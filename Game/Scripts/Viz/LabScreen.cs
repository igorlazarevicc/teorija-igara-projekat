using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using C4.Core;
using C4.Core.AI;
using C4.Core.Lab;
using C4.Game.Ui;
using C4.Game.Views;
using Godot;

namespace C4.Game.Viz;

// Algoritam lab: ista pozicija, ista dubina, različiti algoritmi.
// Dokaz da alfa-beta daje ISTU vrednost kao minimax, a obradi mnogo manje čvorova.
public partial class LabScreen : Control
{
    Board _board;
    readonly Board _original;
    BoardView _mini = null!;
    SpinBox _depth = null!;
    Button _run = null!;
    VBoxContainer _rowsBox = null!;
    Label _verdict = null!, _note = null!;

    readonly ConcurrentQueue<(int Gen, LabRow Row)> _incoming = new();
    int _gen;                                   // broj pokretanja: stari rezultati se ignorišu
    readonly List<LabRow> _results = new();
    readonly List<NodeBar> _bars = new();
    Task? _task;
    CancellationTokenSource? _cts;

    public LabScreen() : this(new Board()) { }

    public LabScreen(Board board)
    {
        _original = board.Clone();
        _board = board.Clone();
    }

    public override void _Ready()
    {
        UiKit.FullRect(this);
        AddChild(UiKit.Background(Palette.Bg0));
        var margin = UiKit.FullRect(UiKit.Margin(28, 20));
        AddChild(margin);
        var root = UiKit.VBox(16);
        margin.AddChild(root);

        var top = UiKit.HBox(12);
        top.AddChild(UiKit.Button("‹  Nazad", App.Back, "GhostButton"));
        top.AddChild(UiKit.Title("Algoritam lab"));
        top.AddChild(UiKit.Muted("da li se rešenje MinMax i AlfaBeta algoritma razlikuje?"));
        root.AddChild(top);

        var body = UiKit.HBox(28);
        body.SizeFlagsVertical = SizeFlags.ExpandFill;
        root.AddChild(body);

        // Levo: pozicija i podešavanja
        var left = UiKit.VBox(12);
        left.CustomMinimumSize = new Vector2(300, 0);
        body.AddChild(left);
        left.AddChild(UiKit.Muted("POZICIJA"));
        _mini = new BoardView { InputEnabled = true, ShowColumnScores = false, CustomMinimumSize = new Vector2(300, 260) };
        _mini.ColumnClicked += c => { if (!_board.IsOver) { _board.Play(c); _mini.SetBoard(_board, true); ClearResults(); } };
        left.AddChild(_mini);
        left.AddChild(UiKit.Muted("Klikni na tablu da dodaš potez i napraviš svoju poziciju."));

        var posButtons = UiKit.HBox(8);
        posButtons.AddChild(UiKit.Button("Prazna", () => SetBoard(new Board())));
        posButtons.AddChild(UiKit.Button("Iz partije", () => SetBoard(_original.Clone())));
        posButtons.AddChild(UiKit.Button("Vrati potez", () => { if (_board.MoveCount > 0) { _board.Undo(); _mini.SetBoard(_board, false); ClearResults(); } }));
        left.AddChild(posButtons);

        var depthRow = UiKit.HBox(10);
        depthRow.AddChild(UiKit.Label("Dubina"));
        _depth = new SpinBox { MinValue = 1, MaxValue = 12, Value = 6, FocusMode = FocusModeEnum.None };
        _depth.ValueChanged += _ => UpdateNote();
        depthRow.AddChild(_depth);
        left.AddChild(depthRow);
        _note = UiKit.Muted("");
        _note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        left.AddChild(_note);

        _run = UiKit.Button("Pokreni sve", Run, "PrimaryButton");
        left.AddChild(_run);
        left.AddChild(UiKit.Button("Prikaži stablo (alfa-beta)", () => App.OpenTree(_board, null), "GhostButton"));

        // Desno: tabela rezultata
        var right = UiKit.VBox(10);
        right.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        body.AddChild(right);
        right.AddChild(Row(UiKit.Muted("ALGORITAM"), UiKit.Muted("POTEZ"), UiKit.Muted("VREDNOST"), UiKit.Muted("ČVOROVI (log skala)"), UiKit.Muted("ODSECANJA"), UiKit.Muted("VREME")));
        _rowsBox = UiKit.VBox(8);
        right.AddChild(_rowsBox);
        _verdict = UiKit.Label("", Palette.FontBody);
        _verdict.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        right.AddChild(_verdict);

        _mini.SetBoard(_board, false);
        UpdateNote();
    }

    void SetBoard(Board b)
    {
        _board = b;
        _mini.SetBoard(_board, false);
        ClearResults();
    }

    void UpdateNote()
    {
        int d = (int)_depth.Value;
        _note.Text = d > LabRunner.MaxMinimaxDepth
            ? $"Minimax se preskače iznad dubine {LabRunner.MaxMinimaxDepth}: obilazi SVE čvorove (7^d) i trajao bi predugo."
            : $"Minimax na dubini {d} obilazi do {Math.Pow(7, d):N0} listova.";
    }

    void ClearResults()
    {
        _cts?.Cancel();
        _gen++;
        _task = null;
        _results.Clear();
        _bars.Clear();
        foreach (var c in _rowsBox.GetChildren()) c.QueueFree();
        _verdict.Text = "";
        _run.Disabled = false;
    }

    void Run()
    {
        if (_board.IsOver) { _verdict.Text = "Partija je završena u ovoj poziciji: nema šta da se traži."; return; }
        ClearResults();
        var board = _board.Clone();
        int depth = (int)_depth.Value;
        var cts = new CancellationTokenSource();
        _cts = cts;
        int gen = _gen;
        _run.Disabled = true;
        _verdict.Text = "Računam…";
        _task = Task.Run(() =>
        {
            foreach (var row in LabRunner.Run(board, depth, cts.Token))
            {
                if (cts.IsCancellationRequested) return;
                _incoming.Enqueue((gen, row));
            }
        }, cts.Token);
    }

    public override void _Process(double delta)
    {
        while (_incoming.TryDequeue(out var item))
            if (item.Gen == _gen) AddResult(item.Row);
        if (_task is { IsCompleted: true })
        {
            _task = null;
            _run.Disabled = false;
            ShowVerdict();
        }
    }

    void AddResult(LabRow r)
    {
        _results.Add(r);
        var name = UiKit.VBox(0);
        name.AddChild(UiKit.Label(r.Name));
        name.AddChild(UiKit.Muted(r.Note));
        var bar = new NodeBar(r.Nodes);
        _bars.Add(bar);
        _rowsBox.AddChild(Row(name, UiKit.Mono($"{r.BestCol + 1}"), UiKit.Mono(Score.Format(r.ScoreRed)), bar,
                              UiKit.Mono(r.Cutoffs > 0 ? $"{r.Cutoffs:N0}" : "—"), UiKit.Mono($"{r.Ms} ms")));
        long max = _results.Max(x => x.Nodes);
        foreach (var b in _bars) b.SetMax(max);
    }

    void ShowVerdict()
    {
        if (_results.Count == 0) return;
        bool sameValue = _results.All(r => r.ScoreRed == _results[0].ScoreRed);
        bool sameMove = _results.All(r => r.BestCol == _results[0].BestCol);
        var first = _results[0];
        var last = _results[^1];
        double pct = 100.0 * last.Nodes / Math.Max(1, first.Nodes);

        string text = sameValue
            ? $"✓ Ista vrednost ({Score.Format(first.ScoreRed)}) kod svih algoritama. Odsecanje ne menja rezultat, samo preskače grane koje ne mogu da promene odluku."
            : "× Vrednosti se razlikuju — ovo NE bi smelo da se desi. Proveri implementaciju!";
        if (sameValue && !sameMove)
            text += " Potez se razlikuje jer više poteza ima ISTU vrednost, a algoritmi ih ispituju drugim redom.";
        text += $"\n{last.Name.TrimStart('+', ' ')} je obradio {pct:0.###} % čvorova koje je obradio {first.Name.ToLower()}.";
        _verdict.Text = text;
        _verdict.AddThemeColorOverride("font_color", sameValue ? Palette.Good : Palette.Bad);
    }

    static HBoxContainer Row(Control name, Control move, Control value, Control nodes, Control cuts, Control time)
    {
        var row = UiKit.HBox(14);
        name.CustomMinimumSize = new Vector2(230, 0);
        move.CustomMinimumSize = new Vector2(60, 0);
        value.CustomMinimumSize = new Vector2(80, 0);
        nodes.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cuts.CustomMinimumSize = new Vector2(100, 0);
        time.CustomMinimumSize = new Vector2(80, 0);
        foreach (var c in new[] { name, move, value, nodes, cuts, time }) row.AddChild(c);
        return row;
    }

    public override void _ExitTree() => _cts?.Cancel();

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.L })
        {
            App.Back();
            GetViewport().SetInputAsHandled();
        }
    }
}
