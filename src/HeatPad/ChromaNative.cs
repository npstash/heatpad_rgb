using System.Runtime.InteropServices;

namespace HeatPad;

/// <summary>The functions of the native Chroma SDK. Razer Synapse installs RzChromaSDK64.dll into System32.</summary>
internal static unsafe class ChromaNative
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

    /// <summary>
    /// APPINFOTYPE. The nested Author struct is flat here: the layout is the same.
    /// The strings are UTF-16 in ushort buffers: a char field makes the struct not blittable in .NET Framework.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AppInfo
    {
        public fixed ushort Title[256];
        public fixed ushort Description[1024];
        public fixed ushort AuthorName[256];
        public fixed ushort AuthorContact[256];
        public uint SupportedDevice;
        public uint Category;
    }

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Init();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int InitSDK(AppInfo* appInfo);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int UnInit();

    /// <summary>A null effectId applies the effect immediately.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int CreateMousepadEffect(int effect, uint* param, Guid* effectId);

    /// <summary>A null effectId applies the effect immediately.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int CreateKeyboardEffect(int effect, uint* param, Guid* effectId);

    /// <summary>A null effectId applies the effect immediately.</summary>
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int CreateChromaLinkEffect(int effect, uint* param, Guid* effectId);

    public static void Copy(string text, ushort* destination, int capacity)
    {
        int length = Math.Min(text.Length, capacity - 1);
        for (int i = 0; i < length; i++)
        {
            destination[i] = text[i];
        }
        destination[length] = 0;
    }
}
