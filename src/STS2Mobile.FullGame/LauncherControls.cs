using System;
using System.Collections.Generic;
using Godot;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>
/// The launcher's widgets: the back button, grouped sections, tappable rows with icons and chevrons, toggle switches,
/// segmented pickers, pills, input fields, the spinner, section footers and callout cards.
/// </summary>
public static class LauncherControls
{
    // Row icons share one slot, so every title in a card starts at the same place.
    private const int IconSlot = 72;
    private const int IconGap = 28;
    private const float RowIconSize = 62;

    /// <summary>Divider inset for rows without an icon.</summary>
    public const int TextInset = LauncherTheme.CardPadding;
    /// <summary>Divider inset for rows with an icon: the divider starts under the title.</summary>
    public const int IconTextInset = LauncherTheme.CardPadding + IconSlot + IconGap;

    private static readonly string[] FontColorStates = ["font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color"];
    private static readonly string[] ButtonStates = ["normal", "hover", "pressed", "hover_pressed", "focus"];

    public static VBoxContainer Section(string? title, out VBoxContainer rows, string? footer = null)
    {
        var group = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        group.AddThemeConstantOverride("separation", 18);
        if (!string.IsNullOrEmpty(title))
        {
            var heading = LauncherTheme.Text(title, LauncherTheme.BodyStrong, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
            heading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            group.AddChild(Inset(heading));
        }

        rows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride("separation", 0);
        group.AddChild(Card(rows, padX: 0, padY: 0));

        if (!string.IsNullOrEmpty(footer))
            group.AddChild(FooterNote(footer));

        return group;
    }

    /// <summary>A grouped card around <paramref name="content"/>.</summary>
    public static PanelContainer Card(Control content, int padX = LauncherTheme.CardPadding, int padY = 36)
    {
        var card = new PanelContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        card.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox(padX, padY));
        card.AddChild(content);
        return card;
    }

    /// <summary>iOS inset section footer: explanatory text beneath a grouped card.</summary>
    public static MarginContainer FooterNote(string text)
    {
        var note = LauncherTheme.Text(text, LauncherTheme.Body, LauncherTheme.CaptionSize, LauncherTheme.InkSecondary);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        note.AddThemeConstantOverride("line_spacing", 6);
        return Inset(note);
    }

    private static MarginContainer Inset(Control content)
    {
        var inset = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        inset.AddThemeConstantOverride("margin_left", LauncherTheme.CardPadding);
        inset.AddThemeConstantOverride("margin_right", LauncherTheme.CardPadding);
        inset.AddChild(content);
        return inset;
    }

    public static Control InsetDivider(int insetLeft = TextInset, int insetRight = LauncherTheme.CardPadding)
    {
        var wrap = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        wrap.AddThemeConstantOverride("margin_left", insetLeft);
        wrap.AddThemeConstantOverride("margin_right", insetRight);
        wrap.AddChild(new ColorRect
        {
            Color = LauncherTheme.Hairline,
            CustomMinimumSize = new Vector2(0, 2),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        return wrap;
    }

    public static PanelContainer Pill(string text, Color fill, Color foreground)
    {
        var pill = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        pill.AddThemeStyleboxOverride("panel", LauncherTheme.Box(fill, Colors.Transparent, 0, LauncherTheme.PillRadius, 24, 8));
        pill.AddChild(LauncherTheme.Text(text, LauncherTheme.BodyStrong, LauncherTheme.CaptionSize, foreground));
        return pill;
    }

    /// <summary>
    /// Builds one tappable row inside a <see cref="Section"/> that auto-sizes to multi-line titles/subtitles
    /// without clipping. The inner <see cref="Button"/> carries <paramref name="buttonName"/> as its <c>Text</c>
    /// so automated simulator taps can find the button by that name.
    /// </summary>
    /// <param name="iconTint">The icon's color; secondary ink when null, or red on a destructive row.</param>
    /// <param name="titleColor">The title's color, for a row that is an action rather than a place to go.</param>
    /// <param name="valueIcon">An icon before the value, in the value's color.</param>
    public static Control MakeGroupedRow(
        string buttonName,
        string title,
        string? subtitle,
        string? value,
        Color? valueColor,
        LauncherIconKind? icon,
        Color? iconTint,
        bool disclosure,
        bool destructive,
        Action onPress,
        out Button button,
        Color? titleColor = null,
        LauncherIconKind? valueIcon = null)
    {
        Color ink = destructive ? LauncherTheme.DestructiveText : titleColor ?? LauncherTheme.Ink;
        Color tint = iconTint ?? (destructive ? LauncherTheme.DestructiveText : LauncherTheme.InkSecondary);
        Control row = MakeRow(buttonName, title, ink, subtitle, icon, tint, () =>
        {
            DeviceHaptics.LightTap();
            onPress();
        }, out HBoxContainer content, out button);

        if (!string.IsNullOrEmpty(value))
        {
            Color color = valueColor ?? LauncherTheme.InkSecondary;
            var trailing = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
            trailing.AddThemeConstantOverride("separation", 10);
            if (valueIcon is { } mark) trailing.AddChild(LauncherIcons.Make(mark, 44, color));
            var label = LauncherTheme.Text(value, LauncherTheme.Body, LauncherTheme.BodySize, color);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            trailing.AddChild(label);
            content.AddChild(trailing);
        }
        if (disclosure)
            content.AddChild(LauncherIcons.Make(LauncherIconKind.DisclosureChevron, 38, LauncherTheme.InkTertiary, stroke: 4.0f));
        return row;
    }

    /// <summary>A row that only states a fact: its name on the left and the value on the right.</summary>
    public static Control MakeValueRow(string label, string value)
    {
        var pad = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        pad.AddThemeConstantOverride("margin_left", LauncherTheme.CardPadding);
        pad.AddThemeConstantOverride("margin_right", LauncherTheme.CardPadding);
        pad.AddThemeConstantOverride("margin_top", 32);
        pad.AddThemeConstantOverride("margin_bottom", 32);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", IconGap);
        row.AddChild(LauncherTheme.Text(label, LauncherTheme.Body, LauncherTheme.RowTitleSize, LauncherTheme.Ink));
        var text = LauncherTheme.Text(value, LauncherTheme.Body, LauncherTheme.BodySize, LauncherTheme.InkSecondary);
        text.HorizontalAlignment = HorizontalAlignment.Right;
        text.VerticalAlignment = VerticalAlignment.Center;
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        text.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(text);
        pad.AddChild(row);
        return pad;
    }

    /// <summary>Builds an iOS Settings-style toggle switch row that auto-sizes to wrapped text.</summary>
    public static Control MakeToggleRow(
        string buttonName,
        string title,
        string? subtitle,
        bool isOn,
        LauncherIconKind? icon,
        Action onToggle,
        out Button button)
    {
        Control row = MakeRow(buttonName, title, LauncherTheme.Ink, subtitle, icon, LauncherTheme.InkSecondary, () =>
        {
            DeviceHaptics.Selection();
            onToggle();
        }, out HBoxContainer content, out button);
        content.AddChild(MakeSwitchVisual(isOn));
        return row;
    }

    private static PanelContainer MakeRow(string buttonName, string title, Color titleColor, string? subtitle, LauncherIconKind? icon, Color iconTint,
        Action pressed, out HBoxContainer content, out Button button)
    {
        var row = new PanelContainer
        {
            CustomMinimumSize = new Vector2(0, LauncherTheme.RowHeight),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        row.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());

        button = MakeHitArea(buttonName, pressed);
        row.AddChild(button);

        var margin = new MarginContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        margin.AddThemeConstantOverride("margin_left", LauncherTheme.CardPadding);
        margin.AddThemeConstantOverride("margin_right", LauncherTheme.CardPadding);
        margin.AddThemeConstantOverride("margin_top", 26);
        margin.AddThemeConstantOverride("margin_bottom", 26);

        content = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", IconGap);

        if (icon is { } kind)
        {
            var slot = new CenterContainer { CustomMinimumSize = new Vector2(IconSlot, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
            slot.AddChild(LauncherIcons.Make(kind, RowIconSize, iconTint));
            content.AddChild(slot);
        }

        var labels = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        labels.AddThemeConstantOverride("separation", 6);
        var titleLabel = LauncherTheme.Text(title, LauncherTheme.Body, LauncherTheme.RowTitleSize, titleColor);
        titleLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        labels.AddChild(titleLabel);
        if (!string.IsNullOrEmpty(subtitle))
        {
            var sub = LauncherTheme.Text(subtitle, LauncherTheme.Body, LauncherTheme.CaptionSize, LauncherTheme.InkSecondary);
            sub.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            sub.AddThemeConstantOverride("line_spacing", 4);
            labels.AddChild(sub);
        }
        content.AddChild(labels);

        margin.AddChild(content);
        row.AddChild(margin);
        return row;
    }

    /// <summary>A button with no look of its own except the pressed fill, under the labels and icons that show what it does.</summary>
    private static Button MakeHitArea(string text, Action pressed)
    {
        var button = new Button
        {
            Text = text,
            ThemeTypeVariation = LauncherTheme.RowButton,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Pass,
            FocusMode = Control.FocusModeEnum.None,
        };
        button.Pressed += pressed;
        return button;
    }

    /// <summary>The iOS switch: a capsule thumb in a capsule track.</summary>
    public static Control MakeSwitchVisual(bool isOn)
    {
        const float w = 160, h = 72, gap = 5, thumbW = 98;
        var visual = new Control
        {
            CustomMinimumSize = new Vector2(w, h),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        visual.Draw += () =>
        {
            Color track = isOn ? LauncherTheme.Success : LauncherTheme.SwitchOffTrack;
            visual.DrawStyleBox(LauncherTheme.Box(track, Colors.Transparent, 0, (int)(h / 2), 0, 0), new Rect2(0, 0, w, h));
            visual.DrawStyleBox(LauncherTheme.Box(LauncherTheme.OnAccent, Colors.Transparent, 0, (int)(h / 2 - gap), 0, 0),
                new Rect2(isOn ? w - gap - thumbW : gap, gap, thumbW, h - gap * 2));
        };
        return visual;
    }

    /// <summary>Two-segment picker in the iOS style.</summary>
    public static PanelContainer MakeSegmented(string leftLabel, string rightLabel, bool rightSelected, Action<bool> onSelect, out Button leftButton, out Button rightButton)
    {
        var track = MakeSegmented([leftLabel, rightLabel], rightSelected ? 1 : 0, index => onSelect(index == 1), out Button[] buttons);
        leftButton = buttons[0];
        rightButton = buttons[1];
        return track;
    }

    /// <summary>
    /// Segmented picker in the iOS style; four or more labels use the smaller font. The track is drawn slimmer than its 44 pt touch area.
    /// </summary>
    /// <param name="selectedIndex">The chosen segment, or -1 for none.</param>
    public static PanelContainer MakeSegmented(IReadOnlyList<string> labels, int selectedIndex, Action<int> onSelect, out Button[] buttons)
    {
        var track = new PanelContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        var trackBox = LauncherTheme.Box(LauncherTheme.SurfaceElevated, Colors.Transparent, 0, 50, 6, 0);
        trackBox.ExpandMarginTop = trackBox.ExpandMarginBottom = -SegmentSlack;
        track.AddThemeStyleboxOverride("panel", trackBox);
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 4);

        int fontSize = labels.Count >= 4 ? LauncherTheme.CaptionSize : LauncherTheme.SmallSize;
        buttons = new Button[labels.Count];
        for (int i = 0; i < labels.Count; i++)
        {
            int index = i;
            buttons[i] = MakeSegmentButton(labels[i], i == selectedIndex, fontSize, () =>
            {
                DeviceHaptics.Selection();
                onSelect(index);
            });
            row.AddChild(buttons[i]);
        }
        track.AddChild(row);
        return track;
    }

    private const int SegmentSlack = 14;

    private static Button MakeSegmentButton(string text, bool active, int fontSize, Action pressed)
    {
        var button = new Button
        {
            Text = text,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, LauncherTheme.MinTouchTarget),
            MouseFilter = Control.MouseFilterEnum.Pass,
            FocusMode = Control.FocusModeEnum.None,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            ClipText = true,
        };
        StyleBox style = new StyleBoxEmpty();
        if (active)
        {
            var thumb = LauncherTheme.Box(LauncherTheme.SegmentActiveFill, Colors.Transparent, 0, 44, 12, 10);
            thumb.ExpandMarginTop = thumb.ExpandMarginBottom = -(SegmentSlack + 6);
            style = thumb;
        }
        foreach (string state in ButtonStates)
            button.AddThemeStyleboxOverride(state, style);
        SetFontColor(button, active ? LauncherTheme.Ink : LauncherTheme.InkSecondary);
        button.AddThemeFontOverride("font", LauncherTheme.Spaced(active ? LauncherTheme.BodyStrong : LauncherTheme.Body, fontSize));
        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.Pressed += pressed;
        return button;
    }

    private static void SetFontColor(Button button, Color color)
    {
        foreach (string state in FontColorStates)
            button.AddThemeColorOverride(state, color);
    }

    public static Control MakeBackButton(Action pressed, out Button button, out Label label, out Control chevron)
    {
        button = MakeHitArea("Back", () =>
        {
            DeviceHaptics.LightTap();
            pressed();
        });
        button.CustomMinimumSize = new Vector2(220, LauncherTheme.MinTouchTarget);
        button.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
        button.AddThemeStyleboxOverride("hover_pressed", new StyleBoxEmpty());
        var box = new HBoxContainer
        {
            AnchorRight = 1,
            AnchorBottom = 1,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        box.AddThemeConstantOverride("separation", 6);
        chevron = LauncherIcons.Make(LauncherIconKind.BackChevron, 58, () => LauncherTheme.Accent, stroke: 4.8f);
        box.AddChild(chevron);
        label = LauncherTheme.Text("Back", LauncherTheme.Body, LauncherTheme.NavTitleSize, LauncherTheme.Accent);
        label.VerticalAlignment = VerticalAlignment.Center;
        box.AddChild(label);
        button.AddChild(box);
        return button;
    }

    /// <summary>
    /// An icon and the button's own text over a dock button, centered together, which the engine's button cannot do. The button keeps its
    /// <c>Text</c> for automated taps and VoiceOver, and goes back to drawing it when it has no icon.
    /// </summary>
    public sealed class LeadingIcon
    {
        private readonly Button _button;
        private readonly Func<Color> _color;
        private readonly HBoxContainer _row;
        private readonly Label _label;
        private Control? _glyph;

        public LeadingIcon(Button button, LauncherIconKind? icon, Func<Color> color)
        {
            _button = button;
            _color = color;
            _row = new HBoxContainer
            {
                AnchorRight = 1,
                AnchorBottom = 1,
                Alignment = BoxContainer.AlignmentMode.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            _row.AddThemeConstantOverride("separation", 18);
            _label = LauncherTheme.Text("", LauncherTheme.BodyStrong, LauncherTheme.ButtonSize, color());
            _label.VerticalAlignment = VerticalAlignment.Center;
            _row.AddChild(_label);
            button.AddChild(_row);
            Show(button.Text, icon);
        }

        /// <summary>Changes the button's text and icon; null for text alone.</summary>
        public void Show(string text, LauncherIconKind? icon)
        {
            _button.Text = text;
            _label.Text = text;
            if (_glyph != null)
            {
                _row.RemoveChild(_glyph);
                _glyph.QueueFree();
                _glyph = null;
            }
            _row.Visible = icon != null;
            if (icon is not { } kind)
            {
                foreach (string state in FontColorStates) _button.RemoveThemeColorOverride(state);
                return;
            }
            SetFontColor(_button, Colors.Transparent);
            _glyph = LauncherIcons.Make(kind, 54, _color);
            _row.AddChild(_glyph);
            _row.MoveChild(_glyph, 0);
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            _glyph?.QueueRedraw();
            _label.AddThemeColorOverride("font_color", _color());
        }
    }

    /// <summary>A callout card with a tinted icon, a bold title and wrapped body text.</summary>
    public static PanelContainer MakeCalloutCard(string title, string body, LauncherIconKind icon, Color tint)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 24);

        Control mark = LauncherIcons.Make(icon, 58, tint, stroke: 4.2f);
        mark.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        row.AddChild(mark);

        var lines = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride("separation", 6);
        var titleLabel = LauncherTheme.Text(title, LauncherTheme.BodyStrong, LauncherTheme.RowTitleSize, LauncherTheme.Ink);
        titleLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        lines.AddChild(titleLabel);
        var bodyLabel = LauncherTheme.Text(body, LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        bodyLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        bodyLabel.AddThemeConstantOverride("line_spacing", 6);
        lines.AddChild(bodyLabel);
        row.AddChild(lines);
        return Card(row, padY: 32);
    }

    /// <summary>
    /// Builds a >= 44 pt action pill button whose visible display label (and optional icon) can differ from
    /// <paramref name="autoTapLabel"/> so automated simulator taps stay stable while players see display names.
    /// </summary>
    /// <param name="slim">Draws the pill at a status badge's height inside the full touch area.</param>
    public static Control MakeActionPillButton(
        string autoTapLabel,
        string displayLabel,
        Color fill,
        Color foreground,
        LauncherIconKind? icon,
        bool expandFill,
        Action pressed,
        out Button button,
        bool slim = false)
    {
        var container = new PanelContainer
        {
            CustomMinimumSize = new Vector2(LauncherTheme.MinTouchTarget, LauncherTheme.MinTouchTarget),
            SizeFlagsHorizontal = expandFill ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        container.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());

        button = MakeHitArea(autoTapLabel, () =>
        {
            DeviceHaptics.LightTap();
            pressed();
        });
        StyleBoxFlat Shape(Color color)
        {
            var box = LauncherTheme.Box(color, Colors.Transparent, 0, LauncherTheme.ButtonRadius, 0, 0);
            if (slim) box.ExpandMarginTop = box.ExpandMarginBottom = -26;
            return box;
        }
        var normal = Shape(fill);
        var active = Shape(fill.Lerp(foreground, 0.20f));
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("hover", normal);
        button.AddThemeStyleboxOverride("pressed", active);
        button.AddThemeStyleboxOverride("hover_pressed", active);
        container.AddChild(button);

        var pad = new MarginContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        pad.AddThemeConstantOverride("margin_left", 32);
        pad.AddThemeConstantOverride("margin_right", 32);
        pad.AddThemeConstantOverride("margin_top", 18);
        pad.AddThemeConstantOverride("margin_bottom", 18);

        var row = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddThemeConstantOverride("separation", 14);
        if (icon is { } kind)
            row.AddChild(LauncherIcons.Make(kind, 46, foreground, stroke: 4.0f));

        var label = LauncherTheme.Text(displayLabel, LauncherTheme.BodyStrong, slim ? LauncherTheme.CaptionSize : LauncherTheme.SmallSize, foreground);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        if (expandFill)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        row.AddChild(label);

        pad.AddChild(row);
        container.AddChild(pad);
        return container;
    }

    /// <summary>A >= 44 pt navigation bar button that is only an accent icon, its glyph in line with the page's right edge.</summary>
    public static Button MakeNavIconButton(string autoTapLabel, LauncherIconKind icon, Action pressed, out Control glyph)
    {
        Button button = MakeHitArea(autoTapLabel, () =>
        {
            DeviceHaptics.LightTap();
            pressed();
        });
        button.CustomMinimumSize = new Vector2(LauncherTheme.MinTouchTarget, LauncherTheme.MinTouchTarget);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        button.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
        button.AddThemeStyleboxOverride("hover_pressed", new StyleBoxEmpty());
        var row = new HBoxContainer { AnchorRight = 1, AnchorBottom = 1, Alignment = BoxContainer.AlignmentMode.End, MouseFilter = Control.MouseFilterEnum.Ignore };
        glyph = LauncherIcons.Make(icon, 64, () => LauncherTheme.Accent);
        row.AddChild(glyph);
        button.AddChild(row);
        return button;
    }

    /// <summary>A >= 44 pt button that is only an icon.</summary>
    public static Button MakeIconButton(string autoTapLabel, LauncherIconKind icon, float size, Color tint, Action pressed)
    {
        Button button = MakeHitArea(autoTapLabel, pressed);
        button.CustomMinimumSize = new Vector2(LauncherTheme.MinTouchTarget, LauncherTheme.MinTouchTarget);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        AddCentered(button, LauncherIcons.Make(icon, size, tint));
        return button;
    }

    /// <summary>A >= 44 pt button that is only a switch.</summary>
    public static Button MakeSwitchButton(string autoTapLabel, bool isOn, Action toggled)
    {
        Button button = MakeHitArea(autoTapLabel, () =>
        {
            DeviceHaptics.Selection();
            toggled();
        });
        Control visual = MakeSwitchVisual(isOn);
        button.CustomMinimumSize = new Vector2(visual.CustomMinimumSize.X, LauncherTheme.MinTouchTarget);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        AddCentered(button, visual);
        return button;
    }

    private static void AddCentered(Button button, Control content)
    {
        var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        center.AddChild(content);
        button.AddChild(center);
    }

    /// <summary>A "Details" button that shows and hides <paramref name="details"/> under it, in place.</summary>
    public static Control MakeDetails(Control details, bool open, Action<bool> toggled, out Button button)
    {
        const string name = "Details";
        var stack = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        stack.AddThemeConstantOverride("separation", 0);

        Control? chevron = null;
        var row = new HBoxContainer { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 10);
        var label = LauncherTheme.Text(name, LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.Accent);
        label.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(label);

        void ShowState(bool shown)
        {
            details.Visible = shown;
            if (chevron != null)
            {
                row.RemoveChild(chevron);
                chevron.QueueFree();
            }
            chevron = LauncherIcons.Make(shown ? LauncherIconKind.CollapseChevron : LauncherIconKind.ExpandChevron, 34, LauncherTheme.Accent, stroke: 4.0f);
            row.AddChild(chevron);
        }
        button = MakeHitArea(name, () =>
        {
            DeviceHaptics.Selection();
            ShowState(!details.Visible);
            toggled(details.Visible);
        });
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        button.CustomMinimumSize = new Vector2(240, LauncherTheme.MinTouchTarget);
        button.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
        button.AddThemeStyleboxOverride("hover_pressed", new StyleBoxEmpty());
        ShowState(open);
        button.AddChild(row);
        stack.AddChild(button);
        stack.AddChild(details);
        return stack;
    }

    /// <summary>
    /// A form field: one rounded box around a <see cref="LineEdit"/> and its >= 44 pt buttons. Paste shows while it is empty and Clear once
    /// it is not; a password also has Show/Hide.
    /// </summary>
    public sealed class LauncherField
    {
        private readonly bool _secret;
        private readonly bool _trimOnPaste;
        private readonly Func<Color> _fill;
        private readonly Control? _leadingIcon;
        private readonly Button _clearButton;
        private readonly Button? _secretButton;
        private readonly Button _pasteButton;

        public PanelContainer Root { get; }
        public LineEdit Input { get; }
        public event Action? Changed;

        /// <param name="fill">The box's color, against what the field sits on.</param>
        public LauncherField(string placeholder, LineEdit.VirtualKeyboardTypeEnum keyboard, bool secret, Func<Color> fill, bool trimOnPaste = true, LauncherIconKind? leadingIcon = null)
        {
            _secret = secret;
            _trimOnPaste = trimOnPaste;
            _fill = fill;

            Root = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Pass };
            var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 0);
            Root.AddChild(row);

            if (leadingIcon is { } kind)
            {
                var slot = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                slot.AddThemeConstantOverride("margin_right", 20);
                _leadingIcon = LauncherIcons.Make(kind, 50, () => LauncherTheme.InkTertiary, stroke: 4.0f);
                slot.AddChild(_leadingIcon);
                row.AddChild(slot);
            }

            Input = new LineEdit
            {
                PlaceholderText = placeholder,
                Secret = secret,
                VirtualKeyboardType = keyboard,
                CustomMinimumSize = new Vector2(0, LauncherTheme.MinTouchTarget),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Pass,
                ContextMenuEnabled = false,
            };
            Input.TextChanged += _ =>
            {
                SyncAccessories();
                Changed?.Invoke();
            };
            Input.FocusEntered += ApplyBox;
            Input.FocusExited += ApplyBox;
            row.AddChild(Input);

            _clearButton = MakeAccessory("", () =>
            {
                DeviceHaptics.LightTap();
                Input.Text = "";
                SyncAccessories();
                Input.GrabFocus();
                Changed?.Invoke();
            });
            row.AddChild(_clearButton);

            if (secret)
            {
                _secretButton = MakeAccessory("", ToggleSecret);
                row.AddChild(_secretButton);
            }

            _pasteButton = MakeAccessory("Paste", PasteFromClipboard);
            _pasteButton.AddThemeFontOverride("font", LauncherTheme.Spaced(LauncherTheme.Body, LauncherTheme.BodySize));
            _pasteButton.AddThemeFontSizeOverride("font_size", LauncherTheme.BodySize);
            row.AddChild(_pasteButton);

            ApplyTheme();
            SyncAccessories();
        }

        public void ApplyTheme()
        {
            ApplyBox();
            _leadingIcon?.QueueRedraw();
            SetIcon(_clearButton, LauncherIconKind.Error, LauncherTheme.InkTertiary);
            RefreshSecretIcon();
            SetFontColor(_pasteButton, LauncherTheme.Accent);
        }

        public void SetText(string text)
        {
            Input.Text = text;
            SyncAccessories();
            Changed?.Invoke();
        }

        public void ResetSecret()
        {
            if (!_secret) return;
            Input.Secret = true;
            RefreshSecretIcon();
        }

        public void SyncAccessories()
        {
            bool empty = Input.Text.Length == 0;
            _clearButton.Visible = !empty;
            _pasteButton.Visible = empty;
        }

        private void ApplyBox()
        {
            bool focused = Input.HasFocus();
            var box = LauncherTheme.Box(_fill(), focused ? LauncherTheme.Accent : _fill(), 3, LauncherTheme.FieldRadius, 0, 6);
            box.ContentMarginLeft = 36;
            box.ContentMarginRight = 12;
            Root.AddThemeStyleboxOverride("panel", box);
        }

        private void ToggleSecret()
        {
            Input.Secret = !Input.Secret;
            RefreshSecretIcon();
            DeviceHaptics.Selection();
        }

        private void RefreshSecretIcon()
        {
            if (_secretButton == null) return;
            SetIcon(_secretButton, Input.Secret ? LauncherIconKind.Eye : LauncherIconKind.EyeOff, Input.Secret ? LauncherTheme.InkSecondary : LauncherTheme.Accent);
        }

        private void PasteFromClipboard()
        {
            string raw = (DisplayServer.ClipboardGet() ?? "").Replace("\r", "").Replace("\n", "");
            string text = _trimOnPaste ? raw.Trim() : raw;
            if (text.Length == 0)
            {
                DeviceHaptics.Warning();
                return;
            }
            Input.Text = text;
            Input.CaretColumn = text.Length;
            SyncAccessories();
            DeviceHaptics.LightTap();
            Changed?.Invoke();
        }

        private static Button MakeAccessory(string text, Action pressed)
        {
            var button = new Button
            {
                Text = text,
                CustomMinimumSize = new Vector2(text.Length > 0 ? 150 : 112, LauncherTheme.MinTouchTarget),
                MouseFilter = Control.MouseFilterEnum.Pass,
                FocusMode = Control.FocusModeEnum.None,
            };
            foreach (string state in ButtonStates)
                button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
            button.Pressed += pressed;
            return button;
        }

        private static void SetIcon(Button button, LauncherIconKind kind, Color tint)
        {
            foreach (Node child in button.GetChildren())
            {
                button.RemoveChild(child);
                child.QueueFree();
            }
            AddCentered(button, LauncherIcons.Make(kind, 50, tint, stroke: 4.0f));
        }
    }

    /// <summary>The iOS activity indicator, eight fading spokes drawn on a plain Control with a timer (no Godot script class needed).</summary>
    public static Control MakeSpinner(float size = 72)
    {
        const int spokes = 8;
        int phase = 0;
        var spinner = new Control
        {
            CustomMinimumSize = new Vector2(size, size),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        var timer = new Godot.Timer { WaitTime = 0.1, Autostart = true, OneShot = false };
        timer.Timeout += () =>
        {
            if (!spinner.IsVisibleInTree()) return;
            phase = (phase + 1) % spokes;
            spinner.QueueRedraw();
        };
        spinner.AddChild(timer);
        spinner.Draw += () =>
        {
            float outer = MathF.Min(spinner.Size.X, spinner.Size.Y) * 0.46f, length = outer * 0.52f, width = outer * 0.22f;
            for (int i = 0; i < spokes; i++)
            {
                float alpha = MathF.Max(0.2f, 1f - (phase - i + spokes) % spokes * 0.13f);
                spinner.DrawSetTransform(spinner.Size / 2f, i * Mathf.Tau / spokes);
                spinner.DrawStyleBox(LauncherTheme.Box(new Color(LauncherTheme.InkSecondary, alpha), Colors.Transparent, 0, (int)MathF.Ceiling(width / 2), 0, 0),
                    new Rect2(outer - length, -width / 2, length, width));
            }
            spinner.DrawSetTransform(Vector2.Zero);
        };
        return spinner;
    }
}
