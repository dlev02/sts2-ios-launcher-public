using System.Runtime.InteropServices;

namespace STS2Mobile.Platform;

/// <summary>
/// Home Screen Quick Actions (<c>UIApplicationShortcutItem</c>) captured in <c>native/scene_lifecycle.mm</c>.
/// Returns null off iOS or when no quick action is pending.
/// </summary>
public static unsafe class DeviceQuickActions
{
    public const string PlayOffline = "com.sts2.quickaction.play";
    public const string PlayOnline = "com.sts2.quickaction.play_online";
    public const string OpenLauncher = "com.sts2.quickaction.launcher";

    private const int Capacity = 256;
    private static readonly delegate* unmanaged<byte*, int, int> TakeFunction =
        (delegate* unmanaged<byte*, int, int>)NativeExports.Find("sts2_quick_action_take");

    public static string? Take()
    {
        if (TakeFunction == null) return null;
        byte* buffer = stackalloc byte[Capacity];
        if (TakeFunction(buffer, Capacity) == 0) return null;
        string? action = Marshal.PtrToStringUTF8((nint)buffer);
        return string.IsNullOrEmpty(action) ? null : action;
    }
}
