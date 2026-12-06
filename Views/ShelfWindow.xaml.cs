using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;
using Brushes = System.Windows.Media.Brushes;
using Image = System.Windows.Controls.Image;

namespace ZeNoxXtreme.Views;

public partial class ShelfWindow : Window
{
    private readonly ShelfProfile _profile;
    private readonly DockTheme _theme;
    private int _activeTabIdx = 0;

    public ShelfWindow(ShelfProfile profile)
    {
        _profile = profile;
        var themes = ThemeService.GetAllThemes();
        _theme = themes.FirstOrDefault(t => t.Name == profile.ThemeName) ?? themes[0];
        InitializeComponent();
        Loaded += (_, _) =>
        {
            Win32Interop.HideFromAltTab(this);
            ApplyLayout();
            RenderTabs();
        };
    }

    private void ApplyLayout()
    {
        var c = _theme.BackgroundColor;
        RootBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(225, c.R, c.G, c.B));
        RootBorder.BorderBrush = new SolidColorBrush(_theme.BorderColor);

        var screens = Screen.AllScreens;
        var s = screens[Math.Clamp(_profile.MonitorIndex, 0, screens.Length - 1)].WorkingArea;
        var src = PresentationSource.FromVisual(this);
        double dx = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dy = src?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

        if (_profile.IsDrawer)
        {
            Width = 340;
            Height = 360;
            Left = _profile.Edge == DockPosition.Left ? s.Left / dx + 8 : (s.Right / dx) - Width - 8;
            Top = s.Top / dy + (s.Height / dy - Height) / 2;
        }
        else
        {
            Width = Math.Min(820, s.Width / dx - 40);
            Height = 200;
            Left = s.Left / dx + (s.Width / dx - Width) / 2;
            Top = _profile.Edge == DockPosition.Bottom ? (s.Bottom / dy) - Height - 8 : s.Top / dy + 8;
        }
    }

    private void RenderTabs()
    {
        TabsBar.Children.Clear();
        if (_profile.Tabs.Count == 0) return;

        for (int i = 0; i < _profile.Tabs.Count; i++)
        {
            int idx = i;
            var tab = _profile.Tabs[i];
            bool active = idx == _activeTabIdx;
            var btn = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 5, 12, 5),
                Margin = new Thickness(0, 0, 6, 0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = active
                    ? new SolidColorBrush(_theme.AccentColor)
                    : new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255)),
                Child = new TextBlock
                {
                    Text = tab.Title,
                    Foreground = new SolidColorBrush(_theme.TextColor),
                    FontWeight = active ? FontWeights.Bold : FontWeights.Normal,
                    FontSize = 12
                }
            };
            btn.MouseLeftButtonUp += (_, _) =>
            {
                _activeTabIdx = idx;
                RenderTabs();
            };
            TabsBar.Children.Add(btn);
        }

        RenderActiveTabContent();
    }

    private void FilterBox_TextChanged(object sender, TextChangedEventArgs e) => RenderActiveTabContent();

    private void RenderActiveTabContent()
    {
        ContentPanel.Children.Clear();
        if (_activeTabIdx < 0 || _activeTabIdx >= _profile.Tabs.Count) return;
        var tab = _profile.Tabs[_activeTabIdx];
        string q = FilterBox?.Text.Trim() ?? "";

        if (!string.IsNullOrEmpty(tab.FolderPath) && Directory.Exists(tab.FolderPath))
        {
            foreach (var dir in Directory.GetDirectories(tab.FolderPath).Take(20))
            {
                string name = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(q) || name.Contains(q, StringComparison.OrdinalIgnoreCase))
                    AddTile(name, dir, "");
            }
            foreach (var file in Directory.GetFiles(tab.FolderPath).Take(32))
            {
                if (Path.GetFileName(file).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                string name = Path.GetFileNameWithoutExtension(file);
                if (string.IsNullOrEmpty(q) || name.Contains(q, StringComparison.OrdinalIgnoreCase))
                    AddTile(name, file, "");
            }
        }
        else
        {
            foreach (var item in tab.Items.Where(i => string.IsNullOrEmpty(q) || i.Title.Contains(q, StringComparison.OrdinalIgnoreCase)))
                AddTile(item.Title, item.TargetPath, item.Arguments);
        }
    }

    private void AddTile(string title, string path, string args)
    {
        var icon = Win32Interop.ExtractIconForPath(path);
        var stack = new StackPanel { Width = 72, Margin = new Thickness(6), Cursor = System.Windows.Input.Cursors.Hand };
        stack.Children.Add(new Image { Source = icon, Width = 38, Height = 38, HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
        stack.Children.Add(new TextBlock
        {
            Text = title,
            Foreground = new SolidColorBrush(_theme.TextColor),
            FontSize = 11,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 4, 0, 0)
        });
        var b = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(4), Background = Brushes.Transparent, Child = stack };
        b.MouseEnter += (_, _) => b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255));
        b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
        b.MouseLeftButtonUp += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(path, args) { UseShellExecute = true }); } catch { }
        };
        ContentPanel.Children.Add(b);
    }
}
