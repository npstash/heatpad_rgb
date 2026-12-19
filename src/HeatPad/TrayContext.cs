using System.Diagnostics;
using System.Globalization;
using HeatPad.Core;
using Microsoft.Win32;

namespace HeatPad;

/// <summary>Runs the update loop and shows the state in the notification area.</summary>
internal sealed class TrayContext : ApplicationContext
{
    // NotifyIcon.Text of .NET Framework accepts a maximum of 63 characters. A longer text throws an exception.
    private const int MaxTooltipLength = 63;

    private const string IconResource = "HeatPad.ico";

    private static readonly TimeSpan IdentifyStep = TimeSpan.FromSeconds(3);

    // Identify mode: one device category at a time shows its color. The other categories are black.
    private static readonly (ChromaDevice Device, Rgb Color, string ColorName)[] IdentifyColors =
    [
        (ChromaDevice.Mousepad, Rgb.Red, "red"),
        (ChromaDevice.MousepadV2, Rgb.Blue, "blue"),
        (ChromaDevice.ChromaLink, new Rgb(R: 255, G: 255, B: 255), "white"),
        (ChromaDevice.Keyboard, new Rgb(R: 255, G: 0, B: 255), "magenta"),
    ];

    private readonly HeatPadSettings _settings;
    private readonly ITemperatureSource? _source;
    private readonly DateTime _startUtc = DateTime.UtcNow;
    private readonly ChromaOutput _chroma = new();
    private readonly NotifyIcon _icon;
    private readonly Icon _trayIcon;
    private readonly CancellationTokenSource _stop = new();
    private readonly System.Windows.Forms.Timer _timer = new();
    private bool _busy;

    // The state of the last update, for the status window.
    private TemperatureReading? _lastReading;
    private DateTime _lastReadingUtc;
    private string _temperatureError = "No reading yet.";
    private string _deviceResults = "No update yet.";
    private bool _devicesOk;

    /// <param name="settings">The settings.</param>
    /// <param name="source">The temperature source. Null starts the identify mode.</param>
    public TrayContext(HeatPadSettings settings, ITemperatureSource? source)
    {
        _settings = settings;
        _source = source;
        var autostart = new ToolStripMenuItem("Start at logon") { CheckOnClick = true, Checked = Autostart.IsEnabled };
        autostart.CheckedChanged += (_, _) => SetAutostart(autostart.Checked);
        var uninstall = new ToolStripMenuItem("Uninstall");
        uninstall.Click += (_, _) => Uninstall();
        var menu = new ContextMenuStrip();
        menu.Opening += (_, _) => uninstall.Enabled = Installation.ProductCode() is not null;
        menu.Items.Add("Status", image: null, onClick: (_, _) => ShowStatus());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(autostart);
        menu.Items.Add(uninstall);
        menu.Items.Add("GitHub page", image: null, onClick: (_, _) => OpenProjectPage());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", image: null, onClick: (_, _) => Stop());
        _trayIcon = LoadIcon();
        _icon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Razer Chroma Heat Pad",
            ContextMenuStrip = menu,
            Visible = true,
        };
        // An exception on the UI thread shows in the tooltip, not in an error dialog.
        Application.ThreadException += OnThreadException;
        Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Application.ThreadException -= OnThreadException;
            _stop.Cancel();
            _timer.Dispose();
            _icon.Visible = false;
            _icon.ContextMenuStrip?.Dispose();
            _icon.Dispose();
            _trayIcon.Dispose();
            _chroma.Dispose();
            _source?.Dispose();
            _stop.Dispose();
        }
        base.Dispose(disposing);
    }

    private static Icon LoadIcon()
    {
        using Stream stream = typeof(TrayContext).Assembly.GetManifestResourceStream(IconResource)
            ?? throw new InvalidOperationException("The exe has no icon resource.");
        return new Icon(stream, SystemInformation.SmallIconSize);
    }

    private static void OpenProjectPage()
    {
        using Process? browser = Process.Start(new ProcessStartInfo(Product.ProjectUrl) { UseShellExecute = true });
    }

    private static void SetAutostart(bool enabled)
    {
        if (enabled)
        {
            Autostart.Enable();
        }
        else
        {
            Autostart.Disable();
        }
    }

    private static void Uninstall()
    {
        if (Installation.ProductCode() is string productCode)
        {
            // The installer closes this app before it removes the files.
            Installation.StartUninstall(productCode);
        }
    }

    /// <summary>Gives the installed .NET Framework 4 release, e.g. "4.8.1 (533325)".</summary>
    private static (bool Ok, string Text) DotNetFramework()
    {
        using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full");
        int release = key?.GetValue("Release") is int value ? value : 0;
        string name = release >= 533320 ? "4.8.1" : release >= 528040 ? "4.8" : "older than 4.8";
        return (release >= 528040, $".NET Framework {name} (release {release})");
    }

    private void ShowStatus()
    {
        var lines = new List<(bool Ok, string Text)>();
        lines.Add((_chroma.Status == "Chroma: ok" && _devicesOk, $"{_chroma.Status}. {_deviceResults}"));
        string library = _source is SynapseCpuSource synapse ? synapse.ClientLibrary : "not loaded";
        if (_source is null)
        {
            lines.Add((true, "CPU temperature: not used in the identify mode."));
        }
        else if (_lastReading is { } reading)
        {
            double age = (DateTime.UtcNow - _lastReadingUtc).TotalSeconds;
            lines.Add((age < 5, string.Format(
                CultureInfo.CurrentCulture,
                "CPU temperature from Synapse: {0:F0} °C, {1:F1} s ago ({2}).",
                reading.Celsius,
                age,
                library)));
        }
        else
        {
            lines.Add((false, $"CPU temperature from Synapse: {_temperatureError} ({library})."));
        }
        lines.Add(DotNetFramework());
        lines.Add((true, "Start at logon: " + (Autostart.IsEnabled ? "on." : "off.")));
        lines.Add((true, "Installed with the MSI: " + (Installation.ProductCode() is null ? "no." : "yes.")));

        bool allOk = lines.All(line => line.Ok);
        string text = $"Razer Chroma Heat Pad {Application.ProductVersion}\n\n"
            + string.Join("\n", lines.Select(line => (line.Ok ? "OK      " : "ERROR  ") + line.Text))
            + "\n\n" + (allOk ? "The app and all its runtime dependencies work." : "A runtime dependency does not work.");
        MessageBox.Show(
            text,
            "Razer Chroma Heat Pad - Status",
            MessageBoxButtons.OK,
            allOk ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    private void Stop()
    {
        _stop.Cancel();
        _timer.Stop();
        ExitThread();
    }

    private void Start()
    {
        TimeSpan period = RefreshPeriod.Effective(
            preferred: TimeSpan.FromMilliseconds(_settings.RefreshMilliseconds),
            sourcePeriod: _source?.UpdatePeriod ?? TimeSpan.Zero);
        _timer.Interval = (int)Math.Max(1, period.TotalMilliseconds);
        _timer.Tick += async (_, _) => await OnTickAsync().ConfigureAwait(true);
        _timer.Start();
        _ = OnTickAsync();
    }

    private async Task OnTickAsync()
    {
        // A slow read must not start a second update.
        if (_busy || _stop.IsCancellationRequested)
        {
            return;
        }
        _busy = true;
        try
        {
            if (_source is null)
            {
                IdentifyTick();
            }
            else
            {
                await TickAsync(source: _source, cancellationToken: _stop.Token).ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException)
        {
            // Exit.
        }
        catch (Exception error)
        {
            // Show the error in the tooltip. An exception must not stop the app with an error dialog.
            SetText("Error: " + error.Message);
        }
        finally
        {
            _busy = false;
        }
    }

    private void IdentifyTick()
    {
        int step = (int)((DateTime.UtcNow - _startUtc).TotalMilliseconds / IdentifyStep.TotalMilliseconds) % IdentifyColors.Length;
        (ChromaDevice lit, Rgb litColor, string colorName) = IdentifyColors[step];
        foreach ((ChromaDevice device, _, _) in IdentifyColors)
        {
            var target = new TargetSettings { Device = device };
            Rgb color = device == lit ? litColor : new Rgb(R: 0, G: 0, B: 0);
            _ = _chroma.Show(device: device, frame: StripFrame.Solid(target: target, color: color));
        }
        SetText($"Identify: {lit} is {colorName}\n{_chroma.Status}");
    }

    private async Task TickAsync(ITemperatureSource source, CancellationToken cancellationToken)
    {
        string temperatureText;
        TemperatureReading? reading;
        try
        {
            reading = await source.ReadAsync(cancellationToken).ConfigureAwait(true);
            _lastReading = reading;
            _lastReadingUtc = DateTime.UtcNow;
            temperatureText = string.Format(
                CultureInfo.CurrentCulture, "{0:F1} °C {1}", reading.Value.Celsius, ShortName(reading.Value.Sensor));
        }
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            reading = null;
            _lastReading = null;
            _temperatureError = error.Message;
            temperatureText = "Temp: " + error.Message;
        }

        // Two targets can use parts of the same device category: merge their frames into one effect.
        var frames = new Dictionary<ChromaDevice, uint[]>();
        foreach (TargetSettings target in _settings.Targets)
        {
            uint[] frame = reading is { } r
                ? StripFrame.Render(
                    celsius: r.Celsius, target: target, coolCelsius: _settings.CoolCelsius, hotCelsius: _settings.HotCelsius)
                : StripFrame.Unknown(target);
            if (frames.TryGetValue(target.Device, out uint[]? merged))
            {
                StripFrame.Overlay(destination: merged, source: frame);
            }
            else
            {
                frames[target.Device] = frame;
            }
        }
        var results = new List<string>();
        var allResults = new List<string>();
        foreach (KeyValuePair<ChromaDevice, uint[]> entry in frames)
        {
            string result = _chroma.Show(device: entry.Key, frame: entry.Value);
            allResults.Add(result);
            if (!result.EndsWith(": ok", StringComparison.Ordinal))
            {
                results.Add(result);
            }
        }
        _devicesOk = results.Count == 0;
        _deviceResults = string.Join(", ", allResults);

        string text = $"{temperatureText}\n{_chroma.Status}";
        SetText(results.Count == 0 ? text : $"{text}\n{string.Join(", ", results)}");
    }

    /// <summary>Gives the last part of a sensor name, e.g. "TZRZ" for "\_SB.PC00.LPCB.EC0.TZRZ".</summary>
    private static string ShortName(string sensor)
    {
        int start = sensor.LastIndexOfAny(['.', '\\']) + 1;
        return start > 0 && start < sensor.Length ? sensor.Substring(start) : sensor;
    }

    private void OnThreadException(object sender, ThreadExceptionEventArgs e) => SetText("Error: " + e.Exception.Message);

    private void SetText(string text) =>
        _icon.Text = text.Length <= MaxTooltipLength ? text : text.Substring(0, MaxTooltipLength);
}
