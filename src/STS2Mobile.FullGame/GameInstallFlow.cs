using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using STS2Mobile.GamePatcher;
using STS2Mobile.Launcher;
using STS2Mobile.Platform;
using STS2Mobile.Steam;
using STS2Mobile.Steam.Depot;

namespace STS2Mobile.FullGame;

/// <summary>
/// The player's side of getting the game: choosing a version, being told why one cannot be used, confirming, and watching the download.
/// Nothing here starts on its own. Any build Steam serves on the chosen branch can be downloaded. The rules are in
/// <see cref="GameInstaller"/>, the words in <see cref="GameInstallMessages"/>.
/// </summary>
public sealed class GameInstallFlow
{
    private const long Megabyte = 1024 * 1024;
    private readonly LauncherView _view;
    private readonly SteamLoginSession _login;
    private readonly GameInstaller _installer;
    private readonly string _gameFolder;

    public GameInstallFlow(LauncherView view, SteamLoginSession login, GameInstaller installer, string gameFolder)
    {
        _view = view;
        _login = login;
        _installer = installer;
        _gameFolder = gameFolder;
    }

    /// <summary>Steam's current build of each branch. It downloads nothing and changes nothing.</summary>
    public async Task<BuildsOnSteam> ReadBuildsAsync(CancellationToken attempt)
    {
        var builds = await SteamBuilds.ReadAsync(_login.Connection, SteamApp.Id, GameLayout.Depot, [GameInstaller.NormalBranch, GameInstaller.BetaBranch], attempt);
        var now = new BuildsOnSteam(builds[GameInstaller.NormalBranch], builds[GameInstaller.BetaBranch]);
        GD.Print($"Steam's builds: Stable {Describe(now.Normal)}, Beta {Describe(now.Beta)}.");
        return now;
    }

    /// <summary>Asks which version to download and downloads it. Returns what went wrong to tell the player, or null when the game's files are all here.</summary>
    /// <exception cref="OperationCanceledException">The player went back, with nothing deleted unless the download had started.</exception>
    public async Task<string?> ChooseAndDownloadAsync(CancellationToken attempt)
    {
        try
        {
            _view.ShowProgress("Asking Steam which versions it has...", -1, canGoBack: true);
            var builds = await ReadBuildsAsync(attempt);
            // Only what can run is offered: an untested build's code is fetched alone and checked first.
            var normal = await CheckCodeAsync(_installer.Check(builds.Normal), attempt);
            var beta = await CheckCodeAsync(_installer.Check(builds.Beta), attempt);
            bool normalUsable = normal.Problem == GameVersionProblem.None, betaUsable = beta.Problem == GameVersionProblem.None;
            if (!normalUsable && !betaUsable) return GameInstallMessages.NeitherUsable(normal, beta, LauncherTheme.DeviceNoun());
            // A game still here (one that does not run, say) is replaced: a switch backs the saves up first.
            var installed = _installer.Pending == null ? InstalledBuild.Read(_gameFolder) : null;
            // Only a real choice is asked. With one version to offer, the question is whether to download it.
            if (!normalUsable) return await ConfirmAndDownloadAsync(beta, installed, normal, "Stable", attempt);
            if (!betaUsable) return await ConfirmAndDownloadAsync(normal, installed, beta, "Beta", attempt);
            bool chooseNormal = await AskAsync(GameInstallMessages.ChooseVersion, GameInstallMessages.StableLabel, GameInstallMessages.BetaLabel, attempt,
                ChooseHeading, VersionCard(normal, beta));
            return await ConfirmAndDownloadAsync(chooseNormal ? normal : beta, installed, null, null, attempt);
        }
        catch (Exception error) when (error is not OperationCanceledException || !attempt.IsCancellationRequested)
        {
            return Failure(error);
        }
        finally { await DeleteCheckedCodeAsync(); }
    }

    /// <summary>
    /// Replaces the game on this iPhone with Steam's current build of <paramref name="branch"/>: an update when it is the installed branch, a
    /// switch otherwise, with the saves backed up first. Returns as <see cref="ChooseAndDownloadAsync"/> does.
    /// </summary>
    public async Task<string?> ReplaceAsync(string branch, InstalledBuild? installed, CancellationToken attempt)
    {
        try
        {
            _view.ShowProgress("Asking Steam for its current build...", -1, canGoBack: true);
            var builds = await ReadBuildsAsync(attempt);
            var check = await CheckCodeAsync(_installer.Check(builds.For(branch)), attempt);
            if (check.Problem != GameVersionProblem.None) return GameInstallMessages.Problem(check, GameInstallMessages.Name(branch), LauncherTheme.DeviceNoun());
            return await ConfirmAndDownloadAsync(check, installed, null, null, attempt);
        }
        catch (Exception error) when (error is not OperationCanceledException || !attempt.IsCancellationRequested)
        {
            return Failure(error);
        }
        finally { await DeleteCheckedCodeAsync(); }
    }

    /// <summary>Confirms, then deletes the game and everything of a download under way. The player's saves and sign-in stay.</summary>
    public async Task DeleteAsync(CancellationToken attempt)
    {
        long? bytes = _installer.Pending != null ? null : await Task.Run(() => _installer.GameBytes, attempt);
        await AskAsync(GameInstallMessages.ConfirmDelete(bytes, LauncherTheme.DeviceNoun()), "Delete the game", null, attempt, heading: "Delete the game");
        _view.ShowProgress("Deleting the game...", -1);
        await Task.Run(_installer.Delete, CancellationToken.None);
    }

    /// <summary>Carries on with the download the player started earlier. Returns as <see cref="ChooseAndDownloadAsync"/> does.</summary>
    public async Task<string?> ContinueAsync(PendingGameDownload pending, CancellationToken attempt)
    {
        try
        {
            var check = _installer.CheckPending(pending);
            using var depot = await OpenAsync(check, attempt);
            var plan = _installer.Plan(check.Profile, depot.Manifest);
            check = CheckSpace(check, plan, "chosen");
            if (check.Problem != GameVersionProblem.None) return GameInstallMessages.Problem(check, "chosen", LauncherTheme.DeviceNoun());
            return await DownloadAsync(check, depot, plan, null, attempt);
        }
        catch (Exception error) when (error is not OperationCanceledException || !attempt.IsCancellationRequested)
        {
            return Failure(error);
        }
    }

    /// <param name="installed">The game this replaces, if any: a switch from another branch backs the saves up first.</param>
    private async Task<string?> ConfirmAndDownloadAsync(GameVersionCheck check, InstalledBuild? installed, GameVersionCheck? other, string? otherName, CancellationToken attempt)
    {
        string branch = check.Build!.Branch, name = GameInstallMessages.Name(branch);
        using var depot = await OpenAsync(check, attempt);
        var plan = _installer.Plan(check.Profile, depot.Manifest);
        check = CheckSpace(check, plan, name);
        string device = LauncherTheme.DeviceNoun();
        // Before anything is deleted.
        if (check.Problem != GameVersionProblem.None) return GameInstallMessages.Problem(check, name, device);
        long download = GameInstaller.DownloadBytes(plan);
        await AskAsync(GameInstallMessages.Confirm(check, download, _installer.HasGameFiles, installed, other, otherName, device), DownloadLabel(branch), null, attempt, SwitchHeading(installed, branch),
            ConfirmCard(check, download, _installer.HasGameFiles, installed, other, otherName, device));
        string? backup = null;
        if (GameInstallMessages.IsSwitch(installed, branch))
        {
            _view.ShowProgress("Copying your saves to a backup...", -1);
            try { backup = await Task.Run(() => SaveBackup.Copy(ProjectSettings.GlobalizePath("user://"), SaveBackup.BeforeSwitchTo(branch), DateTime.UtcNow), attempt); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                GD.PushError("The saves could not be backed up: " + error);
                return GameInstallMessages.BackupFailed(error);
            }
            GD.Print($"Switch from {installed!.Branch} to {branch}: saves backed up to {(backup == null ? "nothing (no saves)" : Path.GetFileName(backup))}.");
        }
        return await DownloadAsync(check, depot, plan, backup, attempt);
    }

    /// <summary>
    /// An untested build's code, fetched alone (about 10 MB) and checked with the patch list and the game references before anything else is
    /// downloaded or deleted. A tested build, or one Steam does not offer, comes back as it was.
    /// </summary>
    private async Task<GameVersionCheck> CheckCodeAsync(GameVersionCheck check, CancellationToken attempt)
    {
        if (check.Problem != GameVersionProblem.None || check.Tested) return check;
        string name = GameInstallMessages.Name(check.Build!.Branch);
        using var depot = await OpenAsync(check, attempt);
        var plan = _installer.Plan(null, depot.Manifest);
        long code = GameInstaller.DownloadBytes(_installer.CodePlan(check.Build.ManifestId, plan));
        _view.ShowProgress(GameInstallMessages.CheckingCode(name, code), -1, canGoBack: true);
        var clock = Stopwatch.StartNew();
        check = await _installer.CheckCodeAsync(check, plan, depot, GamePreparation.CheckCodeAsync, attempt);
        GD.Print($"Code check {name} ({Describe(check.Build)}): {code / Megabyte} MB fetched and checked in {clock.ElapsedMilliseconds} ms: "
            + (check.Problem == GameVersionProblem.CannotRun ? "cannot run, " + check.Reason : $"runs, {check.Skipped?.Count ?? 0} optional changes skipped{(check.Skipped is { Count: > 0 } s ? " (" + string.Join("; ", s) + ")" : "")}, "
                + (check.LeftOut is { Count: > 0 } left ? "built-in mods left out: " + string.Join("; ", left.Select(mod => $"{mod.Id} ({mod.Reason})")) : "every built-in mod fits")) + ".");
        return check;
    }

    /// <summary>Whatever code was fetched to be checked and not taken into a download goes, off the main thread.</summary>
    private Task DeleteCheckedCodeAsync() => Task.Run(() =>
    {
        try { _installer.DeleteCheckedCode(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { GD.PushWarning("The checked code could not be deleted: " + error.Message); }
    });

    private GameVersionCheck CheckSpace(GameVersionCheck check, IReadOnlyList<DepotFile> plan, string name)
    {
        check = _installer.CheckSpace(check, plan);
        GD.Print($"Version {name}: {(check.Tested ? "tested" : "untested")}, {check.Problem}, needs {check.RequiredBytes / Megabyte} MB, {check.AvailableBytes / Megabyte} MB available counting the current game.");
        return check;
    }

    private async Task<SteamDepot> OpenAsync(GameVersionCheck check, CancellationToken attempt)
    {
        _view.ShowProgress("Asking Steam for the game's file list...", -1, canGoBack: true);
        return await SteamDepot.OpenAsync(_login.Connection, SteamApp.Id, GameLayout.Depot, check.Build!.ManifestId, check.Build.Branch, attempt);
    }

    private async Task<string?> DownloadAsync(GameVersionCheck check, SteamDepot depot, IReadOnlyList<DepotFile> plan, string? backup, CancellationToken attempt)
    {
        // The figure the player was asked about: what comes over the network, not what it unpacks to.
        long wire = GameInstaller.DownloadBytes(plan);
        _view.ShowProgress("Getting ready to download...", -1);
        await Task.Run(() =>
        {
            _installer.Begin(check.Build!.Branch, check.Build.ManifestId, check.Build.BuildId);
            // The code checked before the download is already this build's: the download finds it finished.
            _installer.TakeCheckedCode(check.Build.ManifestId, plan);
        }, attempt);
        var clock = Stopwatch.StartNew();
        var (before, _) = MemoryFootprint.Read();
        int reported = -1;
        var result = await _installer.DownloadAsync(plan, depot, (done, total) =>
        {
            int percent = (int)(done * 100 / Math.Max(total, 1));
            if (Interlocked.Exchange(ref reported, percent) == percent) return;
            Callable.From(() => { if (!attempt.IsCancellationRequested) _view.ShowProgress(GameInstallMessages.Progress(wire * percent / 100, wire), percent / 100.0, canGoBack: true); }).CallDeferred();
            if (percent % 10 == 0)
                GD.Print($"Download: {percent}% after {clock.ElapsedMilliseconds} ms, at {DateTime.Now:HH:mm:ss}. Footprint {MemoryFootprint.Read().Current / Megabyte} MB, thermal state {DevicePower.ThermalState()}.");
        }, attempt);
        var (after, peak) = MemoryFootprint.Read();
        var installed = InstalledBuild.Read(_gameFolder);
        _view.SetNotice(GameInstallMessages.Downloaded(check, installed?.Version ?? check.Profile?.Version ?? "unknown", wire, backup, LauncherTheme.DeviceNoun()));
        GD.Print($"Download: finished in {clock.ElapsedMilliseconds} ms. {result.Bytes / Megabyte} MB in {result.DownloadedChunks} chunks fetched, {result.ReusedChunks} chunks and {result.ReusedFiles} files from an earlier run. "
            + $"Footprint {before / Megabyte} MB before, {after / Megabyte} MB after, peak {peak / Megabyte} MB. Installed: {(installed == null ? "-" : GameInstallMessages.Describe(installed))}.");
        return null;
    }

    internal const string ChooseHeading = "Choose a version";

    /// <summary>The confirmation's heading for a switch, or null for the setup step's own.</summary>
    internal static string? SwitchHeading(InstalledBuild? installed, string branch) =>
        GameInstallMessages.IsSwitch(installed, branch) ? "Switch to " + GameInstallMessages.Name(branch) : null;

    internal static string DownloadLabel(string branch) => "Download " + GameInstallMessages.Name(branch);

    /// <summary>What <see cref="GameInstallMessages.ChooseVersion"/> asks, with each version as a row to tap.</summary>
    internal static ChoiceCard VersionCard(GameVersionCheck normal, GameVersionCheck beta)
    {
        static string? Version(GameVersionCheck check) => check.Profile is { } profile ? "v" + profile.Version : check.Build is { BuildId: > 0 } build ? $"Build {build.BuildId}" : null;
        return new(Options: (new("The regular Steam release", Version(normal)), new("Changes being tested", Version(beta))),
            Footer: "Saves do not always move between versions.");
    }

    /// <summary>What <see cref="GameInstallMessages.Confirm"/> says, with its figures as rows.</summary>
    internal static ChoiceCard ConfirmCard(GameVersionCheck check, long downloadBytes, bool replacesGame, InstalledBuild? installed, GameVersionCheck? other,
        string? otherName, string device)
    {
        string branch = check.Build!.Branch;
        var rows = new List<(string, string)>
        {
            ("Version", LauncherView.DisplayBuild(GameInstallMessages.Name(branch) + ", " + GameInstallMessages.Describe(check))),
            ("Download", GameInstallMessages.Gb(downloadBytes)),
            ("Free space needed", GameInstallMessages.Gb(check.RequiredBytes)),
        };
        if (installed != null && replacesGame) rows.Add(("Replaces", LauncherView.DisplayBuild(GameInstallMessages.Describe(installed))));

        var notes = new List<string>();
        if (other != null) notes.Add(GameInstallMessages.Short(other, otherName!, device));
        if (GameInstallMessages.IsSwitch(installed, branch))
        {
            bool toStable = installed!.Branch == GameInstaller.BetaBranch && branch == GameInstaller.NormalBranch;
            notes.Add((toStable ? GameInstallMessages.BetaToStable + " " : "") + GameInstallMessages.BackedUpFirst);
        }
        notes.Add(GameInstallMessages.KeptOn(device));
        // What this app does not know about the build stands apart from what happens to the saves.
        (string, string)? untested = null;
        string? leftOut = GameInstallMessages.LeftOutNote(check);
        if (!check.Tested) untested = ("Untested build", GameInstallMessages.UntestedNote(check, device) + (leftOut == null ? "" : "\n" + leftOut));
        else if (leftOut != null) notes.Add(leftOut);
        return new(Lead: replacesGame ? $"The game on this {device} is deleted before the download starts." : null, Callout: untested, Rows: rows,
            Footer: string.Join("\n", notes), FirstIcon: LauncherIconKind.OfflineReady, HideSteps: installed != null && replacesGame);
    }

    private Task<bool> AskAsync(string question, string first, string? second, CancellationToken attempt, string? heading = null, ChoiceCard? card = null) =>
        _view.AskAsync(question, first, second, canGoBack: second != null || first != "Back", heading, attempt, card);

    private static string Failure(Exception error)
    {
        GD.PushError("The game download stopped: " + error);
        return GameInstallMessages.Failure(error, LauncherTheme.DeviceNoun());
    }

    private static string Describe(BranchBuild? build) => build == null ? "none" : $"build {build.BuildId} manifest {build.ManifestId}";
}
