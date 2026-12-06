using System.Windows.Forms;
using System.Windows.Threading;
using ZeNoxXtreme.Models;
using Point = System.Windows.Point;

namespace ZeNoxXtreme.Services;

public class HotspotService
{
    private readonly DockConfig _config;
    private readonly Action<HotspotAction, Point> _onTrigger;
    private readonly DispatcherTimer _timer;
    private DateTime _lastTrigger = DateTime.MinValue;

    public HotspotService(DockConfig config, Action<HotspotAction, Point> onTrigger)
    {
        _config = config;
        _onTrigger = onTrigger;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _timer.Tick += OnTick;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    private void OnTick(object? sender, EventArgs e)
    {
        if (!_config.EnableHotspots) return;
        if ((DateTime.UtcNow - _lastTrigger).TotalMilliseconds < 900) return;

        var pos = Cursor.Position;
        var screens = Screen.AllScreens;

        foreach (var hs in _config.Hotspots.Where(h => h.Enabled))
        {
            if (hs.MonitorIndex < 0 || hs.MonitorIndex >= screens.Length) continue;
            var b = screens[hs.MonitorIndex].Bounds;
            const int tol = 4;

            bool hit = hs.Corner switch
            {
                HotspotCorner.TopLeft => pos.X <= b.Left + tol && pos.Y <= b.Top + tol,
                HotspotCorner.TopRight => pos.X >= b.Right - tol && pos.Y <= b.Top + tol,
                HotspotCorner.BottomLeft => pos.X <= b.Left + tol && pos.Y >= b.Bottom - tol,
                HotspotCorner.BottomRight => pos.X >= b.Right - tol && pos.Y >= b.Bottom - tol,
                HotspotCorner.TopEdge => pos.Y <= b.Top + 1 && pos.X > b.Left + 40 && pos.X < b.Right - 40,
                HotspotCorner.BottomEdge => pos.Y >= b.Bottom - 2 && pos.X > b.Left + 40 && pos.X < b.Right - 40,
                HotspotCorner.LeftEdge => pos.X <= b.Left + 1 && pos.Y > b.Top + 40 && pos.Y < b.Bottom - 40,
                HotspotCorner.RightEdge => pos.X >= b.Right - 2 && pos.Y > b.Top + 40 && pos.Y < b.Bottom - 40,
                _ => false
            };

            if (hit)
            {
                _lastTrigger = DateTime.UtcNow;
                _onTrigger(hs.Action, new Point(pos.X, pos.Y));
                break;
            }
        }
    }
}
