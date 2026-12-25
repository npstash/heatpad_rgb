using System.Runtime.InteropServices;

namespace HeatPad;

/// <summary>Reads the instance IDs of the connected USB devices from the Windows configuration manager.</summary>
internal static class UsbDevices
{
    private const int CrSuccess = 0;
    private const int CrBufferSmall = 0x1A;
    // Only the devices of the enumerator "USB" that are present now.
    private const uint FilterEnumerator = 0x00000001;
    private const uint FilterPresent = 0x00000100;
    private const string Enumerator = "USB";

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_ID_List_SizeW(out uint length, string filter, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer, uint length, uint flags);

    /// <summary>Gives the instance IDs of the present USB devices, or null if Windows does not give them.</summary>
    public static IReadOnlyList<string>? PresentInstanceIds()
    {
        const uint flags = FilterEnumerator | FilterPresent;
        // The list can grow between the two calls: try again with the new size.
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (CM_Get_Device_ID_List_SizeW(out uint length, Enumerator, flags) != CrSuccess)
            {
                return null;
            }
            var buffer = new char[length];
            int result = CM_Get_Device_ID_ListW(Enumerator, buffer, length, flags);
            if (result == CrBufferSmall)
            {
                continue;
            }
            if (result != CrSuccess)
            {
                return null;
            }
            // The buffer holds strings that end with a zero character; an empty string ends the list.
            return new string(buffer).Split(['\0'], StringSplitOptions.RemoveEmptyEntries);
        }
        return null;
    }
}
