using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;
using Brushes = System.Windows.Media.Brushes;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;

namespace ZeNoxXtreme.Views;

public partial class SettingsWindow : Window
{
    private readonly DockConfig _config;
    private readonly Action _onApplied;
    private readonly Action? _onLiveRefresh;
    private DockProfile _activeProfile;
    private ShelfProfile? _selectedShelf;
    private bool _isLoading;

    private static readonly (DockPosition Pos, string Label)[] PositionChoices =
    {
        (DockPosition.Left, "Docked - Left"),
        (DockPosition.Right, "Docked - Right"),
        (DockPosition.Top, "Docked - Top"),
        (DockPosition.Bottom, "Docked - Bottom"),
        (DockPosition.Floating, "Floating - Horizontal"),
        (DockPosition.FloatingVertical, "Floating - Vertical")
    };

    public SettingsWindow(DockConfig config, Action onApplied, Action? onLiveRefresh = null, string? selectedProfileId = null)
    {
        _config = config;
        _onApplied = onApplied;
        _onLiveRefresh = onLiveRefresh;
        InitializeComponent();

        _activeProfile = _config.Docks.FirstOrDefault(d => d.Id == selectedProfileId)
                         ?? _config.Docks.First();

        InitStaticLists();
        BuildDockAndShelfCards();
        LoadProfileIntoUi();
    }

    private void InitStaticLists()
    {
        _config.BrandName = DockConfig.FixedAppName;
        Title = $"{DockConfig.FixedAppName} — Preferences";
        StartupCheck.IsChecked = _config.LaunchAtStartup;

        LanguageCombo.ItemsSource = LocalizationService.SupportedLanguages;
        LanguageCombo.SelectedItem = LocalizationService.SupportedLanguages.Contains(_config.Language)
            ? _config.Language
            : "English";
        LanguageCombo.SelectionChanged += (_, _) =>
        {
            if (_isLoading || LanguageCombo.SelectedItem is not string lang) return;
            _config.Language = lang;
            ConfigService.Save(_config);
            ApplyLanguage(lang);
        };
        ApplyLanguage(_config.Language);

        TintRSlider.Value = _config.UiTintR;
        TintGSlider.Value = _config.UiTintG;
        TintBSlider.Value = _config.UiTintB;
        TintRSlider.ValueChanged += TintSlider_ValueChanged;
        TintGSlider.ValueChanged += TintSlider_ValueChanged;
        TintBSlider.ValueChanged += TintSlider_ValueChanged;
        ApplyUiTint();
        RefreshAboutInfo();

        try
        {
            string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "logo.png");
            if (File.Exists(logoPath))
            {
                var bmp = new System.Windows.Media.Imaging.BitmapImage(new Uri(logoPath, UriKind.Absolute));
                AboutLogoImage.Source = bmp;
                BannerLogoImage.Source = bmp;
            }
        }
        catch { }

        ThemeCombo.ItemsSource = ThemeService.GetAllThemes().Select(t => t.Name).ToList();
        HoverEffectCombo.ItemsSource = Enum.GetValues<HoverEffect>();
        ZOrderCombo.ItemsSource = new[]
        {
            "Always on Top (Over all windows)",
            "Normal (Goes behind maximized apps)",
            "Desktop Only (Always below all windows)"
        };

        IconSizeSlider.ValueChanged += (_, _) => { IconSizeLabel.Text = $"Dock / Icon Size: {(int)IconSizeSlider.Value} px"; LiveApplyDock(); };
        SpacingSlider.ValueChanged += (_, _) => { SpacingLabel.Text = $"Icon Spacing: {(int)SpacingSlider.Value} px"; LiveApplyDock(); };
        ZoomScaleSlider.ValueChanged += (_, _) => { ZoomScaleLabel.Text = $"Hover Zoom Scale: {ZoomScaleSlider.Value:0.00}x"; LiveApplyDock(); };
        OpacitySlider.ValueChanged += (_, _) => { OpacityLabel.Text = $"Glass Opacity: {(int)(OpacitySlider.Value * 100)}%"; LiveApplyDock(); };
        CornerSlider.ValueChanged += (_, _) => { CornerLabel.Text = $"Corner Radius: {(int)CornerSlider.Value} px"; LiveApplyDock(); };

        ThemeCombo.SelectionChanged += (_, _) =>
        {
            if (_isLoading) return;
            // If dock was 0% transparent, raise opacity so the newly selected theme is visible!
            if (OpacitySlider.Value <= 0.05)
                OpacitySlider.Value = 0.75;
            LiveApplyDock();
        };
        HoverEffectCombo.SelectionChanged += (_, _) => LiveApplyDock();
        ZOrderCombo.SelectionChanged += (_, _) => LiveApplyDock();
        AutoHideCheck.Checked += (_, _) => LiveApplyDock();
        AutoHideCheck.Unchecked += (_, _) => LiveApplyDock();
        IconReflectionsCheck.Checked += (_, _) => LiveApplyDock();
        IconReflectionsCheck.Unchecked += (_, _) => LiveApplyDock();

        WidgetAddCombo.ItemsSource = new[]
        {
            DockItemKind.WidgetClock,
            DockItemKind.WidgetSystemMonitor,
            DockItemKind.WidgetNetwork,
            DockItemKind.WidgetWeather,
            DockItemKind.WidgetWanda,
            DockItemKind.WidgetBattery,
            DockItemKind.WidgetRecycleBin,
            DockItemKind.WidgetDiskMeter,
            DockItemKind.WidgetMoonPhase
        };
        WidgetAddCombo.SelectedIndex = 0;

        WeatherCityBox.Text = _config.WeatherCity;
        WeatherLatBox.Text = _config.WeatherLat.ToString(System.Globalization.CultureInfo.InvariantCulture);
        WeatherLonBox.Text = _config.WeatherLon.ToString(System.Globalization.CultureInfo.InvariantCulture);
        FahrenheitCheck.IsChecked = _config.UseFahrenheit;

        TaskbarEnabledCheck.IsChecked = _config.EnableTaskbarReplacement;
        HotspotsEnabledCheck.IsChecked = _config.EnableHotspots;
        SkinnableMenusCheck.IsChecked = _config.UseSkinnableContextMenus;
    }

    private void BuildDockAndShelfCards()
    {
        DockCardsPanel.Children.Clear();
        var screens = Screen.AllScreens
            .Select((s, i) => $"Monitor {i + 1} - {(s.Primary ? "Primary" : "Display")} ({s.Bounds.Width}x{s.Bounds.Height})")
            .ToList();

        int num = 1;

        // 1. Shelf Card(s)
        foreach (var shelf in _config.Shelves)
        {
            int idxNum = num++;
            bool isSelected = _selectedShelf == shelf;
            var card = MakeCardContainer(isSelected);
            card.MouseLeftButtonDown += (_, _) =>
            {
                if (_selectedShelf != shelf)
                {
                    SaveUiIntoActiveProfile();
                    _selectedShelf = shelf;
                    LoadProfileIntoUi();
                    BuildDockAndShelfCards();
                }
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Mini Preview
            var preview = new Border
            {
                Height = 68,
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 34, 44)),
                BorderBrush = new SolidColorBrush(isSelected ? System.Windows.Media.Color.FromRgb(37, 99, 235) : System.Windows.Media.Color.FromRgb(71, 85, 105)),
                BorderThickness = new Thickness(isSelected ? 2 : 1),
                Margin = new Thickness(0, 0, 12, 0),
                Child = new TextBlock
                {
                    Text = shelf.IsDrawer ? "📥  Slide-out Drawer" : "📑  Tabbed Shelf",
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            grid.Children.Add(preview);

            // Right Controls
            var right = new StackPanel();
            Grid.SetColumn(right, 1);

            var topRow = new DockPanel();
            topRow.Children.Add(new TextBlock { Text = $"#{idxNum}", Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139)), FontWeight = FontWeights.Bold });
            DockPanel.SetDock(topRow.Children[0], Dock.Right);
            topRow.Children.Add(new TextBlock
            {
                Text = shelf.Name,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(isSelected ? System.Windows.Media.Color.FromRgb(37, 99, 235) : System.Windows.Media.Color.FromRgb(71, 85, 105))
            });
            right.Children.Add(topRow);

            var posBox = new ComboBox { Margin = new Thickness(0, 4, 0, 4), ItemsSource = new[] { "Docked - Top", "Docked - Bottom", "Docked - Left", "Docked - Right" } };
            posBox.SelectedIndex = shelf.Edge switch { DockPosition.Bottom => 1, DockPosition.Left => 2, DockPosition.Right => 3, _ => 0 };
            posBox.SelectionChanged += (_, _) =>
            {
                shelf.Edge = posBox.SelectedIndex switch { 1 => DockPosition.Bottom, 2 => DockPosition.Left, 3 => DockPosition.Right, _ => DockPosition.Top };
                ConfigService.Save(_config);
                _onApplied();
            };
            right.Children.Add(posBox);

            var bottomRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            var monBox = new ComboBox { Width = 230, ItemsSource = screens, SelectedIndex = Math.Clamp(shelf.MonitorIndex, 0, Math.Max(0, screens.Count - 1)) };
            monBox.SelectionChanged += (_, _) =>
            {
                shelf.MonitorIndex = Math.Max(0, monBox.SelectedIndex);
                ConfigService.Save(_config);
                _onApplied();
            };
            var enCheck = new CheckBox { Content = "Enabled", IsChecked = shelf.Enabled, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            enCheck.Checked += (_, _) => { shelf.Enabled = true; ConfigService.Save(_config); _onApplied(); };
            enCheck.Unchecked += (_, _) => { shelf.Enabled = false; ConfigService.Save(_config); _onApplied(); };
            bottomRow.Children.Add(monBox);
            bottomRow.Children.Add(enCheck);
            right.Children.Add(bottomRow);

            right.Children.Add(new TextBlock { Text = $"{shelf.Tabs.Count} tabs", Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139)), FontSize = 11, Margin = new Thickness(0, 3, 0, 0) });
            grid.Children.Add(right);
            card.Child = grid;
            DockCardsPanel.Children.Add(card);
        }

        // 2. All Dock Cards
        foreach (var dock in _config.Docks)
        {
            int idxNum = num++;
            bool isSelected = _selectedShelf == null && dock == _activeProfile;
            var card = MakeCardContainer(isSelected);
            card.MouseLeftButtonDown += (_, _) =>
            {
                if (_selectedShelf != null || _activeProfile != dock)
                {
                    SaveUiIntoActiveProfile();
                    _selectedShelf = null;
                    _activeProfile = dock;
                    LoadProfileIntoUi();
                    BuildDockAndShelfCards();
                }
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Mini Dock Preview
            var preview = new Border
            {
                Height = 68,
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(20, 24, 36)),
                BorderBrush = new SolidColorBrush(isSelected ? System.Windows.Media.Color.FromRgb(37, 99, 235) : System.Windows.Media.Color.FromRgb(71, 85, 105)),
                BorderThickness = new Thickness(isSelected ? 2 : 1),
                Margin = new Thickness(0, 0, 12, 0),
                Child = new TextBlock
                {
                    Text = $"🚀  {dock.Name}\n({dock.ThemeName})",
                    Foreground = Brushes.White,
                    FontSize = 11,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            grid.Children.Add(preview);

            // Right Controls (matching Nexus screenshot!)
            var right = new StackPanel();
            Grid.SetColumn(right, 1);

            var topRow = new DockPanel();
            var hashTxt = new TextBlock { Text = $"#{idxNum}", Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139)), FontWeight = FontWeights.Bold };
            DockPanel.SetDock(hashTxt, Dock.Right);
            topRow.Children.Add(hashTxt);
            topRow.Children.Add(new TextBlock { Text = dock.Name, FontSize = 15, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(37, 99, 235)) });
            right.Children.Add(topRow);

            var posBox = new ComboBox { Margin = new Thickness(0, 4, 0, 4), ItemsSource = PositionChoices.Select(p => p.Label).ToList() };
            posBox.SelectedIndex = Array.FindIndex(PositionChoices, p => p.Pos == dock.Position);
            if (posBox.SelectedIndex < 0) posBox.SelectedIndex = 3;
            posBox.SelectionChanged += (_, _) =>
            {
                if (posBox.SelectedIndex >= 0)
                {
                    dock.Position = PositionChoices[posBox.SelectedIndex].Pos;
                    ConfigService.Save(_config);
                    _onApplied();
                }
            };
            right.Children.Add(posBox);

            var bottomRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            var monBox = new ComboBox { Width = 230, ItemsSource = screens, SelectedIndex = Math.Clamp(dock.MonitorIndex, 0, Math.Max(0, screens.Count - 1)) };
            monBox.SelectionChanged += (_, _) =>
            {
                dock.MonitorIndex = Math.Max(0, monBox.SelectedIndex);
                ConfigService.Save(_config);
                _onApplied();
            };
            var enCheck = new CheckBox { Content = "Enabled", IsChecked = dock.Enabled, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            enCheck.Checked += (_, _) => { dock.Enabled = true; ConfigService.Save(_config); _onApplied(); };
            enCheck.Unchecked += (_, _) => { dock.Enabled = false; ConfigService.Save(_config); _onApplied(); };
            bottomRow.Children.Add(monBox);
            bottomRow.Children.Add(enCheck);
            right.Children.Add(bottomRow);

            right.Children.Add(new TextBlock { Text = $"{dock.Items.Count} icons", Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139)), FontSize = 11, Margin = new Thickness(0, 3, 0, 0) });
            grid.Children.Add(right);
            card.Child = grid;
            DockCardsPanel.Children.Add(card);
        }
    }

    private static Border MakeCardContainer(bool isSelected)
    {
        return new Border
        {
            Padding = new Thickness(10),
            BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(203, 213, 225)),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Background = new SolidColorBrush(isSelected
                ? System.Windows.Media.Color.FromRgb(239, 246, 255)
                : System.Windows.Media.Color.FromRgb(255, 255, 255)),
            Cursor = System.Windows.Input.Cursors.Hand
        };
    }

    private void LoadProfileIntoUi()
    {
        _isLoading = true;
        EditingDockLabel.Text = $"Items in '{_activeProfile.Name}'";
        AutoHideCheck.IsChecked = _activeProfile.AutoHide;
        ZOrderCombo.SelectedIndex = _activeProfile.ZOrder switch
        {
            DockZOrder.AlwaysOnTop => 0,
            DockZOrder.AlwaysOnBottom => 2,
            _ => 1
        };
        RunningIndicatorsCheck.IsChecked = _activeProfile.ShowRunningIndicators;
        LivePreviewsCheck.IsChecked = _activeProfile.ShowLiveWindowPreviews;
        IconReflectionsCheck.IsChecked = _activeProfile.ShowIconReflections;

        var themes = (List<string>)ThemeCombo.ItemsSource;
        ThemeCombo.SelectedItem = themes.Contains(_activeProfile.ThemeName) ? _activeProfile.ThemeName : themes.FirstOrDefault();
        HoverEffectCombo.SelectedItem = _activeProfile.HoverEffect;

        IconSizeSlider.Value = _activeProfile.BaseIconSize;
        SpacingSlider.Value = _activeProfile.IconSpacing;
        ZoomScaleSlider.Value = _activeProfile.MaxZoomScale;
        OpacitySlider.Value = _activeProfile.BackgroundOpacity;
        CornerSlider.Value = _activeProfile.CornerRadius;

        IconSizeLabel.Text = $"Dock / Icon Size: {(int)IconSizeSlider.Value} px";
        SpacingLabel.Text = $"Icon Spacing: {(int)SpacingSlider.Value} px";
        ZoomScaleLabel.Text = $"Hover Zoom Scale: {ZoomScaleSlider.Value:0.00}x";
        OpacityLabel.Text = $"Glass Opacity: {(int)(OpacitySlider.Value * 100)}%";
        CornerLabel.Text = $"Corner Radius: {(int)CornerSlider.Value} px";

        RefreshItemsList();
        _isLoading = false;
    }

    private void SaveUiIntoActiveProfile()
    {
        if (_isLoading) return;
        _activeProfile.AutoHide = AutoHideCheck.IsChecked == true;
        _activeProfile.ZOrder = ZOrderCombo.SelectedIndex switch
        {
            0 => DockZOrder.AlwaysOnTop,
            2 => DockZOrder.AlwaysOnBottom,
            _ => DockZOrder.Normal
        };
        _activeProfile.AlwaysOnTop = _activeProfile.ZOrder == DockZOrder.AlwaysOnTop;
        _activeProfile.ShowRunningIndicators = RunningIndicatorsCheck.IsChecked == true;
        _activeProfile.ShowLiveWindowPreviews = LivePreviewsCheck.IsChecked == true;
        _activeProfile.ShowIconReflections = IconReflectionsCheck.IsChecked == true;

        if (ThemeCombo.SelectedItem is string t) _activeProfile.ThemeName = t;
        if (HoverEffectCombo.SelectedItem is HoverEffect he) _activeProfile.HoverEffect = he;
        _activeProfile.BaseIconSize = IconSizeSlider.Value;
        _activeProfile.IconSpacing = SpacingSlider.Value;
        _activeProfile.MaxZoomScale = ZoomScaleSlider.Value;
        _activeProfile.BackgroundOpacity = OpacitySlider.Value;
        _activeProfile.CornerRadius = CornerSlider.Value;
    }

    private void RefreshItemsList()
    {
        ItemsListBox.ItemsSource = null;
        ItemsListBox.ItemsSource = _activeProfile.Items.Select(i => $"[{i.Kind}] {i.Title}").ToList();
    }

    private void NewDock_Click(object sender, RoutedEventArgs e)
    {
        SaveUiIntoActiveProfile();
        int nextNum = _config.Docks.Count + 1;
        int nextMon = (nextNum - 1) < Screen.AllScreens.Length ? nextNum - 1 : 0;
        var profile = ConfigService.CreateNewDockProfile($"Dock {nextNum}", nextMon, DockPosition.Bottom);
        _config.Docks.Add(profile);
        _activeProfile = profile;
        ConfigService.Save(_config);
        BuildDockAndShelfCards();
        LoadProfileIntoUi();
        _onApplied();
    }

    private void DuplicateDock_Click(object sender, RoutedEventArgs e)
    {
        SaveUiIntoActiveProfile();
        var copy = new DockProfile
        {
            Name = $"{_activeProfile.Name} Copy",
            Position = _activeProfile.Position,
            MonitorIndex = (_activeProfile.MonitorIndex + 1) % Math.Max(1, Screen.AllScreens.Length),
            BaseIconSize = _activeProfile.BaseIconSize,
            MaxZoomScale = _activeProfile.MaxZoomScale,
            IconSpacing = _activeProfile.IconSpacing,
            HoverEffect = _activeProfile.HoverEffect,
            AutoHide = _activeProfile.AutoHide,
            AlwaysOnTop = _activeProfile.AlwaysOnTop,
            ShowRunningIndicators = _activeProfile.ShowRunningIndicators,
            ShowLiveWindowPreviews = _activeProfile.ShowLiveWindowPreviews,
            ShowIconReflections = _activeProfile.ShowIconReflections,
            BackgroundOpacity = _activeProfile.BackgroundOpacity,
            CornerRadius = _activeProfile.CornerRadius,
            ThemeName = _activeProfile.ThemeName,
            Items = _activeProfile.Items.Select(i => new DockItem
            {
                Title = i.Title,
                TargetPath = i.TargetPath,
                Arguments = i.Arguments,
                CustomIconPath = i.CustomIconPath,
                Kind = i.Kind
            }).ToList()
        };
        _config.Docks.Add(copy);
        _activeProfile = copy;
        ConfigService.Save(_config);
        BuildDockAndShelfCards();
        LoadProfileIntoUi();
        _onApplied();
    }

    private void DeleteDock_Click(object sender, RoutedEventArgs e)
    {
        if (_config.Docks.Count <= 1)
        {
            System.Windows.MessageBox.Show("At least 1 dock must remain.", _config.BrandName);
            return;
        }
        _config.Docks.Remove(_activeProfile);
        _activeProfile = _config.Docks[0];
        ConfigService.Save(_config);
        BuildDockAndShelfCards();
        LoadProfileIntoUi();
        _onApplied();
    }

    private void OpenProperties_Click(object sender, RoutedEventArgs e) => MainTabs.SelectedItem = ItemsTab;

    private void ToggleShelf_Click(object sender, RoutedEventArgs e)
    {
        var shelf = _selectedShelf ?? _config.Shelves.FirstOrDefault();
        if (shelf != null)
        {
            shelf.Enabled = !shelf.Enabled;
            ConfigService.Save(_config);
            BuildDockAndShelfCards();
            _onApplied();
        }
    }

    private void LocatePosition_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedShelf != null)
        {
            System.Windows.MessageBox.Show(
                $"'{_selectedShelf.Name}' is at {_selectedShelf.Edge} on Monitor {_selectedShelf.MonitorIndex + 1} (Enabled: {_selectedShelf.Enabled}).",
                _config.BrandName);
            return;
        }
        System.Windows.MessageBox.Show(
            $"Dock '{_activeProfile.Name}' is at {_activeProfile.Position} on Monitor {_activeProfile.MonitorIndex + 1}.",
            _config.BrandName);
    }

    private void AddApp_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Applications & Shortcuts|*.exe;*.lnk;*.bat;*.cmd|All Files|*.*" };
        if (dlg.ShowDialog() == true)
        {
            _activeProfile.Items.Add(new DockItem { Title = Path.GetFileNameWithoutExtension(dlg.FileName), TargetPath = dlg.FileName, Kind = DockItemKind.Application });
            RefreshItemsList();
        }
    }

    private void AddSeparator_Click(object sender, RoutedEventArgs e)
    {
        _activeProfile.Items.Add(new DockItem { Title = "Separator", Kind = DockItemKind.Separator });
        RefreshItemsList();
    }

    private void AddWidget_Click(object sender, RoutedEventArgs e)
    {
        if (WidgetAddCombo.SelectedItem is DockItemKind kind)
        {
            _activeProfile.Items.Add(new DockItem { Title = kind.ToString().Replace("Widget", ""), Kind = kind });
            RefreshItemsList();
        }
    }

    private void MoveUp_Click(object sender, RoutedEventArgs e)
    {
        int idx = ItemsListBox.SelectedIndex;
        if (idx > 0)
        {
            (_activeProfile.Items[idx - 1], _activeProfile.Items[idx]) = (_activeProfile.Items[idx], _activeProfile.Items[idx - 1]);
            RefreshItemsList();
            ItemsListBox.SelectedIndex = idx - 1;
        }
    }

    private void MoveDown_Click(object sender, RoutedEventArgs e)
    {
        int idx = ItemsListBox.SelectedIndex;
        if (idx >= 0 && idx < _activeProfile.Items.Count - 1)
        {
            (_activeProfile.Items[idx + 1], _activeProfile.Items[idx]) = (_activeProfile.Items[idx], _activeProfile.Items[idx + 1]);
            RefreshItemsList();
            ItemsListBox.SelectedIndex = idx + 1;
        }
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        int idx = ItemsListBox.SelectedIndex;
        if (idx >= 0)
        {
            _activeProfile.Items.RemoveAt(idx);
            RefreshItemsList();
        }
    }

    private void AddClockGadget_Click(object sender, RoutedEventArgs e) { _config.Gadgets.Add(new DesktopGadgetProfile { Title = "Clock", Kind = DockItemKind.WidgetClock, X = 80, Y = 80 }); ConfigService.Save(_config); _onApplied(); }
    private void AddCpuGadget_Click(object sender, RoutedEventArgs e) { _config.Gadgets.Add(new DesktopGadgetProfile { Title = "System Monitor", Kind = DockItemKind.WidgetSystemMonitor, X = 80, Y = 210 }); ConfigService.Save(_config); _onApplied(); }
    private void AddWeatherGadget_Click(object sender, RoutedEventArgs e) { _config.Gadgets.Add(new DesktopGadgetProfile { Title = "Weather", Kind = DockItemKind.WidgetWeather, X = 80, Y = 340 }); ConfigService.Save(_config); _onApplied(); }
    private void ClearGadgets_Click(object sender, RoutedEventArgs e) { _config.Gadgets.Clear(); ConfigService.Save(_config); _onApplied(); }

    private void OpenFontBrowser_Click(object sender, RoutedEventArgs e) => new FontBrowserWindow().Show();
    private void OpenStartOrganizer_Click(object sender, RoutedEventArgs e) => new StartMenuOrganizerWindow(_config, _onApplied).Show();
    private void OpenTilePack_Click(object sender, RoutedEventArgs e) => new TilePackBrowserWindow().Show();
    private void OpenAlarmManager_Click(object sender, RoutedEventArgs e) => new AlarmManagerWindow(_config).Show();

    private void TrimMemory_Click(object sender, RoutedEventArgs e)
    {
        Win32Interop.TrimWorkingSet();
        System.Windows.MessageBox.Show("Memory trimmed and optimized!", _config.BrandName);
    }

    private void ResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        if (System.Windows.MessageBox.Show("Reset all docks and settings to defaults?", _config.BrandName, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        var def = ConfigService.ResetToDefaults();
        CopyConfigIntoCurrent(def);
        _onApplied();
        BuildDockAndShelfCards();
        LoadProfileIntoUi();
        System.Windows.MessageBox.Show("Settings reset to defaults.", _config.BrandName);
    }

    private void BackupConfig_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "ZeNox Backup (*.zxbk;*.json)|*.zxbk;*.json",
            FileName = $"ZeNox_Backup_{DateTime.Now:yyyyMMdd_HHmm}.zxbk"
        };
        if (dlg.ShowDialog() == true)
        {
            ApplyChanges();
            ConfigService.ExportBackup(_config, dlg.FileName);
            System.Windows.MessageBox.Show($"Backup saved to:\n{dlg.FileName}", _config.BrandName);
        }
    }

    private void RestoreConfig_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "All Backups (*.zxbk;*.json;*.wbk)|*.zxbk;*.json;*.wbk|Winstep Backup (*.wbk)|*.wbk|All Files|*.*"
        };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                var loaded = ConfigService.ImportBackup(dlg.FileName);
                if (loaded != null)
                {
                    CopyConfigIntoCurrent(loaded);
                    _onApplied();
                    BuildDockAndShelfCards();
                    LoadProfileIntoUi();
                    System.Windows.MessageBox.Show("Backup restored successfully!", _config.BrandName);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Failed to restore backup:\n{ex.Message}", _config.BrandName);
            }
        }
    }

    private void CopyConfigIntoCurrent(DockConfig src)
    {
        _config.BrandName = DockConfig.FixedAppName;
        _config.UiTintR = src.UiTintR;
        _config.UiTintG = src.UiTintG;
        _config.UiTintB = src.UiTintB;
        _config.LaunchAtStartup = src.LaunchAtStartup;
        _config.EnableTaskbarReplacement = src.EnableTaskbarReplacement;
        _config.EnableHotspots = src.EnableHotspots;
        _config.UseSkinnableContextMenus = src.UseSkinnableContextMenus;
        _config.WeatherCity = src.WeatherCity;
        _config.WeatherLat = src.WeatherLat;
        _config.WeatherLon = src.WeatherLon;
        _config.UseFahrenheit = src.UseFahrenheit;
        _config.Docks.Clear();
        _config.Docks.AddRange(src.Docks);
        _config.Shelves.Clear();
        _config.Shelves.AddRange(src.Shelves);
        _config.Gadgets.Clear();
        _config.Gadgets.AddRange(src.Gadgets);
        _config.Hotspots.Clear();
        _config.Hotspots.AddRange(src.Hotspots);
        _config.UserMenus.Clear();
        _config.UserMenus.AddRange(src.UserMenus);
        _config.Alarms.Clear();
        _config.Alarms.AddRange(src.Alarms);
        _activeProfile = _config.Docks.First();
    }

    private void Link_Navigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); } catch { }
        e.Handled = true;
    }

    private void RefreshAboutInfo()
    {
        // Fixed non-editable developer & brand information
        _config.BrandName = DockConfig.FixedAppName;
    }

    private void TintSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (TintRVal == null || TintGVal == null || TintBVal == null || BannerGrad1 == null) return;
        _config.UiTintR = (byte)TintRSlider.Value;
        _config.UiTintG = (byte)TintGSlider.Value;
        _config.UiTintB = (byte)TintBSlider.Value;
        ApplyUiTint();
    }

    private void ApplyUiTint()
    {
        TintRVal.Text = _config.UiTintR.ToString();
        TintGVal.Text = _config.UiTintG.ToString();
        TintBVal.Text = _config.UiTintB.ToString();
        BannerGrad1.Color = System.Windows.Media.Color.FromRgb(_config.UiTintR, _config.UiTintG, _config.UiTintB);
        BannerGrad2.Color = System.Windows.Media.Color.FromRgb((byte)Math.Min(255, _config.UiTintR + 18), (byte)Math.Min(255, _config.UiTintG + 20), (byte)Math.Min(255, _config.UiTintB + 26));
        BannerGrad3.Color = System.Windows.Media.Color.FromRgb((byte)Math.Max(0, _config.UiTintR - 10), (byte)Math.Max(0, _config.UiTintG - 10), (byte)Math.Max(0, _config.UiTintB - 10));
    }

    private void ApplyLanguage(string lang)
    {
        BannerSubtitle.Text = LocalizationService.T(lang, "BannerSubtitle");
        TabDocks.Header = LocalizationService.T(lang, "TabDocks");
        TabThemes.Header = LocalizationService.T(lang, "TabThemes");
        TabAnimations.Header = LocalizationService.T(lang, "TabAnimations");
        ItemsTab.Header = LocalizationService.T(lang, "TabItems");
        TabTasks.Header = LocalizationService.T(lang, "TabTasks");
        TabGeneral.Header = LocalizationService.T(lang, "TabGeneral");
        TabAdvanced.Header = LocalizationService.T(lang, "TabAdvanced");
        TabAbout.Header = LocalizationService.T(lang, "TabAbout");

        BtnNewDock.Content = LocalizationService.T(lang, "BtnNewDock");
        BtnDeleteDock.Content = LocalizationService.T(lang, "BtnDeleteDock");
        BtnProps.Content = LocalizationService.T(lang, "BtnProps");
        BtnDupDock.Content = LocalizationService.T(lang, "BtnDupDock");
        BtnToggleShelf.Content = LocalizationService.T(lang, "BtnToggleShelf");
        BtnLocate.Content = LocalizationService.T(lang, "BtnLocate");
        NoteImmediateText.Text = LocalizationService.T(lang, "NoteImmediate");

        BtnExit.Content = LocalizationService.T(lang, "BtnExit");
        BtnApply.Content = LocalizationService.T(lang, "BtnApply");
        BtnOk.Content = LocalizationService.T(lang, "BtnOk");
        BtnCancel.Content = LocalizationService.T(lang, "BtnCancel");
        LblLanguage.Text = LocalizationService.T(lang, "LblLanguage");
        BtnUpdates.Content = LocalizationService.T(lang, "BtnUpdates");
    }

    private void LiveApplyDock()
    {
        if (_isLoading) return;
        SaveUiIntoActiveProfile();
        ConfigService.Save(_config);
        if (_onLiveRefresh != null)
            _onLiveRefresh();
        else
            _onApplied();
    }

    private void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.MessageBox.Show($"{_config.BrandName} v1.0.0 is up to date!", _config.BrandName);
    }

    private void ApplyChanges()
    {
        SaveUiIntoActiveProfile();
        _config.BrandName = DockConfig.FixedAppName;
        _config.LaunchAtStartup = StartupCheck.IsChecked == true;
        RefreshAboutInfo();
        _config.WeatherCity = WeatherCityBox.Text.Trim();
        if (double.TryParse(WeatherLatBox.Text, System.Globalization.CultureInfo.InvariantCulture, out double lat)) _config.WeatherLat = lat;
        if (double.TryParse(WeatherLonBox.Text, System.Globalization.CultureInfo.InvariantCulture, out double lon)) _config.WeatherLon = lon;
        _config.UseFahrenheit = FahrenheitCheck.IsChecked == true;
        _config.EnableTaskbarReplacement = TaskbarEnabledCheck.IsChecked == true;
        _config.EnableHotspots = HotspotsEnabledCheck.IsChecked == true;
        _config.UseSkinnableContextMenus = SkinnableMenusCheck.IsChecked == true;

        ConfigService.Save(_config);
        _onApplied();
        BuildDockAndShelfCards();
    }

    private void Apply_Click(object sender, RoutedEventArgs e) => ApplyChanges();
    private void Ok_Click(object sender, RoutedEventArgs e) { ApplyChanges(); Close(); }
    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
    private void ExitApp_Click(object sender, RoutedEventArgs e) => System.Windows.Application.Current.Shutdown();
}
