namespace HeatPad.Core;

/// <summary>A color with 8 bits for each channel.</summary>
public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static readonly Rgb Green = new(R: 0, G: 255, B: 0);
    public static readonly Rgb Red = new(R: 255, G: 0, B: 0);
    public static readonly Rgb Blue = new(R: 0, G: 0, B: 255);

    /// <summary>Gives the color as a Windows COLORREF (0x00BBGGRR), the color format of the Chroma SDK.</summary>
    public uint ToColorRef() => (uint)(R | (G << 8) | (B << 16));
}
