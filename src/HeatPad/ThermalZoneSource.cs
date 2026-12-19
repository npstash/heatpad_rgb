using System.Runtime.InteropServices;

namespace HeatPad;

/// <summary>
/// Reads the ACPI thermal zones of Windows through the performance counters (PDH).
/// Needs no administrator rights and no other program.
/// </summary>
internal sealed class ThermalZoneSource : ITemperatureSource
{
    // Tenths of a kelvin. Windows 10 and later.
    private const string HighPrecisionPath = @"\Thermal Zone Information(*)\High Precision Temperature";

    // Kelvin.
    private const string StandardPath = @"\Thermal Zone Information(*)\Temperature";

    private const uint ErrorSuccess = 0;
    private const uint PdhMoreData = 0x800007D2;
    private const uint PdhFmtDouble = 0x00000200;
    private const uint PdhFmtNoCap100 = 0x00008000;
    private const double ZeroCelsiusInKelvin = 273.15;

    private readonly string? _zoneFilter;
    private readonly nint _query;
    private readonly nint _counter;
    private readonly double _kelvinPerUnit;

    public ThermalZoneSource(string? zoneFilter)
    {
        _zoneFilter = zoneFilter;
        uint status = PdhOpenQueryW(dataSource: null, userData: 0, query: out _query);
        if (status != ErrorSuccess)
        {
            throw new InvalidOperationException($"PdhOpenQuery failed: 0x{status:X8}.");
        }
        if (PdhAddEnglishCounterW(query: _query, path: HighPrecisionPath, userData: 0, counter: out _counter) == ErrorSuccess)
        {
            _kelvinPerUnit = 0.1;
        }
        else if (PdhAddEnglishCounterW(query: _query, path: StandardPath, userData: 0, counter: out _counter) == ErrorSuccess)
        {
            _kelvinPerUnit = 1.0;
        }
        else
        {
            _ = PdhCloseQuery(_query);
            throw new InvalidOperationException("This computer has no thermal zone counters.");
        }
    }

    public TimeSpan UpdatePeriod => TimeSpan.Zero;

    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken)
    {
        uint status = PdhCollectQueryData(_query);
        if (status != ErrorSuccess)
        {
            throw new InvalidOperationException($"PdhCollectQueryData failed: 0x{status:X8}.");
        }
        TemperatureReading? hottest = null;
        foreach ((string name, double value) in ReadInstances())
        {
            if (_zoneFilter is not null && name.IndexOf(_zoneFilter, StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }
            double celsius = (value * _kelvinPerUnit) - ZeroCelsiusInKelvin;
            if (hottest is null || celsius > hottest.Value.Celsius)
            {
                hottest = new TemperatureReading(Celsius: celsius, Sensor: name);
            }
        }
        if (hottest is null)
        {
            throw new InvalidOperationException(_zoneFilter is null
                ? "No thermal zone gives a value."
                : $"No thermal zone with \"{_zoneFilter}\" in its name gives a value.");
        }
        return Task.FromResult(hottest.Value);
    }

    public void Dispose() => _ = PdhCloseQuery(_query);

    private unsafe List<(string Name, double Value)> ReadInstances()
    {
        const uint format = PdhFmtDouble | PdhFmtNoCap100;
        uint size = 0;
        uint status = PdhGetFormattedCounterArrayW(_counter, format, ref size, out uint count, null);
        if (status != PdhMoreData)
        {
            throw new InvalidOperationException($"PdhGetFormattedCounterArray failed: 0x{status:X8}.");
        }
        byte[] buffer = new byte[size];
        var result = new List<(string Name, double Value)>();
        fixed (byte* bytes = buffer)
        {
            status = PdhGetFormattedCounterArrayW(_counter, format, ref size, out count, (CounterValueItem*)bytes);
            if (status != ErrorSuccess)
            {
                throw new InvalidOperationException($"PdhGetFormattedCounterArray failed: 0x{status:X8}.");
            }
            var items = (CounterValueItem*)bytes;
            for (int i = 0; i < count; i++)
            {
                // 0: valid data, 1: new data. Other values are errors.
                if (items[i].CStatus > 1)
                {
                    continue;
                }
                string name = Marshal.PtrToStringUni(items[i].Name) ?? "?";
                result.Add((name, items[i].DoubleValue));
            }
        }
        return result;
    }

    /// <summary>PDH_FMT_COUNTERVALUE_ITEM_W with a PDH_FMT_COUNTERVALUE of the format double.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct CounterValueItem
    {
        public nint Name;
        public uint CStatus;
        private readonly uint _padding;
        public double DoubleValue;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhOpenQueryW(string? dataSource, nint userData, out nint query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhAddEnglishCounterW(nint query, string path, nint userData, out nint counter);

    [DllImport("pdh.dll", ExactSpelling = true)]
    private static extern uint PdhCollectQueryData(nint query);

    [DllImport("pdh.dll", ExactSpelling = true)]
    private static extern unsafe uint PdhGetFormattedCounterArrayW(
        nint counter, uint format, ref uint bufferSize, out uint itemCount, CounterValueItem* items);

    [DllImport("pdh.dll", ExactSpelling = true)]
    private static extern uint PdhCloseQuery(nint query);
}
