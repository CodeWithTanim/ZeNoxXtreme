using System.Data;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Clipboard = System.Windows.Clipboard;

namespace ZeNoxXtreme.Views;

public class SpotlightResult
{
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Badge { get; set; } = "";
    public string? ActionPath { get; set; }
    public string? WebQuery { get; set; }
    public ImageSource? Icon { get; set; }
}

public partial class SpotlightWindow : Window
{
    private readonly DockConfig _config;
    private readonly List<SpotlightResult> _indexedApps = new();
    private bool _isIndexed;

    public SpotlightWindow(DockConfig config)
    {
        _config = config;
        InitializeComponent();
        Loaded += (_, _) => Win32Interop.HideFromAltTab(this);
        Deactivated += (_, _) => Hide();
    }

    public void OpenLauncher()
    {
        if (!_isIndexed)
        {
            _isIndexed = true;
            IndexStartMenuApps();
        }
        SearchBox.Text = "";
        UpdateResults("");
        Show();
        Activate();
        SearchBox.Focus();
    }

    private void IndexStartMenuApps()
    {
        _indexedApps.Clear();
        foreach (var dock in _config.Docks)
        {
            foreach (var item in dock.Items.Where(i => i.Kind == DockItemKind.Application && !string.IsNullOrEmpty(i.TargetPath)))
            {
                if (_indexedApps.Any(a => a.ActionPath == item.TargetPath)) continue;
                _indexedApps.Add(new SpotlightResult
                {
                    Title = item.Title,
                    Subtitle = item.TargetPath,
                    Badge = dock.Name,
                    ActionPath = item.TargetPath
                });
            }
        }

        string[] startDirs =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
        };

        foreach (var dir in startDirs)
        {
            if (!Directory.Exists(dir)) continue;
            try
            {
                foreach (var lnk in Directory.GetFiles(dir, "*.lnk", SearchOption.AllDirectories).Take(180))
                {
                    string name = Path.GetFileNameWithoutExtension(lnk);
                    if (_indexedApps.Any(a => a.Title.Equals(name, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    _indexedApps.Add(new SpotlightResult
                    {
                        Title = name,
                        Subtitle = lnk,
                        Badge = "App",
                        ActionPath = lnk
                    });
                }
            }
            catch { }
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateResults(SearchBox.Text.Trim());
    }

    private void UpdateResults(string query)
    {
        var results = new List<SpotlightResult>();

        if (string.IsNullOrEmpty(query))
        {
            results.AddRange(_indexedApps.Take(7));
        }
        else
        {
            // Quick math calculator
            if (query.StartsWith("=") || query.Any(c => "+-*/".Contains(c)))
            {
                try
                {
                    string expr = query.TrimStart('=');
                    var val = new DataTable().Compute(expr, null);
                    if (val != null)
                    {
                        results.Add(new SpotlightResult
                        {
                            Title = $"{expr} = {val}",
                            Subtitle = "Press Enter to copy result",
                            Badge = "Calc",
                            WebQuery = $"COPY:{val}"
                        });
                    }
                }
                catch { }
            }

            results.AddRange(_indexedApps
                .Where(a => a.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Take(8));

            results.Add(new SpotlightResult
            {
                Title = $"Search Web for \"{query}\"",
                Subtitle = "Open default browser",
                Badge = "Web",
                WebQuery = $"https://www.google.com/search?q={Uri.EscapeDataString(query)}"
            });
        }

        foreach (var r in results)
        {
            if (r.Icon == null && !string.IsNullOrEmpty(r.ActionPath))
                r.Icon = Win32Interop.ExtractIconForPath(r.ActionPath);
        }

        ResultsList.ItemsSource = results;
        if (results.Count > 0) ResultsList.SelectedIndex = 0;
    }

    private void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
        }
        else if (e.Key == Key.Down && ResultsList.Items.Count > 0)
        {
            ResultsList.SelectedIndex = Math.Min(ResultsList.Items.Count - 1, ResultsList.SelectedIndex + 1);
            e.Handled = true;
        }
        else if (e.Key == Key.Up && ResultsList.Items.Count > 0)
        {
            ResultsList.SelectedIndex = Math.Max(0, ResultsList.SelectedIndex - 1);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            ExecuteSelected();
            e.Handled = true;
        }
    }

    private void ResultsList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => ExecuteSelected();

    private void ExecuteSelected()
    {
        if (ResultsList.SelectedItem is not SpotlightResult res) return;
        Hide();
        try
        {
            if (!string.IsNullOrEmpty(res.ActionPath))
            {
                Process.Start(new ProcessStartInfo(res.ActionPath) { UseShellExecute = true });
            }
            else if (!string.IsNullOrEmpty(res.WebQuery))
            {
                if (res.WebQuery.StartsWith("COPY:"))
                    Clipboard.SetText(res.WebQuery[5..]);
                else
                    Process.Start(new ProcessStartInfo(res.WebQuery) { UseShellExecute = true });
            }
        }
        catch { }
    }
}
