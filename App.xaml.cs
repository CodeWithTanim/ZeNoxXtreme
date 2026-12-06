using System.Diagnostics;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media.Animation;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;
using ZeNoxXtreme.Views;
using Point = System.Windows.Point;

namespace ZeNoxXtreme;

public partial class App : System.Windows.Application
{
    private NotifyIcon? _trayIcon;
    private readonly List<DockWindow> _dockWindows = new();
    private readonly List<ShelfWindow> _shelfWindows = new();
    private readonly List<DesktopGadgetWindow> _gadgetWindows = new();
    private TaskbarWindow? _taskbarWindow;
    private SpotlightWindow? _spotlightWindow;
    private SkinnableMenuWindow? _skinnableMenu;
    private GridStackWindow? _gridStackWindow;
    private HotspotService? _hotspotService;
    private System.Windows.Threading.DispatcherTimer? _alarmTimer;
    private DockConfig _config = new();
    private Mutex? _instanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, ex) =>
        {
            System.Windows.MessageBox.Show($"Startup/Runtime Error:\n{ex.Exception.Message}", "ZeNox Pro");
            ex.Handled = true;
        };

        Win32Interop.timeBeginPeriod(1);
        Timeline.DesiredFrameRateProperty.OverrideMetadata(
            typeof(Timeline),
            new FrameworkPropertyMetadata { DefaultValue = 144 });

        _instanceMutex = new Mutex(true, "ZeNoxXtreme_SingleInstance_Mutex", out bool isNew);
        if (!isNew)
        {
            Shutdown();
            return;
        }

        _config = ConfigService.Load();
        _spotlightWindow = new SpotlightWindow(_config);
        _skinnableMenu = new SkinnableMenuWindow();
        _gridStackWindow = new GridStackWindow();

        _hotspotService = new HotspotService(_config, OnHotspotTriggered);
        _hotspotService.Start();

        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.Invoke(SyncDocks);

        _alarmTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(25) };
        _alarmTimer.Tick += (_, _) => CheckAlarms();
        _alarmTimer.Start();

        SyncDocks();
        SetupTrayIcon(_config.BrandName);

        // Trim unused startup working-set RAM after initialization
        _ = Task.Delay(2000).ContinueWith(_ => Dispatcher.Invoke(Win32Interop.TrimWorkingSet));
    }

    private void OnHotspotTriggered(HotspotAction action, Point pt)
    {
        var theme = ThemeService.GetAllThemes().FirstOrDefault(t => t.Name == _config.GlobalThemeName)
                    ?? ThemeService.GetAllThemes()[0];

        switch (action)
        {
            case HotspotAction.ShowStartMenu:
                ShowStartMenu(pt);
                break;
            case HotspotAction.ToggleSpotlight:
                _spotlightWindow?.OpenLauncher();
                break;
            case HotspotAction.ShowGridStack:
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                _gridStackWindow?.ShowFolder("Desktop Grid Stack", desktop, pt, theme);
                break;
            case HotspotAction.ShowUserMenu:
                if (_config.UserMenus.Count > 0)
                {
                    var entries = _config.UserMenus[0].Items.Select(i => new SkinnableMenuEntry
                    {
                        Text = i.Title,
                        IconImage = Win32Interop.ExtractIconForPath(i.TargetPath),
                        OnClick = () => { try { Process.Start(new ProcessStartInfo(i.TargetPath, i.Arguments) { UseShellExecute = true }); } catch { } }
                    });
                    _skinnableMenu?.ShowMenu(entries, pt, theme);
                }
                break;
            case HotspotAction.ShowShelf:
                if (_config.Shelves.Count > 0)
                {
                    _config.Shelves[0].Enabled = !_config.Shelves[0].Enabled;
                    SyncDocks();
                }
                break;
            case HotspotAction.ToggleTaskbar:
                _config.EnableTaskbarReplacement = !_config.EnableTaskbarReplacement;
                SyncDocks();
                break;
        }
    }

    public void ShowStartMenu(Point pt)
    {
        var theme = ThemeService.GetAllThemes().FirstOrDefault(t => t.Name == _config.GlobalThemeName)
                    ?? ThemeService.GetAllThemes()[0];

        var entries = new List<SkinnableMenuEntry>
        {
            new() { Text = _config.BrandName.ToUpperInvariant(), IsHeader = true },
            new() { Text = "Spotlight Search (Alt+Space)", IconEmoji = "🔍", OnClick = () => _spotlightWindow?.OpenLauncher() },
            new() { Text = "Start Menu Organizer Pro", IconEmoji = "📂", OnClick = () => new StartMenuOrganizerWindow(_config, SyncDocks).Show() },
            new() { Text = "Font Browser", IconEmoji = "🔤", OnClick = () => new FontBrowserWindow().Show() },
            new() { Text = "1,080+ Tile Pack Browser", IconEmoji = "🎨", OnClick = () => new TilePackBrowserWindow().Show() },
            new() { IsSeparator = true },
            new() { Text = "Pinned Apps", IsHeader = true }
        };

        if (_config.Docks.Count > 0)
        {
            foreach (var item in _config.Docks[0].Items.Where(i => i.Kind == DockItemKind.Application).Take(8))
            {
                entries.Add(new SkinnableMenuEntry
                {
                    Text = item.Title,
                    IconImage = Win32Interop.ExtractIconForPath(item.TargetPath),
                    OnClick = () => { try { Process.Start(new ProcessStartInfo(item.TargetPath, item.Arguments) { UseShellExecute = true }); } catch { } }
                });
            }
        }

        entries.Add(new SkinnableMenuEntry { IsSeparator = true });
        entries.Add(new SkinnableMenuEntry { Text = "Settings Studio...", IconEmoji = "⚙", OnClick = () => OpenSettings() });
        entries.Add(new SkinnableMenuEntry { Text = $"Exit {_config.BrandName}", IconEmoji = "⏻", OnClick = () => Shutdown() });

        _skinnableMenu?.ShowMenu(entries, pt, theme);
    }

    public void RefreshActiveDocks()
    {
        foreach (var w in _dockWindows)
            w.ApplyConfigAndRebuild();
    }

    public void SyncDocks()
    {
        foreach (var w in _dockWindows) w.Close();
        _dockWindows.Clear();

        foreach (var s in _shelfWindows) s.Close();
        _shelfWindows.Clear();

        foreach (var g in _gadgetWindows) g.Close();
        _gadgetWindows.Clear();

        _taskbarWindow?.Close();
        _taskbarWindow = null;

        if (_spotlightWindow == null) return;

        bool primaryAssigned = false;
        foreach (var profile in _config.Docks.Where(d => d.Enabled))
        {
            var win = new DockWindow(
                _config,
                profile,
                _spotlightWindow,
                SyncDocks,
                OpenSettings,
                isPrimaryHotkeyHost: !primaryAssigned);
            primaryAssigned = true;
            _dockWindows.Add(win);
            win.Show();
        }

        foreach (var shelf in _config.Shelves.Where(s => s.Enabled))
        {
            var sw = new ShelfWindow(shelf);
            _shelfWindows.Add(sw);
            sw.Show();
        }

        foreach (var gadget in _config.Gadgets.Where(g => g.Enabled))
        {
            var gw = new DesktopGadgetWindow(_config, gadget);
            _gadgetWindows.Add(gw);
            gw.Show();
        }

        if (_config.EnableTaskbarReplacement)
        {
            _taskbarWindow = new TaskbarWindow(_config, ShowStartMenu);
            _taskbarWindow.Show();
        }
    }

    private void ShowInForeground(Window win)
    {
        win.Show();
        if (win.WindowState == WindowState.Minimized)
            win.WindowState = WindowState.Normal;
        win.Topmost = true;
        win.Activate();
        win.Topmost = false;
    }

    private void OpenSettings(string? profileId = null)
    {
        ShowInForeground(new SettingsWindow(_config, SyncDocks, RefreshActiveDocks, profileId));
    }

    private void SetupTrayIcon(string brandName)
    {
        Icon appIcon = SystemIcons.Application;
        string icoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "app.ico");
        if (System.IO.File.Exists(icoPath))
            try { appIcon = new Icon(icoPath); } catch { }

        _trayIcon = new NotifyIcon
        {
            Icon = appIcon,
            Text = brandName,
            Visible = true
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Preferences...", null, (_, _) => OpenSettings());
        menu.Items.Add("Quick Search (Alt+Space)", null, (_, _) => _spotlightWindow?.OpenLauncher());
        menu.Items.Add("Create New Dock", null, (_, _) =>
        {
            int nextIdx = _config.Docks.Count + 1;
            int nextMon = (nextIdx - 1) % Math.Max(1, Screen.AllScreens.Length);
            var nd = ConfigService.CreateNewDockProfile($"Dock {nextIdx}", nextMon, DockPosition.Bottom);
            _config.Docks.Add(nd);
            ConfigService.Save(_config);
            SyncDocks();
            OpenSettings(nd.Id);
        });

        var toolsMenu = new ToolStripMenuItem("Tools");
        toolsMenu.DropDownItems.Add("Start Menu Organizer", null, (_, _) => ShowInForeground(new StartMenuOrganizerWindow(_config, SyncDocks)));
        toolsMenu.DropDownItems.Add("Font Browser", null, (_, _) => ShowInForeground(new FontBrowserWindow()));
        toolsMenu.DropDownItems.Add("1,080+ Tile Pack", null, (_, _) => ShowInForeground(new TilePackBrowserWindow()));
        toolsMenu.DropDownItems.Add("Alarm Manager", null, (_, _) => ShowInForeground(new AlarmManagerWindow(_config)));
        menu.Items.Add(toolsMenu);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add($"Exit {brandName}", null, (_, _) =>
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            Shutdown();
        });

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.DoubleClick += (_, _) => OpenSettings();
    }

    private void CheckAlarms()
    {
        var now = DateTime.Now;
        string hhmm = now.ToString("HH:mm");
        foreach (var alarm in _config.Alarms.Where(a => a.Enabled))
        {
            if (alarm.TimeHHmm == hhmm && alarm.LastFiredDate.Date != now.Date)
            {
                alarm.LastFiredDate = now.Date;
                if (!string.IsNullOrEmpty(alarm.CommandOrPath))
                    try { Process.Start(new ProcessStartInfo(alarm.CommandOrPath) { UseShellExecute = true }); } catch { }
                System.Windows.MessageBox.Show($"⏰ {alarm.Title} ({alarm.TimeHHmm})", _config.BrandName);
            }
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _alarmTimer?.Stop();
        _hotspotService?.Stop();
        Win32Interop.timeEndPeriod(1);
        _trayIcon?.Dispose();
        _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
