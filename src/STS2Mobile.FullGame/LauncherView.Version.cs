using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using STS2Mobile.Launcher;

namespace STS2Mobile.FullGame;

/// <summary>
/// Game version screen: the installed build, Steam's Stable and Beta branches as rows that switch between them, and Delete.
/// Update, or asking Steam again, is the button at the bottom when there is something to do.
/// </summary>
public sealed partial class LauncherView
{
    private VBoxContainer _versionFacts = null!;
    private Button _versionUpdate = null!;
    private Button _askSteamAgain = null!;

    public event Action<VersionAction>? VersionActionRequested;

    private Control[] CreateVersionControls(VBoxContainer page, Container actions)
    {
        _versionFacts = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _versionFacts.AddThemeConstantOverride("separation", LauncherTheme.SectionGap);
        page.AddChild(_versionFacts);

        _versionUpdate = VersionButton(VersionScreen.UpdateLabel, VersionAction.Update);
        _askSteamAgain = VersionButton(VersionScreen.CheckAgainLabel, VersionAction.CheckAgain);
        new LauncherControls.LeadingIcon(_versionUpdate, LauncherIconKind.OfflineReady, () => LauncherTheme.OnAccent);
        foreach (Button button in new[] { _versionUpdate, _askSteamAgain })
        {
            button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            actions.AddChild(button);
        }
        return [_versionFacts, _versionUpdate, _askSteamAgain];
    }

    private Button VersionButton(string label, VersionAction action) =>
        MakePrimaryAction(label, () => VersionActionRequested?.Invoke(action));

    public void ShowVersion(VersionScreen screen)
    {
        _dynamicButtons.Clear();
        FillVersionFacts(screen);
        var visible = new List<Control> { _versionFacts };
        if (Offers(screen, VersionAction.Update)) visible.Add(_versionUpdate);
        if (Offers(screen, VersionAction.CheckAgain)) visible.Add(_askSteamAgain);
        visible.Add(_back);
        if (!_refreshingTheme)
            GD.Print("Version screen: ", string.Join("; ", screen.Facts.Select(fact => fact.Label + " = " + fact.Value)), screen.UpdateAvailable ? "; update available" : "");
        Show(null, "", form: false, navTitle: screen.Heading, visible: visible.ToArray(), logOverride: screen.Status);
        _lastDynamicRebuild = () => ShowVersion(screen);
    }

    private static bool Offers(VersionScreen screen, VersionAction action) => screen.Buttons.Any(button => button.Action == action);

    private void FillVersionFacts(VersionScreen screen)
    {
        ClearChildren(_versionFacts);
        // The first line is how the game stands against Steam, and the rest is about the installed build.
        string[] lines = screen.Status.Split('\n', 2);
        string status = lines[0], device = LauncherTheme.DeviceNoun();
        bool offline = Offers(screen, VersionAction.CheckAgain);

        // A card at the top only for what needs the player; otherwise it is a line under the versions.
        if (screen.UpdateAvailable)
        {
            string text = status.StartsWith(UpdateAvailable + ": ", StringComparison.Ordinal) ? status[(UpdateAvailable.Length + 2)..] : status;
            _versionFacts.AddChild(LauncherControls.MakeCalloutCard(UpdateAvailable, text, LauncherIconKind.OfflineReady, LauncherTheme.Accent));
        }
        else if (offline)
        {
            _versionFacts.AddChild(LauncherControls.MakeCalloutCard("No answer from Steam", status, LauncherIconKind.Warning, LauncherTheme.InkSecondary));
        }

        var installed = LauncherControls.Section($"Installed on this {device}", out var facts, lines.Length > 1 ? lines[1] : null);
        foreach (var fact in screen.Facts.Where(fact => !IsOnSteam(fact)))
        {
            if (facts.GetChildCount() > 0) facts.AddChild(LauncherControls.InsetDivider());
            facts.AddChild(LauncherControls.MakeValueRow(DisplayFactLabel(fact.Label), DisplayBuild(fact.Value)));
        }
        _versionFacts.AddChild(installed);

        var branches = screen.Facts.Where(IsOnSteam).ToList();
        if (branches.Count > 0)
        {
            var onSteam = LauncherControls.Section("Versions on Steam", out var rows, screen.UpdateAvailable ? null : status);
            string installedName = screen.Facts.FirstOrDefault(fact => !IsOnSteam(fact))?.Value ?? "";
            foreach (var fact in branches)
            {
                if (rows.GetChildCount() > 0) rows.AddChild(LauncherControls.InsetDivider());
                string branch = DisplayFactLabel(fact.Label);
                bool isStable = branch == "Stable";
                rows.AddChild(BranchRow(branch, DisplayBuild(fact.Value),
                    isHere: installedName.Split(", ").Contains(branch),
                    screen.Buttons.FirstOrDefault(button => button.Action == (isStable ? VersionAction.SwitchToStable : VersionAction.SwitchToBeta))));
            }
            _versionFacts.AddChild(onSteam);
        }

        if (screen.Buttons.FirstOrDefault(button => button.Action == VersionAction.Delete) is { } delete)
        {
            var section = LauncherControls.Section(null, out var rows);
            rows.AddChild(LauncherControls.MakeGroupedRow(delete.Label, delete.Label, null, null, null, LauncherIconKind.Trash, null,
                disclosure: false, destructive: true, () => DeleteRequested?.Invoke(), out var button));
            _dynamicButtons.Add(button);
            _versionFacts.AddChild(section);
        }
    }

    /// <summary>A branch as a row: a tick on the installed one, and a tap on the other to switch. A branch Steam does not offer does nothing.</summary>
    private Control BranchRow(string branch, string build, bool isHere, VersionButton? switchTo)
    {
        Control row = LauncherControls.MakeGroupedRow(switchTo?.Label ?? branch, branch, build,
            isHere ? "Installed" : switchTo != null ? "Switch" : null, isHere ? LauncherTheme.InkSecondary : LauncherTheme.Accent,
            null, null, disclosure: false, destructive: false,
            () => { if (switchTo != null) VersionActionRequested?.Invoke(switchTo.Action); }, out var button,
            valueIcon: isHere ? LauncherIconKind.Check : null);
        button.Disabled = switchTo == null;
        if (switchTo != null) _dynamicButtons.Add(button);
        return row;
    }

    private static bool IsOnSteam(VersionFact fact) => fact.Label.StartsWith("Steam's", StringComparison.Ordinal);

    private static string DisplayFactLabel(string label) => label switch
    {
        "Its Steam build" => "Steam build",
        "Steam's Stable now" => "Stable",
        "Steam's Beta now" => "Beta",
        _ when label.StartsWith("On this ", StringComparison.Ordinal) => "Version",
        _ => label,
    };

    /// <summary>"build 27301894, v0.115.0, tested, the one on this iPad" as "v0.115.0 · Tested · Build 27301894".</summary>
    internal static string DisplayBuild(string value) => string.Join(" · ", value.Split(", ")
        .Where(part => !part.StartsWith("the one on", StringComparison.Ordinal))
        .OrderBy(part => part.StartsWith("build", StringComparison.Ordinal))
        .Select(part => part.StartsWith('v') ? part : char.ToUpperInvariant(part[0]) + part[1..]));
}
