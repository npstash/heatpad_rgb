using HeatPad.Core;

namespace HeatPad;

internal static class Program
{
    private const string MutexName = @"Local\RazerChromaHeatPad";
    private const string SettingsFileName = "heatpad.json";
    private const string DemoArgument = "--demo";
    private const string IdentifyArgument = "--identify";

    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // The app handles each exception of the UI thread itself: .NET shows no error dialog.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        using var mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out bool createdNew);
        if (!createdNew)
        {
            return 0;
        }

        string settingsPath = Path.Combine(AppContext.BaseDirectory, SettingsFileName);
        HeatPadSettings settings;
        ITemperatureSource? source;
        try
        {
            settings = HeatPadSettings.Load(settingsPath);
            source = args.Contains(IdentifyArgument) ? null
                : args.Contains(DemoArgument)
                    ? new DemoSource(lowCelsius: settings.CoolCelsius - 10, highCelsius: settings.HotCelsius + 10)
                    : CreateSource(settings.Source);
        }
        catch (Exception error) when (error is FormatException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                $"{settingsPath}\n\n{error.Message}", "Razer Chroma Heat Pad", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }

        // The update loop continues on the UI thread.
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        using var context = new TrayContext(settings: settings, source: source);
        Application.Run(context);
        return 0;
    }

    private static ITemperatureSource CreateSource(SourceSettings settings) => settings.Kind switch
    {
        SourceKind.ThermalZone => new ThermalZoneSource(zoneFilter: settings.ThermalZone),
        SourceKind.LibreHardwareMonitor => new LibreHardwareMonitorSource(
            url: new Uri(settings.LibreHardwareMonitorUrl),
            sensorId: settings.LibreHardwareMonitorSensorId,
            updatePeriod: TimeSpan.FromMilliseconds(settings.LibreHardwareMonitorPeriodMilliseconds)),
        _ => throw new InvalidOperationException($"Unknown source kind {settings.Kind}."),
    };
}
