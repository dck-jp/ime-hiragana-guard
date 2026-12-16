using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using ImeHiraganaGuard.Services;

namespace ImeHiraganaGuard.Native;

[SupportedOSPlatform("windows")]
internal static unsafe class Win32TrayHost
{
    private const string WindowClassName = "ImeHiraganaGuard.TrayWnd";
    private const uint TrayIconId = 1u;
    private const uint TrayCallbackMessage = NativeMethods.WM_APP + 1;
    private const uint PollTimerId = 1u;
    private const uint PollIntervalMs = 200u;

    private const int CmdToggleEnabled = 1001;
    private const int CmdModeTransition = 1002;
    private const int CmdModeAlways = 1003;
    private const int CmdToggleStartup = 1004;
    private const int CmdExit = 1005;

    private static ImeGuardService? _guard;
    private static TrayState? _state;
    private static uint _taskbarCreatedMessage;
    private static nint _appIcon;
    private static bool _iconAdded;

    public static int Run()
    {
        _guard = new ImeGuardService();
        _state = new TrayState(SettingsStore.Load());
        _taskbarCreatedMessage = NativeMethods.RegisterWindowMessageW("TaskbarCreated");
        var hInstance = NativeMethods.GetModuleHandleW(0);
        _appIcon = LoadAppIcon(hInstance);

        var wc = new WNDCLASSEXW
        {
            cbSize = (uint)sizeof(WNDCLASSEXW),
            lpfnWndProc = &WndProc,
            hInstance = hInstance,
        };
        fixed (char* cls = WindowClassName)
        {
            wc.lpszClassName = cls;
            NativeMethods.RegisterClassExW(ref wc);
        }

        var hwnd = NativeMethods.CreateWindowExW(0, WindowClassName, "", 0, 0, 0, 0, 0, 0, 0, hInstance, 0);
        if (hwnd == 0)
        {
            return 1;
        }

        UpdateTrayIcon(hwnd, add: true);
        NativeMethods.SetTimer(hwnd, PollTimerId, PollIntervalMs, 0);

        MSG msg;
        int ret;
        while ((ret = NativeMethods.GetMessageW(out msg, 0, 0, 0)) > 0)
        {
            NativeMethods.TranslateMessage(ref msg);
            NativeMethods.DispatchMessageW(ref msg);
        }

        return 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WndProc(nint hwnd, uint msg, nuint wParam, nint lParam)
    {
        try
        {
            if (msg == NativeMethods.WM_TIMER && wParam == PollTimerId)
            {
                _guard?.Tick(_state!.IsEnabled, _state.CorrectOnlyOnImeOn);
                return 0;
            }

            if (msg == TrayCallbackMessage)
            {
                var eventId = (uint)(lParam & 0xFFFF);
                if (eventId == NativeMethods.WM_RBUTTONUP || eventId == NativeMethods.WM_CONTEXTMENU)
                {
                    ShowContextMenu(hwnd);
                }

                return 0;
            }

            if (msg == NativeMethods.WM_DESTROY)
            {
                NativeMethods.KillTimer(hwnd, PollTimerId);
                RemoveTrayIcon(hwnd);
                _state?.Persist();
                NativeMethods.PostQuitMessage(0);
                return 0;
            }

            if (msg == _taskbarCreatedMessage && _taskbarCreatedMessage != 0)
            {
                _iconAdded = false;
                UpdateTrayIcon(hwnd, add: true);
                return 0;
            }

            return NativeMethods.DefWindowProcW(hwnd, msg, wParam, lParam);
        }
        catch
        {
            return 0;
        }
    }

    private static nint LoadAppIcon(nint hInstance)
    {
        var cx = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSMICON);
        var cy = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSMICON);
        var icon = NativeMethods.LoadImageW(hInstance, NativeMethods.IDI_APPICON, NativeMethods.IMAGE_ICON, cx, cy, NativeMethods.LR_SHARED);
        if (icon == 0)
        {
            icon = NativeMethods.LoadIconW(0, NativeMethods.IDI_APPLICATION);
        }

        return icon;
    }

    private static void CopyTooltip(ref NOTIFYICONDATAW data, string text)
    {
        var len = Math.Min(text.Length, 127);
        for (var i = 0; i < len; i++)
        {
            data.szTip[i] = text[i];
        }

        data.szTip[len] = '\0';
    }

    private static void UpdateTrayIcon(nint hwnd, bool add)
    {
        var data = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = hwnd,
            uID = TrayIconId,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP,
            uCallbackMessage = TrayCallbackMessage,
            hIcon = _appIcon,
        };
        CopyTooltip(ref data, _state?.TooltipText ?? string.Empty);

        if (add && !_iconAdded)
        {
            if (NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_ADD, ref data))
            {
                _iconAdded = true;
            }
        }
        else
        {
            NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_MODIFY, ref data);
        }
    }

    private static void RemoveTrayIcon(nint hwnd)
    {
        var data = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = hwnd,
            uID = TrayIconId,
        };
        NativeMethods.Shell_NotifyIconW(NativeMethods.NIM_DELETE, ref data);
        _iconAdded = false;
    }

    private static void ShowContextMenu(nint hwnd)
    {
        var rootMenu = NativeMethods.CreatePopupMenu();
        var modeMenu = NativeMethods.CreatePopupMenu();
        if (rootMenu == 0 || modeMenu == 0)
        {
            if (rootMenu != 0)
            {
                NativeMethods.DestroyMenu(rootMenu);
            }

            if (modeMenu != 0)
            {
                NativeMethods.DestroyMenu(modeMenu);
            }

            return;
        }

        NativeMethods.AppendMenuW(modeMenu, NativeMethods.MF_STRING, (nuint)CmdModeTransition, "IMEオン時のみ補正");
        NativeMethods.AppendMenuW(modeMenu, NativeMethods.MF_STRING, (nuint)CmdModeAlways, "常時補正");
        NativeMethods.CheckMenuRadioItem(
            modeMenu,
            (uint)CmdModeTransition,
            (uint)CmdModeAlways,
            (uint)(_state!.CorrectOnlyOnImeOn ? CmdModeTransition : CmdModeAlways),
            NativeMethods.MF_BYCOMMAND);

        NativeMethods.AppendMenuW(rootMenu, _state!.IsEnabled ? NativeMethods.MF_STRING | NativeMethods.MF_CHECKED : NativeMethods.MF_STRING, (nuint)CmdToggleEnabled, "有効");
        NativeMethods.AppendMenuW(rootMenu, NativeMethods.MF_STRING | NativeMethods.MF_POPUP, (nuint)modeMenu, "補正方法");
        NativeMethods.AppendMenuW(rootMenu, NativeMethods.MF_SEPARATOR, 0, null);
        NativeMethods.AppendMenuW(rootMenu, _state!.StartWithWindows ? NativeMethods.MF_STRING | NativeMethods.MF_CHECKED : NativeMethods.MF_STRING, (nuint)CmdToggleStartup, "スタートアップに登録");
        NativeMethods.AppendMenuW(rootMenu, NativeMethods.MF_SEPARATOR, 0, null);
        NativeMethods.AppendMenuW(rootMenu, NativeMethods.MF_STRING, (nuint)CmdExit, "終了");

        var cmd = 0;
        try
        {
            NativeMethods.GetCursorPos(out var pt);
            NativeMethods.SetForegroundWindow(hwnd);
            cmd = NativeMethods.TrackPopupMenuEx(
                rootMenu,
                NativeMethods.TPM_RIGHTBUTTON | NativeMethods.TPM_BOTTOMALIGN | NativeMethods.TPM_RETURNCMD,
                pt.X,
                pt.Y,
                hwnd,
                0);
            NativeMethods.PostMessageW(hwnd, NativeMethods.WM_NULL, 0, 0);
        }
        finally
        {
            NativeMethods.DestroyMenu(rootMenu);
        }

        switch (cmd)
        {
            case CmdToggleEnabled:
                _state!.ToggleEnabled();
                UpdateTrayIcon(hwnd, add: false);
                break;
            case CmdModeTransition:
                _state!.UseTransitionMode();
                break;
            case CmdModeAlways:
                _state!.UseAlwaysMode();
                break;
            case CmdToggleStartup:
                _state!.ToggleStartWithWindows();
                break;
            case CmdExit:
                NativeMethods.DestroyWindow(hwnd);
                break;
        }
    }
}
