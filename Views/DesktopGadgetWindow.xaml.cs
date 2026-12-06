using System.Windows;
using System.Windows.Threading;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;

namespace ZeNoxXtreme.Views;

public partial class DesktopGadgetWindow : Window
{
    private readonly DockConfig _config;
    private readonly DesktopGadgetProfile _profile;
    private readonly SystemMetricsService _metrics = SystemMetricsService.Shared;
    private readonly DispatcherTimer _timer;

    public DesktopGadgetWindow(DockConfig config, DesktopGadgetProfile profile)
    {
        _config = config;
        _profile = profile;
        InitializeComponent();

        Left = profile.X;
        Top = profile.Y;

        Loaded += (_, _) => Win32Interop.HideFromAltTab(this);
        MouseLeftButtonDown += (_, _) =>
        {
            DragMove();
            _profile.X = Left;
            _profile.Y = Top;
            ConfigService.Save(_config);
        };

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        _metrics.Update();
        await _metrics.RefreshWeatherIfNeededAsync(_config.WeatherLat, _config.WeatherLon, _config.UseFahrenheit);

        switch (_profile.Kind)
        {
            case DockItemKind.WidgetClock:
                MainText.Text = DateTime.Now.ToString("HH:mm:ss");
                SubText.Text = DateTime.Now.ToString("dddd, dd MMM");
                break;
            case DockItemKind.WidgetSystemMonitor:
                MainText.Text = $"CPU {_metrics.Current.CpuPercent:0}%";
                SubText.Text = $"RAM {_metrics.Current.RamUsedGb}/{_metrics.Current.RamTotalGb} GB";
                break;
            case DockItemKind.WidgetNetwork:
                MainText.Text = $"↓ {_metrics.Current.NetDownKbps:0} KB/s";
                SubText.Text = $"↑ {_metrics.Current.NetUpKbps:0} KB/s";
                break;
            case DockItemKind.WidgetWeather:
                MainText.Text = $"{_metrics.Current.WeatherIcon} {_metrics.Current.WeatherTemp}";
                SubText.Text = $"{_config.WeatherCity} • {_metrics.Current.WeatherDesc}";
                break;
            case DockItemKind.WidgetBattery:
                MainText.Text = _metrics.Current.HasBattery ? $"{_metrics.Current.BatteryPercent}%" : "AC Power";
                SubText.Text = _metrics.Current.IsCharging ? "Charging" : "Battery";
                break;
            default:
                MainText.Text = _profile.Title;
                SubText.Text = "Desktop Gadget";
                break;
        }
    }
}
