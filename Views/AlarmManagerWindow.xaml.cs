using System.Windows;
using ZeNoxXtreme.Models;
using ZeNoxXtreme.Services;

namespace ZeNoxXtreme.Views;

public partial class AlarmManagerWindow : Window
{
    private readonly DockConfig _config;

    public AlarmManagerWindow(DockConfig config)
    {
        _config = config;
        InitializeComponent();
        RefreshList();
    }

    private void RefreshList()
    {
        AlarmsList.ItemsSource = null;
        AlarmsList.ItemsSource = _config.Alarms
            .Select(a => $"[{(a.Enabled ? "ON" : "OFF")}] {a.TimeHHmm} — {a.Title} {(string.IsNullOrEmpty(a.CommandOrPath) ? "" : $"({a.CommandOrPath})")}")
            .ToList();
    }

    private void AddAlarm_Click(object sender, RoutedEventArgs e)
    {
        if (!TimeSpan.TryParse(TimeBox.Text.Trim(), out _))
        {
            System.Windows.MessageBox.Show("Enter valid time in HH:mm format (e.g. 14:30).", _config.BrandName);
            return;
        }
        _config.Alarms.Add(new AlarmItem
        {
            Title = string.IsNullOrWhiteSpace(TitleBox.Text) ? "Reminder" : TitleBox.Text.Trim(),
            TimeHHmm = TimeBox.Text.Trim(),
            CommandOrPath = string.IsNullOrWhiteSpace(CmdBox.Text) ? null : CmdBox.Text.Trim(),
            Daily = true,
            Enabled = true
        });
        ConfigService.Save(_config);
        RefreshList();
    }

    private void DeleteAlarm_Click(object sender, RoutedEventArgs e)
    {
        int idx = AlarmsList.SelectedIndex;
        if (idx >= 0 && idx < _config.Alarms.Count)
        {
            _config.Alarms.RemoveAt(idx);
            ConfigService.Save(_config);
            RefreshList();
        }
    }
}
