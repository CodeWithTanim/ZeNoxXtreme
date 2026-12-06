using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Brushes = System.Windows.Media.Brushes;
using Image = System.Windows.Controls.Image;

namespace ZeNoxXtreme.Views;

public partial class TilePackBrowserWindow : Window
{
    private readonly string _tileRoot;
    private readonly Action<string>? _onTileSelected;

    public TilePackBrowserWindow(Action<string>? onTileSelected = null)
    {
        _onTileSelected = onTileSelected;
        InitializeComponent();
        _tileRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "TilePack");
        if (Directory.Exists(_tileRoot))
        {
            var dirs = Directory.GetDirectories(_tileRoot).Select(Path.GetFileName).Where(d => d != null).ToList();
            CategoryCombo.ItemsSource = dirs;
            if (dirs.Count > 0) CategoryCombo.SelectedIndex = 0;
        }
    }

    private void CategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryCombo.SelectedItem is not string cat) return;
        string dir = Path.Combine(_tileRoot, cat);
        if (!Directory.Exists(dir)) return;

        TilesPanel.Children.Clear();
        foreach (var file in Directory.GetFiles(dir, "*.png"))
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(file, UriKind.Absolute);
            bmp.DecodePixelWidth = 64;
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();

            var b = new Border
            {
                Margin = new Thickness(6),
                Padding = new Thickness(4),
                CornerRadius = new CornerRadius(10),
                Background = Brushes.Transparent,
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = Path.GetFileNameWithoutExtension(file),
                Child = new Image { Source = bmp, Width = 56, Height = 56 }
            };
            b.MouseLeftButtonUp += (_, _) =>
            {
                _onTileSelected?.Invoke(file);
                if (_onTileSelected != null) Close();
            };
            TilesPanel.Children.Add(b);
        }
    }
}
