namespace HeatPad.Core;

/// <summary>
/// Makes the shown load fall slowly: a higher reading applies at once, a lower reading pulls the shown load down
/// by at most DecayPerSecond each second.
/// </summary>
public sealed class LoadDecay(double decayPerSecond)
{
    /// <summary>The load that the strip shows, from 0 to 1. Null if there is no reading.</summary>
    public double? Current { get; private set; }

    /// <summary>Takes a new reading and gives the load to show.</summary>
    /// <param name="reading">The new normalized load from 0 to 1, or null if there is no reading.</param>
    /// <param name="elapsed">The time since the last update.</param>
    public double? Update(double? reading, TimeSpan elapsed)
    {
        if (reading is not double value)
        {
            // No reading: the strip shows the unknown state, and the next reading applies at once.
            Current = null;
            return null;
        }
        if (Current is not double current || value >= current)
        {
            Current = value;
            return value;
        }
        double seconds = Math.Max(0.0, elapsed.TotalSeconds);
        Current = Math.Max(value, current - (decayPerSecond * seconds));
        return Current;
    }
}
