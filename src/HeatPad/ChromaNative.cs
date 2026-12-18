using System.Runtime.InteropServices;

namespace HeatPad;

/// <summary>The functions of the native Chroma SDK. Razer Synapse installs RzChromaSDK64.dll into System32.</summary>
internal static unsafe partial class ChromaNative
{
    private const string Library = "RzChromaSDK64.dll";

    public const int Success = 0;
    public const int ServiceNotActive = 1062;
    public const int DeviceNotConnected = 1167;
    public const int NotFound = 1168;

    /// <summary>Mousepad::EFFECT_TYPE CHROMA_CUSTOM, 15 colors.</summary>
    public const int MousepadCustom = 2;

    /// <summary>Mousepad::EFFECT_TYPE CHROMA_CUSTOM2, 20 colors.</summary>
    public const int MousepadCustom2 = 6;

    /// <summary>Keyboard::EFFECT_TYPE CHROMA_CUSTOM, 6 rows of 22 colors.</summary>
    public const int KeyboardCustom = 2;

    /// <summary>ChromaLink::EFFECT_TYPE CHROMA_CUSTOM, 5 colors.</summary>
    public const int ChromaLinkCustom = 1;

    /// <summary>APPINFOTYPE. The nested Author struct is flat here: the layout is the same.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AppInfo
    {
        public fixed char Title[256];
        public fixed char Description[1024];
        public fixed char AuthorName[256];
        public fixed char AuthorContact[256];
        public uint SupportedDevice;
        public uint Category;
    }

    [LibraryImport(Library)]
    public static partial int Init();

    [LibraryImport(Library)]
    public static partial int InitSDK(AppInfo* appInfo);

    [LibraryImport(Library)]
    public static partial int UnInit();

    /// <summary>A null effectId applies the effect immediately.</summary>
    [LibraryImport(Library)]
    public static partial int CreateMousepadEffect(int effect, uint* param, Guid* effectId);

    /// <summary>A null effectId applies the effect immediately.</summary>
    [LibraryImport(Library)]
    public static partial int CreateKeyboardEffect(int effect, uint* param, Guid* effectId);

    /// <summary>A null effectId applies the effect immediately.</summary>
    [LibraryImport(Library)]
    public static partial int CreateChromaLinkEffect(int effect, uint* param, Guid* effectId);

    public static void Copy(string text, char* destination, int capacity)
    {
        int length = Math.Min(text.Length, capacity - 1);
        for (int i = 0; i < length; i++)
        {
            destination[i] = text[i];
        }
        destination[length] = '\0';
    }
}
