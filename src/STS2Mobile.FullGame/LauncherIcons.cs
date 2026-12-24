using System;
using System.Collections.Generic;
using Godot;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

public enum LauncherIconKind
{
    BackChevron,
    DisclosureChevron,
    ExpandChevron,
    CollapseChevron,
    Play,
    Multiplayer,
    OfflineReady,
    GameVersion,
    Cloud,
    CloudDownload,
    CloudUpload,
    Mods,
    Account,
    Settings,
    Tools,
    About,
    /// <summary>The bare letter, for a button that is already a circle.</summary>
    Info,
    Backup,
    Check,
    Warning,
    Error,
    Trash,
    Refresh,
    Lock,
    FaceId,
    ExternalLink,
    Share,
    Import,
    Workshop,
    Search,
    SignOut,
    Clear,
    Eye,
    EyeOff,
    QrCode,
    /// <summary>The nodes of <see cref="ClimbRail"/>, one per step state.</summary>
    StepDone,
    StepCurrent,
    StepWaiting,
}

/// <summary>
/// The launcher's icons: Apple's SF Symbols, which iOS draws for this app when they are first shown, tinted here. None is stored in
/// the app or its source. Off iOS, or where iOS has no symbol by that name, the same icon is drawn as lines.
/// </summary>
public static class LauncherIcons
{
    private const int Medium = 1;
    private const int Semibold = 2;
    // The long side of a circled symbol, in font sizes. The others are drawn against it, so icons in a list share one font size.
    private const float CircleExtent = 1.18f;
    private const int MaxPixels = 512;

    private static readonly Dictionary<(string Name, int Weight, int Pixels), ImageTexture?> Symbols = [];

    /// <summary>Screen pixels in one canvas unit, so each symbol is drawn from a bitmap made for its size on this screen.</summary>
    public static float PixelsPerUnit { get; set; } = 1f;

    public static Control Make(LauncherIconKind kind, float size, Color color, float stroke = 4.2f)
    {
        if (MakeSymbol(kind, size) is not { } symbol) return MakeVector(kind, size, () => color, stroke);
        symbol.Modulate = color;
        return symbol;
    }

    /// <summary>An icon that reads its color again on each redraw, for controls that outlive a theme change.</summary>
    public static Control Make(LauncherIconKind kind, float size, Func<Color> color, float stroke = 4.2f)
    {
        if (MakeSymbol(kind, size) is not { } symbol) return MakeVector(kind, size, color, stroke);
        symbol.Modulate = color();
        symbol.Draw += () => symbol.Modulate = color();
        return symbol;
    }

    private static Control MakeVector(LauncherIconKind kind, float size, Func<Color> color, float stroke)
    {
        var control = new Control
        {
            CustomMinimumSize = new Vector2(size, size),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        control.Draw += () => DrawIcon(control, kind, color(), stroke);
        return control;
    }

    private static TextureRect? MakeSymbol(LauncherIconKind kind, float size)
    {
        var (name, extent, weight) = Symbol(kind);
        float side = MathF.Round(size * extent / CircleExtent);
        // Twice the screen's pixels: the icon rarely lands on whole ones, and the filter then has the detail to stay sharp.
        int pixels = Math.Clamp((int)MathF.Ceiling(side * PixelsPerUnit) * 2, 16, MaxPixels);
        if (SymbolTexture(name, weight, pixels) is not { } texture) return null;
        return new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = new Vector2(side, side),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
    }

    private static ImageTexture? SymbolTexture(string name, int weight, int pixels)
    {
        if (!NativeUi.Available) return null;
        if (Symbols.TryGetValue((name, weight, pixels), out var known)) return known;
        ImageTexture? texture = null;
        if (NativeUi.RenderSfSymbol(name, pixels, pointSize: pixels * 0.8f, weight) is { } rgba)
        {
            // Empty pixels come back black, which the filter would mix into the edges. White everywhere leaves the shape to the alpha.
            for (int i = 0; i < rgba.Length; i += 4)
                rgba[i] = rgba[i + 1] = rgba[i + 2] = byte.MaxValue;
            using Image image = Image.CreateFromData(pixels, pixels, false, Image.Format.Rgba8, rgba);
            texture = ImageTexture.CreateFromImage(image);
        }
        else GD.PushWarning("SF Symbol not drawn, using lines: " + name);
        return Symbols[(name, weight, pixels)] = texture;
    }

    /// <summary>The symbol for a kind, its long side in font sizes, and its weight.</summary>
    private static (string Name, float Extent, int Weight) Symbol(LauncherIconKind kind) => kind switch
    {
        LauncherIconKind.BackChevron => ("chevron.left", 1.04f, Semibold),
        LauncherIconKind.DisclosureChevron => ("chevron.right", 1.04f, Semibold),
        LauncherIconKind.ExpandChevron => ("chevron.down", 1.12f, Semibold),
        LauncherIconKind.CollapseChevron => ("chevron.up", 1.12f, Semibold),
        LauncherIconKind.Play => ("play.fill", 1.02f, Medium),
        LauncherIconKind.Multiplayer => ("person.2.fill", 1.59f, Medium),
        LauncherIconKind.OfflineReady => ("arrow.down.circle.fill", 1.18f, Medium),
        LauncherIconKind.GameVersion => ("square.stack.3d.up.fill", 1.37f, Medium),
        LauncherIconKind.Cloud => ("icloud.fill", 1.42f, Medium),
        LauncherIconKind.CloudDownload => ("icloud.and.arrow.down.fill", 1.42f, Medium),
        LauncherIconKind.CloudUpload => ("icloud.and.arrow.up.fill", 1.42f, Medium),
        LauncherIconKind.Mods => ("puzzlepiece.extension.fill", 1.39f, Medium),
        LauncherIconKind.Account => ("person.crop.circle.fill", 1.18f, Medium),
        LauncherIconKind.Settings => ("gear", 1.31f, Medium),
        LauncherIconKind.Tools => ("wrench.and.screwdriver.fill", 1.42f, Medium),
        LauncherIconKind.About => ("info.circle.fill", 1.18f, Medium),
        LauncherIconKind.Info => ("info", 1.14f, Medium),
        LauncherIconKind.Backup => ("clock.arrow.circlepath", 1.20f, Medium),
        LauncherIconKind.Check => ("checkmark.circle.fill", 1.18f, Medium),
        LauncherIconKind.Warning => ("exclamationmark.triangle.fill", 1.24f, Medium),
        LauncherIconKind.Error => ("xmark.circle.fill", 1.18f, Medium),
        LauncherIconKind.Trash => ("trash", 1.28f, Medium),
        LauncherIconKind.Refresh => ("arrow.clockwise", 1.24f, Medium),
        LauncherIconKind.Lock => ("lock.fill", 1.15f, Medium),
        LauncherIconKind.FaceId => ("faceid", 1.22f, Medium),
        LauncherIconKind.ExternalLink => ("arrow.up.right.square", 1.17f, Medium),
        LauncherIconKind.Share => ("square.and.arrow.up", 1.37f, Medium),
        LauncherIconKind.Import => ("square.and.arrow.down", 1.32f, Medium),
        LauncherIconKind.Workshop => ("shippingbox.fill", 1.25f, Medium),
        LauncherIconKind.Search => ("magnifyingglass", 1.19f, Medium),
        LauncherIconKind.SignOut => ("rectangle.portrait.and.arrow.right", 1.41f, Medium),
        LauncherIconKind.Clear => ("xmark", 1.04f, Semibold),
        LauncherIconKind.Eye => ("eye", 1.55f, Medium),
        LauncherIconKind.EyeOff => ("eye.slash", 1.55f, Medium),
        LauncherIconKind.QrCode => ("qrcode", 1.12f, Medium),
        LauncherIconKind.StepDone => ("checkmark.circle.fill", 1.18f, Medium),
        LauncherIconKind.StepCurrent => ("circle.inset.filled", 1.18f, Medium),
        LauncherIconKind.StepWaiting => ("circle", 1.18f, Medium),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private static void DrawIcon(Control c, LauncherIconKind kind, Color color, float stroke)
    {
        Vector2 s = c.Size;
        float w = s.X, h = s.Y, m = MathF.Min(w, h);
        Vector2 center = s / 2f;
        float r = m * 0.36f;

        switch (kind)
        {
            case LauncherIconKind.BackChevron:
                c.DrawPolyline([new(w * 0.64f, h * 0.2f), new(w * 0.32f, h * 0.5f), new(w * 0.64f, h * 0.8f)], color, stroke, true);
                break;

            case LauncherIconKind.DisclosureChevron:
                c.DrawPolyline([new(w * 0.36f, h * 0.24f), new(w * 0.66f, h * 0.5f), new(w * 0.36f, h * 0.76f)], color, stroke * 0.9f, true);
                break;

            case LauncherIconKind.ExpandChevron:
                c.DrawPolyline([new(w * 0.24f, h * 0.36f), new(w * 0.5f, h * 0.66f), new(w * 0.76f, h * 0.36f)], color, stroke * 0.9f, true);
                break;

            case LauncherIconKind.CollapseChevron:
                c.DrawPolyline([new(w * 0.24f, h * 0.64f), new(w * 0.5f, h * 0.34f), new(w * 0.76f, h * 0.64f)], color, stroke * 0.9f, true);
                break;

            case LauncherIconKind.Play:
                c.DrawColoredPolygon([new(w * 0.26f, h * 0.16f), new(w * 0.84f, h * 0.5f), new(w * 0.26f, h * 0.84f)], color);
                break;

            case LauncherIconKind.Multiplayer:
                c.DrawCircle(new(w * 0.34f, h * 0.34f), m * 0.14f, color, antialiased: true);
                c.DrawArc(new(w * 0.34f, h * 0.84f), m * 0.24f, Mathf.Pi * 1.08f, Mathf.Pi * 1.92f, 24, color, stroke, true);
                c.DrawCircle(new(w * 0.70f, h * 0.38f), m * 0.11f, color, antialiased: true);
                c.DrawArc(new(w * 0.70f, h * 0.82f), m * 0.20f, Mathf.Pi * 1.32f, Mathf.Pi * 1.92f, 20, color, stroke, true);
                break;

            case LauncherIconKind.OfflineReady:
                c.DrawArc(center, r, 0, Mathf.Tau, 32, color, stroke * 0.85f, true);
                c.DrawLine(new(w * 0.5f, h * 0.32f), new(w * 0.5f, h * 0.66f), color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.37f, h * 0.53f), new(w * 0.5f, h * 0.67f), new(w * 0.63f, h * 0.53f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.GameVersion:
                // Stacked layers icon
                c.DrawPolyline([new(w * 0.5f, h * 0.16f), new(w * 0.84f, h * 0.34f), new(w * 0.5f, h * 0.52f), new(w * 0.16f, h * 0.34f), new(w * 0.5f, h * 0.16f)], color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.18f, h * 0.54f), new(w * 0.5f, h * 0.70f), new(w * 0.82f, h * 0.54f)], color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.18f, h * 0.70f), new(w * 0.5f, h * 0.86f), new(w * 0.82f, h * 0.70f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Cloud:
                DrawCloudOutline(c, w, h, color, stroke * 0.85f, yShift: 0.06f);
                break;

            case LauncherIconKind.CloudDownload:
                DrawCloudOutline(c, w, h, color, stroke * 0.8f, yShift: -0.06f);
                c.DrawLine(new(w * 0.5f, h * 0.52f), new(w * 0.5f, h * 0.86f), color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.35f, h * 0.72f), new(w * 0.5f, h * 0.87f), new(w * 0.65f, h * 0.72f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.CloudUpload:
                DrawCloudOutline(c, w, h, color, stroke * 0.8f, yShift: -0.06f);
                c.DrawLine(new(w * 0.5f, h * 0.87f), new(w * 0.5f, h * 0.53f), color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.35f, h * 0.67f), new(w * 0.5f, h * 0.52f), new(w * 0.65f, h * 0.67f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Mods:
                // Modular grid squares
                float pad = w * 0.18f, gap = w * 0.08f, cell = (w - pad * 2 - gap) / 2f;
                c.DrawRect(new Rect2(pad, pad, cell, cell), color, false, stroke * 0.85f, true);
                c.DrawRect(new Rect2(pad + cell + gap, pad, cell, cell), color, false, stroke * 0.85f, true);
                c.DrawRect(new Rect2(pad, pad + cell + gap, cell, cell), color, false, stroke * 0.85f, true);
                c.DrawRect(new Rect2(pad + cell + gap, pad + cell + gap, cell, cell), color, true);
                break;

            case LauncherIconKind.Account:
                c.DrawArc(new(w * 0.5f, h * 0.34f), m * 0.16f, 0, Mathf.Tau, 28, color, stroke * 0.85f, true);
                c.DrawArc(new(w * 0.5f, h * 0.86f), m * 0.30f, Mathf.Pi * 1.15f, Mathf.Pi * 1.85f, 28, color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Settings:
                // Gear with eight teeth
                c.DrawArc(center, m * 0.24f, 0, Mathf.Tau, 28, color, stroke * 0.85f, true);
                c.DrawArc(center, m * 0.09f, 0, Mathf.Tau, 20, color, stroke * 0.75f, true);
                for (int tooth = 0; tooth < 8; tooth++)
                {
                    float angle = tooth * Mathf.Pi / 4f;
                    Vector2 dir = new(MathF.Cos(angle), MathF.Sin(angle));
                    c.DrawLine(center + dir * (m * 0.27f), center + dir * (m * 0.39f), color, stroke * 0.95f, true);
                }
                break;

            case LauncherIconKind.Tools:
                // Sliders
                c.DrawLine(new(w * 0.18f, h * 0.32f), new(w * 0.82f, h * 0.32f), color, stroke * 0.8f, true);
                c.DrawCircle(new(w * 0.36f, h * 0.32f), m * 0.09f, color);
                c.DrawLine(new(w * 0.18f, h * 0.68f), new(w * 0.82f, h * 0.68f), color, stroke * 0.8f, true);
                c.DrawCircle(new(w * 0.64f, h * 0.68f), m * 0.09f, color);
                break;

            case LauncherIconKind.About:
                c.DrawArc(center, r, 0, Mathf.Tau, 32, color, stroke * 0.85f, true);
                c.DrawCircle(new(w * 0.5f, h * 0.34f), stroke * 0.55f, color);
                c.DrawLine(new(w * 0.5f, h * 0.46f), new(w * 0.5f, h * 0.68f), color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Info:
                c.DrawCircle(new(w * 0.5f, h * 0.22f), stroke * 0.85f, color, antialiased: true);
                c.DrawLine(new(w * 0.5f, h * 0.40f), new(w * 0.5f, h * 0.82f), color, stroke, true);
                break;

            case LauncherIconKind.Backup:
                // Counter-clockwise history arc + clock hands
                c.DrawArc(center, r, -Mathf.Pi * 0.72f, Mathf.Pi * 0.92f, 32, color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.15f, h * 0.26f), new(w * 0.24f, h * 0.42f), new(w * 0.40f, h * 0.34f)], color, stroke * 0.8f, true);
                c.DrawLine(center, new(w * 0.5f, h * 0.34f), color, stroke * 0.8f, true);
                c.DrawLine(center, new(w * 0.64f, h * 0.56f), color, stroke * 0.8f, true);
                break;

            case LauncherIconKind.Check:
                c.DrawPolyline([new(w * 0.22f, h * 0.52f), new(w * 0.42f, h * 0.72f), new(w * 0.78f, h * 0.30f)], color, stroke, true);
                break;

            case LauncherIconKind.Warning:
                c.DrawPolyline([new(w * 0.5f, h * 0.16f), new(w * 0.84f, h * 0.80f), new(w * 0.16f, h * 0.80f), new(w * 0.5f, h * 0.16f)], color, stroke * 0.85f, true);
                c.DrawLine(new(w * 0.5f, h * 0.38f), new(w * 0.5f, h * 0.58f), color, stroke * 0.85f, true);
                c.DrawCircle(new(w * 0.5f, h * 0.69f), stroke * 0.52f, color);
                break;

            case LauncherIconKind.Error:
                c.DrawArc(center, r, 0, Mathf.Tau, 32, color, stroke * 0.85f, true);
                c.DrawLine(new(w * 0.36f, h * 0.36f), new(w * 0.64f, h * 0.64f), color, stroke * 0.85f, true);
                c.DrawLine(new(w * 0.64f, h * 0.36f), new(w * 0.36f, h * 0.64f), color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Trash:
                c.DrawLine(new(w * 0.20f, h * 0.28f), new(w * 0.80f, h * 0.28f), color, stroke * 0.85f, true);
                c.DrawLine(new(w * 0.38f, h * 0.18f), new(w * 0.62f, h * 0.18f), color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.28f, h * 0.28f), new(w * 0.32f, h * 0.82f), new(w * 0.68f, h * 0.82f), new(w * 0.72f, h * 0.28f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Refresh:
                c.DrawArc(center, r, 0.3f, Mathf.Tau - 0.5f, 32, color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.70f, h * 0.18f), new(w * 0.84f, h * 0.34f), new(w * 0.64f, h * 0.38f)], color, stroke * 0.8f, true);
                break;

            case LauncherIconKind.Lock:
                c.DrawRect(new Rect2(w * 0.24f, h * 0.46f, w * 0.52f, h * 0.36f), color, false, stroke * 0.85f, true);
                c.DrawArc(new(w * 0.5f, h * 0.46f), w * 0.16f, Mathf.Pi, Mathf.Tau, 24, color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.FaceId:
                // Four corners around two eyes and a mouth
                foreach (var (x, y) in new[] { (0.18f, 0.18f), (0.82f, 0.18f), (0.82f, 0.82f), (0.18f, 0.82f) })
                {
                    float inX = x < 0.5f ? 0.18f : -0.18f, inY = y < 0.5f ? 0.18f : -0.18f;
                    c.DrawPolyline([new(w * (x + inX), h * y), new(w * x, h * y), new(w * x, h * (y + inY))], color, stroke * 0.85f, true);
                }
                c.DrawLine(new(w * 0.38f, h * 0.38f), new(w * 0.38f, h * 0.46f), color, stroke * 0.85f, true);
                c.DrawLine(new(w * 0.62f, h * 0.38f), new(w * 0.62f, h * 0.46f), color, stroke * 0.85f, true);
                c.DrawArc(new(w * 0.5f, h * 0.50f), m * 0.17f, Mathf.Pi * 0.2f, Mathf.Pi * 0.8f, 16, color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Share:
                DrawTray(c, w, h, color, stroke * 0.85f);
                c.DrawPolyline([new(w * 0.35f, h * 0.29f), new(w * 0.5f, h * 0.14f), new(w * 0.65f, h * 0.29f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Import:
                DrawTray(c, w, h, color, stroke * 0.85f);
                c.DrawPolyline([new(w * 0.35f, h * 0.43f), new(w * 0.5f, h * 0.58f), new(w * 0.65f, h * 0.43f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Search:
                c.DrawArc(new(w * 0.44f, h * 0.44f), m * 0.24f, 0, Mathf.Tau, 32, color, stroke * 0.85f, true);
                c.DrawLine(new(w * 0.62f, h * 0.62f), new(w * 0.82f, h * 0.82f), color, stroke, true);
                break;

            case LauncherIconKind.ExternalLink:
                c.DrawPolyline([new(w * 0.52f, h * 0.24f), new(w * 0.22f, h * 0.24f), new(w * 0.22f, h * 0.78f), new(w * 0.76f, h * 0.78f), new(w * 0.76f, h * 0.48f)], color, stroke * 0.8f, true);
                c.DrawLine(new(w * 0.46f, h * 0.54f), new(w * 0.80f, h * 0.20f), color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.58f, h * 0.20f), new(w * 0.80f, h * 0.20f), new(w * 0.80f, h * 0.42f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Workshop:
                // Package / box icon
                c.DrawPolyline([new(w * 0.5f, h * 0.16f), new(w * 0.84f, h * 0.34f), new(w * 0.84f, h * 0.68f), new(w * 0.5f, h * 0.86f), new(w * 0.16f, h * 0.68f), new(w * 0.16f, h * 0.34f), new(w * 0.5f, h * 0.16f)], color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.16f, h * 0.34f), new(w * 0.5f, h * 0.52f), new(w * 0.84f, h * 0.34f)], color, stroke * 0.8f, true);
                c.DrawLine(new(w * 0.5f, h * 0.52f), new(w * 0.5f, h * 0.86f), color, stroke * 0.8f, true);
                break;

            case LauncherIconKind.SignOut:
                // Door frame on left with rightward exit arrow
                c.DrawPolyline([new(w * 0.52f, h * 0.18f), new(w * 0.20f, h * 0.18f), new(w * 0.20f, h * 0.82f), new(w * 0.52f, h * 0.82f)], color, stroke * 0.85f, true);
                c.DrawLine(new(w * 0.44f, h * 0.50f), new(w * 0.82f, h * 0.50f), color, stroke * 0.85f, true);
                c.DrawPolyline([new(w * 0.66f, h * 0.32f), new(w * 0.84f, h * 0.50f), new(w * 0.66f, h * 0.68f)], color, stroke * 0.85f, true);
                break;

            case LauncherIconKind.Clear:
                c.DrawLine(new(w * 0.28f, h * 0.28f), new(w * 0.72f, h * 0.72f), color, stroke * 0.9f, true);
                c.DrawLine(new(w * 0.72f, h * 0.28f), new(w * 0.28f, h * 0.72f), color, stroke * 0.9f, true);
                break;

            case LauncherIconKind.Eye:
                DrawEyeOutline(c, w, h, color, stroke * 0.82f);
                c.DrawCircle(center, m * 0.11f, color);
                break;

            case LauncherIconKind.EyeOff:
                DrawEyeOutline(c, w, h, color, stroke * 0.82f);
                c.DrawCircle(center, m * 0.10f, color);
                c.DrawLine(new(w * 0.20f, h * 0.80f), new(w * 0.80f, h * 0.20f), color, stroke * 0.95f, true);
                break;

            case LauncherIconKind.QrCode:
                // Three finder squares and the code's last quarter
                float finder = m * 0.27f, dot = m * 0.11f;
                foreach (Vector2 at in new Vector2[] { new(0.15f, 0.15f), new(0.58f, 0.15f), new(0.15f, 0.58f) })
                {
                    c.DrawRect(new Rect2(at * m, new Vector2(finder, finder)), color, false, stroke * 0.85f, true);
                    c.DrawRect(new Rect2(at * m + new Vector2(finder - dot, finder - dot) / 2, new Vector2(dot, dot)), color, true, -1, true);
                }
                foreach (Vector2 at in new Vector2[] { new(0.56f, 0.56f), new(0.77f, 0.56f), new(0.665f, 0.665f), new(0.56f, 0.77f), new(0.77f, 0.77f) })
                    c.DrawRect(new Rect2(at * m, new Vector2(dot, dot)), color, true, -1, true);
                break;

            case LauncherIconKind.StepDone:
                c.DrawCircle(center, m * 0.46f, color, antialiased: true);
                c.DrawPolyline([new(w * 0.29f, h * 0.52f), new(w * 0.44f, h * 0.67f), new(w * 0.71f, h * 0.36f)], LauncherTheme.OnAccent, m * 0.09f, true);
                break;

            case LauncherIconKind.StepCurrent:
                c.DrawCircle(center, m * 0.42f, color, false, m * 0.08f, true);
                c.DrawCircle(center, m * 0.27f, color, antialiased: true);
                break;

            case LauncherIconKind.StepWaiting:
                c.DrawCircle(center, m * 0.42f, color, false, m * 0.08f, true);
                break;
        }
    }

    // The open box of the share and import icons, with the arrow's shaft.
    private static void DrawTray(Control c, float w, float h, Color color, float stroke)
    {
        c.DrawPolyline([new(w * 0.36f, h * 0.38f), new(w * 0.22f, h * 0.38f), new(w * 0.22f, h * 0.84f), new(w * 0.78f, h * 0.84f), new(w * 0.78f, h * 0.38f), new(w * 0.64f, h * 0.38f)], color, stroke, true);
        c.DrawLine(new(w * 0.5f, h * 0.15f), new(w * 0.5f, h * 0.57f), color, stroke, true);
    }

    private static void DrawEyeOutline(Control c, float w, float h, Color color, float stroke)
    {
        c.DrawPolyline([
            new(w * 0.14f, h * 0.50f),
            new(w * 0.30f, h * 0.30f),
            new(w * 0.50f, h * 0.24f),
            new(w * 0.70f, h * 0.30f),
            new(w * 0.86f, h * 0.50f),
            new(w * 0.70f, h * 0.70f),
            new(w * 0.50f, h * 0.76f),
            new(w * 0.30f, h * 0.70f),
            new(w * 0.14f, h * 0.50f),
        ], color, stroke, true);
    }

    private static void DrawCloudOutline(Control c, float w, float h, Color color, float stroke, float yShift)
    {
        float y = h * yShift;
        c.DrawArc(new(w * 0.32f, h * 0.54f + y), w * 0.16f, Mathf.Pi * 0.5f, Mathf.Pi * 1.45f, 20, color, stroke, true);
        c.DrawArc(new(w * 0.50f, h * 0.42f + y), w * 0.20f, Mathf.Pi * 1.05f, Mathf.Pi * 1.95f, 24, color, stroke, true);
        c.DrawArc(new(w * 0.70f, h * 0.54f + y), w * 0.15f, -Mathf.Pi * 0.45f, Mathf.Pi * 0.5f, 20, color, stroke, true);
        c.DrawLine(new(w * 0.32f, h * 0.70f + y), new(w * 0.70f, h * 0.70f + y), color, stroke, true);
    }
}
