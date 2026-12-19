using System.Runtime.InteropServices;

namespace HeatPad;

/// <summary>
/// Reads the CPU package temperature from the NVIDIA FrameView SDK, through HeatPadFv.dll.
/// HeatPadFv.dll links the official FvSDK_x64.lib; the NVIDIA App installs the SDK and its service.
/// The service samples the temperature approximately each 100 ms. Needs no administrator rights.
/// </summary>
internal sealed class FrameViewCpuSource : ITemperatureSource
{
    private const string HelperLibrary = "HeatPadFv.dll";

    // FvStatus values.
    private const int Success = 0x00;
    private const int NoData = 0x03;

    public FrameViewCpuSource()
    {
        int status;
        try
        {
            status = NativeMethods.HeatPadFv_Open();
        }
        catch (DllNotFoundException)
        {
            throw new InvalidOperationException($"{HelperLibrary} is missing next to the exe.");
        }
        if (status != Success)
        {
            NativeMethods.HeatPadFv_Close();
            throw new InvalidOperationException(status == 0x06
                ? "The NVIDIA FrameView SDK is not installed."
                : $"The NVIDIA FrameView SDK cannot start: status 0x{status:X}.");
        }
    }

    public string Description => "NVIDIA FrameView SDK";

    public TimeSpan UpdatePeriod => TimeSpan.FromMilliseconds(100);

    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken)
    {
        int status = NativeMethods.HeatPadFv_ReadCpuPackageTemperature(out double celsius);
        if (status == NoData)
        {
            throw new InvalidOperationException("FrameView gives no CPU temperature yet.");
        }
        if (status != Success)
        {
            throw new InvalidOperationException($"FrameView cannot read the CPU temperature: status 0x{status:X}.");
        }
        return Task.FromResult(new TemperatureReading(Celsius: celsius, Sensor: "CPU"));
    }

    public void Dispose() => NativeMethods.HeatPadFv_Close();

    private static class NativeMethods
    {
        [DllImport(HelperLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int HeatPadFv_Open();

        [DllImport(HelperLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern int HeatPadFv_ReadCpuPackageTemperature(out double celsius);

        [DllImport(HelperLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        public static extern void HeatPadFv_Close();
    }
}
