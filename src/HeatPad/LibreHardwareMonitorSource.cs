using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace HeatPad;

/// <summary>
/// Reads a temperature from the web server of LibreHardwareMonitor (data.json).
/// </summary>
internal sealed class LibreHardwareMonitorSource(Uri url, string? sensorId, TimeSpan updatePeriod) : ITemperatureSource
{
    private const string PackageSensorText = "CPU Package";
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(2) };

    public TimeSpan UpdatePeriod => updatePeriod;

    public async Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken)
    {
        LhmNode root = await _http.GetFromJsonAsync(url, LhmJsonContext.Default.LhmNode, cancellationToken)
            .ConfigureAwait(true)
            ?? throw new InvalidOperationException("LibreHardwareMonitor gave no data.");
        List<(LhmNode Node, double Celsius)> temperatures = [];
        Collect(node: root, result: temperatures);
        return Select(temperatures);
    }

    public void Dispose() => _http.Dispose();

    private TemperatureReading Select(List<(LhmNode Node, double Celsius)> temperatures)
    {
        if (sensorId is not null)
        {
            foreach ((LhmNode node, double celsius) in temperatures)
            {
                if (node.SensorId == sensorId)
                {
                    return new TemperatureReading(Celsius: celsius, Sensor: node.Text ?? sensorId);
                }
            }
            throw new InvalidOperationException($"LibreHardwareMonitor has no temperature sensor {sensorId}.");
        }
        foreach ((LhmNode node, double celsius) in temperatures)
        {
            if (node.Text == PackageSensorText)
            {
                return new TemperatureReading(Celsius: celsius, Sensor: PackageSensorText);
            }
        }
        // No package sensor (e.g. AMD): use the hottest CPU sensor.
        TemperatureReading? hottest = null;
        foreach ((LhmNode node, double celsius) in temperatures)
        {
            bool isCpu = node.SensorId?.Contains("cpu", StringComparison.OrdinalIgnoreCase) ?? false;
            if (isCpu && (hottest is null || celsius > hottest.Value.Celsius))
            {
                hottest = new TemperatureReading(Celsius: celsius, Sensor: node.Text ?? "CPU");
            }
        }
        return hottest ?? throw new InvalidOperationException("LibreHardwareMonitor has no CPU temperature sensor.");
    }

    private static void Collect(LhmNode node, List<(LhmNode Node, double Celsius)> result)
    {
        if (TryParseCelsius(node, out double celsius))
        {
            result.Add((node, celsius));
        }
        foreach (LhmNode child in node.Children)
        {
            Collect(node: child, result: result);
        }
    }

    /// <summary>Parses a value such as "54.0 °C" or "54,0 °C".</summary>
    private static bool TryParseCelsius(LhmNode node, out double celsius)
    {
        celsius = double.NaN;
        string? value = node.Value;
        bool isTemperature = node.Type == "Temperature" || (value?.EndsWith("°C", StringComparison.Ordinal) ?? false);
        if (!isTemperature || value is null || node.SensorId is null)
        {
            return false;
        }
        string number = value.Replace("°C", "", StringComparison.Ordinal).Trim().Replace(',', '.');
        return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out celsius);
    }
}

/// <summary>A node of the data.json tree of LibreHardwareMonitor.</summary>
internal sealed class LhmNode
{
    public string? Text { get; set; }

    public string? Value { get; set; }

    public string? SensorId { get; set; }

    public string? Type { get; set; }

    public List<LhmNode> Children { get; set; } = [];
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(LhmNode))]
internal sealed partial class LhmJsonContext : JsonSerializerContext;
