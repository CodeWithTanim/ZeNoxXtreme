using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace ZeNoxXtreme.Services;

public static class InternalCommandsService
{
    [DllImport("user32.dll")]
    private static extern bool LockWorkStation();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    private const int HWND_BROADCAST = 0xffff;
    private const uint WM_SYSCOMMAND = 0x0112;
    private static readonly IntPtr SC_MONITORPOWER = (IntPtr)0xF170;

    public static readonly IReadOnlyList<(string Id, string Title, string Emoji)> AllCommands = new[]
    {
        ("EmptyRecycleBin", "Empty Recycle Bin", "🗑"),
        ("LockPC", "Lock Workstation", "🔒"),
        ("MonitorOff", "Turn Off Monitor", "🖥"),
        ("ShowDesktop", "Show Desktop", "🪟"),
        ("OpenControlPanel", "Control Panel", "🎛"),
        ("OpenThisPC", "This PC", "💻"),
        ("OpenTaskMgr", "Task Manager", "📊"),
        ("OpenSnipping", "Screenshot / Snip", "✂"),
        ("OpenSettings", "Windows Settings", "⚙"),
        ("VolumeMixer", "Volume Mixer", "🔊"),
    };

    public static void Execute(string commandId)
    {
        try
        {
            switch (commandId)
            {
                case "EmptyRecycleBin":
                    Win32Interop.SHEmptyRecycleBin(IntPtr.Zero, null, 0);
                    break;
                case "LockPC":
                    LockWorkStation();
                    break;
                case "MonitorOff":
                    SendMessage((IntPtr)HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, (IntPtr)2);
                    break;
                case "ShowDesktop":
                    Process.Start(new ProcessStartInfo("explorer.exe", "shell:::{3080F90D-D7AD-11D9-BD98-0000947B0257}") { UseShellExecute = true });
                    break;
                case "OpenControlPanel":
                    Process.Start(new ProcessStartInfo("explorer.exe", "shell:::{26EE0668-A00A-44D7-9371-BEB064C98683}") { UseShellExecute = true });
                    break;
                case "OpenThisPC":
                    Process.Start(new ProcessStartInfo("explorer.exe", "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}") { UseShellExecute = true });
                    break;
                case "OpenTaskMgr":
                    Process.Start(new ProcessStartInfo("Taskmgr.exe") { UseShellExecute = true });
                    break;
                case "OpenSnipping":
                    Process.Start(new ProcessStartInfo("ms-screenclip:") { UseShellExecute = true });
                    break;
                case "OpenSettings":
                    Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true });
                    break;
                case "VolumeMixer":
                    Process.Start(new ProcessStartInfo("sndvol.exe") { UseShellExecute = true });
                    break;
            }
        }
        catch { }
    }

    public static (double usedPct, double freeGb, double totalGb) GetSystemDriveStats()
    {
        try
        {
            var root = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            var di = new DriveInfo(root);
            if (di.IsReady && di.TotalSize > 0)
            {
                double total = Math.Round(di.TotalSize / (1024.0 * 1024 * 1024), 0);
                double free = Math.Round(di.AvailableFreeSpace / (1024.0 * 1024 * 1024), 0);
                double usedPct = Math.Round((1.0 - (double)di.AvailableFreeSpace / di.TotalSize) * 100, 0);
                return (usedPct, free, total);
            }
        }
        catch { }
        return (0, 0, 0);
    }

    public static (string emoji, string label) GetMoonPhase()
    {
        // Known new moon epoch: Jan 6, 2000 18:14 UTC
        var epoch = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
        double days = (DateTime.UtcNow - epoch).TotalDays;
        double cycle = 29.53058867;
        double phase = (days % cycle) / cycle;
        if (phase < 0) phase += 1;

        return phase switch
        {
            < 0.0625 => ("🌑", "New"),
            < 0.1875 => ("🌒", "Wax Cres"),
            < 0.3125 => ("🌓", "1st Qtr"),
            < 0.4375 => ("🌔", "Wax Gib"),
            < 0.5625 => ("🌕", "Full"),
            < 0.6875 => ("🌖", "Wan Gib"),
            < 0.8125 => ("🌗", "3rd Qtr"),
            < 0.9375 => ("🌘", "Wan Cres"),
            _ => ("🌑", "New")
        };
    }
}
