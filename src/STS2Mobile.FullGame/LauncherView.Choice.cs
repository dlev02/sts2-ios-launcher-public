using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using STS2Mobile.Launcher;
using STS2Mobile.Platform;

namespace STS2Mobile.FullGame;

/// <summary>Questions with one or two answers, as a paragraph or as a card of facts.</summary>
public sealed partial class LauncherView
{
    private VBoxContainer _choiceSection = null!;

    private Control[] CreateChoiceControls(VBoxContainer page)
    {
        _choiceSection = new VBoxContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _choiceSection.AddThemeConstantOverride("separation", LauncherTheme.SectionGap);
        page.AddChild(_choiceSection);
        return [_choiceSection];
    }

    /// <summary>Shows a question and waits for the player's answer: true for the first button, false for the second.</summary>
    public Task<bool> AskAsync(string question, string first, string? second = null, bool canGoBack = false, string? heading = null,
        CancellationToken cancel = default, ChoiceCard? card = null) =>
        AwaitChoiceAsync(() => ShowChoice(question, first, second, canGoBack, heading, card), cancel);

    /// <summary>Shows a cloud save question beside the two saves and waits for the player's answer.</summary>
    public Task<bool> AskCloudAsync(CloudSaveComparison comparison, string question, string first, string second, CancellationToken cancel,
        SaveSetKind? sendFrom = null) =>
        AwaitChoiceAsync(() => ShowCloudChoice(comparison, question, first, second, sendFrom), cancel);

    private async Task<bool> AwaitChoiceAsync(Action show, CancellationToken cancel)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Answered(bool choice) => answer.TrySetResult(choice);
        ChoiceMade += Answered;
        try
        {
            show();
            return await answer.Task.WaitAsync(cancel);
        }
        finally { ChoiceMade -= Answered; }
    }

    public void ShowChoice(string question, string first, string? second = null, bool canGoBack = false, string? heading = null, ChoiceCard? card = null)
    {
        _dynamicButtons.Clear();
        SetChoiceButtons(first, card?.FirstIcon, second);
        var visible = new List<Control>();
        if (card != null)
        {
            FillChoiceCard(card, first, second);
            visible.Add(_choiceSection);
        }
        if (card?.Options == null)
        {
            visible.Add(_choiceFirst);
            if (second != null) visible.Add(_choiceSecond);
        }
        if (canGoBack) visible.Add(_back);
        string? title = heading ?? StepHeading();
        Show(title, card == null ? question : card.Lead ?? "", form: false, navTitle: title ?? AppName, visible: visible.ToArray(), logOverride: question);
        if (card is { HideSteps: true }) DrawSteps(null);
        _lastDynamicRebuild = () => ShowChoice(question, first, second, canGoBack, heading, card);
    }

    private void SetChoiceButtons(string first, LauncherIconKind? firstIcon, string? second)
    {
        _choiceFirstTone = LauncherChoiceStyle.Classify(first);
        _choiceFirst.ThemeTypeVariation = _choiceFirstTone switch
        {
            LauncherChoiceTone.Destructive => LauncherTheme.DestructiveFillButton,
            LauncherChoiceTone.Caution => LauncherTheme.CautionButton,
            _ => LauncherTheme.PrimaryButton,
        };
        _choiceFirstLabel.Show(first, firstIcon);
        _choiceSecond.Text = second ?? "";
    }

    private void FillChoiceCard(ChoiceCard card, string first, string? second)
    {
        ClearChildren(_choiceSection);
        if (card.Callout is { } callout)
            _choiceSection.AddChild(LauncherControls.MakeCalloutCard(callout.Title, callout.Text, LauncherIconKind.Warning, LauncherTheme.InkSecondary));
        var section = LauncherControls.Section(null, out var rows, card.Footer);
        _choiceSection.AddChild(section);

        if (card.Title != null || card.Stats != null) rows.AddChild(StatsBlock(card));
        foreach (var (label, value) in card.Rows ?? [])
        {
            if (rows.GetChildCount() > 0) rows.AddChild(LauncherControls.InsetDivider());
            rows.AddChild(LauncherControls.MakeValueRow(label, value));
        }
        if (card.Options is not { } options || second == null) return;
        foreach (var (label, option, answer) in new[] { (first, options.First, true), (second, options.Second, false) })
        {
            if (rows.GetChildCount() > 0) rows.AddChild(LauncherControls.InsetDivider());
            rows.AddChild(LauncherControls.MakeGroupedRow(label, label, option.Meaning, option.Value, null, null, null,
                disclosure: true, destructive: false, () => ChoiceMade?.Invoke(answer), out var button));
            _dynamicButtons.Add(button);
        }
    }

    private static MarginContainer StatsBlock(ChoiceCard card)
    {
        var pad = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            pad.AddThemeConstantOverride(side, LauncherTheme.CardPadding);
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 28);
        pad.AddChild(box);
        if (card.Title is { } title)
        {
            var head = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            head.AddThemeConstantOverride("separation", 24);
            if (card.Icon is { } icon) head.AddChild(LauncherIcons.Make(icon, 62, LauncherTheme.InkSecondary));
            var name = LauncherTheme.Text(title, LauncherTheme.BodyStrong, LauncherTheme.RowTitleSize, LauncherTheme.Ink);
            name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            name.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            head.AddChild(name);
            box.AddChild(head);
        }
        if (card.Stats is { } stats)
        {
            var cells = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            cells.AddThemeConstantOverride("separation", 20);
            foreach (var (label, value) in stats) cells.AddChild(StatCell(label, value));
            box.AddChild(cells);
        }
        return pad;
    }
}
