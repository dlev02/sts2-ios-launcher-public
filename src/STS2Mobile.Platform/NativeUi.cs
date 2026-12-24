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

    private static readonly delegate* unmanaged<byte*, int, int> AppDisplayNameFunction =
        (delegate* unmanaged<byte*, int, int>)NativeExports.Find("sts2_ui_app_display_name");

    private static readonly delegate* unmanaged<byte*, byte*, int, int> BundleResourcePathFunction =
        (delegate* unmanaged<byte*, byte*, int, int>)NativeExports.Find("sts2_ui_bundle_resource_path");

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

    /// <summary>
    /// Reads the app bundle's <c>CFBundleDisplayName</c> (or <c>CFBundleName</c>) on iOS, or null off iOS.
    /// </summary>
    public static string? AppDisplayName()
    {
        if (AppDisplayNameFunction == null) return null;
        byte* buffer = stackalloc byte[512];
        if (AppDisplayNameFunction(buffer, 512) == 0) return null;
        string? name = Marshal.PtrToStringUTF8((nint)buffer);
        return string.IsNullOrEmpty(name) ? null : name;
    }

    /// <summary>
    /// Resolves an optional readable file inside the iOS app bundle resources (e.g. <c>Branding/logo.png</c>), or null when absent.
    /// </summary>
    public static string? BundleResourcePath(string relativePath)
    {
        if (BundleResourcePathFunction == null || string.IsNullOrEmpty(relativePath)) return null;
        byte[] relBytes = Encoding.UTF8.GetBytes(relativePath + '\0');
        byte* buffer = stackalloc byte[PathCapacity];
        fixed (byte* relPtr = relBytes)
        {
            if (BundleResourcePathFunction(relPtr, buffer, PathCapacity) == 0) return null;
        }
        string? path = Marshal.PtrToStringUTF8((nint)buffer);
        return string.IsNullOrEmpty(path) ? null : path;
    }
}
