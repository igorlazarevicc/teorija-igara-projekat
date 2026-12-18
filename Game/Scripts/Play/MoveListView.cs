using System;
using System.Collections.Generic;
using C4.Core;
using C4.Core.AI;
using C4.Core.Lab;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Play;

// Lista odigranih poteza sa ocenom i (posle analize) oznakom ✓ ○ ?! ?? ‼.
public partial class MoveListView : ScrollContainer
{
    public event Action<int>? PlyClicked;   // broj poteza posle kog želimo da vidimo tablu

    VBoxContainer _rows = null!;

    public override void _Ready()
    {
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        _rows = UiKit.VBox(2);
        _rows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(_rows);
    }

    public void SetMoves(int[] history, IReadOnlyList<int?> evals, IReadOnlyList<MoveReview>? reviews, int selectedPly)
    {
        foreach (var child in _rows.GetChildren()) child.QueueFree();

        for (int i = 0; i < history.Length; i++)
        {
            var mover = i % 2 == 0 ? Player.Red : Player.Yellow;
            int ply = i + 1;
            var review = reviews is not null && i < reviews.Count ? reviews[i] : null;
            int? eval = review?.ScoreRedAfter ?? (ply < evals.Count ? evals[ply] : null);

            var button = new Button
            {
                CustomMinimumSize = new Vector2(0, 30),
                FocusMode = FocusModeEnum.None,
                ThemeTypeVariation = "GhostButton",
                ToggleMode = true,
                ButtonPressed = ply == selectedPly,
            };
            button.Pressed += () => PlyClicked?.Invoke(ply);

            var row = UiKit.HBox(8);
            var margin = UiKit.Margin(10, 0);
            UiKit.FullRect(margin);
            margin.AddChild(row);

            row.AddChild(UiKit.Mono($"{ply,2}.", Palette.TextLo));
            row.AddChild(new Dot(Palette.Of(mover), 10));
            row.AddChild(UiKit.Label($"kolona {history[i] + 1}"));
            row.AddChild(UiKit.Spacer());
            row.AddChild(UiKit.Mono(eval is int e ? Score.Format(e) : "", Palette.TextLo));
            if (review is not null)
            {
                var color = review.Mark switch
                {
                    MoveMark.Mistake => Palette.Bad,
                    MoveMark.Inaccuracy => Palette.Warn,
                    MoveMark.Only => Palette.Accent,
                    _ => Palette.Good,
                };
                var mark = UiKit.Label(review.Symbol, Palette.FontBody, color);   // simboli ‼ ✓ ○ su u Inter fontu
                mark.CustomMinimumSize = new Vector2(24, 0);
                mark.HorizontalAlignment = HorizontalAlignment.Right;
                row.AddChild(mark);
            }
            UiKit.IgnoreMouse(margin);
            button.AddChild(margin);
            _rows.AddChild(button);
        }

        // Skroluj do kraja (ili do izabranog poteza) kad se lista izgradi
        Callable.From(() => { ScrollVertical = selectedPly > 0 ? Math.Max(0, (selectedPly - 4) * 32) : (int)GetVScrollBar().MaxValue; }).CallDeferred();
    }
}
