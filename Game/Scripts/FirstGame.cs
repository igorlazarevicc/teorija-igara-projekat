using C4.Core;
using C4.Core.AI;
using C4.Game.Ui;
using C4.Game.Views;
using Godot;

namespace C4.Game;

// FAZA 3: prva igriva verzija. Ti si crveni, AI je žuti.
// Namerno mala: tabla, jedan natpis i dva dugmeta. U Fazi 4 je zamenjuje pravi ekran igre.
public partial class FirstGame : Control
{
    readonly Board _board = new();
    readonly SearchManager _ai = new(new Searcher());
    BoardView _view = null!;
    Label _status = null!;
    bool _aiThinking;

    // _Ready se poziva jednom, kad čvor uđe u stablo scene. Ovde pravimo decu.
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var bg = new ColorRect { Color = Palette.Bg0 };
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 24);
        AddChild(margin);

        var column = new VBoxContainer();
        margin.AddChild(column);

        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _status.AddThemeFontSizeOverride("font_size", Palette.FontLarge);
        column.AddChild(_status);

        _view = new BoardView { SizeFlagsVertical = SizeFlags.ExpandFill };
        _view.ColumnClicked += OnColumnClicked;   // pretplata na događaj
        column.AddChild(_view);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddChild(buttons);

        var newGame = new Button { Text = "Nova partija" };
        newGame.Pressed += NewGame;
        buttons.AddChild(newGame);

        var undo = new Button { Text = "Vrati potez" };
        undo.Pressed += Undo;
        buttons.AddChild(undo);

        _view.SetBoard(_board, false);
        UpdateStatus();
    }

    void OnColumnClicked(int col)
    {
        if (_aiThinking || _board.IsOver || _board.ToMove != Player.Red) return;
        PlayMove(col);
    }

    void PlayMove(int col)
    {
        _board.Play(col);
        _view.SetBoard(_board, true);
        UpdateStatus();

        if (!_board.IsOver && _board.ToMove == Player.Yellow)
        {
            _aiThinking = true;
            _view.InputEnabled = false;
            _ai.Start(_board, new SearchLimits(1000));   // pretraga u pozadinskoj niti
        }
    }

    // Svaki frejm: da li je AI javio nešto?
    public override void _Process(double delta)
    {
        while (_ai.TryGet(out var info))
        {
            if (!info.IsFinal)
            {
                _status.Text = $"AI razmišlja… dubina {info.Depth}, ocena {Score.Format(info.ScoreRed)}";
                continue;
            }
            _aiThinking = false;
            _view.InputEnabled = true;
            if (info.BestMove >= 0) PlayMove(info.BestMove);
        }
    }

    void NewGame()
    {
        _ai.Stop();
        while (_board.MoveCount > 0) _board.Undo();
        _aiThinking = false;
        _view.InputEnabled = true;
        _view.SetBoard(_board, false);
        UpdateStatus();
    }

    void Undo()
    {
        if (_aiThinking || _board.MoveCount < 2) return;
        _board.Undo();
        _board.Undo();
        _view.SetBoard(_board, false);
        UpdateStatus();
    }

    void UpdateStatus()
    {
        _status.Text = _board.Result switch
        {
            GameResult.RedWins => "Pobedio si!",
            GameResult.YellowWins => "AI je pobedio.",
            GameResult.Draw => "Nerešeno.",
            _ => _board.ToMove == Player.Red ? "Tvoj potez (crveni)" : "AI je na potezu…",
        };
    }

    // Kad ekran nestane, zaustavi pozadinsku nit.
    public override void _ExitTree() => _ai.Dispose();
}
