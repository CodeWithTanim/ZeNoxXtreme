using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ZeNoxXtreme.Views;

public partial class FontBrowserWindow : Window
{
    private readonly List<System.Windows.Media.FontFamily> _allFonts;

    public FontBrowserWindow()
    {
        InitializeComponent();
        _allFonts = Fonts.SystemFontFamilies.OrderBy(f => f.Source).ToList();
        RenderFonts();
    }

    private void FilterBox_TextChanged(object sender, TextChangedEventArgs e) => RenderFonts();
    private void SampleBox_TextChanged(object sender, TextChangedEventArgs e) => RenderFonts();
    private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => RenderFonts();

    private void RenderFonts()
    {
        if (FontsList == null || SampleBox == null || SizeSlider == null) return;
        string q = FilterBox?.Text.Trim() ?? "";
        string sample = string.IsNullOrEmpty(SampleBox.Text) ? "ZeNox Pro 144Hz" : SampleBox.Text;
        double sz = SizeSlider.Value;

        FontsList.Items.Clear();
        foreach (var ff in _allFonts.Where(f => string.IsNullOrEmpty(q) || f.Source.Contains(q, StringComparison.OrdinalIgnoreCase)).Take(250))
        {
            var panel = new StackPanel { Margin = new Thickness(6, 4, 6, 4) };
            panel.Children.Add(new TextBlock { Text = ff.Source, FontSize = 11, Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(96, 165, 250)) });
            panel.Children.Add(new TextBlock { Text = sample, FontFamily = ff, FontSize = sz, Foreground = System.Windows.Media.Brushes.White });
            FontsList.Items.Add(panel);
        }
    }
}
