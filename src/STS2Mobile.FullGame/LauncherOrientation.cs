using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Godot;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>
/// The launcher stays portrait on iPhone and adapts to landscape or portrait on iPad. The game defaults to landscape,
/// unless Portrait Mode and Set Portrait as Default are both enabled in <see cref="PhoneGraphicsSettings"/>.
/// </summary>
public static class LauncherOrientation
{
    private static readonly Vector2I GameCanvas = new(1920, 1080);
    private const long TurnLimitMilliseconds = 2000;
    private const float PadUnitsPerPoint = 2.55f;

    /// <summary>True once the window has switched to game scale, so launcher resize handlers never overwrite it.</summary>
    public static bool InGame { get; private set; }

    public static void UseLauncher(Window window)
    {
        InGame = false;
        if (!DevicePower.IsPad() && LauncherTheme.DeviceNoun() != "iPad")
        {
            UsePortrait(window);
            return;
        }
        SafeAreaCanvas.SetPortrait(false);
        ScreenOrientation.SetDeferEdges(false);
        ScreenOrientation.SetAll();
        window.ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
        ApplyLauncherScale(window);
    }

    public static void ApplyLauncherScale(Window window)
    {
        if (InGame) return;
        if (!DevicePower.IsPad() && LauncherTheme.DeviceNoun() != "iPad")
        {
            if (window.ContentScaleSize != LauncherTheme.PortraitCanvas)
                window.ContentScaleSize = LauncherTheme.PortraitCanvas;
            return;
        }
        Vector2I size = DisplayServer.WindowGetSize();
        if (size.X <= 0 || size.Y <= 0) size = DisplayServer.ScreenGetSize();
        if (size.X <= 0 || size.Y <= 0) return;
        float screenScale = MathF.Max(1f, DisplayServer.ScreenGetScale());
        float pointsW = size.X / screenScale;
        float pointsH = size.Y / screenScale;
        int canvasW = Math.Clamp((int)MathF.Round(pointsW * PadUnitsPerPoint), 1080, 4096);
        int canvasH = Math.Clamp((int)MathF.Round(pointsH * PadUnitsPerPoint), 1080, 4096);
        var target = new Vector2I(canvasW, canvasH);
        if (window.ContentScaleSize != target)
            window.ContentScaleSize = target;
    }

    public static void UsePortrait(Window window)
    {
        InGame = false;
        SafeAreaCanvas.SetPortrait(false);
        ScreenOrientation.SetDeferEdges(false);
        ScreenOrientation.Set(landscape: false);
        window.ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
        window.ContentScaleSize = LauncherTheme.PortraitCanvas;
    }

    /// <summary>Enters the game's chosen orientation (landscape unless Portrait Mode + Set Portrait as Default are enabled).</summary>
    public static Task UseGameAsync(Window window, bool portrait, ScreenFit screenFit)
    {
        InGame = true;
        SafeAreaCanvas.SetScreenFit(screenFit);
        return portrait ? UseGamePortraitAsync(window) : UseLandscapeAsync(window, screenFit);
    }

    /// <summary>Turns to landscape and waits until iOS has turned the window, then applies the landscape canvas layout.</summary>
    public static async Task UseLandscapeAsync(Window window, ScreenFit screenFit)
    {
        SafeAreaCanvas.SetPortrait(false);
        SafeAreaCanvas.SetScreenFit(screenFit);
        ScreenOrientation.SetDeferEdges(true);
        ScreenOrientation.Set(landscape: true);
        window.ContentScaleSize = GameCanvas;
        var clock = Stopwatch.StartNew();
        Vector2I size = DisplayServer.WindowGetSize();
        while (size.X < size.Y && clock.ElapsedMilliseconds < TurnLimitMilliseconds)
        {
            await window.ToSignal(window.GetTree(), SceneTree.SignalName.ProcessFrame);
            size = DisplayServer.WindowGetSize();
        }
        // Let UIKit commit landscape safeAreaInsets on the next frame before measuring the side inset.
        await window.ToSignal(window.GetTree(), SceneTree.SignalName.ProcessFrame);
        size = DisplayServer.WindowGetSize();
        long aspect = SafeAreaCanvas.Layout(size.X, size.Y, out int w, out int h);
        window.ContentScaleAspect = (Window.ContentScaleAspectEnum)aspect;
        window.ContentScaleSize = new Vector2I(w, h);
        GD.Print($"Orientation: landscape for the game, window {size.X}x{size.Y}, canvas {w}x{h} ({window.ContentScaleAspect}), fit={screenFit}, sideInset={SafeAreaCanvas.SideInset():0.####} after {clock.ElapsedMilliseconds} ms.");
        if (SafeAreaCanvas.DebugState() is { } safeState) GD.Print($"Safe area state: {safeState} displaySafe={DisplayServer.GetDisplaySafeArea()}.");
        if (ScreenOrientation.GestureState() is { } gestures) GD.Print($"Edge gestures: {gestures}.");
    }

    /// <summary>Keeps or turns the window to portrait for the game when Set Portrait as Default is enabled.</summary>
    public static async Task UseGamePortraitAsync(Window window)
    {
        SafeAreaCanvas.SetPortrait(true);
        ScreenOrientation.SetDeferEdges(true);
        ScreenOrientation.Set(landscape: false);
        Vector2I size = DisplayServer.WindowGetSize();
        long aspect = SafeAreaCanvas.Layout(size.X, size.Y, out int w, out int h);
        window.ContentScaleAspect = (Window.ContentScaleAspectEnum)aspect;
        window.ContentScaleSize = new Vector2I(w, h);
        var clock = Stopwatch.StartNew();
        while (size.Y < size.X && clock.ElapsedMilliseconds < TurnLimitMilliseconds)
        {
            await window.ToSignal(window.GetTree(), SceneTree.SignalName.ProcessFrame);
            size = DisplayServer.WindowGetSize();
        }
        aspect = SafeAreaCanvas.Layout(size.X, size.Y, out w, out h);
        window.ContentScaleAspect = (Window.ContentScaleAspectEnum)aspect;
        window.ContentScaleSize = new Vector2I(w, h);
        GD.Print($"Orientation: portrait for the game, window {size.X}x{size.Y} after {clock.ElapsedMilliseconds} ms.");
        if (ScreenOrientation.GestureState() is { } gestures) GD.Print($"Edge gestures: {gestures}.");
    }
}
