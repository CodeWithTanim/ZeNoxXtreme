using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;
using Brushes = System.Windows.Media.Brushes;
using Image = System.Windows.Controls.Image;
using Point = System.Windows.Point;

namespace ZeNoxXtreme.Views;

public partial class SubDockWindow : Window
{
    public SubDockWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Win32Interop.HideFromAltTab(this);
        Deactivated += (_, _) => Hide();
    }

    public void ShowSubDock(List<DockItem> items, Point anchor, DockTheme theme)
    {
        var c = theme.BackgroundColor;
        RootBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(230, c.R, c.G, c.B));
        RootBorder.BorderBrush = new SolidColorBrush(theme.BorderColor);
        SubPanel.Children.Clear();

        foreach (var item in items)
        {
            var icon = Win32Interop.ExtractIconForPath(!string.IsNullOrEmpty(item.CustomIconPath) ? item.CustomIconPath : item.TargetPath);
            var b = new Border
            {
                Width = 46,
                Height = 46,
                Margin = new Thickness(4),
                CornerRadius = new CornerRadius(10),
                Background = Brushes.Transparent,
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = item.Title,
                Child = new Image { Source = icon, Width = 36, Height = 36 }
            };
            b.MouseEnter += (_, _) => b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(50, 255, 255, 255));
            b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonUp += (_, _) =>
            {
                Hide();
                try { Process.Start(new ProcessStartInfo(item.TargetPath, item.Arguments) { UseShellExecute = true }); } catch { }
            };
            SubPanel.Children.Add(b);
        }

        UpdateLayout();
        Left = Math.Max(8, anchor.X - ActualWidth / 2);
        Top = Math.Max(8, anchor.Y - ActualHeight - 8);
        Show();
        Activate();
    }
}
