using System;
using System.Collections.Generic;
using Godot;
using STS2Mobile.Launcher;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>
/// Tools screen (Unlock all, storage breakdown and shader cache reset, Save backups shortcut, and
/// Share game log) and About screen (app identity, privacy summary, links to the Steam Store and to the app's releases on
/// GitHub, each opened after the player confirms, and third-party license table).
/// </summary>
public sealed partial class LauncherView
{
    private VBoxContainer _toolsSection = null!;
    private VBoxContainer _aboutSection = null!;
    private Button _unlockAll = null!;
    private Button _cancelUnlockAll = null!;
    private bool _unlockAllDetailsOpen;

    public event Action? ToolsRequested;
    public event Action? UnlockAllRequested;
    public event Action? UnlockAllCancelRequested;
    public event Action? ClearShaderCacheRequested;
    public event Action? AboutRequested;
    public event Action? StorePageRequested;
    public event Action? ReleasesPageRequested;

    private Control[] CreateToolsControls(VBoxContainer page, Container actions)
    {
        _toolsSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _toolsSection.AddThemeConstantOverride("separation", LauncherTheme.SectionGap);
        page.AddChild(_toolsSection);

        _aboutSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _aboutSection.AddThemeConstantOverride("separation", LauncherTheme.SectionGap);
        page.AddChild(_aboutSection);

        _unlockAll = MakePrimaryAction(ToolsScreen.UnlockLabel, () => UnlockAllRequested?.Invoke());
        _cancelUnlockAll = MakeSecondaryAction(ToolsScreen.CancelQueuedLabel, () => UnlockAllCancelRequested?.Invoke());
        foreach (Button button in new[] { _unlockAll, _cancelUnlockAll })
        {
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            actions.AddChild(button);
            actions.MoveChild(button, _deleteGame.GetIndex());
        }
        return [_toolsSection, _aboutSection, _unlockAll, _cancelUnlockAll];
    }

    public void ShowTools(UnlockAllState state, int backupCount = 0, StorageBreakdown? storage = null, bool canShareLog = false)
    {
        _dynamicButtons.Clear();
        ClearChildren(_toolsSection);

        string statusText = ToolsScreen.Status(state, LauncherTheme.DeviceNoun());
        if (!_refreshingTheme) _unlockAllDetailsOpen = false;
        _toolsSection.AddChild(UnlockAllCard(state, statusText));

        var used = storage ?? new StorageBreakdown(0, 0, 0, 0);
        var storageGroup = LauncherControls.Section("Storage", out var storageRows,
            "Clearing the shader cache prepares effects again when you reopen the app. The game stays downloaded.");
        (string Label, long Bytes)[] breakdown =
        [
            ("Game files", used.GameBytes),
            ("Mods", used.ModsBytes),
            ("Save backups", used.SaveBackupsBytes),
            ("Shader cache", used.ShaderCacheBytes),
        ];
        foreach (var (label, bytes) in breakdown)
        {
            storageRows.AddChild(MetricRow(label, AppStorage.FormatBytes(bytes)));
            storageRows.AddChild(LauncherControls.InsetDivider());
        }
        storageRows.AddChild(LauncherControls.MakeGroupedRow(
            ToolsScreen.ClearShaderCacheLabel, ToolsScreen.ClearShaderCacheLabel, null, null, null,
            icon: null, iconTint: null, disclosure: false, destructive: false,
            () => ClearShaderCacheRequested?.Invoke(), out var clearCacheBtn, titleColor: LauncherTheme.Accent));
        _dynamicButtons.Add(clearCacheBtn);
        _toolsSection.AddChild(storageGroup);

        var files = LauncherControls.Section(null, out var fileRows, canShareLog ? ToolsScreen.ShareGameLogFooter : null);
        fileRows.AddChild(LauncherControls.MakeGroupedRow(
            BackupsButtonLabel, BackupsButtonLabel, null,
            backupCount == 0 ? "None" : $"{backupCount} saved", null,
            LauncherIconKind.Backup, null, disclosure: true, destructive: false,
            () => BackupsRequested?.Invoke(BackupsOrigin.Tools), out var backupsBtn));
        _dynamicButtons.Add(backupsBtn);
        if (canShareLog)
        {
            fileRows.AddChild(LauncherControls.InsetDivider(LauncherControls.IconTextInset));
            fileRows.AddChild(MakeShareLogRow());
        }
        _toolsSection.AddChild(files);

        var visible = new List<Control> { _toolsSection };
        if (state == UnlockAllState.Offered) visible.Add(_unlockAll);
        if (state == UnlockAllState.Queued) visible.Add(_cancelUnlockAll);
        visible.Add(_back);
        Show(null, "", form: false, navTitle: ToolsScreen.Heading, visible: visible.ToArray(), logOverride: statusText);
        _lastDynamicRebuild = () => ShowTools(state, backupCount, storage, canShareLog);
    }

    /// <summary>What Unlock all does in a line, with the whole of it under Details. Its button is in the dock.</summary>
    private PanelContainer UnlockAllCard(UnlockAllState state, string statusText)
    {
        var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 10);

        var header = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        header.AddThemeConstantOverride("separation", 20);
        header.AddChild(LauncherTheme.Text(ToolsScreen.UnlockLabel, LauncherTheme.BodyStrong, LauncherTheme.CardTitleSize, LauncherTheme.Ink));
        if (state == UnlockAllState.Queued) header.AddChild(LauncherControls.Pill("Queued", LauncherTheme.AccentFill, LauncherTheme.Accent));
        else if (state == UnlockAllState.Unavailable) header.AddChild(LauncherControls.Pill("Unavailable", LauncherTheme.SurfaceElevated, LauncherTheme.InkSecondary));
        box.AddChild(header);

        var summary = LauncherTheme.Text(ToolsScreen.Summary(state), LauncherTheme.Body, LauncherTheme.BodySize, LauncherTheme.InkSecondary);
        summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        box.AddChild(summary);

        var full = LauncherTheme.Text(statusText, LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        full.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        full.AddThemeConstantOverride("line_spacing", 8);
        var padded = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        padded.AddThemeConstantOverride("margin_bottom", 24);
        padded.AddChild(full);
        box.AddChild(LauncherControls.MakeDetails(padded, _unlockAllDetailsOpen, open => _unlockAllDetailsOpen = open, out var detailsBtn));
        _dynamicButtons.Add(detailsBtn);

        PanelContainer card = LauncherControls.Card(box);
        // The Details button brings its own room below its text.
        var edge = LauncherTheme.CardBox();
        edge.ContentMarginBottom = 6;
        card.AddThemeStyleboxOverride("panel", edge);
        return card;
    }

    private Control MakeShareLogRow()
    {
        Control row = LauncherControls.MakeGroupedRow(
            ToolsScreen.ShareGameLogLabel, ToolsScreen.ShareGameLogLabel, null, null, null,
            LauncherIconKind.Share, null, disclosure: false, destructive: false,
            () => GameLogShareRequested?.Invoke(), out var button);
        _dynamicButtons.Add(button);
        return row;
    }

    /// <summary>A name and its value in a card, with nothing to press.</summary>
    private static MarginContainer MetricRow(string label, string value, bool wrapLabel = false)
    {
        var pad = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        pad.AddThemeConstantOverride("margin_left", LauncherTheme.CardPadding);
        pad.AddThemeConstantOverride("margin_right", LauncherTheme.CardPadding);
        pad.AddThemeConstantOverride("margin_top", 26);
        pad.AddThemeConstantOverride("margin_bottom", 26);
        var line = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 24);
        var name = LauncherTheme.Text(label, LauncherTheme.Body, LauncherTheme.BodySize, LauncherTheme.Ink);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (wrapLabel) name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        line.AddChild(name);
        var figure = LauncherTheme.Text(value, LauncherTheme.Body, LauncherTheme.BodySize, LauncherTheme.InkSecondary);
        figure.HorizontalAlignment = HorizontalAlignment.Right;
        figure.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        line.AddChild(figure);
        pad.AddChild(line);
        return pad;
    }

    public void ShowAbout((string Version, string Build)? version)
    {
        _dynamicButtons.Clear();
        ClearChildren(_aboutSection);

        var idBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        idBox.AddThemeConstantOverride("separation", 16);
        var top = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride("separation", 20);
        top.AddChild(LauncherTheme.Text(AppName, LauncherTheme.BodyStrong, LauncherTheme.CardTitleSize, LauncherTheme.Ink));
        if (version is { } known)
            top.AddChild(LauncherControls.Pill(known.Build == known.Version ? $"v{known.Version}" : $"v{known.Version} ({known.Build})",
                LauncherTheme.SurfaceElevated, LauncherTheme.InkSecondary));
        idBox.AddChild(top);
        idBox.AddChild(AboutText(
            "An unofficial fan project, not made or endorsed by Mega Crit. This app holds none of the game: it downloads Slay the Spire 2 from Steam after you sign in with an account that owns it."));
        _aboutSection.AddChild(LauncherControls.Card(idBox));

        var links = LauncherControls.Section(null, out var linkRows, "Links open in your browser after you confirm.");
        linkRows.AddChild(LauncherControls.MakeGroupedRow(
            AboutScreen.StoreLabel, AboutScreen.StoreLabel, null, null, null,
            LauncherIconKind.ExternalLink, null, disclosure: false, destructive: false,
            () => StorePageRequested?.Invoke(), out var storeBtn));
        _dynamicButtons.Add(storeBtn);
        linkRows.AddChild(LauncherControls.InsetDivider(LauncherControls.IconTextInset));
        linkRows.AddChild(LauncherControls.MakeGroupedRow(
            AboutScreen.ReleasesLabel, AboutScreen.ReleasesLabel, null, null, null,
            LauncherIconKind.ExternalLink, null, disclosure: false, destructive: false,
            () => ReleasesPageRequested?.Invoke(), out var releasesBtn));
        _dynamicButtons.Add(releasesBtn);
        _aboutSection.AddChild(links);

        var privacy = LauncherControls.Section("Privacy & network", out var privacyRows);
        var privacyPad = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            privacyPad.AddThemeConstantOverride(side, LauncherTheme.CardPadding);
        privacyPad.AddChild(AboutText(AboutScreen.Privacy(LauncherTheme.DeviceNoun())));
        privacyRows.AddChild(privacyPad);
        _aboutSection.AddChild(privacy);

        var licenses = LauncherControls.Section(AboutScreen.NoticesHeading, out var licenseRows, AboutScreen.NoticesFooter);
        for (int i = 0; i < AboutScreen.Notices.Count; i++)
        {
            if (i > 0) licenseRows.AddChild(LauncherControls.InsetDivider());
            var (component, license) = AboutScreen.Notices[i];
            licenseRows.AddChild(MetricRow(component, license, wrapLabel: true));
        }
        _aboutSection.AddChild(licenses);

        Show(null, "", form: false, navTitle: AboutScreen.Heading, visible: [_aboutSection, _back], logOverride: AboutScreen.Status(version, LauncherTheme.DeviceNoun()));
        _lastDynamicRebuild = () => ShowAbout(version);
    }
    private static Label AboutText(string text)
    {
        var label = LauncherTheme.Text(text, LauncherTheme.Body, LauncherTheme.SmallSize, LauncherTheme.InkSecondary);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.AddThemeConstantOverride("line_spacing", 8);
        return label;
    }
}
