using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace HeatPad;

/// <summary>
/// Reads the CPU and the GPU temperature from the hardware monitor of Razer Synapse 4.
/// The client library RzSystemCommon gets the values through a named pipe from the Synapse hardware service.
/// Needs no administrator rights.
/// </summary>
internal sealed class SynapseSource : ITemperatureSource
{
    // Synapse 4 downloads the libraries into this folder. The file names contain the version, e.g. "_v1.0.30.0".
    private static readonly string LibraryFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Razer", "RazerAppEngine", "User Data", "Apps", "Common", "RzDLLService");

    private const string ClientPattern = "RzSystemCommon_v*.dll";
    private const string ServerPattern = "RzSystemService_v*.dll";
    private const string ContainerId = "RazerChromaHeatPad";

    // GetHardwareDataByType: 5 is the CPU and the GPU temperature.
    private const int CpuAndGpuTemperatureType = 5;

    // The fastest sample interval that the service gives. It ignores a shorter request.
    private const int SampleMilliseconds = 500;

    private readonly IntPtr _module;
    private readonly GetHardwareDataByTypeFunction _getHardwareDataByType;
    private readonly FreeMallocFunction _freeMalloc;
    private readonly StringFunction _unregister;
    private readonly BoolFunction _terminate;

    // The library calls this function for each sample. The field keeps the delegate alive.
    private readonly SampleCallback _callback = (_, _) => { };

    public SynapseSource()
    {
        string client = NewestFile(ClientPattern);
        string server = NewestFile(ServerPattern);
        ClientLibrary = Path.GetFileName(client);

        // The client library loads its own dependencies from its folder.
        _ = NativeMethods.SetDllDirectory(LibraryFolder);
        _module = NativeMethods.LoadLibrary(client);
        _ = NativeMethods.SetDllDirectory(null);
        if (_module == IntPtr.Zero)
        {
            throw new InvalidOperationException($"{ClientLibrary} does not load: error {Marshal.GetLastWin32Error()}.");
        }

        _getHardwareDataByType = Function<GetHardwareDataByTypeFunction>("GetHardwareDataByType");
        _freeMalloc = Function<FreeMallocFunction>("FreeMalloc");
        _unregister = Function<StringFunction>("UnRegisterFFIEvent");
        _terminate = Function<BoolFunction>("DeviceTerminate");

        if (!Function<StringFunction>("SetServerDLLPath")(server)
            || !Function<BoolFunction>("DeviceInit")()
            || !Function<CallbackFunction>("SetNodeFFIEvent")(Marshal.GetFunctionPointerForDelegate(_callback))
            || !Function<RegisterFunction>("RegisterFFIEvent")(ContainerId, 0, SampleMilliseconds))
        {
            throw new InvalidOperationException($"{ClientLibrary} does not start the hardware monitor.");
        }
    }

    /// <summary>The file name of the Synapse client library, for the status.</summary>
    public string ClientLibrary { get; }

    public string Description => $"Razer Synapse, {ClientLibrary}";

    public TimeSpan UpdatePeriod => TimeSpan.FromMilliseconds(SampleMilliseconds);

    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken)
    {
        IntPtr data = _getHardwareDataByType(CpuAndGpuTemperatureType);
        if (data == IntPtr.Zero)
        {
            throw new InvalidOperationException("Synapse gives no temperature data.");
        }
        string json;
        try
        {
            json = Marshal.PtrToStringAnsi(data) ?? "";
        }
        finally
        {
            _freeMalloc(data);
        }
        TemperatureData temperatures = Parse(json);
        // Before the first sample, the service gives 0 for each value and no "isSupported".
        if (temperatures.Status != "SUCCESS" || temperatures.IsSupported != true)
        {
            throw new InvalidOperationException("Synapse gives no temperature yet.");
        }
        double? cpu = temperatures.CpuTemperature > 0 ? temperatures.CpuTemperature : null;
        double? gpu = temperatures.GpuTemperature > 0 ? temperatures.GpuTemperature : null;
        if (cpu is null && gpu is null)
        {
            throw new InvalidOperationException("Synapse gives no temperature yet.");
        }
        return Task.FromResult(new TemperatureReading(CpuCelsius: cpu, GpuCelsius: gpu));
    }

    public void Dispose()
    {
        _ = _unregister(ContainerId);
        _ = _terminate();
        _ = NativeMethods.FreeLibrary(_module);
    }

    private static string NewestFile(string pattern)
    {
        string[] files = Directory.Exists(LibraryFolder) ? Directory.GetFiles(LibraryFolder, pattern) : [];
        return files.OrderByDescending(FileVersion).FirstOrDefault()
            ?? throw new InvalidOperationException($"Synapse 4 has no {pattern.Replace("_v*", "")} in {LibraryFolder}.");
    }

    /// <summary>Gives the version in a file name such as "RzSystemCommon_v1.0.30.0.dll".</summary>
    private static Version FileVersion(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        int start = name.LastIndexOf("_v", StringComparison.Ordinal);
        return start >= 0 && Version.TryParse(name.Substring(start + 2), out Version? version) ? version : new Version(0, 0);
    }

    private static TemperatureData Parse(string json)
    {
        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            return new DataContractJsonSerializer(typeof(TemperatureData)).ReadObject(stream) as TemperatureData
                ?? throw new InvalidOperationException("Synapse gives invalid temperature data.");
        }
        catch (SerializationException error)
        {
            throw new InvalidOperationException("Synapse gives invalid temperature data: " + error.Message, error);
        }
    }

    private T Function<T>(string name)
        where T : Delegate
    {
        IntPtr address = NativeMethods.GetProcAddress(_module, name);
        if (address == IntPtr.Zero)
        {
            throw new InvalidOperationException($"{ClientLibrary} has no function {name}.");
        }
        return Marshal.GetDelegateForFunctionPointer<T>(address);
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr GetHardwareDataByTypeFunction(int type);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void FreeMallocFunction(IntPtr data);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool BoolFunction();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool StringFunction(string value);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool RegisterFunction(string containerId, int flags, int intervalMilliseconds);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool CallbackFunction(IntPtr callback);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void SampleCallback(IntPtr data, IntPtr size);

    /// <summary>The answer of GetHardwareDataByType for the CPU and the GPU temperature.</summary>
    [DataContract]
    private sealed class TemperatureData
    {
        [DataMember(Name = "CPUTemperature")]
        public double? CpuTemperature { get; set; }

        [DataMember(Name = "GPUTemperature")]
        public double? GpuTemperature { get; set; }

        [DataMember(Name = "isSupported")]
        public bool? IsSupported { get; set; }

        [DataMember(Name = "status")]
        public string? Status { get; set; }
    }

    private static class NativeMethods
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetDllDirectory(string? path);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr LoadLibrary(string path);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        public static extern IntPtr GetProcAddress(IntPtr module, [MarshalAs(UnmanagedType.LPStr)] string name);

        [DllImport("kernel32.dll")]
        public static extern bool FreeLibrary(IntPtr module);
    }
}
