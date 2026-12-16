using System.Runtime.InteropServices;
using ImeHiraganaGuard.Native;

namespace ImeHiraganaGuard;

internal static class Program
{
    private const string MutexName = @"Local\ImeHiraganaGuard.single-instance";

    [STAThread]
    public static int Main(string[] args)
    {
        using var mutex = new Mutex(initiallyOwned: true, MutexName, out var created);
        if (!created)
        {
            return 0;
        }

        try
        {
            if (!OperatingSystem.IsWindows())
            {
                return 1;
            }

            return Win32TrayHost.Run();
        }
        finally
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                mutex.ReleaseMutex();
            }
        }
    }
}
