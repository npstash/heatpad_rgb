using System.Globalization;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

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
        using HttpResponseMessage response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(true);
        response.EnsureSuccessStatusCode();
        using Stream stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(true);
        LhmNode root;
        try
        {
            root = new DataContractJsonSerializer(typeof(LhmNode)).ReadObject(stream) as LhmNode
                ?? throw new InvalidOperationException("LibreHardwareMonitor gave no data.");
        }
        catch (SerializationException error)
        {
            throw new InvalidOperationException("LibreHardwareMonitor gave invalid data: " + error.Message, error);
        }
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
            bool isCpu = node.SensorId?.IndexOf("cpu", StringComparison.OrdinalIgnoreCase) >= 0;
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
        foreach (LhmNode child in node.Children ?? [])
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
        string number = value.Replace("°C", "").Trim().Replace(',', '.');
        return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out celsius);
    }
}

/// <summary>A node of the data.json tree of LibreHardwareMonitor.</summary>
[DataContract]
internal sealed class LhmNode
{
    [DataMember(Name = "Text")]
    public string? Text { get; set; }

    [DataMember(Name = "Value")]
    public string? Value { get; set; }

    [DataMember(Name = "SensorId")]
    public string? SensorId { get; set; }

    [DataMember(Name = "Type")]
    public string? Type { get; set; }

    [DataMember(Name = "Children")]
    public List<LhmNode>? Children { get; set; }
}
