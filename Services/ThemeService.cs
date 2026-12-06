using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Color = System.Windows.Media.Color;

namespace ZeNoxXtreme.Services;

public class DockTheme
{
    public string Name { get; set; } = "Obsidian Glass";
    public Color BackgroundColor { get; set; } = Color.FromArgb(195, 18, 20, 28);
    public Color BorderColor { get; set; } = Color.FromArgb(110, 255, 255, 255);
    public Color AccentColor { get; set; } = Color.FromRgb(96, 165, 250);
    public Color TextColor { get; set; } = Colors.White;
    public string? BackgroundImagePath { get; set; }
    public bool IsExtractedNexusTheme { get; set; }
}

public static class ThemeService
{
    public static List<DockTheme> GetAllThemes()
    {
        var list = new List<DockTheme>
        {
            new()
            {
                Name = "Obsidian Glass",
                BackgroundColor = Color.FromArgb(195, 18, 20, 28),
                BorderColor = Color.FromArgb(95, 255, 255, 255),
                AccentColor = Color.FromRgb(96, 165, 250),
                TextColor = Colors.White
            },
            new()
            {
                Name = "Frosted Light",
                BackgroundColor = Color.FromArgb(205, 240, 244, 250),
                BorderColor = Color.FromArgb(150, 255, 255, 255),
                AccentColor = Color.FromRgb(37, 99, 235),
                TextColor = Color.FromRgb(20, 24, 34)
            },
            new()
            {
                Name = "Cyber Neon",
                BackgroundColor = Color.FromArgb(215, 12, 10, 26),
                BorderColor = Color.FromArgb(180, 0, 245, 212),
                AccentColor = Color.FromRgb(0, 245, 212),
                TextColor = Color.FromRgb(235, 255, 252)
            },
            new()
            {
                Name = "Emerald Velvet",
                BackgroundColor = Color.FromArgb(205, 10, 28, 24),
                BorderColor = Color.FromArgb(120, 52, 211, 153),
                AccentColor = Color.FromRgb(52, 211, 153),
                TextColor = Colors.White
            },
            new()
            {
                Name = "Crimson Sunset",
                BackgroundColor = Color.FromArgb(205, 32, 14, 22),
                BorderColor = Color.FromArgb(120, 251, 113, 133),
                AccentColor = Color.FromRgb(251, 113, 133),
                TextColor = Colors.White
            }
        };

        // Also discover all extracted Nexus .nxs + PNG themes!
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "Assets", "Themes"),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "extracted", "code$AppDataDir", "NeXuS", "Backgrounds")),
                @"c:\Users\victu\OneDrive\Desktop\nexus\extracted\code$AppDataDir\NeXuS\Backgrounds"
            };

            foreach (var dir in candidates)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var nxs in Directory.GetFiles(dir, "*.nxs", SearchOption.AllDirectories))
                {
                    string folder = Path.GetDirectoryName(nxs)!;
                    string themeName = Path.GetFileNameWithoutExtension(nxs);
                    var png = Directory.GetFiles(folder, "*.png").FirstOrDefault()
                              ?? Directory.GetFiles(folder, "*.jpg").FirstOrDefault();
                    if (png != null)
                    {
                        list.Add(new DockTheme
                        {
                            Name = $"Nexus: {themeName}",
                            BackgroundImagePath = png,
                            IsExtractedNexusTheme = true,
                            BackgroundColor = Color.FromArgb(140, 20, 22, 30),
                            BorderColor = Color.FromArgb(80, 255, 255, 255),
                            AccentColor = Color.FromRgb(56, 189, 248),
                            TextColor = Colors.White
                        });
                    }
                }
                break;
            }
        }
        catch { }

        return list;
    }

    public static ImageBrush? LoadBackgroundBrush(DockTheme theme)
    {
        if (string.IsNullOrEmpty(theme.BackgroundImagePath) || !File.Exists(theme.BackgroundImagePath))
            return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(theme.BackgroundImagePath, UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            return new ImageBrush(bmp) { Stretch = Stretch.Fill };
        }
        catch
        {
            return null;
        }
    }
}
