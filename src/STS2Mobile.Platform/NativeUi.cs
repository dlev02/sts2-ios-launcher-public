using System.Runtime.InteropServices;
using System.Text;

namespace STS2Mobile.Platform;

/// <summary>
/// Native iOS UI helpers (<c>native/native_ui.mm</c>): renders SF Symbols to straight-alpha white RGBA8 bitmaps
/// and resolves Apple's San Francisco system font paths via CoreText. Returns null off iOS.
/// </summary>
public static unsafe class NativeUi
{
    private const int PathCapacity = 4096;

    private static readonly delegate* unmanaged<byte*, float, int, byte*, int, int, int> RenderSymbolFunction =
        (delegate* unmanaged<byte*, float, int, byte*, int, int, int>)NativeExports.Find("sts2_ui_render_sf_symbol");

    private static readonly delegate* unmanaged<int, byte*, int, int> SystemFontPathFunction =
        (delegate* unmanaged<int, byte*, int, int>)NativeExports.Find("sts2_ui_system_font_path");

    public static bool Available => RenderSymbolFunction != null;

    /// <summary>
    /// Renders an iOS SF Symbol into a straight-alpha white RGBA8 buffer (<paramref name="pixelSize"/> x <paramref name="pixelSize"/>).
    /// Weight: 0 = Regular, 1 = Medium, 2 = Semibold, 3 = Bold.
    /// </summary>
    public static byte[]? RenderSfSymbol(string symbolName, int pixelSize, float pointSize = 48f, int weight = 1)
    {
        if (RenderSymbolFunction == null || string.IsNullOrEmpty(symbolName) || pixelSize <= 0 || pixelSize > 512)
            return null;

        byte[] nameBytes = Encoding.UTF8.GetBytes(symbolName + '\0');
        byte[] rgba = new byte[pixelSize * pixelSize * 4];
        fixed (byte* namePtr = nameBytes)
        fixed (byte* rgbaPtr = rgba)
        {
            return RenderSymbolFunction(namePtr, pointSize, weight, rgbaPtr, pixelSize, pixelSize) != 0 ? rgba : null;
        }
    }

    /// <summary>
    /// Resolves the readable system font file path on iOS (0 = Regular, 1 = Semibold, 2 = Bold, 3 = Monospaced), or null off iOS.
    /// </summary>
    public static string? SystemFontPath(int style)
    {
        if (SystemFontPathFunction == null) return null;
        byte* buffer = stackalloc byte[PathCapacity];
        if (SystemFontPathFunction(style, buffer, PathCapacity) == 0) return null;
        string? path = Marshal.PtrToStringUTF8((nint)buffer);
        return string.IsNullOrEmpty(path) ? null : path;
    }
}
