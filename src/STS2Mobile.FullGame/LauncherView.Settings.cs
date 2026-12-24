using System;
using System.Collections.Generic;
using Godot;
using STS2Mobile.Launcher;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>
/// The Settings screen: the launcher's appearance and the graphics and orientation choices it shares with the game.
/// </summary>
public sealed partial class LauncherView
{
    private VBoxContainer _settingsSection = null!;

    public event Action? SettingsRequested;
    public event Action<LauncherAppearanceMode>? AppearanceSelected;
    public event Action? QuickLaunchToggled;
    public event Action<bool>? StartInPortraitSelected;
    public event Action<ScreenFit>? ScreenFitSelected;
    public event Action? HapticsToggled;
    public event Action<int>? BatteryPresetSelected;
    public event Action<int>? RenderResolutionSelected;
    public event Action? LowerIdleFrameRateToggled;
    public event Action? CoolDownWhenHotToggled;

    private Control[] CreateSettingsControls(VBoxContainer page)
    {
        _settingsSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _settingsSection.AddThemeConstantOverride("separation", LauncherTheme.SectionGap);
        page.AddChild(_settingsSection);
        return [_settingsSection];
    }

    public void ShowSettings(LauncherAppearanceMode appearance, PhoneGraphicsSettings graphics, double appliedFactor, int? preserveScroll = null, bool quickLaunch = false)
    {
        _dynamicButtons.Clear();
        ClearChildren(_settingsSection);

        string device = LauncherTheme.DeviceNoun();

        var launcherGroup = LauncherControls.Section(SettingsScreen.LauncherSection, out var launcherRows, SettingsScreen.QuickLaunchFooter);
        launcherRows.AddChild(MakePickerRow(
            SettingsScreen.AppearanceSection,
            SettingsScreen.AppearanceOptions,
            (int)appearance,
            index => AppearanceSelected?.Invoke(SettingsScreen.AppearanceForIndex(index))));
        launcherRows.AddChild(LauncherControls.InsetDivider());
        launcherRows.AddChild(MakeSettingToggle(SettingsScreen.QuickLaunchButton, quickLaunch, () => QuickLaunchToggled?.Invoke()));
        _settingsSection.AddChild(launcherGroup);

        // An iPad has no notch or Dynamic Island for the screen fit to clear.
        var displayGroup = LauncherControls.Section(SettingsScreen.DisplaySection, out var displayRows,
            (device == "iPad" ? "" : SettingsScreen.ScreenFitHelp(graphics) + "\n") + SettingsScreen.DisplayFooter);
        displayRows.AddChild(MakePickerRow(
            "Launch orientation",
            SettingsScreen.OrientationOptions,
            graphics.StartInPortrait ? 1 : 0,
            index => StartInPortraitSelected?.Invoke(index == 1)));
        displayRows.AddChild(LauncherControls.InsetDivider());
        displayRows.AddChild(MakePickerRow(
            "Landscape screen fit",
            SettingsScreen.ScreenFitOptions,
            graphics.ScreenFit == ScreenFit.FullScreen ? 1 : 0,
            index => ScreenFitSelected?.Invoke(SettingsScreen.ScreenFitForIndex(index))));
        if (DeviceHaptics.Supported)
        {
            displayRows.AddChild(LauncherControls.InsetDivider());
            displayRows.AddChild(MakeSettingToggle(SettingsScreen.HapticsButton, graphics.HapticsEnabled, () => HapticsToggled?.Invoke()));
        }
        _settingsSection.AddChild(displayGroup);

        var perfGroup = LauncherControls.Section(SettingsScreen.PerformanceSection, out var perfRows, SettingsScreen.PerformanceFooterFor(device));
        perfRows.AddChild(MakePickerRow(
            "Battery saver",
            SettingsScreen.BatteryPresetOptions(graphics),
            SettingsScreen.BatteryPresetIndex(graphics),
            index => BatteryPresetSelected?.Invoke(index)));
        perfRows.AddChild(LauncherControls.InsetDivider());
        perfRows.AddChild(MakePickerRow(
            "Render resolution",
            SettingsScreen.ResolutionOptions,
            (int)graphics.Resolution,
            index => RenderResolutionSelected?.Invoke(index),
            note: SettingsScreen.IsResolutionPending(graphics, appliedFactor) ? SettingsScreen.ResolutionPendingNote : null));
        perfRows.AddChild(LauncherControls.InsetDivider());
        perfRows.AddChild(MakeSettingToggle(SettingsScreen.LowerIdleButton, graphics.LowerIdleFrameRate, () => LowerIdleFrameRateToggled?.Invoke()));
        perfRows.AddChild(LauncherControls.InsetDivider());
        perfRows.AddChild(MakeSettingToggle(SettingsScreen.CoolDownButton, graphics.CoolDownWhenHot, () => CoolDownWhenHotToggled?.Invoke()));
        _settingsSection.AddChild(perfGroup);

        Show(null, "", form: false, navTitle: SettingsScreen.Heading, visible: [_settingsSection, _back],
            logOverride: SettingsScreen.Summary(appearance, graphics), preserveScroll: preserveScroll);
        _lastDynamicRebuild = () => ShowSettings(appearance, graphics, appliedFactor, quickLaunch: quickLaunch);
    }

    private Control MakeSettingToggle(string label, bool isOn, Action toggled)
    {
        Control row = LauncherControls.MakeToggleRow(label, label, null, isOn, icon: null, toggled, out var button);
        _dynamicButtons.Add(button);
        return row;
    }

    /// <summary>A title and its segmented picker: side by side where the page is wide, and the picker under the title where it is not.</summary>
    /// <param name="note">What the choice still waits for, beside the title.</param>
    private MarginContainer MakePickerRow(string title, IReadOnlyList<string> options, int selectedIndex, Action<int> onSelect, string? note = null)
    {
        const float titleWidth = 560, pickerWidth = 840;
        var pad = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        pad.AddThemeConstantOverride("margin_left", LauncherTheme.CardPadding);
        pad.AddThemeConstantOverride("margin_right", LauncherTheme.CardPadding);
        pad.AddThemeConstantOverride("margin_top", 12);
        pad.AddThemeConstantOverride("margin_bottom", 12);

        var flow = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        flow.AddThemeConstantOverride("h_separation", 24);
        flow.AddThemeConstantOverride("v_separation", 0);

        var header = new HBoxContainer
        {
            CustomMinimumSize = new Vector2(titleWidth, 84),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        header.AddThemeConstantOverride("separation", 20);
        var titleLabel = LauncherTheme.Text(title, LauncherTheme.Body, LauncherTheme.RowTitleSize, LauncherTheme.Ink);
        titleLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        header.AddChild(titleLabel);
        if (!string.IsNullOrEmpty(note))
        {
            var noteLabel = LauncherTheme.Text(note, LauncherTheme.Body, LauncherTheme.CaptionSize, LauncherTheme.Accent);
            noteLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            header.AddChild(noteLabel);
        }
        flow.AddChild(header);

        var picker = LauncherControls.MakeSegmented(options, selectedIndex, onSelect, out Button[] buttons);
        picker.CustomMinimumSize = new Vector2(pickerWidth, 0);
        _dynamicButtons.AddRange(buttons);
        flow.AddChild(picker);

        pad.AddChild(flow);
        return pad;
    }
}
