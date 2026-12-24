using System.Collections.Generic;

namespace STS2Mobile.FullGame;

/// <summary>
/// The facts of a question laid out as a card, in place of the paragraph that says the same. The log still has the paragraph.
/// </summary>
/// <param name="Lead">A sentence over the card, for what the player must not miss.</param>
/// <param name="Callout">A warning in a card of its own over the facts.</param>
/// <param name="Title">The card's own title, with <paramref name="Icon"/> before it.</param>
/// <param name="Stats">Figures side by side, as on the Cloud saves screen.</param>
/// <param name="Rows">Facts one to a row.</param>
/// <param name="Options">The two answers as rows to tap, in place of the dock's buttons.</param>
/// <param name="Footer">What is worth knowing, under the card.</param>
/// <param name="FirstIcon">The icon on the first button.</param>
/// <param name="HideSteps">Leaves out the setup steps, for a question about a game that is already set up.</param>
public sealed record ChoiceCard(
    string? Lead = null,
    (string Title, string Text)? Callout = null,
    string? Title = null,
    LauncherIconKind? Icon = null,
    IReadOnlyList<(string Label, string Value)>? Stats = null,
    IReadOnlyList<(string Label, string Value)>? Rows = null,
    (ChoiceOption First, ChoiceOption Second)? Options = null,
    string? Footer = null,
    LauncherIconKind? FirstIcon = null,
    bool HideSteps = false);

/// <summary>An answer as a row: what it means under its label, and a short fact on the right.</summary>
public sealed record ChoiceOption(string Meaning, string? Value = null);
