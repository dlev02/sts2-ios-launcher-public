using System.Collections.Generic;
using System.Linq;
using Godot;
using STS2Mobile.Launcher;

namespace STS2Mobile.FullGame;

/// <summary>
/// The setup steps from Sign in at the bottom to Play at the top, each drawn as done, current or waiting. native/setup_overlay.mm draws
/// the same list over the engine, with the same sizes.
/// </summary>
public sealed class ClimbRail
{
    private const float StepHeight = 76;
    private const float NodeSize = 42;
    // Between a node's edge and the rail on either side of it.
    private const float NodeGap = 5;
    private const float RailX = 24;
    private const float RailWidth = 4;
    private const float LabelX = 76;
    private readonly Godot.Control _canvas = new() { MouseFilter = Godot.Control.MouseFilterEnum.Ignore };
    private IReadOnlyList<SetupStepView> _steps = [];

    public PanelContainer Control { get; }

    public ClimbRail()
    {
        Control = new PanelContainer { MouseFilter = Godot.Control.MouseFilterEnum.Ignore };
        ApplyTheme();
        Control.AddChild(_canvas);
        _canvas.Draw += Draw;
    }

    public void ApplyTheme()
    {
        Control.AddThemeStyleboxOverride("panel", LauncherTheme.CardBox(padX: 36, padY: 26));
        _canvas.QueueRedraw();
        foreach (Node node in _canvas.GetChildren()) ((Godot.Control)node).QueueRedraw();
    }

    public void Show(IReadOnlyList<SetupStepView> steps)
    {
        // Progress comes many times a second with the same steps.
        if (_steps.SequenceEqual(steps)) return;
        _steps = steps;
        _canvas.CustomMinimumSize = new Vector2(0, steps.Count * StepHeight);
        foreach (Node old in _canvas.GetChildren())
        {
            _canvas.RemoveChild(old);
            old.QueueFree();
        }
        for (int index = 0; index < steps.Count; index++)
        {
            Godot.Control node = steps[index].State switch
            {
                SetupStepState.Done => LauncherIcons.Make(LauncherIconKind.StepDone, NodeSize, () => LauncherTheme.Success),
                SetupStepState.Current => LauncherIcons.Make(LauncherIconKind.StepCurrent, NodeSize, () => LauncherTheme.Accent),
                _ => LauncherIcons.Make(LauncherIconKind.StepWaiting, NodeSize, () => LauncherTheme.Separator),
            };
            node.Size = node.CustomMinimumSize;
            node.Position = Centre(index) - node.Size / 2;
            _canvas.AddChild(node);
        }
        _canvas.QueueRedraw();
    }

    private Vector2 Centre(int index) => new(RailX, (_steps.Count - 1 - index) * StepHeight + StepHeight / 2);

    // The rail and the names. The nodes are icons on top.
    private void Draw()
    {
        const float length = StepHeight - NodeSize - NodeGap * 2;
        for (int index = 0; index + 1 < _steps.Count; index++)
        {
            Vector2 top = Centre(index + 1) + new Vector2(-RailWidth / 2, NodeSize / 2 + NodeGap);
            if (_steps[index].State == SetupStepState.Done) DrawRail(top, length, LauncherTheme.Success);
            else
            {
                DrawRail(top, length / 3, LauncherTheme.Separator);
                DrawRail(top + new Vector2(0, length * 2 / 3), length / 3, LauncherTheme.Separator);
            }
        }
        for (int index = 0; index < _steps.Count; index++)
        {
            var step = _steps[index];
            Vector2 centre = Centre(index);
            // The symbol's tick is a hole, which would show the card through it.
            if (step.State == SetupStepState.Done) _canvas.DrawCircle(centre, NodeSize * 0.34f, LauncherTheme.OnAccent, antialiased: true);
            Font font = LauncherTheme.Spaced(step.State == SetupStepState.Current ? LauncherTheme.BodyStrong : LauncherTheme.Body, LauncherTheme.StepSize);
            Color text = step.State switch
            {
                SetupStepState.Done => LauncherTheme.InkSecondary,
                SetupStepState.Current => LauncherTheme.Ink,
                _ => LauncherTheme.InkTertiary,
            };
            float baseline = centre.Y + font.GetAscent(LauncherTheme.StepSize) / 2 - font.GetDescent(LauncherTheme.StepSize) / 2;
            _canvas.DrawString(font, new Vector2(LabelX, baseline), step.Label, HorizontalAlignment.Left, -1, LauncherTheme.StepSize, text);
        }
    }

    private void DrawRail(Vector2 at, float length, Color color) =>
        _canvas.DrawStyleBox(LauncherTheme.Box(color, Colors.Transparent, 0, (int)(RailWidth / 2), 0, 0), new Rect2(at, new Vector2(RailWidth, length)));
}
