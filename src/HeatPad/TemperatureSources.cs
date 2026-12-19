namespace HeatPad;

/// <summary>A temperature and the name of the sensor that gave it.</summary>
internal readonly record struct TemperatureReading(double Celsius, string Sensor);

/// <summary>Gives the current temperature.</summary>
internal interface ITemperatureSource : IDisposable
{
    /// <summary>The name of the source, for the status.</summary>
    string Description { get; }

    /// <summary>The update period of the source. Zero if the source has no fixed period.</summary>
    TimeSpan UpdatePeriod { get; }

    /// <summary>Reads the temperature. Throws an exception if the temperature is not available.</summary>
    Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken);
}

/// <summary>A source that could not start. Each read gives its error: the strip shows the unknown state.</summary>
internal sealed class FailedSource(string message) : ITemperatureSource
{
    public string Description => "no source";

    public TimeSpan UpdatePeriod => TimeSpan.Zero;

    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken) =>
        throw new InvalidOperationException(message);

    public void Dispose()
    {
    }
}

/// <summary>Sweeps the temperature up and down, to show the gradient without heat.</summary>
internal sealed class DemoSource(double lowCelsius, double highCelsius) : ITemperatureSource
{
    public string Description => "demo";

    private static readonly TimeSpan HalfCycle = TimeSpan.FromSeconds(10);
    private readonly DateTime _startUtc = DateTime.UtcNow;

    public TimeSpan UpdatePeriod => TimeSpan.Zero;

    public Task<TemperatureReading> ReadAsync(CancellationToken cancellationToken)
    {
        double cycles = (DateTime.UtcNow - _startUtc).TotalMilliseconds / HalfCycle.TotalMilliseconds;
        double phase = cycles % 2.0;
        double fraction = phase <= 1.0 ? phase : 2.0 - phase;
        return Task.FromResult(new TemperatureReading(
            Celsius: lowCelsius + (fraction * (highCelsius - lowCelsius)), Sensor: "demo"));
    }

    public void Dispose()
    {
    }
}
