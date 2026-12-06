using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using ZeNoxXtreme.Services;
using Point = System.Windows.Point;

namespace ZeNoxXtreme.Views;

public partial class PreviewPopupWindow : Window
{
    private IntPtr _thumbHandle = IntPtr.Zero;
    private IntPtr _targetHwnd = IntPtr.Zero;

    public PreviewPopupWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Win32Interop.HideFromAltTab(this);
        MouseLeftButtonUp += OnClicked;
        Closed += (_, _) => UnregisterThumb();
    }

    private void OnClicked(object sender, MouseButtonEventArgs e)
    {
        if (_targetHwnd != IntPtr.Zero)
        {
            Win32Interop.ActivateWindow(_targetHwnd);
            HidePreview();
        }
    }

    public void ShowPreview(IntPtr targetHwnd, string title, Point screenAnchorTopLeft)
    {
        if (targetHwnd == IntPtr.Zero)
        {
            HidePreview();
            return;
        }

        _targetHwnd = targetHwnd;
        TitleText.Text = title;

        Left = Math.Max(8, screenAnchorTopLeft.X - Width / 2);
        Top = Math.Max(8, screenAnchorTopLeft.Y - Height - 6);

        if (!IsVisible) Show();
        UpdateThumbnail();
    }

    public void HidePreview()
    {
        UnregisterThumb();
        if (IsVisible) Hide();
    }

    private void UpdateThumbnail()
    {
        UnregisterThumb();
        var myHwnd = new WindowInteropHelper(this).Handle;
        if (myHwnd == IntPtr.Zero || _targetHwnd == IntPtr.Zero) return;

        if (Win32Interop.DwmRegisterThumbnail(myHwnd, _targetHwnd, out _thumbHandle) == 0 && _thumbHandle != IntPtr.Zero)
        {
            var props = new Win32Interop.DWM_THUMBNAIL_PROPERTIES
            {
                dwFlags = Win32Interop.DWM_TNP_RECTDESTINATION | Win32Interop.DWM_TNP_OPACITY | Win32Interop.DWM_TNP_VISIBLE | Win32Interop.DWM_TNP_SOURCECLIENTAREAONLY,
                fVisible = true,
                opacity = 255,
                fSourceClientAreaOnly = false,
                rcDestination = new Win32Interop.RECT
                {
                    Left = 18,
                    Top = 40,
                    Right = (int)Width - 18,
                    Bottom = (int)Height - 18
                }
            };
            Win32Interop.DwmUpdateThumbnailProperties(_thumbHandle, ref props);
        }
    }

    private void UnregisterThumb()
    {
        if (_thumbHandle != IntPtr.Zero)
        {
            Win32Interop.DwmUnregisterThumbnail(_thumbHandle);
            _thumbHandle = IntPtr.Zero;
        }
    }
}
