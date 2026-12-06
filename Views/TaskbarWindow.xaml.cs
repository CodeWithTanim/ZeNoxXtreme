using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Threading;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;
using Brushes = System.Windows.Media.Brushes;
using Point = System.Windows.Point;

namespace ZeNoxXtreme.Views;

public partial class TaskbarWindow : Window
{
    private readonly DockConfig _config;
    private readonly Action<Point> _onOpenStartMenu;
    private readonly DispatcherTimer _timer;

    public TaskbarWindow(DockConfig config, Action<Point> onOpenStartMenu)
    {
        _config = config;
        _onOpenStartMenu = onOpenStartMenu;
        InitializeComponent();

        Loaded += (_, _) =>
        {
            Win32Interop.HideFromAltTab(this);
            PositionBar();
            RefreshTasks();
        };

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => RefreshTasks();
        _timer.Start();
    }

    private void PositionBar()
    {
        var screens = Screen.AllScreens;
        var s = screens[Math.Clamp(_config.TaskbarMonitorIndex, 0, screens.Length - 1)].Bounds;
        var src = PresentationSource.FromVisual(this);
        double dx = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dy = src?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

        Left = s.Left / dx;
        Width = s.Width / dx;
        Top = s.Bottom / dy - Height;
        StartLabel.Text = _config.BrandName;
    }

    private string _lastTaskSignature = "";

    private void RefreshTasks()
    {
        ClockText.Text = DateTime.Now.ToString("HH:mm  |  ddd dd MMM");

        var running = Win32Interop.GetRunningAppWindows();
        var flat = running.SelectMany(kv => kv.Value.Take(2)).ToList();
        string sig = string.Join("|", flat.Select(x => $"{x.hWnd}:{x.title}"));
        if (sig == _lastTaskSignature) return;
        _lastTaskSignature = sig;

        TasksPanel.Children.Clear();
        foreach (var (hwnd, title) in flat)
        {
            var btn = new Border
            {
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255)),
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 6, 0),
                MaxWidth = 170,
                Cursor = System.Windows.Input.Cursors.Hand,
                Child = new TextBlock
                {
                    Text = title,
                    Foreground = Brushes.White,
                    FontSize = 11,
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            };
            btn.MouseEnter += (_, _) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(80, 96, 165, 250));
            btn.MouseLeave += (_, _) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255));
            btn.MouseLeftButtonUp += (_, _) => Win32Interop.ActivateWindow(hwnd);
            TasksPanel.Children.Add(btn);
        }
    }

    private void StartButton_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _onOpenStartMenu(new Point(Left + 8, Top - 320));
    }
}
