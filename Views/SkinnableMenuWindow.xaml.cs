using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeNoxXtreme.Services;
using Brushes = System.Windows.Media.Brushes;
using Image = System.Windows.Controls.Image;
using Point = System.Windows.Point;

namespace ZeNoxXtreme.Views;

public class SkinnableMenuEntry
{
    public string Text { get; set; } = "";
    public string? IconEmoji { get; set; }
    public ImageSource? IconImage { get; set; }
    public bool IsSeparator { get; set; }
    public bool IsHeader { get; set; }
    public Action? OnClick { get; set; }
}

public partial class SkinnableMenuWindow : Window
{
    public SkinnableMenuWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Win32Interop.HideFromAltTab(this);
        Deactivated += (_, _) => Hide();
    }

    public void ShowMenu(IEnumerable<SkinnableMenuEntry> entries, Point screenPos, DockTheme theme)
    {
        var c = theme.BackgroundColor;
        RootBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, c.R, c.G, c.B));
        RootBorder.BorderBrush = new SolidColorBrush(theme.BorderColor);
        MenuPanel.Children.Clear();

        foreach (var entry in entries)
        {
            if (entry.IsSeparator)
            {
                MenuPanel.Children.Add(new Border
                {
                    Height = 1,
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(45, 255, 255, 255)),
                    Margin = new Thickness(8, 4, 8, 4)
                });
                continue;
            }

            if (entry.IsHeader)
            {
                MenuPanel.Children.Add(new TextBlock
                {
                    Text = entry.Text,
                    Foreground = new SolidColorBrush(theme.AccentColor),
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(10, 6, 10, 4)
                });
                continue;
            }

            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            if (entry.IconImage != null)
            {
                row.Children.Add(new Image { Source = entry.IconImage, Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center });
            }
            else if (!string.IsNullOrEmpty(entry.IconEmoji))
            {
                row.Children.Add(new TextBlock { Text = entry.IconEmoji, FontSize = 13, Foreground = new SolidColorBrush(theme.TextColor), VerticalAlignment = VerticalAlignment.Center });
            }

            var txt = new TextBlock
            {
                Text = entry.Text,
                Foreground = new SolidColorBrush(theme.TextColor),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 12, 0)
            };
            Grid.SetColumn(txt, 1);
            row.Children.Add(txt);

            var itemBorder = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Background = Brushes.Transparent,
                Cursor = System.Windows.Input.Cursors.Hand,
                Child = row
            };
            itemBorder.MouseEnter += (_, _) => itemBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(65, theme.AccentColor.R, theme.AccentColor.G, theme.AccentColor.B));
            itemBorder.MouseLeave += (_, _) => itemBorder.Background = Brushes.Transparent;
            itemBorder.MouseLeftButtonUp += (_, _) =>
            {
                Hide();
                entry.OnClick?.Invoke();
            };
            MenuPanel.Children.Add(itemBorder);
        }

        UpdateLayout();
        var mon = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)screenPos.X, (int)screenPos.Y)).WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        double dx = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
        double dy = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

        double ptX = screenPos.X / dx;
        double ptY = screenPos.Y / dy;
        double monLeft = mon.Left / dx;
        double monTop = mon.Top / dy;
        double monRight = mon.Right / dx;
        double monBottom = mon.Bottom / dy;

        double x = (ptX + ActualWidth > monRight - 8) ? (ptX - ActualWidth) : ptX;
        double y = (ptY + ActualHeight > monBottom - 8) ? (monBottom - ActualHeight - 8) : ptY;

        Left = Math.Clamp(x, monLeft + 8, Math.Max(monLeft + 8, monRight - ActualWidth - 8));
        Top = Math.Clamp(y, monTop + 8, Math.Max(monTop + 8, monBottom - ActualHeight - 8));
        Show();
        Activate();
    }
}
