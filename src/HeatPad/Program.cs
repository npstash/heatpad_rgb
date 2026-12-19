using HeatPad.Core;

namespace HeatPad;

internal static class Program
{
    private const string MutexName = @"Local\HeatPadRGB";
    private const string ExitEventName = @"Local\HeatPadRGB.Exit";
    private const string DemoArgument = "--demo";
    private const string IdentifyArgument = "--identify";

    // The installer calls the exe with this argument before it changes the files.
    private const string ExitArgument = "--exit";

    // The time that --exit waits for the running instance to stop.
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(5);

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains(ExitArgument))
        {
            StopRunningInstance();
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
        // Null: the identify mode, which uses no temperature.
        Func<ITemperatureSource>? createSource = args.Contains(IdentifyArgument) ? null
            : args.Contains(DemoArgument)
                ? () => new DemoSource(lowCelsius: settings.Cpu.CoolCelsius - 10, highCelsius: settings.Cpu.HotCelsius + 10)
                : () => new FrameViewSource();

        // The update loop continues on the UI thread.
        var uiContext = new WindowsFormsSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(uiContext);
        using var context = new TrayContext(settings: settings, createSource: createSource);

        // The installer stops the app through this event before it changes the files.
        using var exitEvent = new EventWaitHandle(initialState: false, mode: EventResetMode.AutoReset, name: ExitEventName);
        RegisteredWaitHandle exitWait = ThreadPool.RegisterWaitForSingleObject(
            exitEvent,
            (_, _) => uiContext.Post(_ => context.RequestExit(), null),
            null,
            Timeout.Infinite,
            executeOnlyOnce: true);
        Application.Run(context);
        _ = exitWait.Unregister(null);
        return 0;
    }

    /// <summary>Asks the running instance to stop, and waits until it has stopped.</summary>
    private static void StopRunningInstance()
    {
        if (!EventWaitHandle.TryOpenExisting(ExitEventName, out EventWaitHandle? exitEvent))
        {
            return;
        }
        using (exitEvent)
        {
            _ = exitEvent.Set();
        }
        using var mutex = new Mutex(initiallyOwned: false, name: MutexName);
        try
        {
            if (mutex.WaitOne(ExitTimeout))
            {
                mutex.ReleaseMutex();
            }
        }
        catch (AbandonedMutexException)
        {
            // The instance stopped without a release of the mutex: it has stopped.
        }
    }
}
