namespace HeatPad.Core;

/// <summary>Finds the Razer Laptop Cooling Pad in the list of the connected USB devices.</summary>
public static class CoolingPadPresence
{
    /// <summary>The USB vendor and product ID of the cooling pad, as Windows writes them in a device instance ID.</summary>
    public const string UsbId = "VID_1532&PID_0F43";

    /// <summary>The USB ID for the user, e.g. in the status window.</summary>
    public const string UsbIdText = "USB 1532:0F43";

    /// <summary>Gives true if one of the device instance IDs belongs to the cooling pad.</summary>
    public static bool IsConnected(IEnumerable<string> deviceInstanceIds) =>
        deviceInstanceIds.Any(id => id.IndexOf(UsbId, StringComparison.OrdinalIgnoreCase) >= 0);
}
