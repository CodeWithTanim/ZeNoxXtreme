using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using ZeNoxXtreme.Models;

namespace ZeNoxXtreme.Services;

public static class ConfigService
{
    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ZeNoxXtreme");

    private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public static DockConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<DockConfig>(json, JsonOpts);
                if (cfg != null)
                {
                    if (cfg.Docks.Count == 0 && cfg.Items != null && cfg.Items.Count > 0)
                    {
                        cfg.Docks.Add(new DockProfile { Name = "Main Dock", Items = cfg.Items });
                        cfg.Items = null;
                    }
                    EnsureDefaultsPopulated(cfg);
                    cfg.LaunchAtStartup = IsStartupRegistryEnabled();
                    return cfg;
                }
            }
        }
        catch { }

        var def = CreateDefault();
        Save(def);
        return def;
    }

    public static void Save(DockConfig config)
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(config, JsonOpts));
            ApplyStartupSetting(config.LaunchAtStartup);
        }
        catch { }
    }

    public static void ExportBackup(DockConfig config, string targetPath)
    {
        File.WriteAllText(targetPath, JsonSerializer.Serialize(config, JsonOpts));
    }

    public static DockConfig? ImportBackup(string sourcePath)
    {
        if (sourcePath.EndsWith(".wbk", StringComparison.OrdinalIgnoreCase))
        {
            var wbkCfg = ImportWinstepWbk(sourcePath);
            EnsureDefaultsPopulated(wbkCfg);
            Save(wbkCfg);
            return wbkCfg;
        }

        var json = File.ReadAllText(sourcePath);
        var cfg = JsonSerializer.Deserialize<DockConfig>(json, JsonOpts);
        if (cfg != null)
        {
            EnsureDefaultsPopulated(cfg);
            Save(cfg);
        }
        return cfg;
    }

    private static DockConfig ImportWinstepWbk(string path)
    {
        var cfg = new DockConfig();
        var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        string currentSection = "";

        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                currentSection = line[1..^1].Trim();
                if (!sections.ContainsKey(currentSection))
                    sections[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq > 0 && !string.IsNullOrEmpty(currentSection))
            {
                sections[currentSection][line[..eq].Trim()] = line[(eq + 1)..].Trim();
            }
        }

        static string Get(Dictionary<string, string> d, string k, string def = "") =>
            d.TryGetValue(k, out var v) ? v : def;

        // Parse [DOCKS]
        if (sections.TryGetValue("DOCKS", out var docksSec))
        {
            int noDocks = int.TryParse(Get(docksSec, "NoDocks", "0"), out int nd) ? nd : 0;
            var screens = System.Windows.Forms.Screen.AllScreens;

            for (int d = 1; d <= noDocks; d++)
            {
                string rawName = Get(docksSec, $"DockName{d}", $"Dock {d}").Replace("/", "");
                if (string.IsNullOrWhiteSpace(rawName)) rawName = $"Dock {d}";

                int orient = int.TryParse(Get(docksSec, $"DockOrientation{d}", "3"), out int o) ? o : 3;
                bool docked = !Get(docksSec, $"DockDocked{d}", "True").Equals("False", StringComparison.OrdinalIgnoreCase);
                double iconSize = double.TryParse(Get(docksSec, $"DockIconSize{d}", "48"), out double isz) ? isz : 48;
                double spacing = double.TryParse(Get(docksSec, $"DockIconSpacing{d}", "8"), out double sp) ? sp : 8;
                int posX = int.TryParse(Get(docksSec, $"DockPosX{d}", "0"), out int px) ? px : 0;
                int posY = int.TryParse(Get(docksSec, $"DockPosY{d}", "0"), out int py) ? py : 0;
                int dockAlpha = int.TryParse(Get(docksSec, $"DockAlpha{d}", "0"), out int da) ? da : 0;
                // In Winstep .wbk, DockAlpha=1 (or 255) often means transparent background
                double bgOpacity = dockAlpha == 1 ? 0.0 : (dockAlpha > 1 ? Math.Clamp(1.0 - dockAlpha / 255.0, 0.0, 1.0) : 0.72);

                int monitorIdx = 0;
                for (int s = 0; s < screens.Length; s++)
                {
                    if (screens[s].Bounds.Contains(posX, posY))
                    {
                        monitorIdx = s;
                        break;
                    }
                }

                DockPosition pos = !docked
                    ? (orient is 0 or 1 ? DockPosition.FloatingVertical : DockPosition.Floating)
                    : orient switch
                    {
                        0 => DockPosition.Left,
                        1 => DockPosition.Right,
                        2 => DockPosition.Top,
                        _ => DockPosition.Bottom
                    };

                var profile = new DockProfile
                {
                    Name = rawName,
                    Position = pos,
                    MonitorIndex = monitorIdx,
                    FloatingX = posX,
                    FloatingY = posY,
                    BaseIconSize = Math.Clamp(iconSize, 32, 80),
                    IconSpacing = Math.Clamp(spacing, 2, 24),
                    BackgroundOpacity = bgOpacity,
                    Enabled = true
                };

                int noItems = int.TryParse(Get(docksSec, $"DockNoItems{d}", "0"), out int ni) ? ni : 0;
                for (int i = 0; i < noItems; i++)
                {
                    string label = Get(docksSec, $"{d}Label{i}", "");
                    string itemPath = Get(docksSec, $"{d}Path{i}", "");
                    string iconPath = Get(docksSec, $"{d}IconPath{i}", "");
                    string args = Get(docksSec, $"{d}Args{i}", "");
                    int type = int.TryParse(Get(docksSec, $"{d}Type{i}", "1"), out int tp) ? tp : 1;

                    if (type == 0)
                    {
                        profile.Items.Add(new DockItem { Title = "Separator", Kind = DockItemKind.Separator });
                        continue;
                    }

                    if (type == 3)
                    {
                        DockItemKind wk = itemPath switch
                        {
                            "1" => DockItemKind.WidgetRecycleBin,
                            "2" or "6" => DockItemKind.WidgetSystemMonitor,
                            "4" => DockItemKind.WidgetWeather,
                            "5" => DockItemKind.WidgetNetwork,
                            "7" => DockItemKind.WidgetWanda,
                            "9" => DockItemKind.WidgetBattery,
                            _ => DockItemKind.WidgetClock
                        };
                        profile.Items.Add(new DockItem { Title = string.IsNullOrEmpty(label) ? wk.ToString() : label, Kind = wk });
                        continue;
                    }

                    if (itemPath == "*12")
                    {
                        itemPath = "explorer.exe";
                        args = "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
                    }

                    profile.Items.Add(new DockItem
                    {
                        Title = string.IsNullOrEmpty(label) ? Path.GetFileNameWithoutExtension(itemPath) : label,
                        TargetPath = itemPath,
                        Arguments = args,
                        CustomIconPath = File.Exists(iconPath) ? iconPath : "",
                        Kind = Directory.Exists(itemPath) ? DockItemKind.Folder : DockItemKind.Application
                    });
                }

                cfg.Docks.Add(profile);
            }
        }

        // Parse [SHELF]
        if (sections.TryGetValue("SHELF", out var shelfSec))
        {
            bool disabled = Get(shelfSec, "Disabled", "True").Equals("True", StringComparison.OrdinalIgnoreCase);
            int noTabs = int.TryParse(Get(shelfSec, "NoTabs", "0"), out int nt) ? nt : 0;
            var shelf = new ShelfProfile
            {
                Name = "Imported Shelf",
                Enabled = !disabled,
                Edge = DockPosition.Top
            };

            for (int t = 1; t <= noTabs; t++)
            {
                string tabName = Get(shelfSec, $"TabName{t}", $"Tab {t}");
                int tabItems = int.TryParse(Get(shelfSec, $"TabNoItems{t}", "0"), out int ti) ? ti : 0;
                var tab = new ShelfTab { Title = tabName };
                for (int i = 0; i < tabItems; i++)
                {
                    string lbl = Get(shelfSec, $"{t}Label{i}", "");
                    string pth = Get(shelfSec, $"{t}Path{i}", "");
                    if (!string.IsNullOrEmpty(lbl) || !string.IsNullOrEmpty(pth))
                        tab.Items.Add(new DockItem { Title = lbl, TargetPath = pth });
                }
                shelf.Tabs.Add(tab);
            }
            if (shelf.Tabs.Count > 0)
                cfg.Shelves.Add(shelf);
        }

        return cfg;
    }

    public static DockConfig ResetToDefaults()
    {
        var def = CreateDefault();
        Save(def);
        return def;
    }

    public static bool IsStartupRegistryEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: false);
            return key?.GetValue("ZeNoxXtreme") != null;
        }
        catch { return false; }
    }

    public static void ApplyStartupSetting(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
            if (key == null) return;

            if (enabled)
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath))
                    key.SetValue("ZeNoxXtreme", $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue("ZeNoxXtreme", throwOnMissingValue: false);
            }
        }
        catch { }
    }

    public static DockProfile CreateNewDockProfile(string name, int monitorIndex = 0, DockPosition position = DockPosition.Bottom)
    {
        string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string sysDir = Environment.SystemDirectory;

        return new DockProfile
        {
            Name = name,
            MonitorIndex = monitorIndex,
            Position = position,
            Items = new List<DockItem>
            {
                new() { Title = "File Explorer", TargetPath = Path.Combine(winDir, "explorer.exe"), Kind = DockItemKind.Application },
                new() { Title = "Terminal", TargetPath = Path.Combine(sysDir, "cmd.exe"), Kind = DockItemKind.Application },
                new() { Title = "Separator", Kind = DockItemKind.Separator },
                new() { Title = "Clock", Kind = DockItemKind.WidgetClock },
                new() { Title = "System Monitor", Kind = DockItemKind.WidgetSystemMonitor }
            }
        };
    }

    private static void EnsureDefaultsPopulated(DockConfig cfg)
    {
        string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string sysDir = Environment.SystemDirectory;
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        if (cfg.Docks.Count == 0)
            cfg.Docks.Add(CreateDefaultDock());

        if (cfg.Shelves.Count == 0)
        {
            cfg.Shelves.Add(new ShelfProfile
            {
                Name = "Main Shelf",
                Enabled = false,
                IsDrawer = false,
                Edge = DockPosition.Top,
                Tabs = new List<ShelfTab>
                {
                    new()
                    {
                        Title = "Quick Apps",
                        Items = new List<DockItem>
                        {
                            new() { Title = "Explorer", TargetPath = Path.Combine(winDir, "explorer.exe") },
                            new() { Title = "Notepad", TargetPath = Path.Combine(sysDir, "notepad.exe") },
                            new() { Title = "Calculator", TargetPath = Path.Combine(sysDir, "calc.exe") },
                            new() { Title = "Task Manager", TargetPath = Path.Combine(sysDir, "Taskmgr.exe") }
                        }
                    },
                    new() { Title = "Desktop", FolderPath = desktop },
                    new() { Title = "Documents", FolderPath = docs }
                }
            });
            cfg.Shelves.Add(new ShelfProfile
            {
                Name = "Side Drawer",
                Enabled = false,
                IsDrawer = true,
                Edge = DockPosition.Right,
                Tabs = new List<ShelfTab>
                {
                    new() { Title = "Drawer", FolderPath = desktop }
                }
            });
        }

        if (cfg.Hotspots.Count == 0)
        {
            cfg.Hotspots.Add(new HotspotConfig { Name = "Top-Left: Start Menu", Corner = HotspotCorner.TopLeft, Action = HotspotAction.ShowStartMenu, Enabled = false });
            cfg.Hotspots.Add(new HotspotConfig { Name = "Top-Right: Spotlight", Corner = HotspotCorner.TopRight, Action = HotspotAction.ToggleSpotlight, Enabled = false });
            cfg.Hotspots.Add(new HotspotConfig { Name = "Bottom-Right: Quick Grid", Corner = HotspotCorner.BottomRight, Action = HotspotAction.ShowGridStack, Enabled = false });
        }

        if (cfg.UserMenus.Count == 0)
        {
            cfg.UserMenus.Add(new UserMenuProfile
            {
                Name = "Power & System Menu",
                Items = new List<DockItem>
                {
                    new() { Title = "Task Manager", TargetPath = Path.Combine(sysDir, "Taskmgr.exe") },
                    new() { Title = "Control Panel", TargetPath = Path.Combine(sysDir, "control.exe") },
                    new() { Title = "Command Prompt", TargetPath = Path.Combine(sysDir, "cmd.exe") },
                    new() { Title = "Device Manager", TargetPath = Path.Combine(sysDir, "devmgmt.msc") }
                }
            });
        }
    }

    private static DockProfile CreateDefaultDock()
    {
        string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string sysDir = Environment.SystemDirectory;
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        var mainDock = new DockProfile
        {
            Name = "Main Dock",
            Position = DockPosition.Bottom,
            MonitorIndex = 0
        };

        mainDock.Items.Add(new DockItem { Title = "File Explorer", TargetPath = Path.Combine(winDir, "explorer.exe"), Kind = DockItemKind.Application });
        mainDock.Items.Add(new DockItem { Title = "Edge / Browser", TargetPath = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", Kind = DockItemKind.Application });
        mainDock.Items.Add(new DockItem { Title = "Terminal", TargetPath = Path.Combine(sysDir, "cmd.exe"), Kind = DockItemKind.Application });
        mainDock.Items.Add(new DockItem { Title = "Notepad", TargetPath = Path.Combine(sysDir, "notepad.exe"), Kind = DockItemKind.Application });
        mainDock.Items.Add(new DockItem
        {
            Title = "Tools Sub-Dock",
            Kind = DockItemKind.SubDock,
            SubItems = new List<DockItem>
            {
                new() { Title = "Task Manager", TargetPath = Path.Combine(sysDir, "Taskmgr.exe") },
                new() { Title = "Calculator", TargetPath = Path.Combine(sysDir, "calc.exe") },
                new() { Title = "Paint", TargetPath = Path.Combine(sysDir, "mspaint.exe") }
            }
        });
        mainDock.Items.Add(new DockItem
        {
            Title = "Desktop Grid",
            TargetPath = desktop,
            Kind = DockItemKind.GridStack
        });
        mainDock.Items.Add(new DockItem { Title = "Separator", Kind = DockItemKind.Separator });
        mainDock.Items.Add(new DockItem { Title = "System Monitor", Kind = DockItemKind.WidgetSystemMonitor });
        mainDock.Items.Add(new DockItem { Title = "Network Meter", Kind = DockItemKind.WidgetNetwork });
        mainDock.Items.Add(new DockItem { Title = "Weather", Kind = DockItemKind.WidgetWeather });
        mainDock.Items.Add(new DockItem { Title = "Wanda Fortune", Kind = DockItemKind.WidgetWanda });
        mainDock.Items.Add(new DockItem { Title = "Battery", Kind = DockItemKind.WidgetBattery });
        mainDock.Items.Add(new DockItem { Title = "Clock", Kind = DockItemKind.WidgetClock });
        mainDock.Items.Add(new DockItem { Title = "Recycle Bin", Kind = DockItemKind.WidgetRecycleBin });

        return mainDock;
    }

    private static DockConfig CreateDefault()
    {
        var cfg = new DockConfig();
        cfg.Docks.Add(CreateDefaultDock());
        EnsureDefaultsPopulated(cfg);
        return cfg;
    }
}
