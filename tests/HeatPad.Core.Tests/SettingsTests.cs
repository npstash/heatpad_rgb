using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class SettingsTests
{
    [Fact]
    public void Built_in_settings_drive_the_cooling_pad_from_60_to_100_degrees()
    {
        var settings = new HeatPadSettings();

        Assert.Equal(60, settings.CoolCelsius);
        Assert.Equal(100, settings.HotCelsius);
        Assert.Equal(250, settings.RefreshMilliseconds);
        Assert.Equal([ChromaDevice.CoolingPad], settings.Targets.Select(t => t.Device));
    }
}
