using System.Text.Json.Serialization;

namespace ZeNoxXtreme.Models;

public enum DockPosition
{
    Bottom,
    Top,
    Left,
    Right,
    Floating,
    FloatingVertical
}

public enum HoverEffect
{
    Magnify,
    Wave,
    Bounce,
    Glow
}

public enum DockZOrder
{
    AlwaysOnTop,
    Normal,
    AlwaysOnBottom
}

public enum DockItemKind
{
    Application,
    Folder,
    Separator,
    WidgetClock,
    WidgetSystemMonitor,
    WidgetBattery,
    WidgetNetwork,
    WidgetRecycleBin,
    WidgetWeather,
    WidgetWanda,
    WidgetVolume,
    WidgetDiskMeter,
    WidgetMoonPhase,
    SubDock,
    GridStack,
    UserMenu,
    LaunchPad,
    InternalCommand
}

public enum HotspotCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
    TopEdge,
    BottomEdge,
    LeftEdge,
    RightEdge
}

public enum HotspotAction
{
    ShowStartMenu,
    ToggleSpotlight,
    ShowShelf,
    ShowGridStack,
    ShowUserMenu,
    ToggleTaskbar
}

public class DockItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Title { get; set; } = string.Empty;
    public string TargetPath { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public string CustomIconPath { get; set; } = string.Empty;
    public DockItemKind Kind { get; set; } = DockItemKind.Application;
    public List<DockItem> SubItems { get; set; } = new();

    [JsonIgnore]
    public bool IsRunning { get; set; }

    [JsonIgnore]
    public IntPtr ActiveWindowHandle { get; set; }

    [JsonIgnore]
    public int RunningCount { get; set; }
}

public class DockProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Main Dock";
    public bool Enabled { get; set; } = true;
    public DockPosition Position { get; set; } = DockPosition.Bottom;
    public int MonitorIndex { get; set; } = 0;
    public double FloatingX { get; set; } = 200;
    public double FloatingY { get; set; } = 200;
    public double BaseIconSize { get; set; } = 48;
    public double MaxZoomScale { get; set; } = 1.18;
    public double IconSpacing { get; set; } = 8;
    public HoverEffect HoverEffect { get; set; } = HoverEffect.Magnify;
    public bool AutoHide { get; set; } = false;
    public bool AlwaysOnTop { get; set; } = false;
    public DockZOrder ZOrder { get; set; } = DockZOrder.Normal;
    public bool ShowRunningIndicators { get; set; } = true;
    public bool ShowLiveWindowPreviews { get; set; } = false;
    public bool ShowIconReflections { get; set; } = false;
    public double BackgroundOpacity { get; set; } = 0.72;
    public double CornerRadius { get; set; } = 18;
    public string ThemeName { get; set; } = "Obsidian Glass";
    public List<DockItem> Items { get; set; } = new();
}

public class ShelfTab
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Title { get; set; } = "Apps";
    public string? FolderPath { get; set; }
    public List<DockItem> Items { get; set; } = new();
}

public class ShelfProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Main Shelf";
    public bool Enabled { get; set; } = true;
    public bool IsDrawer { get; set; } = false;
    public int MonitorIndex { get; set; } = 0;
    public DockPosition Edge { get; set; } = DockPosition.Top;
    public string ThemeName { get; set; } = "Obsidian Glass";
    public List<ShelfTab> Tabs { get; set; } = new();
}

public class DesktopGadgetProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Title { get; set; } = "Clock";
    public DockItemKind Kind { get; set; } = DockItemKind.WidgetClock;
    public bool Enabled { get; set; } = true;
    public double X { get; set; } = 60;
    public double Y { get; set; } = 60;
    public string ThemeName { get; set; } = "Obsidian Glass";
}

public class HotspotConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Top-Left Start Menu";
    public bool Enabled { get; set; } = true;
    public HotspotCorner Corner { get; set; } = HotspotCorner.TopLeft;
    public HotspotAction Action { get; set; } = HotspotAction.ShowStartMenu;
    public int MonitorIndex { get; set; } = 0;
}

public class UserMenuProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Quick Tools";
    public List<DockItem> Items { get; set; } = new();
}

public class AlarmItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Title { get; set; } = "Reminder";
    public string TimeHHmm { get; set; } = "09:00";
    public bool Daily { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public string? CommandOrPath { get; set; }
    [JsonIgnore]
    public DateTime LastFiredDate { get; set; } = DateTime.MinValue;
}

public class DockConfig
{
    public const string FixedAppName = "ZeNox Xtreme";
    public const string FixedShortName = "ZeNox";
    public const string FixedOwner = "MD SAMIUR RAHMAN TANIM";
    public const string FixedRole = "Software Developer";
    public const string FixedAddress = "Pabna, Bangladesh";
    public const string FixedWhatsApp = "+8801575120682";
    public const string FixedWebsite = "https://codewithtanim.is-a.dev/";
    public const string FixedGitHub = "https://github.com/CodeWithTanim";
    public const string FixedLinkedIn = "https://www.linkedin.com/in/codewithtanim/";
    public const string FixedInstagram = "https://www.instagram.com/codewithtanim/";
    public const string FixedX = "https://x.com/CodeWithTanim/";

    public string BrandName { get; set; } = FixedAppName;
    public string OwnerName { get; set; } = "Your Name / Studio";
    public string CompanyAddress { get; set; } = "Dhaka, Bangladesh";
    public string SupportEmail { get; set; } = "support@zenox.local";
    public string WebsiteUrl { get; set; } = "https://codewithtanim.is-a.dev/";
    public byte UiTintR { get; set; } = 37;
    public byte UiTintG { get; set; } = 44;
    public byte UiTintB { get; set; } = 58;
    public string Language { get; set; } = "English";
    public bool LaunchAtStartup { get; set; } = false;
    public bool EnableTaskbarReplacement { get; set; } = false;
    public int TaskbarMonitorIndex { get; set; } = 0;
    public bool EnableHotspots { get; set; } = false;
    public bool UseSkinnableContextMenus { get; set; } = true;
    public string GlobalThemeName { get; set; } = "Obsidian Glass";

    public string WeatherCity { get; set; } = "Dhaka";
    public double WeatherLat { get; set; } = 23.8103;
    public double WeatherLon { get; set; } = 90.4125;
    public bool UseFahrenheit { get; set; } = false;

    public List<DockProfile> Docks { get; set; } = new();
    public List<ShelfProfile> Shelves { get; set; } = new();
    public List<DesktopGadgetProfile> Gadgets { get; set; } = new();
    public List<HotspotConfig> Hotspots { get; set; } = new();
    public List<UserMenuProfile> UserMenus { get; set; } = new();
    public List<AlarmItem> Alarms { get; set; } = new();

    // Legacy single-dock fallback
    public List<DockItem>? Items { get; set; }
}
