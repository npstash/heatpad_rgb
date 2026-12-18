using System.Text.Json;
using System.Text.Json.Serialization;

namespace HeatPad.Core;

/// <summary>The kind of the temperature source.</summary>
public enum SourceKind
{
    /// <summary>The ACPI thermal zones of Windows, through the performance counters. Needs no other program.</summary>
    ThermalZone,

    /// <summary>The web server of LibreHardwareMonitor (data.json).</summary>
    LibreHardwareMonitor,
}

/// <summary>A device category of the Chroma SDK that can show the strip.</summary>
public enum ChromaDevice
{
    /// <summary>The Razer Laptop Cooling Pad. Synapse shows the mousepad category on it: same as MousepadV2.</summary>
    CoolingPad,

    /// <summary>Mousepad category, 15 LEDs.</summary>
    Mousepad,

    /// <summary>Mousepad category, extended layout with 20 LEDs.</summary>
    MousepadV2,

    /// <summary>Chroma Link category, 5 LEDs.</summary>
    ChromaLink,

    /// <summary>Keyboard category, 22 columns. All 6 rows of a column get the same color.</summary>
    Keyboard,
}

public static class ChromaDeviceInfo
{
    /// <summary>Gives the number of strip positions (LEDs or columns) of the device category.</summary>
    public static int LedCount(this ChromaDevice device) => device switch
    {
        ChromaDevice.CoolingPad => 20,
        ChromaDevice.Mousepad => 15,
        ChromaDevice.MousepadV2 => 20,
        ChromaDevice.ChromaLink => 5,
        ChromaDevice.Keyboard => 22,
        _ => throw new ArgumentOutOfRangeException(nameof(device), device, "Unknown device category."),
    };

    /// <summary>Gives the number of rows of the device category. Each row repeats the strip.</summary>
    public static int Rows(this ChromaDevice device) => device == ChromaDevice.Keyboard ? 6 : 1;
}

// The settings types use settable properties: the JSON source generator sets each init-only property,
// also a missing one, and thus replaces the default values with zero.

/// <summary>One device category that shows the strip.</summary>
public sealed record TargetSettings
{
    public ChromaDevice Device { get; set; } = ChromaDevice.CoolingPad;

    /// <summary>The first LED index of the strip in the device category.</summary>
    public int FirstLed { get; set; }

    /// <summary>The number of LEDs of the strip. Null uses all LEDs from FirstLed to the end.</summary>
    public int? LedCount { get; set; }
}

/// <summary>The temperature source.</summary>
public sealed record SourceSettings
{
    public SourceKind Kind { get; set; } = SourceKind.ThermalZone;

    /// <summary>A part of the name of the thermal zone instance. Null uses the hottest zone.</summary>
    public string? ThermalZone { get; set; }

    public string LibreHardwareMonitorUrl { get; set; } = "http://localhost:8085/data.json";

    /// <summary>The SensorId of the sensor, e.g. "/intelcpu/0/temperature/0". Null uses the CPU package sensor.</summary>
    public string? LibreHardwareMonitorSensorId { get; set; }

    /// <summary>The update period of LibreHardwareMonitor. The loop does not read more frequently.</summary>
    public int LibreHardwareMonitorPeriodMilliseconds { get; set; } = 1000;
}

/// <summary>The settings of the application, from the file heatpad.json.</summary>
public sealed record HeatPadSettings
{
    public double CoolCelsius { get; set; } = 60;

    public double HotCelsius { get; set; } = 100;

    /// <summary>The preferred period of the update loop.</summary>
    public int RefreshMilliseconds { get; set; } = 250;

    public SourceSettings Source { get; set; } = new();

    public IReadOnlyList<TargetSettings> Targets { get; set; } =
    [
        new TargetSettings { Device = ChromaDevice.CoolingPad },
    ];

    public static HeatPadSettings Parse(string json)
    {
        HeatPadSettings settings = JsonSerializer.Deserialize(json, SettingsJsonContext.Default.HeatPadSettings)
            ?? throw new FormatException("The settings file is empty.");
        settings.Validate();
        return settings;
    }

    /// <summary>Reads the settings file. If the file does not exist, gives the default settings.</summary>
    public static HeatPadSettings Load(string path)
    {
        return File.Exists(path) ? Parse(File.ReadAllText(path)) : new HeatPadSettings();
    }

    public void Validate()
    {
        if (!(HotCelsius > CoolCelsius))
        {
            throw new FormatException("hotCelsius must be above coolCelsius.");
        }
        if (RefreshMilliseconds < 1)
        {
            throw new FormatException("refreshMilliseconds must be 1 or more.");
        }
        if (Source.LibreHardwareMonitorPeriodMilliseconds < 1)
        {
            throw new FormatException("libreHardwareMonitorPeriodMilliseconds must be 1 or more.");
        }
        if (Targets.Count == 0)
        {
            throw new FormatException("targets must contain one target or more.");
        }
        foreach (TargetSettings target in Targets)
        {
            int available = target.Device.LedCount();
            int count = target.LedCount ?? (available - target.FirstLed);
            if (target.FirstLed < 0 || count < 1 || target.FirstLed + count > available)
            {
                throw new FormatException(
                    $"The LED range of the target {target.Device} must be inside 0..{available - 1}.");
            }
        }
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    WriteIndented = true)]
[JsonSerializable(typeof(HeatPadSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
