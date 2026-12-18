using System.Collections.Generic;
using System.Linq;
using C4.Core;
using C4.Core.AI;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Play;

// Desni panel, kartica "Engine": šta AI trenutno misli.
public partial class EnginePanel : VBoxContainer
{
    Dot _leaderDot = null!;
    Label _leader = null!, _meta = null!, _stats = null!, _hidden = null!, _who = null!, _about = null!;
    readonly List<(Label score, Label moves)> _lines = new();
    Control _content = null!;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 12);

        _hidden = UiKit.Muted("Prikaz razmišljanja je isključen za ovu partiju.");
        _hidden.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        AddChild(_hidden);

        var content = UiKit.VBox(12);
        _content = content;
        AddChild(content);

        // Ko vodi
        var leaderRow = UiKit.HBox(8);
        _leaderDot = new Dot(Palette.TextLo, 14);
        _leader = UiKit.Label("Izjednačeno", Palette.FontLarge);
        _leader.AddThemeFontOverride("font", Palette.UiBold);
        leaderRow.AddChild(_leaderDot);
        leaderRow.AddChild(_leader);
        content.AddChild(leaderRow);

        _meta = UiKit.Mono("—", Palette.TextLo);
        content.AddChild(_meta);

        content.AddChild(new HSeparator());
        content.AddChild(UiKit.Muted("NAJBOLJI NASTAVCI"));
        for (int i = 0; i < 3; i++)
        {
            var row = UiKit.HBox(10);
            var score = UiKit.Mono("", Palette.TextHi);
            score.CustomMinimumSize = new Vector2(64, 0);
            var moves = UiKit.Mono("", Palette.TextLo);
            moves.ClipText = true;
            moves.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(score);
            row.AddChild(moves);
            content.AddChild(row);
            _lines.Add((score, moves));
        }

        content.AddChild(new HSeparator());
        _stats = UiKit.Mono("", Palette.TextLo);
        _stats.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        content.AddChild(_stats);

        content.AddChild(new HSeparator());
        _who = UiKit.Label("", Palette.FontBody);
        _who.AddThemeFontOverride("font", Palette.UiBold);
        _about = UiKit.Muted("");
        _about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        content.AddChild(_who);
        content.AddChild(_about);

        SetThinkingVisible(true);
    }

    public void SetThinkingVisible(bool visible)
    {
        _hidden.Visible = !visible;
        _content.Visible = visible;
    }

    public void SetOpponent(string title, string about)
    {
        _who.Text = title;
        _about.Text = about;
    }

    public void Clear()
    {
        _leader.Text = "…";
        _leaderDot.Color = Palette.TextLo;
        _meta.Text = "čekam";
        _stats.Text = "";
        foreach (var (s, m) in _lines) { s.Text = ""; m.Text = ""; }
    }

    public void SetInfo(SearchInfo info)
    {
        int s = info.ScoreRed;
        if (Score.IsMate(s))
        {
            var winner = s > 0 ? Player.Red : Player.Yellow;
            _leader.Text = $"{winner.Name()} dobija za {Score.MovesToWin(s)}";
            _leaderDot.Color = Palette.Of(winner);
        }
        else if (System.Math.Abs(s) < 30)
        {
            _leader.Text = "Izjednačeno";
            _leaderDot.Color = Palette.TextLo;
        }
        else
        {
            var leader = s > 0 ? Player.Red : Player.Yellow;
            _leader.Text = $"Vodi {leader.Name()}  {Score.Format(s)}";
            _leaderDot.Color = Palette.Of(leader);
        }

        _meta.Text = $"dubina {info.Depth} · {Big(info.Nodes)} čvorova · {Big(info.NodesPerSecond)}/s";

        for (int i = 0; i < _lines.Count; i++)
        {
            var (scoreLabel, movesLabel) = _lines[i];
            if (i < info.Lines.Count)
            {
                var line = info.Lines[i];
                int lineRed = info.Side == Player.Red ? line.Score : -line.Score;
                scoreLabel.Text = Score.Format(lineRed);
                movesLabel.Text = string.Join("  ", line.Moves.Select(c => c + 1));
            }
            else { scoreLabel.Text = ""; movesLabel.Text = ""; }
        }

        _stats.Text = $"odsecanja: {Big(info.Cutoffs)}   ·   TT pogodaka: {info.TTHitRate:P0}";
    }

    // 1234567 -> "1.2 M"
    static string Big(long n) => n switch
    {
        >= 1_000_000 => $"{n / 1_000_000.0:0.0} M",
        >= 1_000 => $"{n / 1_000.0:0} k",
        _ => n.ToString(),
    };
}
