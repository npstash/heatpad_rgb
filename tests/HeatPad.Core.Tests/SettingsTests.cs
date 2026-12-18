using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class SettingsTests
{
    [Fact]
    public void Empty_object_gives_the_defaults()
    {
        HeatPadSettings settings = HeatPadSettings.Parse("{}");

        Assert.Equal(60, settings.CoolCelsius);
        Assert.Equal(100, settings.HotCelsius);
        Assert.Equal(250, settings.RefreshMilliseconds);
        Assert.Equal(SourceKind.ThermalZone, settings.Source.Kind);
        Assert.Equal([ChromaDevice.CoolingPad], settings.Targets.Select(t => t.Device));
    }

    [Fact]
    public void File_values_override_the_defaults()
    {
        const string json = """
            {
              // A comment is allowed.
              "coolCelsius": 50,
              "hotCelsius": 95,
              "source": { "kind": "libreHardwareMonitor", "libreHardwareMonitorSensorId": "/amdcpu/0/temperature/2" },
              "targets": [ { "device": "mousepadV2", "firstLed": 2, "ledCount": 10 } ] /* a block comment */
            }
            """;

        HeatPadSettings settings = HeatPadSettings.Parse(json);

        Assert.Equal(50, settings.CoolCelsius);
        Assert.Equal(95, settings.HotCelsius);
        Assert.Equal(SourceKind.LibreHardwareMonitor, settings.Source.Kind);
        Assert.Equal("/amdcpu/0/temperature/2", settings.Source.LibreHardwareMonitorSensorId);
        TargetSettings target = Assert.Single(settings.Targets);
        Assert.Equal(ChromaDevice.MousepadV2, target.Device);
        Assert.Equal(2, target.FirstLed);
        Assert.Equal(10, target.LedCount);
    }

    [Theory]
    [InlineData("""{ "coolCelsius": 100, "hotCelsius": 100 }""")]
    [InlineData("""{ "refreshMilliseconds": 0 }""")]
    [InlineData("""{ "targets": [] }""")]
    [InlineData("""{ "targets": [ { "device": "chromaLink", "firstLed": 3, "ledCount": 3 } ] }""")]
    [InlineData("""{ "unknownSetting": 1 }""")]
    [InlineData("""{ "source": { "kind": "nothing" } }""")]
    [InlineData("""{ "source": { "kind": "1" } }""")]
    [InlineData("""{ "targets": [ { "device": "toaster" } ] }""")]
    [InlineData("""{ "source": { "unknownSetting": 1 } }""")]
    [InlineData("""{ "coolCelsius": "warm" }""")]
    [InlineData("""not json""")]
    public void Invalid_settings_are_rejected(string json)
    {
        Assert.Throws<FormatException>(() => HeatPadSettings.Parse(json));
    }

    [Fact]
    public void Shipped_settings_file_is_valid()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "heatpad.json");

        HeatPadSettings settings = HeatPadSettings.Parse(File.ReadAllText(path));

        Assert.Equal(new HeatPadSettings().CoolCelsius, settings.CoolCelsius);
    }
}
