using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;

namespace ZeNoxXtreme.Views;

public partial class StartMenuOrganizerWindow : Window
{
    private readonly DockConfig _config;
    private readonly Action _onSyncDocks;
    private readonly List<(string Name, string Category, string FullPath)> _entries = new();

    public StartMenuOrganizerWindow(DockConfig config, Action onSyncDocks)
    {
        _config = config;
        _onSyncDocks = onSyncDocks;
        InitializeComponent();
        LoadStartMenu();
        RenderList("");
    }

    private void LoadStartMenu()
    {
        _entries.Clear();
        string[] roots =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
        };
        foreach (var r in roots)
        {
            if (!Directory.Exists(r)) continue;
            foreach (var lnk in Directory.GetFiles(r, "*.lnk", SearchOption.AllDirectories))
            {
                string cat = Path.GetFileName(Path.GetDirectoryName(lnk) ?? "Programs");
                _entries.Add((Path.GetFileNameWithoutExtension(lnk), cat, lnk));
            }
        }
        _entries.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RenderList(SearchBox.Text.Trim());

    private void RenderList(string q)
    {
        AppsList.ItemsSource = _entries
            .Where(e => string.IsNullOrEmpty(q) || e.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || e.Category.Contains(q, StringComparison.OrdinalIgnoreCase))
            .Select(e => $"[{e.Category}]  {e.Name}  —  {e.FullPath}")
            .ToList();
    }

    private string? GetSelectedPath()
    {
        if (AppsList.SelectedItem is not string s) return null;
        int idx = s.LastIndexOf("  —  ", StringComparison.Ordinal);
        return idx >= 0 ? s[(idx + 5)..] : null;
    }

    private void LaunchSelected_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path != null) try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { }
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path != null) try { Process.Start("explorer.exe", $"/select,\"{path}\""); } catch { }
    }

    private void PinToDock_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path != null && _config.Docks.Count > 0)
        {
            _config.Docks[0].Items.Add(new DockItem
            {
                Title = Path.GetFileNameWithoutExtension(path),
                TargetPath = path,
                Kind = DockItemKind.Application
            });
            ConfigService.Save(_config);
            _onSyncDocks();
            System.Windows.MessageBox.Show($"Pinned '{Path.GetFileNameWithoutExtension(path)}' to {_config.Docks[0].Name}!", _config.BrandName);
        }
    }
}
