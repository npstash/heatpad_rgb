using HeatPad.Core;

namespace HeatPad;

internal static class Program
{
    private const string MutexName = @"Local\RazerChromaHeatPad";
    private const string DemoArgument = "--demo";
    private const string IdentifyArgument = "--identify";

    // The uninstaller calls the exe with this argument.
    private const string RemoveAutostartArgument = "--remove-autostart";

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains(RemoveAutostartArgument))
        {
            Autostart.Disable();
            return 0;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // The app handles each exception of the UI thread itself: .NET shows no error dialog.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        using var mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out bool createdNew);
        if (!createdNew)
        {
            return 0;
        }

        var settings = new HeatPadSettings();
        ITemperatureSource? source = args.Contains(IdentifyArgument) ? null
            : args.Contains(DemoArgument)
                ? new DemoSource(lowCelsius: settings.CoolCelsius - 10, highCelsius: settings.HotCelsius + 10)
                : CreateSource();

        // The update loop continues on the UI thread.
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        using var context = new TrayContext(settings: settings, source: source);
        Application.Run(context);
        return 0;
    }

    /// <summary>
    /// Gives the NVIDIA FrameView SDK as the source: it samples each 100 ms.
    /// If it is not available, gives the hardware monitor of Razer Synapse: it updates each 1 to 5 seconds.
    /// </summary>
    private static ITemperatureSource CreateSource()
    {
        string frameViewError;
        try
        {
            return new FrameViewCpuSource();
        }
        catch (InvalidOperationException error)
        {
            frameViewError = error.Message;
        }
        try
        {
            return new SynapseCpuSource();
        }
        catch (InvalidOperationException error)
        {
            return new FailedSource($"{frameViewError} {error.Message}");
        }
    }
}
