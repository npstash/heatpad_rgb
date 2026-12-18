using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace HeatPad.Core;

/// <summary>
/// Reads the settings file with the JSON serializer of the framework, and converts it into the typed settings.
/// </summary>
internal static class SettingsFile
{
    public static HeatPadSettings Read(string json)
    {
        RootFile file;
        try
        {
            RejectUnknown(json);
            var serializer = new DataContractJsonSerializer(typeof(RootFile));
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            file = serializer.ReadObject(stream) as RootFile
                ?? throw new FormatException("The settings file does not contain a JSON object.");
        }
        catch (Exception error) when (error is SerializationException or XmlException)
        {
            throw new FormatException("The settings file is not valid: " + error.Message, error);
        }
        return Convert(file);
    }

    private static HeatPadSettings Convert(RootFile file)
    {
        var defaults = new HeatPadSettings();
        var settings = new HeatPadSettings
        {
            CoolCelsius = file.CoolCelsius ?? defaults.CoolCelsius,
            HotCelsius = file.HotCelsius ?? defaults.HotCelsius,
            RefreshMilliseconds = file.RefreshMilliseconds ?? defaults.RefreshMilliseconds,
            Source = file.Source is null ? defaults.Source : Convert(file.Source),
        };
        if (file.Targets is not null)
        {
            settings.Targets = file.Targets.Select(Convert).ToList();
        }
        return settings;
    }

    private static SourceSettings Convert(SourceFile file)
    {
        var defaults = new SourceSettings();
        return new SourceSettings
        {
            Kind = file.Kind is null ? defaults.Kind : ParseEnum<SourceKind>(value: file.Kind, name: "source.kind"),
            ThermalZone = file.ThermalZone,
            LibreHardwareMonitorUrl = file.LibreHardwareMonitorUrl ?? defaults.LibreHardwareMonitorUrl,
            LibreHardwareMonitorSensorId = file.LibreHardwareMonitorSensorId,
            LibreHardwareMonitorPeriodMilliseconds =
                file.LibreHardwareMonitorPeriodMilliseconds ?? defaults.LibreHardwareMonitorPeriodMilliseconds,
        };
    }

    private static TargetSettings Convert(TargetFile file)
    {
        var defaults = new TargetSettings();
        return new TargetSettings
        {
            Device = file.Device is null ? defaults.Device : ParseEnum<ChromaDevice>(value: file.Device, name: "device"),
            FirstLed = file.FirstLed ?? defaults.FirstLed,
            LedCount = file.LedCount,
        };
    }

    /// <summary>Parses the name of an enum value, e.g. "mousepadV2". Rejects numbers.</summary>
    private static T ParseEnum<T>(string value, string name)
        where T : struct, Enum
    {
        bool isName = value.Length > 0 && char.IsLetter(value[0]);
        if (isName && Enum.TryParse(value, ignoreCase: true, out T result))
        {
            return result;
        }
        string allowed = string.Join(", ", Enum.GetNames(typeof(T)).Select(n => char.ToLowerInvariant(n[0]) + n.Substring(1)));
        throw new FormatException($"{name} \"{value}\" is not one of: {allowed}.");
    }

    /// <summary>Rejects a setting with an unknown name, e.g. a typo. The serializer ignores such a setting.</summary>
    private static void RejectUnknown(string json)
    {
        using XmlDictionaryReader reader = JsonReaderWriterFactory.CreateJsonReader(
            Encoding.UTF8.GetBytes(json), XmlDictionaryReaderQuotas.Max);
        XElement root = XElement.Load(reader);
        CheckNames(element: root, contract: typeof(RootFile), name: "The settings file");
        if (root.Element("source") is { } source)
        {
            CheckNames(element: source, contract: typeof(SourceFile), name: "source");
        }
        foreach (XElement target in root.Element("targets")?.Elements() ?? [])
        {
            CheckNames(element: target, contract: typeof(TargetFile), name: "A target");
        }
    }

    private static void CheckNames(XElement element, Type contract, string name)
    {
        if ((string?)element.Attribute("type") != "object")
        {
            // The serializer reports a wrong value type.
            return;
        }
        var known = new HashSet<string>(
            contract.GetProperties()
                .Select(property => property.GetCustomAttribute<DataMemberAttribute>()?.Name)
                .OfType<string>(),
            StringComparer.Ordinal);
        foreach (XElement child in element.Elements())
        {
            // A JSON name that is not a valid XML name becomes <item item="name">.
            string key = (string?)child.Attribute("item") ?? child.Name.LocalName;
            if (!known.Contains(key))
            {
                throw new FormatException($"{name} contains the unknown setting \"{key}\".");
            }
        }
    }

    [DataContract]
    private sealed class RootFile
    {
        [DataMember(Name = "coolCelsius")]
        public double? CoolCelsius { get; set; }

        [DataMember(Name = "hotCelsius")]
        public double? HotCelsius { get; set; }

        [DataMember(Name = "refreshMilliseconds")]
        public int? RefreshMilliseconds { get; set; }

        [DataMember(Name = "source")]
        public SourceFile? Source { get; set; }

        [DataMember(Name = "targets")]
        public List<TargetFile>? Targets { get; set; }
    }

    [DataContract]
    private sealed class SourceFile
    {
        [DataMember(Name = "kind")]
        public string? Kind { get; set; }

        [DataMember(Name = "thermalZone")]
        public string? ThermalZone { get; set; }

        [DataMember(Name = "libreHardwareMonitorUrl")]
        public string? LibreHardwareMonitorUrl { get; set; }

        [DataMember(Name = "libreHardwareMonitorSensorId")]
        public string? LibreHardwareMonitorSensorId { get; set; }

        [DataMember(Name = "libreHardwareMonitorPeriodMilliseconds")]
        public int? LibreHardwareMonitorPeriodMilliseconds { get; set; }
    }

    [DataContract]
    private sealed class TargetFile
    {
        [DataMember(Name = "device")]
        public string? Device { get; set; }

        [DataMember(Name = "firstLed")]
        public int? FirstLed { get; set; }

        [DataMember(Name = "ledCount")]
        public int? LedCount { get; set; }
    }
}
