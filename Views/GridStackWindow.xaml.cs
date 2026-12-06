using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;
using Brushes = System.Windows.Media.Brushes;
using Image = System.Windows.Controls.Image;
using Point = System.Windows.Point;

namespace ZeNoxXtreme.Views;

public partial class GridStackWindow : Window
{
    private readonly List<(string Title, string Path, string? CustomIcon, string Args)> _entries = new();

    public GridStackWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Win32Interop.HideFromAltTab(this);
        Deactivated += (_, _) => Hide();
    }

    public void ShowItems(string title, IEnumerable<DockItem> items, Point anchor, DockTheme theme)
    {
        ApplyTheme(title, theme);
        _entries.Clear();
        foreach (var item in items)
            _entries.Add((item.Title, item.TargetPath, item.CustomIconPath, item.Arguments));
        if (FilterBox != null) FilterBox.Text = "";
        RenderEntries();
        PositionAndShow(anchor);
    }

    public void ShowFolder(string title, string folderPath, Point anchor, DockTheme theme)
    {
        ApplyTheme(title, theme);
        _entries.Clear();
        if (Directory.Exists(folderPath))
        {
            foreach (var dir in Directory.GetDirectories(folderPath).Take(24))
                _entries.Add((Path.GetFileName(dir), dir, null, ""));
            foreach (var file in Directory.GetFiles(folderPath).Take(36))
            {
                if (Path.GetFileName(file).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                _entries.Add((Path.GetFileNameWithoutExtension(file), file, null, ""));
            }
        }
        if (FilterBox != null) FilterBox.Text = "";
        RenderEntries();
        PositionAndShow(anchor);
    }

    private void FilterBox_TextChanged(object sender, TextChangedEventArgs e) => RenderEntries();

    private void RenderEntries()
    {
        GridPanel.Children.Clear();
        string q = FilterBox?.Text.Trim() ?? "";
        foreach (var e in _entries)
        {
            if (string.IsNullOrEmpty(q) || e.Title.Contains(q, StringComparison.OrdinalIgnoreCase))
                AddTile(e.Title, e.Path, e.CustomIcon, e.Args);
        }
    }

    private void ApplyTheme(string title, DockTheme theme)
    {
        HeaderText.Text = title;
        HeaderText.Foreground = new SolidColorBrush(theme.TextColor);
        var c = theme.BackgroundColor;
        RootBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, c.R, c.G, c.B));
        RootBorder.BorderBrush = new SolidColorBrush(theme.BorderColor);
    }

    private void AddTile(string title, string path, string? customIcon, string args)
    {
        var icon = Win32Interop.ExtractIconForPath(!string.IsNullOrEmpty(customIcon) ? customIcon : path);
        var stack = new StackPanel { Width = 78, Margin = new Thickness(6), Cursor = System.Windows.Input.Cursors.Hand };
        stack.Children.Add(new Image { Source = icon, Width = 42, Height = 42, HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
        stack.Children.Add(new TextBlock
        {
            Text = title,
            Foreground = HeaderText.Foreground,
            FontSize = 11,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 4, 0, 0)
        });

        var card = new Border
        {
            CornerRadius = new CornerRadius(10),
            Background = Brushes.Transparent,
            Padding = new Thickness(4),
            Child = stack
        };
        card.MouseEnter += (_, _) => card.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(45, 255, 255, 255));
        card.MouseLeave += (_, _) => card.Background = Brushes.Transparent;
        card.MouseLeftButtonUp += (_, _) =>
        {
            Hide();
            try { Process.Start(new ProcessStartInfo(path, args) { UseShellExecute = true }); } catch { }
        };
        GridPanel.Children.Add(card);
    }

    private void PositionAndShow(Point anchor)
    {
        UpdateLayout();
        Left = Math.Max(10, anchor.X - Width / 2);
        Top = Math.Max(10, anchor.Y - Math.Min(420, ActualHeight > 0 ? ActualHeight : 300) - 10);
        Show();
        Activate();
    }
}
