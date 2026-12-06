using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;

namespace ZeNoxXtreme.Services;

public class SystemMetricsSnapshot
{
    public double CpuPercent { get; set; }
    public double RamPercent { get; set; }
    public double RamUsedGb { get; set; }
    public double RamTotalGb { get; set; }
    public int BatteryPercent { get; set; }
    public bool IsCharging { get; set; }
    public bool HasBattery { get; set; }
    public double NetDownKbps { get; set; }
    public double NetUpKbps { get; set; }
    public long RecycleItems { get; set; }
    public long RecycleBytes { get; set; }
    public string WeatherTemp { get; set; } = "--°";
    public string WeatherDesc { get; set; } = "Loading";
    public string WeatherIcon { get; set; } = "☀";
}

public class SystemMetricsService
{
    public static SystemMetricsService Shared { get; } = new();

    private readonly PerformanceCounter? _cpuCounter;
    private long _lastBytesReceived;
    private long _lastBytesSent;
    private DateTime _lastNetSample = DateTime.UtcNow;
    private DateTime _lastMetricsUpdate = DateTime.MinValue;
    private DateTime _lastWeatherFetch = DateTime.MinValue;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(6) };
    private List<string>? _wandaQuotes;
    private readonly Random _rng = new();

    public SystemMetricsSnapshot Current { get; } = new();

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private class MEMORYSTATUSEX
    {
        public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

    public SystemMetricsService()
    {
        try
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _cpuCounter.NextValue();
        }
        catch { }

        (_lastBytesReceived, _lastBytesSent) = GetTotalNetworkBytes();
    }

    private void EnsureWandaQuotesLoaded()
    {
        if (_wandaQuotes != null) return;
        _wandaQuotes = new List<string>();
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "Assets", "Wanda"),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "extracted", "code$AppDataDir", "Wanda")),
                @"c:\Users\victu\OneDrive\Desktop\nexus\extracted\code$AppDataDir\Wanda"
            };

            foreach (var dir in candidates)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var file in Directory.GetFiles(dir, "*.src"))
                {
                    var text = File.ReadAllText(file);
                    var parts = text.Split("%%", StringSplitOptions.RemoveEmptyEntries);
                    foreach (var p in parts)
                    {
                        var trimmed = p.Trim();
                        if (!string.IsNullOrWhiteSpace(trimmed))
                            _wandaQuotes.Add(trimmed);
                    }
                }
                if (_wandaQuotes.Count > 0) break;
            }
        }
        catch { }

        if (_wandaQuotes.Count == 0)
            _wandaQuotes.Add("Stay curious, build great software! -- ZeNox");
    }

    public string GetRandomWandaQuote()
    {
        EnsureWandaQuotesLoaded();
        if (_wandaQuotes == null || _wandaQuotes.Count == 0) return "No quotes loaded.";
        return _wandaQuotes[_rng.Next(_wandaQuotes.Count)];
    }

    public void Update()
    {
        // Throttle shared updates to once per second even if multiple docks/gadgets call it
        if ((DateTime.UtcNow - _lastMetricsUpdate).TotalMilliseconds < 950) return;
        _lastMetricsUpdate = DateTime.UtcNow;
        try
        {
            if (_cpuCounter != null)
                Current.CpuPercent = Math.Clamp(Math.Round(_cpuCounter.NextValue(), 0), 0, 100);
        }
        catch { }

        try
        {
            var mem = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(mem))
            {
                Current.RamPercent = mem.dwMemoryLoad;
                Current.RamTotalGb = Math.Round(mem.ullTotalPhys / (1024.0 * 1024 * 1024), 1);
                Current.RamUsedGb = Math.Round((mem.ullTotalPhys - mem.ullAvailPhys) / (1024.0 * 1024 * 1024), 1);
            }
        }
        catch { }

        try
        {
            var ps = SystemInformation.PowerStatus;
            Current.HasBattery = ps.BatteryChargeStatus != BatteryChargeStatus.NoSystemBattery;
            Current.BatteryPercent = (int)Math.Round(ps.BatteryLifePercent * 100);
            Current.IsCharging = ps.PowerLineStatus == PowerLineStatus.Online;
        }
        catch { }

        try
        {
            var now = DateTime.UtcNow;
            double dt = (now - _lastNetSample).TotalSeconds;
            if (dt >= 0.4)
            {
                var (rx, tx) = GetTotalNetworkBytes();
                Current.NetDownKbps = Math.Max(0, (rx - _lastBytesReceived) / 1024.0 / dt);
                Current.NetUpKbps = Math.Max(0, (tx - _lastBytesSent) / 1024.0 / dt);
                _lastBytesReceived = rx;
                _lastBytesSent = tx;
                _lastNetSample = now;
            }
        }
        catch { }

        try
        {
            var (items, bytes) = Win32Interop.GetRecycleBinStats();
            Current.RecycleItems = items;
            Current.RecycleBytes = bytes;
        }
        catch { }
    }

    public async Task RefreshWeatherIfNeededAsync(double lat, double lon, bool fahrenheit)
    {
        if ((DateTime.UtcNow - _lastWeatherFetch).TotalMinutes < 15) return;
        _lastWeatherFetch = DateTime.UtcNow;

        try
        {
            string unit = fahrenheit ? "fahrenheit" : "celsius";
            string url = $"https://api.open-meteo.com/v1/forecast?latitude={lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&longitude={lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}&current_weather=true&temperature_unit={unit}";
            var json = await _http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("current_weather", out var cw))
            {
                double temp = cw.GetProperty("temperature").GetDouble();
                int code = cw.GetProperty("weathercode").GetInt32();
                string sym = fahrenheit ? "°F" : "°C";
                Current.WeatherTemp = $"{Math.Round(temp)}{sym}";
                (Current.WeatherIcon, Current.WeatherDesc) = DecodeWeatherCode(code);
            }
        }
        catch
        {
            Current.WeatherDesc = "Offline";
        }
    }

    private static (string icon, string desc) DecodeWeatherCode(int code) => code switch
    {
        0 => ("☀", "Clear"),
        1 or 2 => ("⛅", "Partly Cloudy"),
        3 => ("☁", "Cloudy"),
        45 or 48 => ("🌫", "Fog"),
        51 or 53 or 55 or 61 or 63 or 65 => ("🌧", "Rain"),
        71 or 73 or 75 => ("❄", "Snow"),
        95 or 96 or 99 => ("⛈", "Storm"),
        _ => ("🌤", "Fair")
    };

    private static (long rx, long tx) GetTotalNetworkBytes()
    {
        long rx = 0, tx = 0;
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            var stats = ni.GetIPv4Statistics();
            rx += stats.BytesReceived;
            tx += stats.BytesSent;
        }
        return (rx, tx);
    }
}
