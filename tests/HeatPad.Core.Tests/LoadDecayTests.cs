using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class LoadDecayTests
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    [Fact]
    public void First_reading_applies_at_once()
    {
        var decay = new LoadDecay(decayPerSecond: 0.2);

        Assert.Equal(0.3, decay.Update(reading: 0.3, elapsed: Second));
    }

    [Fact]
    public void Higher_reading_applies_at_once()
    {
        var decay = new LoadDecay(decayPerSecond: 0.2);
        decay.Update(reading: 0.2, elapsed: Second);

        Assert.Equal(0.9, decay.Update(reading: 0.9, elapsed: TimeSpan.FromMilliseconds(250)));
    }

    [Fact]
    public void Lower_reading_falls_by_0_2_per_second()
    {
        var decay = new LoadDecay(decayPerSecond: 0.2);
        decay.Update(reading: 1.0, elapsed: Second);

        Assert.Equal(0.95, decay.Update(reading: 0.0, elapsed: TimeSpan.FromMilliseconds(250))!.Value, precision: 9);
        Assert.Equal(0.75, decay.Update(reading: 0.0, elapsed: Second)!.Value, precision: 9);
    }

    [Fact]
    public void Fall_stops_at_the_reading()
    {
        var decay = new LoadDecay(decayPerSecond: 0.2);
        decay.Update(reading: 0.8, elapsed: Second);

        Assert.Equal(0.7, decay.Update(reading: 0.7, elapsed: Second)!.Value, precision: 9);
    }

    [Fact]
    public void Higher_reading_stops_the_fall()
    {
        var decay = new LoadDecay(decayPerSecond: 0.2);
        decay.Update(reading: 1.0, elapsed: Second);
        decay.Update(reading: 0.0, elapsed: Second);

        Assert.Equal(0.85, decay.Update(reading: 0.85, elapsed: Second));
    }

    [Fact]
    public void Lower_reading_after_a_stop_falls_from_the_shown_load()
    {
        var decay = new LoadDecay(decayPerSecond: 0.2);
        decay.Update(reading: 1.0, elapsed: Second);
        decay.Update(reading: 0.5, elapsed: Second);

        Assert.Equal(0.6, decay.Update(reading: 0.5, elapsed: Second)!.Value, precision: 9);
    }

    [Fact]
    public void Full_range_takes_5_seconds()
    {
        var decay = new LoadDecay(decayPerSecond: 0.2);
        decay.Update(reading: 1.0, elapsed: Second);
        double? load = null;
        for (int i = 0; i < 20; i++)
        {
            load = decay.Update(reading: 0.0, elapsed: TimeSpan.FromMilliseconds(250));
        }

        Assert.Equal(0.0, load!.Value, precision: 9);
    }

    [Fact]
    public void Missing_reading_gives_no_load()
    {
        var decay = new LoadDecay(decayPerSecond: 0.2);
        decay.Update(reading: 1.0, elapsed: Second);

        Assert.Null(decay.Update(reading: null, elapsed: Second));
        Assert.Equal(0.1, decay.Update(reading: 0.1, elapsed: Second));
    }
}
