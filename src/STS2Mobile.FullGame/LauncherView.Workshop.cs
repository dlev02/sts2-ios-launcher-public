using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace STS2Mobile.FullGame;

/// <summary>One Steam Workshop item in a list: its title and one line about it.</summary>
/// <param name="Problem">The line says why this app cannot download the item.</param>
/// <param name="Installed">The item is already on this device.</param>
public sealed record WorkshopRow(ulong Id, string Title, string Line, bool Problem, bool Installed = false);

/// <summary>Which list the Workshop screen shows, in the order of its segments.</summary>
public enum WorkshopSource
{
    Popular,
    Subscribed,
    Search,
}

public sealed partial class LauncherView
{
    private const string WorkshopHeading = "Steam Workshop";
    private VBoxContainer _workshopSection = null!;
    private static readonly string[] WorkshopSources = ["Popular", "Subscribed", "Search"];
    private LauncherControls.LauncherField _workshopField = null!;
    private LineEdit _workshopQuery = null!;
    private VBoxContainer _workshopResultsHost = null!;
    private Button _workshopDownload = null!;

    public event Action? WorkshopRequested;
    public event Action? WorkshopPopularRequested;
    public event Action<string>? WorkshopSearchRequested;
    public event Action? WorkshopSubscribedRequested;
    public event Action<ulong>? WorkshopItemRequested;
    public event Action? WorkshopDownloadRequested;
    public event Action? WorkshopUpdatesRequested;

    private Control[] CreateWorkshopControls(VBoxContainer page, Container actions)
    {
        _workshopSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _workshopSection.AddThemeConstantOverride("separation", 12);

        _workshopField = new LauncherControls.LauncherField("Mod name, link or Workshop ID", LineEdit.VirtualKeyboardTypeEnum.Default, secret: false,
            () => LauncherTheme.Surface, leadingIcon: LauncherIconKind.Search);
        _workshopQuery = _workshopField.Input;
        _workshopQuery.TextSubmitted += _ => SubmitWorkshopQuery();
        _workshopSection.AddChild(_workshopField.Root);

        _workshopResultsHost = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _workshopResultsHost.AddThemeConstantOverride("separation", 24);
        _workshopSection.AddChild(_workshopResultsHost);
        page.AddChild(_workshopSection);

        _workshopDownload = MakePrimaryAction("", () => WorkshopDownloadRequested?.Invoke());
        _workshopDownload.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        actions.AddChild(_workshopDownload);

        return [_workshopSection, _workshopDownload];
    }

    /// <param name="status">What the list is, or why it is empty. On the screen only when there are no rows to speak for themselves.</param>
    /// <param name="source">The list the rows are from, or null before one was asked for.</param>
    public void ShowWorkshop(string status, IReadOnlyList<WorkshopRow> rows, WorkshopSource? source = null)
    {
        _dynamicButtons.Clear();
        ClearChildren(_workshopResultsHost);

        _workshopResultsHost.AddChild(LauncherControls.MakeSegmented(WorkshopSources, source is { } shown ? (int)shown : -1, OpenWorkshopSource, out Button[] segments));
        _dynamicButtons.AddRange(segments);

        if (rows.Count > 0)
        {
            var group = LauncherControls.Section(source == WorkshopSource.Search ? $"{rows.Count} {(rows.Count == 1 ? "result" : "results")}" : null, out var listRows,
                source == WorkshopSource.Subscribed ? "Downloading a mod here does not change your subscriptions." : null);
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0) listRows.AddChild(LauncherControls.InsetDivider());
                var item = rows[i];
                ulong id = item.Id;
                listRows.AddChild(LauncherControls.MakeGroupedRow(
                    item.Title, item.Title, item.Line,
                    item.Installed ? "Installed" : item.Problem ? "Unavailable" : null, null,
                    icon: null, iconTint: null, disclosure: true, destructive: false,
                    () => WorkshopItemRequested?.Invoke(id), out var rowBtn,
                    titleColor: item.Problem ? LauncherTheme.InkSecondary : null,
                    valueIcon: item.Installed ? LauncherIconKind.Check : null));
                _dynamicButtons.Add(rowBtn);
            }
            _workshopResultsHost.AddChild(group);
        }
        else _workshopResultsHost.AddChild(LauncherControls.FooterNote(status));

        if (!_refreshingTheme)
            GD.Print("Workshop list: ", string.Join("; ", rows.Select(row => row.Id + " = " + row.Title + (row.Problem ? " [" + row.Line + "]" : ""))));
        Show(null, "", form: false, navTitle: WorkshopHeading, visible: [_workshopSection, _back], logOverride: status);
        _lastDynamicRebuild = () => ShowWorkshop(status, rows, source);
    }

    public void ShowWorkshopItem(string title, string details, string? download)
    {
        _dynamicButtons.Clear();
        _workshopDownload.Text = download ?? "";
        if (download != null) Show(title, details, form: false, navTitle: "Workshop mod", visible: [_workshopDownload, _back]);
        else Show(title, details, form: false, navTitle: "Workshop mod", visible: [_back]);
    }

    private void OpenWorkshopSource(int segment)
    {
        switch ((WorkshopSource)segment)
        {
            case WorkshopSource.Popular: WorkshopPopularRequested?.Invoke(); break;
            case WorkshopSource.Subscribed: WorkshopSubscribedRequested?.Invoke(); break;
            default: SubmitWorkshopQuery(); break;
        }
    }

    /// <summary>Searches for the field's text; with none, the field waits for it.</summary>
    private void SubmitWorkshopQuery()
    {
        if (string.IsNullOrWhiteSpace(_workshopQuery.Text)) _workshopQuery.GrabFocus();
        else WorkshopSearchRequested?.Invoke(_workshopQuery.Text);
    }
}
