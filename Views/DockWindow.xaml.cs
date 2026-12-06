using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;
using Point = System.Windows.Point;
using Color = System.Windows.Media.Color;
using Brushes = System.Windows.Media.Brushes;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace ZeNoxXtreme.Views;

public partial class DockWindow : Window
{
    private readonly DockConfig _config;
    private readonly DockProfile _profile;
    private readonly SystemMetricsService _metrics = SystemMetricsService.Shared;
    private readonly PreviewPopupWindow _previewPopup = new();
    private readonly SubDockWindow _subDockWindow = new();
    private readonly GridStackWindow _gridStackWindow = new();
    private readonly SkinnableMenuWindow _skinnableMenu = new();
    private readonly SpotlightWindow _spotlight;
    private readonly Action _syncAllDocks;
    private readonly Action<string?> _openSettings;
    private readonly bool _isPrimaryHotkeyHost;
    private readonly List<DockSlot> _slots = new();
    private readonly Stopwatch _frameWatch = Stopwatch.StartNew();
    private double _lastFrameSeconds;
    private bool _isRenderingHooked;
    private readonly DispatcherTimer _metricsTimer;
    private DockTheme _currentTheme = new();
    private bool _isMouseOverDock;
    private Point _mousePosInPanel = new(-9999, -9999);
    private int _hoveredIndex = -1;
    private double _autoHideOffset = 0;
    private DockSlot? _dragSlot;
    private Point _dragStartPos;
    private bool _isDraggingItem;

    public string ProfileId => _profile.Id;

    private sealed class DockSlot
    {
        public required DockItem Item { get; init; }
        public required Border Container { get; init; }
        public required Border ContentHost { get; init; }
        public required Ellipse Indicator { get; init; }
        public double CurrentScale { get; set; } = 1.0;
        public double TargetScale { get; set; } = 1.0;
        public double BounceOffset { get; set; } = 0.0;
        public Action? RefreshWidgetAction { get; set; }
    }

    public DockWindow(
        DockConfig config,
        DockProfile profile,
        SpotlightWindow spotlight,
        Action syncAllDocks,
        Action<string?> openSettings,
        bool isPrimaryHotkeyHost = false)
    {
        _config = config;
        _profile = profile;
        _spotlight = spotlight;
        _syncAllDocks = syncAllDocks;
        _openSettings = openSettings;
        _isPrimaryHotkeyHost = isPrimaryHotkeyHost;
        InitializeComponent();

        Loaded += OnLoaded;
        SizeChanged += (_, _) => UpdateWindowPosition();
        Closed += OnClosed;
        MouseEnter += (_, _) =>
        {
            _isMouseOverDock = true;
            EnsureRenderingActive();
        };
        MouseLeave += (_, _) =>
        {
            _isMouseOverDock = false;
            _hoveredIndex = -1;
            _mousePosInPanel = new Point(-9999, -9999);
            TooltipPopup.IsOpen = false;
            _previewPopup.HidePreview();
            EnsureRenderingActive();
        };
        MouseMove += (_, e) => _mousePosInPanel = e.GetPosition(ItemsPanel);

        // Allow dragging dock freely anywhere across any monitor when holding Ctrl or dragging the dock bar background
        DockBar.MouseLeftButtonDown += (_, e) =>
        {
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) || _profile.Position is DockPosition.Floating or DockPosition.FloatingVertical)
            {
                if (e.OriginalSource == DockBar || Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
                {
                    if (_profile.Position != DockPosition.FloatingVertical)
                        _profile.Position = DockPosition.Floating;
                    DragMove();
                    _profile.FloatingX = Left;
                    _profile.FloatingY = Top;
                    ConfigService.Save(_config);
                    e.Handled = true;
                }
            }
        };

        _lastFrameSeconds = _frameWatch.Elapsed.TotalSeconds;
        EnsureRenderingActive();

        _metricsTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        _metricsTimer.Tick += async (_, _) => await RefreshLiveStateAsync();
        _metricsTimer.Start();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Win32Interop.HideFromAltTab(this);
        if (_isPrimaryHotkeyHost)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var source = HwndSource.FromHwnd(hwnd);
            source?.AddHook(WndProc);
            Win32Interop.RegisterHotKey(hwnd, 9001, Win32Interop.MOD_ALT, Win32Interop.VK_SPACE);
        }

        ApplyConfigAndRebuild();
        await RefreshLiveStateAsync();
    }

    private void EnsureRenderingActive()
    {
        if (_isRenderingHooked) return;
        _isRenderingHooked = true;
        _lastFrameSeconds = _frameWatch.Elapsed.TotalSeconds;
        CompositionTarget.Rendering += OnAnimationFrame;
    }

    private void StopRenderingIfIdle()
    {
        if (!_isRenderingHooked) return;
        _isRenderingHooked = false;
        CompositionTarget.Rendering -= OnAnimationFrame;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        StopRenderingIfIdle();
        _metricsTimer.Stop();
        _previewPopup.Close();
        _subDockWindow.Close();
        _gridStackWindow.Close();
        _skinnableMenu.Close();
        if (_isPrimaryHotkeyHost)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
                Win32Interop.UnregisterHotKey(hwnd, 9001);
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Interop.WM_HOTKEY && wParam.ToInt32() == 9001)
        {
            _spotlight.OpenLauncher();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void ApplyConfigAndRebuild()
    {
        if (_profile.AlwaysOnTop && _profile.ZOrder == DockZOrder.Normal)
            _profile.ZOrder = DockZOrder.AlwaysOnTop;

        Topmost = _profile.ZOrder == DockZOrder.AlwaysOnTop;
        if (_profile.ZOrder == DockZOrder.AlwaysOnBottom)
            Win32Interop.SendToBottom(this);

        Title = $"{_config.BrandName} - {_profile.Name}";

        var themes = ThemeService.GetAllThemes();
        _currentTheme = themes.FirstOrDefault(t => t.Name == _profile.ThemeName) ?? themes[0];

        if (_profile.BackgroundOpacity <= 0.02)
        {
            DockBar.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
            DockBar.BorderBrush = Brushes.Transparent;
            DockBar.BorderThickness = new Thickness(0);
            DockBar.Effect = null;
        }
        else
        {
            DockBar.BorderThickness = new Thickness(1);
            DockBar.BorderBrush = new SolidColorBrush(_currentTheme.BorderColor);
            if (DockBar.Effect == null)
                DockBar.Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 4, Opacity = 0.48, Color = Colors.Black, RenderingBias = RenderingBias.Performance };

            var imgBrush = ThemeService.LoadBackgroundBrush(_currentTheme);
            if (imgBrush != null)
            {
                imgBrush.Opacity = _profile.BackgroundOpacity;
                DockBar.Background = imgBrush;
            }
            else
            {
                var c = _currentTheme.BackgroundColor;
                byte a = (byte)Math.Clamp(_profile.BackgroundOpacity * 255, 1, 255);
                DockBar.Background = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
            }
        }

        DockBar.CornerRadius = new CornerRadius(_profile.CornerRadius);
        DockBar.ContextMenu = BuildDockContextMenu();

        bool isVertical = _profile.Position is DockPosition.Left or DockPosition.Right or DockPosition.FloatingVertical;
        ItemsPanel.Orientation = isVertical ? System.Windows.Controls.Orientation.Vertical : System.Windows.Controls.Orientation.Horizontal;

        RebuildSlots();
        UpdateWindowPosition();
    }

    private void RebuildSlots()
    {
        ItemsPanel.Children.Clear();
        _slots.Clear();

        for (int i = 0; i < _profile.Items.Count; i++)
        {
            var item = _profile.Items[i];
            int idx = i;

            if (item.Kind == DockItemKind.Separator)
            {
                bool vert = _profile.Position is DockPosition.Left or DockPosition.Right;
                var sep = new Border
                {
                    Width = vert ? _profile.BaseIconSize * 0.7 : 2,
                    Height = vert ? 2 : _profile.BaseIconSize * 0.7,
                    Margin = new Thickness(6),
                    Background = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
                    CornerRadius = new CornerRadius(1)
                };
                ItemsPanel.Children.Add(sep);
                continue;
            }

            var indicator = new Ellipse
            {
                Width = 5,
                Height = 5,
                Fill = new SolidColorBrush(_currentTheme.AccentColor),
                Visibility = Visibility.Hidden,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Margin = new Thickness(0, 3, 0, 0)
            };

            var contentHost = new Border
            {
                Width = _profile.BaseIconSize,
                Height = _profile.BaseIconSize,
                CornerRadius = new CornerRadius(12),
                Background = Brushes.Transparent,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };

            Action? refreshWidget = PopulateSlotContent(item, contentHost);

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(contentHost);
            if (_profile.ShowIconReflections)
            {
                var refl = new System.Windows.Shapes.Rectangle
                {
                    Width = _profile.BaseIconSize,
                    Height = _profile.BaseIconSize * 0.35,
                    IsHitTestVisible = false,
                    Opacity = 0.28,
                    Margin = new Thickness(0, 1, 0, 0),
                    Fill = new VisualBrush(contentHost)
                    {
                        Transform = new ScaleTransform(1, -1, 0.5, 0.5),
                        Stretch = Stretch.None,
                        AlignmentY = AlignmentY.Top
                    },
                    OpacityMask = new LinearGradientBrush(
                        System.Windows.Media.Color.FromArgb(200, 255, 255, 255),
                        System.Windows.Media.Color.FromArgb(0, 255, 255, 255),
                        90)
                };
                stack.Children.Add(refl);
            }
            stack.Children.Add(indicator);

            var container = new Border
            {
                Child = stack,
                Margin = new Thickness(_profile.IconSpacing / 2),
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = Brushes.Transparent,
                AllowDrop = item.Kind == DockItemKind.Application
            };

            if (item.Kind == DockItemKind.Application)
            {
                container.Drop += (_, de) =>
                {
                    if (de.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] dropped && dropped.Length > 0)
                    {
                        // If dropping .exe/.lnk/folder, let Dock_Drop add it to the dock instead of opening it with the app
                        bool isShortcutOrApp = dropped.All(f =>
                            Directory.Exists(f) ||
                            f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".url", StringComparison.OrdinalIgnoreCase));
                        if (isShortcutOrApp) return;

                        de.Handled = true;
                        foreach (var f in dropped)
                            try { Process.Start(new ProcessStartInfo(item.TargetPath, $"\"{f}\"") { UseShellExecute = true }); } catch { }
                    }
                };
            }

            var slot = new DockSlot
            {
                Item = item,
                Container = container,
                ContentHost = contentHost,
                Indicator = indicator,
                RefreshWidgetAction = refreshWidget
            };

            container.MouseEnter += (_, _) => OnSlotHover(slot, idx);
            container.PreviewMouseLeftButtonDown += (_, e) =>
            {
                if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
                {
                    _dragSlot = slot;
                    _dragStartPos = e.GetPosition(this);
                    _isDraggingItem = false;
                }
            };
            container.PreviewMouseMove += (_, e) =>
            {
                if (_dragSlot == slot && e.LeftButton == MouseButtonState.Pressed && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
                {
                    var cur = e.GetPosition(this);
                    if (!_isDraggingItem && (Math.Abs(cur.X - _dragStartPos.X) > 8 || Math.Abs(cur.Y - _dragStartPos.Y) > 8))
                    {
                        _isDraggingItem = true;
                        container.CaptureMouse();
                    }
                    if (_isDraggingItem)
                    {
                        var barPt = e.GetPosition(DockBar);
                        bool outside = barPt.X < -24 || barPt.Y < -24 || barPt.X > DockBar.ActualWidth + 24 || barPt.Y > DockBar.ActualHeight + 24;
                        container.Opacity = outside ? 0.35 : 0.75;
                    }
                }
            };
            container.PreviewMouseLeftButtonUp += (_, e) =>
            {
                if (_dragSlot == slot && _isDraggingItem)
                {
                    container.ReleaseMouseCapture();
                    container.Opacity = 1.0;
                    _isDraggingItem = false;
                    _dragSlot = null;

                    var barPt = e.GetPosition(DockBar);
                    bool outside = barPt.X < -24 || barPt.Y < -24 || barPt.X > DockBar.ActualWidth + 24 || barPt.Y > DockBar.ActualHeight + 24;
                    if (outside)
                    {
                        _profile.Items.Remove(slot.Item);
                        ConfigService.Save(_config);
                        ApplyConfigAndRebuild();
                    }
                    else if (_hoveredIndex >= 0 && _hoveredIndex < _slots.Count && _slots[_hoveredIndex] != slot)
                    {
                        int oldIdx = _profile.Items.IndexOf(slot.Item);
                        int newIdx = _profile.Items.IndexOf(_slots[_hoveredIndex].Item);
                        if (oldIdx >= 0 && newIdx >= 0)
                        {
                            _profile.Items.RemoveAt(oldIdx);
                            _profile.Items.Insert(newIdx, slot.Item);
                            ConfigService.Save(_config);
                            ApplyConfigAndRebuild();
                        }
                    }
                    e.Handled = true;
                    return;
                }
                _dragSlot = null;
                _isDraggingItem = false;
                OnSlotClick(slot);
            };
            if (_config.UseSkinnableContextMenus)
            {
                container.MouseRightButtonUp += (_, e) =>
                {
                    e.Handled = true;
                    var pt = container.PointToScreen(e.GetPosition(container));
                    ShowSkinnableItemMenu(item, pt);
                };
            }
            else
            {
                container.ContextMenu = BuildItemContextMenu(item);
            }

            _slots.Add(slot);
            ItemsPanel.Children.Add(container);
        }
    }

    private Action? PopulateSlotContent(DockItem item, Border host)
    {
        if (!string.IsNullOrEmpty(item.CustomIconPath))
        {
            var customSrc = Win32Interop.ExtractIconForPath(item.CustomIconPath);
            if (customSrc != null)
            {
                host.Child = new System.Windows.Controls.Image
                {
                    Source = customSrc,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(2)
                };
                return null;
            }
        }

        if (item.Kind is DockItemKind.Application or DockItemKind.Folder or DockItemKind.SubDock or DockItemKind.GridStack or DockItemKind.UserMenu or DockItemKind.LaunchPad or DockItemKind.InternalCommand)
        {
            var iconSrc = !string.IsNullOrEmpty(item.CustomIconPath)
                ? Win32Interop.ExtractIconForPath(item.CustomIconPath)
                : (!string.IsNullOrEmpty(item.TargetPath) && item.Kind is DockItemKind.Application or DockItemKind.Folder
                    ? Win32Interop.ExtractIconForPath(item.TargetPath)
                    : null);

            if (iconSrc != null)
            {
                host.Child = new System.Windows.Controls.Image
                {
                    Source = iconSrc,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(2)
                };
            }
            else
            {
                string emoji = item.Kind switch
                {
                    DockItemKind.SubDock => "🗂",
                    DockItemKind.GridStack => "⊞",
                    DockItemKind.UserMenu => "☰",
                    DockItemKind.LaunchPad => "⚡",
                    DockItemKind.InternalCommand => "⚙",
                    _ => "🚀"
                };
                host.Child = MakeBadge(emoji, "#3360A5FA");
            }
            return null;
        }

        var titleBlock = new TextBlock
        {
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(_currentTheme.TextColor),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };
        var subBlock = new TextBlock
        {
            FontSize = 9,
            Foreground = new SolidColorBrush(Color.FromArgb(200, _currentTheme.TextColor.R, _currentTheme.TextColor.G, _currentTheme.TextColor.B)),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };

        var panel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Margin = new Thickness(3)
        };
        panel.Children.Add(titleBlock);
        panel.Children.Add(subBlock);

        if (_profile.BackgroundOpacity <= 0.02)
        {
            host.Background = Brushes.Transparent;
            host.BorderThickness = new Thickness(0);
        }
        else
        {
            host.Background = new SolidColorBrush(Color.FromArgb(75, 255, 255, 255));
            host.BorderBrush = new SolidColorBrush(Color.FromArgb(65, 255, 255, 255));
            host.BorderThickness = new Thickness(1);
        }
        host.Child = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Child = panel };

        return item.Kind switch
        {
            DockItemKind.WidgetClock => () =>
            {
                titleBlock.Text = DateTime.Now.ToString("HH:mm");
                subBlock.Text = DateTime.Now.ToString("ddd dd");
            },
            DockItemKind.WidgetSystemMonitor => () =>
            {
                titleBlock.Text = $"CPU {_metrics.Current.CpuPercent:0}%";
                subBlock.Text = $"RAM {_metrics.Current.RamPercent:0}%";
            },
            DockItemKind.WidgetNetwork => () =>
            {
                titleBlock.Text = $"↓{_metrics.Current.NetDownKbps:0}K";
                subBlock.Text = $"↑{_metrics.Current.NetUpKbps:0}K";
            },
            DockItemKind.WidgetBattery => () =>
            {
                if (_metrics.Current.HasBattery)
                {
                    titleBlock.Text = _metrics.Current.IsCharging ? "⚡BAT" : "🔋BAT";
                    subBlock.Text = $"{_metrics.Current.BatteryPercent}%";
                }
                else
                {
                    titleBlock.Text = "🔌AC";
                    subBlock.Text = "Desktop";
                }
            },
            DockItemKind.WidgetRecycleBin => () =>
            {
                titleBlock.Text = _metrics.Current.RecycleItems > 0 ? "🗑 Full" : "🗑 Empty";
                subBlock.Text = $"{_metrics.Current.RecycleItems} items";
            },
            DockItemKind.WidgetWeather => () =>
            {
                titleBlock.Text = $"{_metrics.Current.WeatherIcon} {_metrics.Current.WeatherTemp}";
                subBlock.Text = _config.WeatherCity;
            },
            DockItemKind.WidgetWanda => () =>
            {
                titleBlock.Text = "🐠";
                titleBlock.FontSize = 16;
                subBlock.Text = "Wanda";
            },
            DockItemKind.WidgetDiskMeter => () =>
            {
                var (pct, freeGb, _) = InternalCommandsService.GetSystemDriveStats();
                titleBlock.Text = $"💾 {pct:0}%";
                subBlock.Text = $"{freeGb:0}G free";
            },
            DockItemKind.WidgetMoonPhase => () =>
            {
                var (emoji, label) = InternalCommandsService.GetMoonPhase();
                titleBlock.Text = emoji;
                titleBlock.FontSize = 16;
                subBlock.Text = label;
            },
            _ => null
        };
    }

    private static UIElement MakeBadge(string emoji, string hexBg)
    {
        var bg = (Color)ColorConverter.ConvertFromString(hexBg);
        return new Border
        {
            Background = new SolidColorBrush(bg),
            CornerRadius = new CornerRadius(12),
            Child = new TextBlock
            {
                Text = emoji,
                FontSize = 22,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    private void OnSlotHover(DockSlot slot, int index)
    {
        _hoveredIndex = index;
        TooltipText.Text = slot.Item.Kind switch
        {
            DockItemKind.WidgetSystemMonitor => $"CPU: {_metrics.Current.CpuPercent:0}% | RAM: {_metrics.Current.RamUsedGb}/{_metrics.Current.RamTotalGb} GB",
            DockItemKind.WidgetWeather => $"{_config.WeatherCity}: {_metrics.Current.WeatherTemp} ({_metrics.Current.WeatherDesc})",
            DockItemKind.WidgetRecycleBin => $"Recycle Bin: {_metrics.Current.RecycleItems} items (Click to open)",
            DockItemKind.WidgetWanda => "Wanda Fortune Fish (Click for a quote!)",
            _ => slot.Item.Title
        };
        TooltipPopup.Placement = _profile.Position switch
        {
            DockPosition.Right => System.Windows.Controls.Primitives.PlacementMode.Left,
            DockPosition.Left => System.Windows.Controls.Primitives.PlacementMode.Right,
            DockPosition.Top => System.Windows.Controls.Primitives.PlacementMode.Bottom,
            _ => System.Windows.Controls.Primitives.PlacementMode.Top
        };
        TooltipPopup.PlacementTarget = slot.Container;
        TooltipPopup.IsOpen = true;

        if (_profile.ShowLiveWindowPreviews && slot.Item.IsRunning && slot.Item.ActiveWindowHandle != IntPtr.Zero)
        {
            var pt = slot.Container.PointToScreen(new Point(slot.Container.ActualWidth / 2, 0));
            _previewPopup.ShowPreview(slot.Item.ActiveWindowHandle, slot.Item.Title, pt);
        }
        else
        {
            _previewPopup.HidePreview();
        }
    }

    private void OnSlotClick(DockSlot slot)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;
        slot.BounceOffset = -12;
        EnsureRenderingActive();
        try
        {
            switch (slot.Item.Kind)
            {
                case DockItemKind.Application:
                case DockItemKind.Folder:
                    if (slot.Item.IsRunning && slot.Item.ActiveWindowHandle != IntPtr.Zero)
                    {
                        Win32Interop.ActivateWindow(slot.Item.ActiveWindowHandle);
                    }
                    else if (!string.IsNullOrEmpty(slot.Item.TargetPath))
                    {
                        Process.Start(new ProcessStartInfo(slot.Item.TargetPath, slot.Item.Arguments) { UseShellExecute = true });
                    }
                    break;

                case DockItemKind.WidgetRecycleBin:
                    Process.Start(new ProcessStartInfo("explorer.exe", "shell:RecycleBinFolder") { UseShellExecute = true });
                    break;

                case DockItemKind.WidgetSystemMonitor:
                    Process.Start(new ProcessStartInfo("Taskmgr.exe") { UseShellExecute = true });
                    break;

                case DockItemKind.WidgetClock:
                    Process.Start(new ProcessStartInfo("ms-clock:") { UseShellExecute = true });
                    break;

                case DockItemKind.WidgetWanda:
                    string quote = _metrics.GetRandomWandaQuote();
                    System.Windows.MessageBox.Show(quote, $"{_config.BrandName} — Wanda says:", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;

                case DockItemKind.SubDock:
                    var subAnchor = slot.Container.PointToScreen(new Point(slot.Container.ActualWidth / 2, 0));
                    _subDockWindow.ShowSubDock(slot.Item.SubItems, subAnchor, _currentTheme);
                    break;

                case DockItemKind.GridStack:
                    var gridAnchor = slot.Container.PointToScreen(new Point(slot.Container.ActualWidth / 2, 0));
                    if (!string.IsNullOrEmpty(slot.Item.TargetPath) && Directory.Exists(slot.Item.TargetPath))
                        _gridStackWindow.ShowFolder(slot.Item.Title, slot.Item.TargetPath, gridAnchor, _currentTheme);
                    else
                        _gridStackWindow.ShowItems(slot.Item.Title, slot.Item.SubItems, gridAnchor, _currentTheme);
                    break;

                case DockItemKind.UserMenu:
                    var menuAnchor = slot.Container.PointToScreen(new Point(slot.Container.ActualWidth / 2, 0));
                    var userMenu = _config.UserMenus.FirstOrDefault();
                    if (userMenu != null)
                    {
                        var entries = userMenu.Items.Select(i => new SkinnableMenuEntry
                        {
                            Text = i.Title,
                            IconImage = Win32Interop.ExtractIconForPath(i.TargetPath),
                            OnClick = () => { try { Process.Start(new ProcessStartInfo(i.TargetPath, i.Arguments) { UseShellExecute = true }); } catch { } }
                        });
                        _skinnableMenu.ShowMenu(entries, menuAnchor, _currentTheme);
                    }
                    break;

                case DockItemKind.LaunchPad:
                    foreach (var sub in slot.Item.SubItems)
                    {
                        try { Process.Start(new ProcessStartInfo(sub.TargetPath, sub.Arguments) { UseShellExecute = true }); } catch { }
                    }
                    break;

                case DockItemKind.InternalCommand:
                    InternalCommandsService.Execute(slot.Item.TargetPath);
                    break;
            }
        }
        catch { }
    }

    private System.Windows.Controls.ContextMenu BuildDockContextMenu()
    {
        var menu = new System.Windows.Controls.ContextMenu();

        var newDock = new System.Windows.Controls.MenuItem { Header = "+ Create New Dock" };
        newDock.Click += (_, _) =>
        {
            int nextIdx = _config.Docks.Count + 1;
            int nextMon = (_profile.MonitorIndex + 1) % Math.Max(1, Screen.AllScreens.Length);
            _config.Docks.Add(ConfigService.CreateNewDockProfile($"Dock {nextIdx}", nextMon, DockPosition.Bottom));
            ConfigService.Save(_config);
            _syncAllDocks();
        };
        menu.Items.Add(newDock);

        var posMenu = new System.Windows.Controls.MenuItem { Header = "Position" };
        foreach (var p in Enum.GetValues<DockPosition>())
        {
            var posVal = p;
            var pi = new System.Windows.Controls.MenuItem
            {
                Header = posVal.ToString(),
                IsChecked = _profile.Position == posVal
            };
            pi.Click += (_, _) =>
            {
                _profile.Position = posVal;
                if (posVal == DockPosition.Floating)
                {
                    _profile.FloatingX = Left;
                    _profile.FloatingY = Top;
                }
                ConfigService.Save(_config);
                ApplyConfigAndRebuild();
            };
            posMenu.Items.Add(pi);
        }
        menu.Items.Add(posMenu);

        var moveMenu = new System.Windows.Controls.MenuItem { Header = "Move to Display" };
        var screens = Screen.AllScreens;
        for (int s = 0; s < screens.Length; s++)
        {
            int screenIdx = s;
            var mi = new System.Windows.Controls.MenuItem
            {
                Header = $"Display {s + 1} ({screens[s].Bounds.Width}x{screens[s].Bounds.Height})",
                IsChecked = _profile.MonitorIndex == s && _profile.Position != DockPosition.Floating
            };
            mi.Click += (_, _) =>
            {
                _profile.MonitorIndex = screenIdx;
                if (_profile.Position == DockPosition.Floating)
                    _profile.Position = DockPosition.Bottom;
                ConfigService.Save(_config);
                ApplyConfigAndRebuild();
            };
            moveMenu.Items.Add(mi);
        }
        menu.Items.Add(moveMenu);

        var floatItem = new System.Windows.Controls.MenuItem
        {
            Header = "Free-Floating Mode (Ctrl+Drag anywhere)",
            IsChecked = _profile.Position == DockPosition.Floating
        };
        floatItem.Click += (_, _) =>
        {
            _profile.Position = _profile.Position == DockPosition.Floating ? DockPosition.Bottom : DockPosition.Floating;
            _profile.FloatingX = Left;
            _profile.FloatingY = Top;
            ConfigService.Save(_config);
            ApplyConfigAndRebuild();
        };
        menu.Items.Add(floatItem);

        var settings = new System.Windows.Controls.MenuItem { Header = $"{_config.BrandName} Settings..." };
        settings.Click += (_, _) => _openSettings(_profile.Id);
        menu.Items.Add(settings);

        if (_config.Docks.Count > 1)
        {
            menu.Items.Add(new Separator());
            var deleteDock = new System.Windows.Controls.MenuItem { Header = $"Delete '{_profile.Name}'" };
            deleteDock.Click += (_, _) =>
            {
                _config.Docks.Remove(_profile);
                ConfigService.Save(_config);
                _syncAllDocks();
            };
            menu.Items.Add(deleteDock);
        }

        return menu;
    }

    private void ShowSkinnableItemMenu(DockItem item, Point screenPt)
    {
        var entries = new List<SkinnableMenuEntry>
        {
            new() { Text = item.Title, IsHeader = true },
            new() { Text = "Dock Entry Properties", IconEmoji = "📝", OnClick = () => new DockEntryPropertiesWindow(item, () => { ConfigService.Save(_config); ApplyConfigAndRebuild(); }).Show() },
            new() { Text = "Change Icon...", IconEmoji = "🖼", OnClick = () => ChangeItemIcon(item) },
            new() { Text = "Remove from Dock", IconEmoji = "✖", OnClick = () => { _profile.Items.Remove(item); ConfigService.Save(_config); ApplyConfigAndRebuild(); } },
            new() { IsSeparator = true }
        };

        if (item.Kind == DockItemKind.WidgetRecycleBin)
            entries.Add(new SkinnableMenuEntry { Text = "Empty Recycle Bin", IconEmoji = "🗑", OnClick = () => Win32Interop.SHEmptyRecycleBin(IntPtr.Zero, null, 0) });

        entries.Add(new SkinnableMenuEntry { Text = "Position: Top", IconEmoji = "⬆", OnClick = () => SetPosition(DockPosition.Top) });
        entries.Add(new SkinnableMenuEntry { Text = "Position: Bottom", IconEmoji = "⬇", OnClick = () => SetPosition(DockPosition.Bottom) });
        entries.Add(new SkinnableMenuEntry { Text = "Position: Left", IconEmoji = "⬅", OnClick = () => SetPosition(DockPosition.Left) });
        entries.Add(new SkinnableMenuEntry { Text = "Position: Right", IconEmoji = "➡", OnClick = () => SetPosition(DockPosition.Right) });
        entries.Add(new SkinnableMenuEntry { Text = "Position: Floating", IconEmoji = "✥", OnClick = () => SetPosition(DockPosition.Floating) });
        entries.Add(new SkinnableMenuEntry { IsSeparator = true });
        entries.Add(new SkinnableMenuEntry { Text = "Layer: Always on Top", IconEmoji = "📌", OnClick = () => SetZOrder(DockZOrder.AlwaysOnTop) });
        entries.Add(new SkinnableMenuEntry { Text = "Layer: Normal (Behind Apps)", IconEmoji = "🪟", OnClick = () => SetZOrder(DockZOrder.Normal) });
        entries.Add(new SkinnableMenuEntry { Text = "Layer: Desktop Only (Bottom)", IconEmoji = "🖥", OnClick = () => SetZOrder(DockZOrder.AlwaysOnBottom) });
        entries.Add(new SkinnableMenuEntry { IsSeparator = true });
        entries.Add(new SkinnableMenuEntry { Text = $"{_config.BrandName} Preferences...", IconEmoji = "⚙", OnClick = () => _openSettings(_profile.Id) });

        _skinnableMenu.ShowMenu(entries, screenPt, _currentTheme);
    }

    private void ChangeItemIcon(DockItem item)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Icons & Images (*.png;*.ico;*.jpg;*.exe)|*.png;*.ico;*.jpg;*.jpeg;*.exe|All Files|*.*"
        };
        if (dlg.ShowDialog() == true)
        {
            item.CustomIconPath = dlg.FileName;
            ConfigService.Save(_config);
            ApplyConfigAndRebuild();
        }
    }

    private void SetZOrder(DockZOrder z)
    {
        _profile.ZOrder = z;
        _profile.AlwaysOnTop = z == DockZOrder.AlwaysOnTop;
        ConfigService.Save(_config);
        ApplyConfigAndRebuild();
    }

    private void SetPosition(DockPosition pos)
    {
        _profile.Position = pos;
        if (pos == DockPosition.Floating)
        {
            _profile.FloatingX = Left;
            _profile.FloatingY = Top;
        }
        ConfigService.Save(_config);
        ApplyConfigAndRebuild();
    }

    private System.Windows.Controls.ContextMenu BuildItemContextMenu(DockItem item)
    {
        var menu = new System.Windows.Controls.ContextMenu();

        if (item.Kind == DockItemKind.WidgetRecycleBin)
        {
            var empty = new System.Windows.Controls.MenuItem { Header = "Empty Recycle Bin" };
            empty.Click += (_, _) => Win32Interop.SHEmptyRecycleBin(IntPtr.Zero, null, 0);
            menu.Items.Add(empty);
        }

        var spotlight = new System.Windows.Controls.MenuItem { Header = "Open Spotlight Launcher (Alt+Space)" };
        spotlight.Click += (_, _) => _spotlight.OpenLauncher();
        menu.Items.Add(spotlight);

        var settings = new System.Windows.Controls.MenuItem { Header = $"Edit '{_profile.Name}' in Settings..." };
        settings.Click += (_, _) => _openSettings(_profile.Id);
        menu.Items.Add(settings);

        var remove = new System.Windows.Controls.MenuItem { Header = "Remove Item from Dock" };
        remove.Click += (_, _) =>
        {
            _profile.Items.Remove(item);
            ConfigService.Save(_config);
            ApplyConfigAndRebuild();
        };
        menu.Items.Add(remove);

        return menu;
    }

    private void OnAnimationFrame(object? sender, EventArgs e)
    {
        double now = _frameWatch.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - _lastFrameSeconds, 0.001, 0.05);
        _lastFrameSeconds = now;

        double lerpFactor = 1.0 - Math.Exp(-18.0 * dt);
        double bounceDecay = Math.Exp(-12.0 * dt);
        bool isVert = _profile.Position is DockPosition.Left or DockPosition.Right or DockPosition.FloatingVertical;

        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            double target = 1.0;

            if (_isMouseOverDock && _hoveredIndex >= 0)
            {
                if (_profile.HoverEffect == HoverEffect.Magnify)
                {
                    var pos = slot.Container.TranslatePoint(new Point(slot.Container.ActualWidth / 2, slot.Container.ActualHeight / 2), ItemsPanel);
                    double dist = isVert ? Math.Abs(_mousePosInPanel.Y - pos.Y) : Math.Abs(_mousePosInPanel.X - pos.X);
                    double radius = _profile.BaseIconSize * 1.8;
                    if (dist < radius)
                    {
                        double factor = Math.Cos((dist / radius) * (Math.PI / 2));
                        target = 1.0 + (_profile.MaxZoomScale - 1.0) * factor;
                    }
                }
                else if (_profile.HoverEffect == HoverEffect.Wave)
                {
                    int delta = Math.Abs(i - _hoveredIndex);
                    if (delta <= 2)
                        target = 1.0 + (_profile.MaxZoomScale - 1.0) * (1.0 - delta * 0.35);
                }
                else if (_profile.HoverEffect is HoverEffect.Bounce or HoverEffect.Glow && i == _hoveredIndex)
                {
                    target = Math.Min(1.35, _profile.MaxZoomScale);
                }
            }

            slot.TargetScale = target;
            slot.CurrentScale += (slot.TargetScale - slot.CurrentScale) * lerpFactor;
            slot.BounceOffset *= bounceDecay;

            double size = _profile.BaseIconSize * slot.CurrentScale;
            if (Math.Abs(slot.ContentHost.Width - size) > 0.05)
            {
                slot.ContentHost.Width = size;
                slot.ContentHost.Height = size;
            }
            if (Math.Abs(slot.BounceOffset) > 0.05 || slot.ContentHost.RenderTransform is TranslateTransform)
            {
                slot.ContentHost.RenderTransform = new TranslateTransform(0, slot.BounceOffset);
            }

            if (_profile.HoverEffect == HoverEffect.Glow && i == _hoveredIndex && _isMouseOverDock)
            {
                if (slot.ContentHost.Effect == null)
                {
                    slot.ContentHost.Effect = new DropShadowEffect
                    {
                        Color = _currentTheme.AccentColor,
                        BlurRadius = 16,
                        ShadowDepth = 0,
                        Opacity = 0.9
                    };
                }
            }
            else if (slot.ContentHost.Effect != null)
            {
                slot.ContentHost.Effect = null;
            }
        }

        double targetHide = (_profile.AutoHide && _profile.Position is not (DockPosition.Floating or DockPosition.FloatingVertical) && !_isMouseOverDock) ? 1.0 : 0.0;
        bool hideMoving = Math.Abs(targetHide - _autoHideOffset) > 0.002;
        if (hideMoving)
        {
            _autoHideOffset += (targetHide - _autoHideOffset) * (1.0 - Math.Exp(-12.0 * dt));
            UpdateWindowPosition();
        }

        // Unhook 144fps CompositionTarget.Rendering when completely idle -> 0% CPU!
        if (!_isMouseOverDock && !hideMoving)
        {
            bool anyAnimating = _slots.Any(s =>
                Math.Abs(s.CurrentScale - 1.0) > 0.003 ||
                Math.Abs(s.BounceOffset) > 0.05);
            if (!anyAnimating)
                StopRenderingIfIdle();
        }
    }

    private async Task RefreshLiveStateAsync()
    {
        _metrics.Update();
        await _metrics.RefreshWeatherIfNeededAsync(_config.WeatherLat, _config.WeatherLon, _config.UseFahrenheit);

        var runningMap = Win32Interop.GetRunningAppWindows();

        foreach (var slot in _slots)
        {
            slot.RefreshWidgetAction?.Invoke();

            if (slot.Item.Kind == DockItemKind.Application && !string.IsNullOrEmpty(slot.Item.TargetPath))
            {
                string exeName = System.IO.Path.GetFileName(slot.Item.TargetPath);
                var match = runningMap.FirstOrDefault(kv =>
                    kv.Key.Equals(slot.Item.TargetPath, StringComparison.OrdinalIgnoreCase) ||
                    System.IO.Path.GetFileName(kv.Key).Equals(exeName, StringComparison.OrdinalIgnoreCase));

                if (match.Value != null && match.Value.Count > 0)
                {
                    slot.Item.IsRunning = true;
                    slot.Item.ActiveWindowHandle = match.Value[0].hWnd;
                    slot.Item.RunningCount = match.Value.Count;
                    slot.Indicator.Visibility = _profile.ShowRunningIndicators ? Visibility.Visible : Visibility.Hidden;
                }
                else
                {
                    slot.Item.IsRunning = false;
                    slot.Item.ActiveWindowHandle = IntPtr.Zero;
                    slot.Item.RunningCount = 0;
                    slot.Indicator.Visibility = Visibility.Hidden;
                }
            }
        }
    }

    private void UpdateWindowPosition()
    {
        if (_profile.Position is DockPosition.Floating or DockPosition.FloatingVertical)
        {
            Left = _profile.FloatingX;
            Top = _profile.FloatingY;
            return;
        }

        var screens = Screen.AllScreens;
        var screen = screens[Math.Clamp(_profile.MonitorIndex, 0, screens.Length - 1)];
        var area = screen.WorkingArea;

        var dpi = VisualTreeHelper.GetDpi(this);
        double dpiX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
        double dpiY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

        double w = ActualWidth > 0 ? ActualWidth : DesiredSize.Width;
        double h = ActualHeight > 0 ? ActualHeight : DesiredSize.Height;

        double leftDip = area.Left / dpiX;
        double topDip = area.Top / dpiY;
        double widthDip = area.Width / dpiX;
        double heightDip = area.Height / dpiY;

        double hideShift = _autoHideOffset * 68;

        switch (_profile.Position)
        {
            case DockPosition.Bottom:
                Left = leftDip + (widthDip - w) / 2;
                Top = topDip + heightDip - h + 14 + hideShift;
                break;
            case DockPosition.Top:
                Left = leftDip + (widthDip - w) / 2;
                Top = topDip - 14 - hideShift;
                break;
            case DockPosition.Left:
                Left = leftDip - 14 - hideShift;
                Top = topDip + (heightDip - h) / 2;
                break;
            case DockPosition.Right:
                Left = leftDip + widthDip - w + 14 + hideShift;
                Top = topDip + (heightDip - h) / 2;
                break;
        }
    }

    private void Dock_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            if (e.AllowedEffects.HasFlag(System.Windows.DragDropEffects.Copy))
                e.Effects = System.Windows.DragDropEffects.Copy;
            else if (e.AllowedEffects.HasFlag(System.Windows.DragDropEffects.Link))
                e.Effects = System.Windows.DragDropEffects.Link;
            else if (e.AllowedEffects.HasFlag(System.Windows.DragDropEffects.Move))
                e.Effects = System.Windows.DragDropEffects.Move;
            else
                e.Effects = e.AllowedEffects;
        }
        else
        {
            e.Effects = System.Windows.DragDropEffects.None;
        }
        e.Handled = true;
    }

    private void Dock_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop)) return;
        if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is not string[] files) return;

        e.Handled = true;
        foreach (var f in files)
        {
            bool isDir = Directory.Exists(f);
            _profile.Items.Add(new DockItem
            {
                Title = System.IO.Path.GetFileNameWithoutExtension(f),
                TargetPath = f,
                Kind = isDir ? DockItemKind.Folder : DockItemKind.Application
            });
        }
        ConfigService.Save(_config);
        ApplyConfigAndRebuild();
    }
}
