using C4.Core;
using C4.Core.AI;
using C4.Game.Ui;
using C4.Game.Views;
using Godot;

namespace C4.Game.Screens;

// Glavni meni. Desno se u pozadini igra tiha partija dva slaba AI-ja, da ekran "živi".
public partial class MainMenu : Control
{
    readonly Board _demo = new();
    readonly SearchManager _demoAi = new(new Searcher(options: new SearchOptions { UseTT = false, ExactRootScores = true }));
    BoardView _demoView = null!;
    double _nextMoveAt;
    bool _searching;

    public override void _Ready()
    {
        UiKit.FullRect(this);
        AddChild(UiKit.Background(Palette.Bg0));

        var margin = UiKit.FullRect(UiKit.Margin(72, 56));
        AddChild(margin);
        var row = UiKit.HBox(48);
        margin.AddChild(row);

        // Levo: naslov i dugmad
        var left = UiKit.VBox(14);
        left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        left.Alignment = BoxContainer.AlignmentMode.Center;
        row.AddChild(left);

        var dots = UiKit.HBox(8);
        foreach (var p in new[] { Player.Red, Player.Yellow, Player.Red, Player.Yellow })
            dots.AddChild(new Dot(Palette.Of(p), 18));
        left.AddChild(dots);

        var title = UiKit.Label("ČETIRI U RED", Palette.FontHero);
        title.AddThemeFontOverride("font", Palette.UiBold);
        left.AddChild(title);
        left.AddChild(UiKit.Label("vidi kako mašina razmišlja", Palette.FontLarge, Palette.TextLo));
        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 24) });

        AddMenuButton(left, "Igraj protiv AI", () => App.ShowNewGame(0), primary: true);
        AddMenuButton(left, "Dva igrača", () => App.ShowNewGame(1));
        AddMenuButton(left, "AI protiv AI", () => App.ShowNewGame(2));
        AddMenuButton(left, "Algoritam lab", () => App.OpenLab(new Board()));   // FAZA 6
        AddMenuButton(left, "Podešavanja", App.ShowSettings);
        AddMenuButton(left, "Izlaz", () => GetTree().Quit());

        left.AddChild(new Control { CustomMinimumSize = new Vector2(0, 24) });
        left.AddChild(UiKit.Muted("Elfak · Teorija igara · minimax, alfa-beta, iterative deepening"));

        // Desno: demo tabla
        _demoView = new BoardView
        {
            InputEnabled = false,
            ShowColumnScores = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            Modulate = new Color(1, 1, 1, 0.85f),
        };
        row.AddChild(_demoView);
        _demoView.SetBoard(_demo, false);
        _nextMoveAt = Now() + 0.8;
    }

    // Zgodno za pravljenje dugmadi istog izgleda
    void AddMenuButton(VBoxContainer parent, string text, System.Action action, bool primary = false)
    {
        var b = UiKit.Button(text, () => { Sfx.Play(this, "click"); action(); }, primary ? "PrimaryButton" : "");
        b.CustomMinimumSize = new Vector2(320, 48);
        b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        b.Alignment = HorizontalAlignment.Left;
        parent.AddChild(b);
    }

    public override void _Process(double delta)
    {
        // Demo partija: kad je gotova, posle pauze kreće ispočetka
        if (_demo.IsOver)
        {
            if (Now() < _nextMoveAt) return;
            while (_demo.MoveCount > 0) _demo.Undo();
            _demoView.SetBoard(_demo, false);
            _nextMoveAt = Now() + 0.8;
            return;
        }

        if (!_searching && Now() >= _nextMoveAt && !_demoView.Animating)
        {
            _demoAi.Start(_demo, new SearchLimits(60, MaxDepth: 4));
            _searching = true;
        }

        while (_demoAi.TryGet(out var info))
        {
            if (!info.IsFinal) continue;
            _searching = false;
            if (info.BestMove < 0) continue;
            // Malo nasumičnosti da svaka demo partija bude drugačija
            int move = MoveChooser.Choose(info, Personality.Pripravnik with { BlunderChance = 0.5, BlunderMargin = 400 }, System.Random.Shared);
            _demo.Play(move);
            _demoView.SetBoard(_demo, true);
            _nextMoveAt = Now() + (_demo.IsOver ? 2.5 : 0.7);
        }
    }

    static double Now() => Time.GetTicksMsec() / 1000.0;

    public override void _ExitTree() => _demoAi.Dispose();
}
