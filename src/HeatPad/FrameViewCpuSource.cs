using System.Runtime.InteropServices;

namespace HeatPad;

/// <summary>
/// Reads the CPU package temperature from the NVIDIA FrameView SDK. The NVIDIA App installs the SDK and its service.
/// The service samples the temperature approximately each 100 ms. Needs no administrator rights.
/// </summary>
internal sealed unsafe class FrameViewCpuSource : ITemperatureSource
{
    private const string LibraryName = "FvSDK_x64.dll";

    // FvMetricType eCPUPkgTemp: CPU package temperature in celsius.
    private const uint CpuPackageTemperature = 0xB0CCC37A;

    // FvStatus values.
    private const int Success = 0x00;
    private const int SessionInProgress = 0x14;

    // The indexes of the functions that fv_QueryInterface gives.
    private const uint CreateSessionIndex = 0;
    private const uint DestroySessionIndex = 1;
    private const uint EnableMetricsIndex = 2;
    private const uint SampleDataIndex = 3;
    private const uint ReadDataIndex = 4;
    private const uint StartSessionIndex = 5;
    private const uint StopSessionIndex = 6;
    private const uint InitializeIndex = 7;
    private const uint ShutdownIndex = 8;

    private readonly IntPtr _module;
    private readonly IntPtr _session;
    private readonly SessionFunction _sampleData;
    private readonly ReadDataFunction _readData;
    private readonly SessionOnlyFunction _stopSession;
    private readonly SessionOnlyFunction _destroySession;
    private readonly NoArgumentFunction _shutdown;

    public FrameViewCpuSource()
    {
        string path = Path.Combine(Environment.SystemDirectory, LibraryName);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException("The NVIDIA FrameView SDK is not installed.");
        }
        _module = NativeMethods.LoadLibrary(path);
        if (_module == IntPtr.Zero)
        {
            throw new InvalidOperationException($"{LibraryName} does not load: error {Marshal.GetLastWin32Error()}.");
        }
        IntPtr queryAddress = NativeMethods.GetProcAddress(_module, "fv_QueryInterface");
        if (queryAddress == IntPtr.Zero)
        {
            throw new InvalidOperationException($"{LibraryName} has no fv_QueryInterface.");
        }
        var query = Marshal.GetDelegateForFunctionPointer<QueryInterfaceFunction>(queryAddress);
        T Function<T>(uint index)
            where T : Delegate
        {
            IntPtr address = query(index);
            return address == IntPtr.Zero
                ? throw new InvalidOperationException($"{LibraryName} has no function {index}.")
                : Marshal.GetDelegateForFunctionPointer<T>(address);
        }

        _sampleData = Function<SessionFunction>(SampleDataIndex);
        _readData = Function<ReadDataFunction>(ReadDataIndex);
        _stopSession = Function<SessionOnlyFunction>(StopSessionIndex);
        _destroySession = Function<SessionOnlyFunction>(DestroySessionIndex);
        _shutdown = Function<NoArgumentFunction>(ShutdownIndex);

        Check(Function<NoArgumentFunction>(InitializeIndex)(), "initialize");
        IntPtr session;
        Check(Function<CreateSessionFunction>(CreateSessionIndex)(&session), "create a session");
        _session = session;
        uint metric = CpuPackageTemperature;
        Check(Function<EnableMetricsFunction>(EnableMetricsIndex)(_session, &metric, 1), "enable the CPU temperature");
        int started = Function<SessionOnlyFunction>(StartSessionIndex)(_session);
        if (started != Success && started != SessionInProgress)
        {
            Check(started, "start the session");
        }
    }

    public string Description => "NVIDIA FrameView SDK";

    public TimeSpan UpdatePeriod => TimeSpan.FromMilliseconds(100);

    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken)
    {
        _ = _sampleData(_session, 0);
        var samples = new SamplesV1 { Version = SamplesV1.CurrentVersion, Type = CpuPackageTemperature };
        // The first call gives the number of samples since the last call.
        _ = _readData(_session, &samples, 1);
        int count = (int)samples.NumSamples;
        if (count <= 0)
        {
            throw new InvalidOperationException("FrameView gives no CPU temperature yet.");
        }
        var data = new CpuPackageTemperatureV1[count];
        for (int i = 0; i < count; i++)
        {
            data[i] = CpuPackageTemperatureV1.Create();
        }
        fixed (CpuPackageTemperatureV1* buffer = data)
        {
            samples.Data = buffer;
            Check(_readData(_session, &samples, 1), "read the CPU temperature");
            count = Math.Min(count, (int)samples.NumSamples);
        }
        if (count <= 0)
        {
            throw new InvalidOperationException("FrameView gives no CPU temperature yet.");
        }
        return Task.FromResult(new TemperatureReading(Celsius: data[count - 1].Temperature, Sensor: "CPU"));
    }

    public void Dispose()
    {
        _ = _stopSession(_session);
        _ = _destroySession(_session);
        _ = _shutdown();
        _ = NativeMethods.FreeLibrary(_module);
    }

    private static void Check(int status, string action)
    {
        if (status != Success)
        {
            throw new InvalidOperationException($"FrameView cannot {action}: status 0x{status:X}.");
        }
    }

    /// <summary>Samples_v1 of FvSDK.h.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SamplesV1
    {
        public const uint CurrentVersion = 24u | (1u << 16);

        public uint Version;
        public uint Type;
        public UIntPtr NumSamples;
        public CpuPackageTemperatureV1* Data;
    }

    /// <summary>CPUPkgTemp_v1 of FvSDK.h: BaseMetric_v1, then the temperature.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct CpuPackageTemperatureV1
    {
        public uint BaseVersion;
        public ulong Timestamp;
        public uint Version;
        public double Temperature;

        public static CpuPackageTemperatureV1 Create() => new()
        {
            BaseVersion = 16u | (1u << 16),
            Version = 32u | (1u << 16),
        };
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr QueryInterfaceFunction(uint index);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NoArgumentFunction();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int CreateSessionFunction(IntPtr* session);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SessionOnlyFunction(IntPtr session);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int SessionFunction(IntPtr session, int flags);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EnableMetricsFunction(IntPtr session, uint* metrics, uint count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadDataFunction(IntPtr session, SamplesV1* samples, uint count);

    private static class NativeMethods
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr LoadLibrary(string path);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        public static extern IntPtr GetProcAddress(IntPtr module, [MarshalAs(UnmanagedType.LPStr)] string name);

        [DllImport("kernel32.dll")]
        public static extern bool FreeLibrary(IntPtr module);
    }
}
