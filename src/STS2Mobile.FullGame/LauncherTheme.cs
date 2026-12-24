using System;
using System.Collections.Generic;
using Godot;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>
/// The launcher's Light and Dark palettes, following the iOS appearance or the player's choice, and its type. Text is set in the
/// device's own San Francisco, read from iOS when the app opens; the bundled Atkinson Hyperlegible (SIL Open Font License, in
/// <c>fonts/</c>) stands in where that cannot be read or drawn. No game art, font or icon is used.
/// </summary>
public static class LauncherTheme
{
    // The portrait canvas is 1080 units wide, scaled to the device (~2.88 canvas units per iOS point on iPhone 11 Pro).
    public static readonly Vector2I PortraitCanvas = new(1080, 1920);

    public sealed record Palette(
        Color Canvas,
        Color Surface,
        Color SurfaceElevated,
        Color SubSurface,
        Color Separator,
        Color Hairline,
        Color CardBorder,
        Color Ink,
        Color InkSecondary,
        Color InkTertiary,
        Color OnAccent,
        Color Accent,
        Color AccentPressed,
        Color AccentFill,
        Color Success,
        Color SuccessText,
        Color SuccessFill,
        Color Destructive,
        Color DestructiveText,
        Color DestructivePressed,
        Color DestructiveFill,
        Color SwitchOffTrack,
        Color SegmentActiveFill,
        Color CautionFill,
        Color CautionBorder,
        Color CautionText,
        Color Glass,
        Color GlassRim);

    public static readonly Palette LightPalette = new(
        Canvas: new("f2f2f7"),
        Surface: new("ffffff"),
        SurfaceElevated: new("e5e5ea"),
        SubSurface: new("f2f2f7"),
        Separator: new("c6c6c8"),
        Hairline: new("e5e5ea"),
        CardBorder: new("ffffff"),
        Ink: new("000000"),
        InkSecondary: new("6c6c70"),
        InkTertiary: new("8e8e93"),
        OnAccent: new("ffffff"),
        Accent: new("007aff"),
        AccentPressed: new("0062cc"),
        AccentFill: new("e5f1ff"),
        Success: new("34c759"),
        SuccessText: new("1f7a36"),
        SuccessFill: new("e6f7ea"),
        Destructive: new("ff3b30"),
        DestructiveText: new("d70015"),
        DestructivePressed: new("d70015"),
        DestructiveFill: new("ffebe9"),
        SwitchOffTrack: new("d8d8dc"),
        SegmentActiveFill: new("ffffff"),
        CautionFill: new("ffebe9"),
        CautionBorder: new("ff3b30"),
        CautionText: new("d70015"),
        Glass: new("ffffff"),
        GlassRim: new(0, 0, 0, 0.10f));

    public static readonly Palette DarkPalette = new(
        Canvas: new("000000"),
        Surface: new("1c1c1e"),
        SurfaceElevated: new("2c2c2e"),
        SubSurface: new("2c2c2e"),
        Separator: new("38383a"),
        Hairline: new("38383a"),
        CardBorder: new("2a2a2d"),
        Ink: new("ffffff"),
        InkSecondary: new("aeaeb2"),
        InkTertiary: new("8e8e93"),
        OnAccent: new("ffffff"),
        Accent: new("0a84ff"),
        AccentPressed: new("006ee6"),
        AccentFill: new("13263e"),
        Success: new("30d158"),
        SuccessText: new("30d158"),
        SuccessFill: new("132a1a"),
        Destructive: new("ff453a"),
        DestructiveText: new("ff453a"),
        DestructivePressed: new("d9362c"),
        DestructiveFill: new("2c1618"),
        SwitchOffTrack: new("39393d"),
        SegmentActiveFill: new("636366"),
        CautionFill: new("2c1618"),
        CautionBorder: new("ff453a"),
        CautionText: new("ffffff"),
        Glass: new("2a2a2c"),
        GlassRim: new(1, 1, 1, 0.34f));

    private static readonly LauncherAppearanceState Appearance = new();

    public static bool IsDark => Appearance.IsDark;
    public static LauncherAppearanceMode ActiveMode => Appearance.ActiveMode;
    public static LauncherAppearanceMode SavedMode => Appearance.SavedMode;
    public static Palette Current => IsDark ? DarkPalette : LightPalette;

    /// <summary>Primary screen background: iOS grouped canvas.</summary>
    public static Color Canvas => Current.Canvas;
    /// <summary>Inset grouped card and row surface.</summary>
    public static Color Surface => Current.Surface;
    /// <summary>Pressed row state, pill and track background.</summary>
    public static Color SurfaceElevated => Current.SurfaceElevated;
    /// <summary>Nested stat cell and form input surface inside a card.</summary>
    public static Color SubSurface => Current.SubSurface;
    /// <summary>Hairline navigation/dock dividers, waiting steps and scroll grabbers.</summary>
    public static Color Separator => Current.Separator;
    /// <summary>Divider between rows inside a card.</summary>
    public static Color Hairline => Current.Hairline;
    /// <summary>The card's hairline edge: barely lighter than the card in Dark, and the card's own white in Light.</summary>
    public static Color CardBorder => Current.CardBorder;
    /// <summary>Primary label ink.</summary>
    public static Color Ink => Current.Ink;
    /// <summary>Secondary labels, descriptions, metadata and footers (WCAG AA >= 4.5:1).</summary>
    public static Color InkSecondary => Current.InkSecondary;
    /// <summary>Placeholders, waiting steps, disclosure chevrons and disabled text.</summary>
    public static Color InkTertiary => Current.InkTertiary;
    /// <summary>White foreground for solid accent/destructive buttons, glyphs and checkmarks.</summary>
    public static Color OnAccent => Current.OnAccent;
    /// <summary>iOS system blue: primary actions, navigation back, progress and focus.</summary>
    public static Color Accent => Current.Accent;
    /// <summary>Soft accent fill for action pills and status badges.</summary>
    public static Color AccentFill => Current.AccentFill;
    /// <summary>iOS system green: completed steps and active switches.</summary>
    public static Color Success => Current.Success;
    /// <summary>Accessible green text on light and dark card surfaces.</summary>
    public static Color SuccessText => Current.SuccessText;
    /// <summary>Soft success fill for notices and status pills.</summary>
    public static Color SuccessFill => Current.SuccessFill;
    /// <summary>iOS system red: solid destructive actions.</summary>
    public static Color Destructive => Current.Destructive;
    /// <summary>Accessible red text on light and dark surfaces.</summary>
    public static Color DestructiveText => Current.DestructiveText;
    /// <summary>Soft destructive fill for error notices, danger buttons and delete pills.</summary>
    public static Color DestructiveFill => Current.DestructiveFill;
    /// <summary>Unselected iOS toggle switch track.</summary>
    public static Color SwitchOffTrack => Current.SwitchOffTrack;
    /// <summary>Selected iOS segmented control pill.</summary>
    public static Color SegmentActiveFill => Current.SegmentActiveFill;
    /// <summary>
    /// Controls that float over the page, as Liquid Glass does on iOS 26 and later: the navigation bar's buttons and the dock's secondary
    /// ones. Cards and rows are content and never use it. Nothing shows through: no page scrolls under these controls.
    /// </summary>
    public static Color Glass => Current.Glass;

    public const int LargeTitleSize = 88;
    public const int NavTitleSize = 44;
    public const int CardTitleSize = 52;
    public const int RowTitleSize = 44;
    public const int BodySize = 40;
    public const int SmallSize = 38;
    public const int CaptionSize = 34;
    public const int ButtonSize = 44;
    public const int StepSize = 40;

    public const float MinTouchTarget = 128;
    public const float TouchHeight = 140;
    public const float RowHeight = 140;
    /// <summary>The widest a page gets, about 690 points: an iPad centres it, and an iPhone never reaches it.</summary>
    public const float MaxContentWidth = 1760;
    /// <summary>A page at least this wide sets the dock's buttons side by side.</summary>
    public const float WideContentWidth = 1500;
    public const int SidePadding = 48;
    /// <summary>Space between the cards and sections of a page.</summary>
    public const int SectionGap = 48;
    /// <summary>Left and right padding inside a card. Section titles and footers line up with it.</summary>
    public const int CardPadding = 40;
    public const int CardRadius = 56;
    public const int ButtonRadius = 70;
    public const int FieldRadius = 44;
    public const int PillRadius = 40;
    /// <summary>A navigation bar button, 44 points across on an iPhone.</summary>
    public const int NavButtonSize = 118;
    public const int ProgressBarHeight = 12;

    public const string PrimaryButton = "PrimaryButton";
    public const string TintedButton = "TintedButton";
    public const string CautionButton = "CautionButton";
    public const string DangerButton = "DangerButton";
    public const string DestructiveFillButton = "DestructiveFillButton";
    public const string QuietButton = "QuietButton";
    public const string AccentQuietButton = "AccentQuietButton";
    public const string RowButton = "RowButton";
    public const string GlassButton = "GlassButton";

    private static readonly Lazy<Fonts> Loaded = new(LoadFonts);
    private static readonly Dictionary<(Font Font, int Spacing), Font> SpacedFonts = [];

    public static Font Heading => Loaded.Value.Heading;
    public static Font Body => Loaded.Value.Body;
    public static Font BodyStrong => Loaded.Value.BodyStrong;
    public static Font Figures => Loaded.Value.Figures;

    /// <summary>
    /// The font with the letter spacing iOS gives San Francisco at this size, tighter in text and looser in large titles, which the engine
    /// leaves out. The monospaced and bundled fonts need none.
    /// </summary>
    public static Font Spaced(Font font, int size)
    {
        int spacing = size switch { < SmallSize => 0, < CardTitleSize => -1, < LargeTitleSize => -2, _ => 1 };
        if (spacing == 0 || !Loaded.Value.FromSystem || font == Figures || font is not FontVariation variation) return font;
        if (SpacedFonts.TryGetValue((font, spacing), out var known)) return known;
        var spaced = (FontVariation)variation.Duplicate();
        spaced.SpacingGlyph = spacing;
        return SpacedFonts[(font, spacing)] = spaced;
    }

    /// <summary>
    /// Reloads the persisted preference from disk and resolves the effective Light/Dark palette against
    /// <c>STS2_APPEARANCE</c> and live iOS System Appearance, syncing UIKit's window override when needed.
    /// Returns true if the active palette changed (or on the first call).
    /// </summary>
    public static bool SyncAppearance(string launcherFolder) =>
        Appearance.SyncFromDisk(launcherFolder, OS.GetEnvironment(LauncherAppearance.EnvOverride), DeviceAppearance.IsSystemDark, DeviceAppearance.SetOverride);

    /// <summary>
    /// Applies a newly saved preference in memory without re-reading disk, syncing UIKit's override when needed.
    /// Returns true if the active palette changed.
    /// </summary>
    public static bool ApplySavedAppearance(LauncherAppearanceMode saved) =>
        Appearance.ApplySaved(saved, OS.GetEnvironment(LauncherAppearance.EnvOverride), DeviceAppearance.IsSystemDark, DeviceAppearance.SetOverride);

    /// <summary>
    /// Polls live iOS System Appearance without touching disk; no-ops while effective mode is Light or Dark.
    /// Returns true only when the active palette flipped.
    /// </summary>
    public static bool PollSystemAppearance() =>
        Appearance.PollSystem(DeviceAppearance.IsSystemDark);

    /// <summary>Device noun for UI prose: "iPad" on iPad form factors, "iPhone" otherwise.</summary>
    public static string DeviceNoun()
    {
        string model = OS.GetEnvironment("SIMULATOR_MODEL_IDENTIFIER");
        if (model.Length == 0) model = OS.GetModelName();
        return model.Contains("iPad", StringComparison.OrdinalIgnoreCase) ? "iPad" : "iPhone";
    }

    /// <summary>The theme every launcher control inherits from its root.</summary>
    public static Theme Create()
    {
        var p = Current;
        var theme = new Theme { DefaultFont = Body, DefaultFontSize = BodySize };

        theme.SetColor("font_color", "Label", p.Ink);

        theme.SetTypeVariation(PrimaryButton, "Button");
        theme.SetTypeVariation(TintedButton, "Button");
        theme.SetTypeVariation(CautionButton, "Button");
        theme.SetTypeVariation(DangerButton, "Button");
        theme.SetTypeVariation(DestructiveFillButton, "Button");
        theme.SetTypeVariation(QuietButton, "Button");
        theme.SetTypeVariation(AccentQuietButton, "Button");
        theme.SetTypeVariation(RowButton, "Button");
        theme.SetTypeVariation(GlassButton, RowButton);

        StyleButton(theme, "Button", p.Glass, Colors.Transparent, p.Ink, ButtonSize, GlassPressed, borderWidth: 0);
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
            Lift((StyleBoxFlat)theme.GetStylebox(state, "Button"));
        StyleButton(theme, PrimaryButton, p.Accent, Colors.Transparent, p.OnAccent, ButtonSize, p.AccentPressed, borderWidth: 0);
        StyleButton(theme, TintedButton, p.AccentFill, Colors.Transparent, p.Accent, ButtonSize, p.AccentFill.Lerp(p.Accent, 0.18f), borderWidth: 0);
        StyleButton(theme, CautionButton, p.CautionFill, p.CautionBorder, p.CautionText, ButtonSize, p.CautionFill.Lerp(p.CautionBorder, 0.22f), borderWidth: 3);
        StyleButton(theme, DangerButton, p.DestructiveFill, Colors.Transparent, p.DestructiveText, ButtonSize, p.DestructiveFill.Lerp(p.Destructive, 0.18f), borderWidth: 0);
        StyleButton(theme, DestructiveFillButton, p.Destructive, Colors.Transparent, p.OnAccent, ButtonSize, p.DestructivePressed, borderWidth: 0);
        StyleQuiet(theme, QuietButton, p.InkSecondary, p.Ink);
        StyleQuiet(theme, AccentQuietButton, p.Accent, p.AccentPressed);
        StyleRow(theme);
        StyleGlassButton(theme);

        // LauncherField draws the box and its focus ring around the input and its buttons.
        var field = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "focus", "read_only" })
            theme.SetStylebox(state, "LineEdit", field);
        theme.SetColor("font_color", "LineEdit", p.Ink);
        theme.SetColor("font_placeholder_color", "LineEdit", p.InkTertiary);
        theme.SetColor("caret_color", "LineEdit", p.Accent);
        theme.SetColor("selection_color", "LineEdit", p.AccentFill);
        theme.SetFont("font", "LineEdit", Spaced(Body, BodySize));
        theme.SetFontSize("font_size", "LineEdit", BodySize);

        theme.SetStylebox("background", "ProgressBar", Box(p.SurfaceElevated, Colors.Transparent, 0, ProgressBarHeight / 2, 0, 0));
        theme.SetStylebox("fill", "ProgressBar", Box(p.Accent, Colors.Transparent, 0, ProgressBarHeight / 2, 0, 0));

        var sepLine = new StyleBoxFlat { BgColor = p.Hairline, ContentMarginTop = 1, ContentMarginBottom = 1 };
        theme.SetStylebox("separator", "HSeparator", sepLine);
        theme.SetConstant("separation", "HSeparator", 2);

        return theme;
    }

    public static Label Text(string text, Font font, int size, Color color)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontOverride("font", Spaced(font, size));
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    public static Godot.Button MakeButton(string text, string variation, Action pressed)
    {
        var button = new Godot.Button
        {
            Text = text,
            ThemeTypeVariation = variation,
            CustomMinimumSize = new Vector2(0, TouchHeight),
            MouseFilter = Control.MouseFilterEnum.Pass,
            FocusMode = Control.FocusModeEnum.None,
        };
        button.Pressed += pressed;
        button.Draw += () =>
        {
            if (button.ThemeTypeVariation == "Button" && !button.Disabled) DrawGlassRim(button, new Rect2(Vector2.Zero, button.Size));
        };
        return button;
    }

    /// <summary>
    /// The edge of a glass capsule or circle, drawn over its fill: light catches the top and the bottom and fades out at the sides.
    /// </summary>
    public static void DrawGlassRim(CanvasItem canvas, Rect2 shape)
    {
        const int steps = 24;
        const float width = 2.5f;
        shape = shape.Grow(-width / 2);
        float radius = MathF.Min(MathF.Min(shape.Size.X, shape.Size.Y) / 2, ButtonRadius);
        Color rim = Current.GlassRim;
        var points = new List<Vector2>();
        var colors = new List<Color>();
        for (int corner = 0; corner < 4; corner++)
        {
            // Clockwise on screen from the right side's lower corner.
            var centre = new Vector2(corner is 0 or 3 ? shape.End.X - radius : shape.Position.X + radius, corner is 0 or 1 ? shape.End.Y - radius : shape.Position.Y + radius);
            for (int step = 0; step <= steps; step++)
            {
                float angle = (corner + step / (float)steps) * Mathf.Pi / 2;
                var normal = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                Vector2 point = centre + normal * radius;
                // Corners meet where a side has no length, and a doubled point would leave a tick in the line.
                if (points.Count > 0 && (point.DistanceTo(points[^1]) < 0.5f || point.DistanceTo(points[0]) < 0.5f)) continue;
                points.Add(point);
                colors.Add(new Color(rim, rim.A * Mathf.Lerp(0.25f, 1f, normal.Y * normal.Y)));
            }
        }
        points.Add(points[0]);
        colors.Add(colors[0]);
        canvas.DrawPolylineColors(points.ToArray(), colors.ToArray(), width, antialiased: true);
    }

    /// <summary>iOS inset grouped card surface, with its hairline edge.</summary>
    public static StyleBoxFlat CardBox(int padX = CardPadding, int padY = 36) => Box(Surface, CardBorder, 2, CardRadius, padX, padY);

    public static StyleBoxFlat Box(Color fill, Color border, int borderWidth, int radius, int padX = 28, int padY = 16) => new()
    {
        BgColor = fill,
        BorderColor = border,
        BorderWidthLeft = borderWidth,
        BorderWidthTop = borderWidth,
        BorderWidthRight = borderWidth,
        BorderWidthBottom = borderWidth,
        CornerRadiusTopLeft = radius,
        CornerRadiusTopRight = radius,
        CornerRadiusBottomLeft = radius,
        CornerRadiusBottomRight = radius,
        ContentMarginLeft = padX,
        ContentMarginRight = padX,
        ContentMarginTop = padY,
        ContentMarginBottom = padY,
        // The engine's 8 segments a corner show on the larger radii.
        CornerDetail = Math.Clamp(radius / 3, 6, 20),
        AntiAliasing = true,
        AntiAliasingSize = 1f,
    };

    private static Fonts LoadFonts() => LoadSystemFonts() ?? LoadBundledFonts();

    /// <summary>
    /// San Francisco from the device, or null off iOS and where a file cannot be read or drawn. iOS keeps every weight of it in one
    /// variable file, so a path that repeats is read once and the weights are picked from its axis.
    /// </summary>
    private static Fonts? LoadSystemFonts()
    {
        try
        {
            var files = new Dictionary<string, FontFile>(StringComparer.Ordinal);
            FontFile? Load(int style)
            {
                if (NativeUi.SystemFontPath(style) is not { } path) return null;
                if (files.TryGetValue(path, out var known)) return known;
                var font = new FontFile
                {
                    Data = System.IO.File.ReadAllBytes(path),
                    Hinting = TextServer.Hinting.None,
                    SubpixelPositioning = TextServer.SubpixelPositioning.OneQuarter,
                };
                return files[path] = font;
            }
            if (Load(0) is not { } regular || Load(1) is not { } semibold || Load(2) is not { } bold) return null;
            // The optical size axis runs from text to display cuts; titles sit in between.
            Font heading = Weight(bold, 700, opticalSize: 30);
            Font body = Weight(regular, 400, opticalSize: 17);
            Font bodyStrong = Weight(semibold, 600, opticalSize: 17);
            foreach (Font font in new[] { heading, body, bodyStrong })
            {
                if (Draws(font)) continue;
                GD.PushWarning("The system font cannot be drawn, using the bundled one.");
                return null;
            }
            Font figures = Load(3) is { } mono && Weight(mono, 450) is { } monoFont && Draws(monoFont)
                ? monoFont
                : Weight(LoadBundledFont("res://fonts/AtkinsonHyperlegibleMono.ttf"), 450);
            return new Fonts(heading, body, bodyStrong, figures, FromSystem: true);
        }
        catch (Exception error)
        {
            GD.PushWarning("System font not read, using the bundled one: " + error.Message);
            return null;
        }
    }

    /// <summary>The font measures a title and has outlines for it: a format the engine cannot read can report widths and draw nothing.</summary>
    private static bool Draws(Font font)
    {
        const string sample = "Slay the Spire 2";
        if (font.GetStringSize(sample, HorizontalAlignment.Left, -1, RowTitleSize).X <= 20f) return false;
        TextServer server = TextServerManager.GetPrimaryInterface();
        var rids = font.GetRids();
        if (rids.Count == 0) return false;
        Rid rid = rids[0];
        var glyph = server.FontGetGlyphIndex(rid, RowTitleSize, sample[0], 0);
        return glyph != 0 && server.FontGetGlyphContours(rid, RowTitleSize, glyph).TryGetValue("points", out Variant points) && points.AsVector3Array().Length > 0;
    }

    private static Font LoadBundledFont(string name)
    {
        var font = ResourceLoader.Exists(name) ? ResourceLoader.Load<FontFile>(name) : null;
        if (font == null) GD.PushWarning("Launcher font missing, using the engine's: " + name);
        return font ?? ThemeDB.FallbackFont;
    }

    /// <summary>Falls back to the engine font if bundled fonts did not import.</summary>
    private static Fonts LoadBundledFonts()
    {
        Font body = LoadBundledFont("res://fonts/AtkinsonHyperlegibleNext.ttf");
        Font figures = LoadBundledFont("res://fonts/AtkinsonHyperlegibleMono.ttf");
        return new Fonts(Weight(body, 700), Weight(body, 400), Weight(body, 650), Weight(figures, 450), FromSystem: false);
    }

    private static Font Weight(Font font, int weight, int? opticalSize = null)
    {
        if (font is not FontFile) return font;
        TextServer server = TextServerManager.GetPrimaryInterface();
        var axes = new Godot.Collections.Dictionary { { server.NameToTag("wght"), weight } };
        if (opticalSize is { } size) axes.Add(server.NameToTag("opsz"), size);
        return new FontVariation { BaseFont = font, VariationOpentype = axes };
    }

    private static void StyleButton(Theme theme, string type, Color fill, Color border, Color text, int size, Color pressedFill, int borderWidth = 0)
    {
        int width = border == Colors.Transparent || border == fill ? 0 : borderWidth;
        var normal = Box(fill, border, width, ButtonRadius, 32, 18);
        var pressed = Box(pressedFill, width == 0 ? Colors.Transparent : border, width, ButtonRadius, 32, 18);
        var disabled = Box(SurfaceElevated, Colors.Transparent, 0, ButtonRadius, 32, 18);
        theme.SetStylebox("normal", type, normal);
        theme.SetStylebox("hover", type, normal);
        theme.SetStylebox("pressed", type, pressed);
        theme.SetStylebox("hover_pressed", type, pressed);
        theme.SetStylebox("disabled", type, disabled);
        theme.SetStylebox("focus", type, new StyleBoxEmpty());
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            theme.SetColor(state, type, text);
        theme.SetColor("font_disabled_color", type, InkTertiary);
        theme.SetFont("font", type, Spaced(BodyStrong, size));
        theme.SetFontSize("font_size", type, size);
    }

    private static Color GlassPressed => Glass.Lerp(Ink, 0.12f);

    /// <summary>The soft shadow that parts white glass from the light page. On the black page it does not show.</summary>
    private static void Lift(StyleBoxFlat box)
    {
        box.ShadowColor = new Color(0, 0, 0, 0.07f);
        box.ShadowSize = 14;
        box.ShadowOffset = new Vector2(0, 4);
    }

    /// <summary>A circle in the middle of a taller touch area. The button's text is not drawn, as on a row.</summary>
    private static void StyleGlassButton(Theme theme)
    {
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            var box = Box(state.EndsWith("pressed", StringComparison.Ordinal) ? GlassPressed : Glass, Colors.Transparent, 0, NavButtonSize / 2, 0, 0);
            box.ExpandMarginTop = box.ExpandMarginBottom = -(MinTouchTarget - NavButtonSize) / 2;
            Lift(box);
            theme.SetStylebox(state, GlassButton, box);
        }
    }

    private static void StyleQuiet(Theme theme, string type, Color color, Color pressed)
    {
        var none = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" })
            theme.SetStylebox(state, type, none);
        foreach (string state in new[] { "font_color", "font_hover_color", "font_focus_color" })
            theme.SetColor(state, type, color);
        theme.SetColor("font_pressed_color", type, pressed);
        theme.SetColor("font_hover_pressed_color", type, pressed);
        theme.SetColor("font_disabled_color", type, InkTertiary);
        theme.SetFont("font", type, Spaced(BodyStrong, ButtonSize));
        theme.SetFontSize("font_size", type, ButtonSize);
    }

    private static void StyleRow(Theme theme)
    {
        // The pressed fill sits inside the card, so it never crosses the card's rounded corners.
        const int inset = 10;
        var idle = new StyleBoxEmpty();
        var pressed = Box(SurfaceElevated, Colors.Transparent, 0, CardRadius - inset, 0, 0);
        pressed.ExpandMarginLeft = pressed.ExpandMarginTop = pressed.ExpandMarginRight = pressed.ExpandMarginBottom = -inset;
        foreach (string state in new[] { "normal", "hover", "focus", "disabled" })
            theme.SetStylebox(state, RowButton, idle);
        theme.SetStylebox("pressed", RowButton, pressed);
        theme.SetStylebox("hover_pressed", RowButton, pressed);
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            theme.SetColor(state, RowButton, Colors.Transparent);
        theme.SetFont("font", RowButton, BodyStrong);
        theme.SetFontSize("font_size", RowButton, 1);
    }

    private sealed record Fonts(Font Heading, Font Body, Font BodyStrong, Font Figures, bool FromSystem);
}
