using System.Runtime.InteropServices;
using ImeHiraganaGuard.Native;

namespace ImeHiraganaGuard.Services;

/// <summary>
/// Polls the foreground window's IME. When IME is on and the conversion
/// mode has no IME_CMODE_NATIVE (half- or full-width alphanumeric),
/// forces hiragana (NATIVE | FULLSHAPE), preserving other mode bits.
/// Does nothing when IME is off.
/// </summary>
internal sealed class ImeGuardService
{
    private bool _initialized;
    private bool _wasOpen;

    public void Tick(bool enabled, bool correctOnlyOnImeOn)
    {
        if (!enabled)
        {
            _initialized = false;
            _wasOpen = false;
            return;
        }

        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        TryCorrect(correctOnlyOnImeOn);
    }

    private void TryCorrect(bool correctOnlyOnImeOn)
    {
        var hwnd = GetFocusWindow();
        if (hwnd == 0)
        {
            return;
        }

        var imeWnd = NativeMethods.ImmGetDefaultIMEWnd(hwnd);
        if (imeWnd == 0)
        {
            return;
        }

        if (!NativeMethods.TrySendImeControl(imeWnd, NativeMethods.IMC_GETOPENSTATUS, 0, out var openResult))
        {
            return;
        }

        var isOpen = openResult != 0;

        if (!_initialized)
        {
            _wasOpen = isOpen;
            _initialized = true;
            // Skip the first sample in transition mode so launching the
            // app does not look like an off→on edge.
            if (correctOnlyOnImeOn)
            {
                return;
            }
        }

        var shouldCorrect = isOpen && (!correctOnlyOnImeOn || !_wasOpen);
        _wasOpen = isOpen;

        if (!shouldCorrect)
        {
            return;
        }

        if (!NativeMethods.TrySendImeControl(imeWnd, NativeMethods.IMC_GETCONVERSIONMODE, 0, out var modeResult))
        {
            return;
        }

        var mode = (uint)modeResult;
        if (!TryGetCorrectedMode(mode, out var newMode))
        {
            return;
        }

        NativeMethods.TrySendImeControl(imeWnd, NativeMethods.IMC_SETCONVERSIONMODE, (nint)newMode, out _);
    }

    /// <summary>
    /// Returns true when <paramref name="currentMode"/> is alphanumeric
    /// (no NATIVE bit) and a hiragana mode should be applied.
    /// </summary>
    internal static bool TryGetCorrectedMode(uint currentMode, out uint newMode)
    {
        if ((currentMode & NativeMethods.IME_CMODE_NATIVE) != 0)
        {
            newMode = currentMode;
            return false;
        }

        // Drop language bits (NATIVE/KATAKANA) then force hiragana + full-width.
        // Other flags such as IME_CMODE_ROMAN are left intact.
        newMode = (currentMode & ~NativeMethods.IME_CMODE_LANGUAGE)
                  | NativeMethods.IME_CMODE_NATIVE
                  | NativeMethods.IME_CMODE_FULLSHAPE;
        return newMode != currentMode;
    }

    private static nint GetFocusWindow()
    {
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == 0)
        {
            return 0;
        }

        var threadId = NativeMethods.GetWindowThreadProcessId(foreground, out _);
        var info = new GUITHREADINFO
        {
            cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>()
        };

        if (NativeMethods.GetGUIThreadInfo(threadId, ref info))
        {
            if (info.hwndFocus != 0)
            {
                return info.hwndFocus;
            }

            if (info.hwndActive != 0)
            {
                return info.hwndActive;
            }
        }

        return foreground;
    }
}
