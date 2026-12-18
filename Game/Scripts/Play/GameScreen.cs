using System;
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

namespace C4.Game.Play;

// Glavni ekran igre: tabla, eval bar, panel sa razmišljanjem AI-ja, lista poteza, kraj partije, analiza.
//
// Tok jednog poteza:
//   StartTurn()  -> ako igra AI: pokreni pretragu u pozadini; ako igra čovek: (opciono) analiziraj poziciju
//   _Process()   -> svaki frejm čita izveštaje pretrage i osvežava prikaz
//   konačan izveštaj AI-ja -> _pendingMove -> PlayMove() kad animacija prethodnog diska završi
//   klik čoveka -> PlayMove()
public partial class GameScreen : Control
{
    // Događaji ka ostatku aplikacije (povezuje ih App u Fazi 5 i 6).
    public event Action? ExitRequested;
    public event Action<Board, Action>? TreeRequested;   // tabla + šta uraditi kad se stablo zatvori
    public event Action<Board, Action>? LabRequested;

    readonly GameConfig _cfg;
    readonly Board _board = new();
    readonly Random _rng = new();

    // Pretraga
    readonly Dictionary<Player, Searcher> _aiSearchers = new();
    Searcher _analysisSearcher = null!;
    SearchManager _search = null!;
    bool _searchIsAiMove;
    ulong _thinkStartMs;
    int _pendingMove = -1;
    double _pendingAt;
    bool _paused;

    // Ocena posle svakog broja poteza (indeks = MoveCount), iz ugla crvenog
    readonly List<int?> _evals = new() { null };

    // Analiza partije (radi u pozadini)
    List<MoveReview>? _reviews;
    Task<List<MoveReview>>? _analysisTask;
    CancellationTokenSource? _analysisCts;
    volatile float _analysisProgress;

    // Pregled starih pozicija posle kraja partije (-1 = gledamo poslednju)
    int _viewPly = -1;

    // UI
    BoardView _view = null!;
    EvalBar _evalBar = null!;
    EnginePanel _engine = null!;
    EvalGraph _graph = null!;
    MoveListView _moves = null!;
    EndOverlay _end = null!;
    Control _pauseOverlay = null!, _enginePage = null!, _gamePage = null!;
    Button _engineTab = null!, _gameTab = null!, _playNow = null!, _undo = null!, _rematch = null!, _treeBtn = null!, _labBtn = null!;
    Label _status = null!, _moveNo = null!;
    Dot _statusDot = null!;
    ProgressBar _thinkBar = null!;

    public GameScreen() : this(GameConfig.Default) { }   // Godot zahteva konstruktor bez parametara

    public GameScreen(GameConfig cfg) => _cfg = cfg;

    public override void _Ready()
    {
        UiKit.FullRect(this);
        BuildSearchers();
        BuildUi();
        NewGame();
    }

    public override void _ExitTree()
    {
        _search.Dispose();
        _analysisCts?.Cancel();
    }

    // ===================== Pretraga =====================

    void BuildSearchers()
    {
        foreach (var side in new[] { Player.Red, Player.Yellow })
        {
            if (_cfg.AiFor(side) is not { } p) continue;
            bool exactRoot = _cfg.ShowThinking || p.BlunderChance > 0;  // ocene kolona i/ili greške traže sve kolone
            _aiSearchers[side] = new Searcher(p.Weights, new SearchOptions { ExactRootScores = exactRoot });
        }
        // Kad je čovek na potezu, "engine u pozadini" analizira poziciju (ako je razmišljanje uključeno).
        _analysisSearcher = new Searcher(options: new SearchOptions { ExactRootScores = true, TTLog2 = 19 });
        _search = new SearchManager(_analysisSearcher);
    }

    void StartTurn()
    {
        if (_paused || _board.IsOver) return;
        var side = _board.ToMove;
        _searchIsAiMove = false;

        if (_cfg.AiFor(side) is { } p)
        {
            _search.Searcher = _aiSearchers[side];
            _search.Start(_board, new SearchLimits(_cfg.TimeMs, p.MaxDepth));
            _searchIsAiMove = true;
            _thinkStartMs = Time.GetTicksMsec();
        }
        else if (_cfg.ShowThinking)
        {
            _search.Searcher = _analysisSearcher;
            _search.Start(_board, new SearchLimits(30_000));
        }
        else
        {
            _search.Stop();
        }
        if (_cfg.ShowThinking) _engine.Clear();
        UpdateUi();
    }

    public override void _Process(double delta)
    {
        while (_search.TryGet(out var info)) OnSearchInfo(info);

        // AI je izabrao potez: odigraj ga kad prethodni disk završi pad
        if (_pendingMove >= 0 && !_view.Animating && NowSec() >= _pendingAt && !_paused)
        {
            int move = _pendingMove;
            _pendingMove = -1;
            PlayMove(move);
        }

        if (_searchIsAiMove && _search.IsRunning)
            _thinkBar.Value = Math.Min(1.0, (Time.GetTicksMsec() - _thinkStartMs) / (double)_cfg.TimeMs);

        PollAnalysis();
    }

    void OnSearchInfo(SearchInfo info)
    {
        if (info.Error is not null)
        {
            GD.PushError("Greška u pretrazi: " + info.Error);
            _status.Text = "Greška u pretrazi (vidi Output)";
        }

        if (info.Depth > 0)
        {
            _evals[_board.MoveCount] = info.ScoreRed;
            if (_cfg.ShowThinking && _viewPly < 0)
            {
                _evalBar.SetScore(info.ScoreRed);
                _engine.SetInfo(info);
                _view.SetColumnScores(info.RootScores);
                _view.SetGhosts(info.Pv);
            }
            if (_searchIsAiMove) _status.Text = $"{_cfg.NameOf(_board.ToMove)} razmišlja…  dubina {info.Depth}";
            _graph.SetData(_evals, _reviews, _board.MoveCount);   // lista poteza se osvežava tek posle poteza
        }

        if (info.IsFinal && _searchIsAiMove)
        {
            var p = _cfg.AiFor(_board.ToMove)!;
            int move = MoveChooser.Choose(info, p, _rng);
            if (move < 0 || !_board.CanPlay(move)) move = Moves.CenterOrder.First(_board.CanPlay);
            _pendingMove = move;
            // U AI vs AI potezi ne smeju da "lete": bar 0,6 s po potezu, da bi moglo da se prati
            double minThink = _cfg.Mode == GameMode.AiVsAi ? 0.6 : 0.15;
            _pendingAt = _thinkStartMs / 1000.0 + minThink;
            _searchIsAiMove = false;
            _thinkBar.Value = 1;
        }
    }

    static double NowSec() => Time.GetTicksMsec() / 1000.0;

    // ===================== Potezi =====================

    void OnColumnClicked(int col)
    {
        if (!CanHumanPlay()) return;
        if (!_board.CanPlay(col)) { _view.Shake(col); return; }
        PlayMove(col);
    }

    bool CanHumanPlay() =>
        !_paused && !_board.IsOver && _cfg.IsHuman(_board.ToMove) && _pendingMove < 0 && !_view.Animating && _viewPly < 0;

    void PlayMove(int col)
    {
        int row = _board.ColumnHeight(col);
        _board.Play(col);
        _evals.Add(_evals[^1]);                                  // privremeno: dok ne stigne nova ocena
        Sfx.Play(this, "drop", 0.9f + 0.05f * (Board.Height - row));

        _view.ClearOverlays();
        _view.SetBoard(_board, animate: true);

        if (_board.IsOver) OnGameOver();
        else StartTurn();
    }

    void PlayNow()
    {
        if (_searchIsAiMove) _search.PlayNow();
    }

    void Undo()
    {
        if (_cfg.Mode == GameMode.AiVsAi || _board.MoveCount == 0) return;
        _search.Stop();
        _pendingMove = -1;
        CancelAnalysis();
        _reviews = null;
        _viewPly = -1;
        _end.Visible = false;

        // Vraćaj dok ponovo ne bude čovek na potezu (protiv AI-ja to su obično 2 poteza).
        do _board.Undo();
        while (_board.MoveCount > 0 && !_cfg.IsHuman(_board.ToMove));

        _evals.RemoveRange(_board.MoveCount + 1, _evals.Count - _board.MoveCount - 1);
        _view.ClearOverlays();
        _view.SetBoard(_board, animate: false);
        StartTurn();
    }

    void NewGame()
    {
        _search.Stop();
        CancelAnalysis();
        while (_board.MoveCount > 0) _board.Undo();
        foreach (var s in _aiSearchers.Values) s.Reset();
        _analysisSearcher.Reset();
        _evals.Clear();
        _evals.Add(null);
        _reviews = null;
        _viewPly = -1;
        _pendingMove = -1;
        _paused = false;
        _pauseOverlay.Visible = false;
        _end.Visible = false;
        _evalBar.ResetBar();
        _view.ClearOverlays();
        _view.SetBoard(_board, animate: false);
        StartTurn();
    }

    void TogglePause()
    {
        if (_board.IsOver) return;
        _paused = !_paused;
        _pauseOverlay.Visible = _paused;
        if (_paused)
        {
            _search.Stop();
            _pendingMove = -1;
            _searchIsAiMove = false;
            UpdateUi();
        }
        else StartTurn();
    }

    // ===================== Kraj partije i analiza =====================

    void OnGameOver()
    {
        _search.Stop();
        _searchIsAiMove = false;
        var result = _board.Result;
        _evals[_board.MoveCount] = result switch
        {
            GameResult.RedWins => Score.Win,
            GameResult.YellowWins => -Score.Win,
            _ => 0,
        };
        if (_cfg.ShowThinking) _evalBar.SetScore(_evals[_board.MoveCount]!.Value);

        string title;
        Color color;
        if (result == GameResult.Draw) { title = "Nerešeno"; color = Palette.TextHi; Sfx.Play(this, "draw"); }
        else
        {
            var winner = result == GameResult.RedWins ? Player.Red : Player.Yellow;
            color = Palette.Of(winner);
            bool humanWon = _cfg.Mode == GameMode.HumanVsAi && _cfg.IsHuman(winner);
            bool humanLost = _cfg.Mode == GameMode.HumanVsAi && !_cfg.IsHuman(winner);
            title = humanWon ? "Pobeda!" : humanLost ? $"{_cfg.NameOf(winner)} pobeđuje" : $"{winner.Name()} pobeđuje";
            Sfx.Play(this, humanLost ? "lose" : "win");
        }
        string subtitle = $"posle {_board.MoveCount} poteza" + (result == GameResult.Draw ? " · tabla je puna" : " · " + LineKind());
        _end.ShowResult(title, subtitle, color, animate: !Settings.Current.ReducedMotion);
        UpdateUi();
    }

    // Kakva je pobednička linija: vodoravna, uspravna ili dijagonalna.
    string LineKind()
    {
        foreach (var p in new[] { Player.Red, Player.Yellow })
        {
            ulong cells = _board.WinningCells(p);
            if (cells == 0) continue;
            int low = System.Numerics.BitOperations.TrailingZeroCount(cells);
            ulong rest = cells & (cells - 1);
            int step = System.Numerics.BitOperations.TrailingZeroCount(rest) - low;
            return step switch { 1 => "uspravno", Board.H1 => "vodoravno", _ => "dijagonalno" };
        }
        return "";
    }

    void StartAnalysis()
    {
        if (_analysisTask is not null || !_board.IsOver) return;
        var moves = _board.History;
        var cts = new CancellationTokenSource();
        _analysisCts = cts;
        _analysisProgress = 0;
        _end.SetProgress(0);
        _analysisTask = Task.Run(() => GameAnalyzer.Analyze(moves, 250, cts.Token, (i, n) => _analysisProgress = (float)i / n));
    }

    void PollAnalysis()
    {
        if (_analysisTask is null) return;
        _end.SetProgress(_analysisProgress);
        if (!_analysisTask.IsCompleted) return;

        if (_analysisTask.IsCompletedSuccessfully)
        {
            _reviews = _analysisTask.Result;
            // Ocene iz analize su preciznije; poslednja pozicija zadržava rezultat partije.
            for (int i = 0; i + 1 < _board.MoveCount && i < _reviews.Count; i++)
                _evals[i + 1] = _reviews[i].ScoreRedAfter;
            _end.SetKeyMoment(KeyMomentText());
            ShowGamePage();
        }
        _end.SetProgress(null);
        _analysisTask = null;
        _analysisCts = null;
        RefreshGraphAndMoves();
    }

    string KeyMomentText()
    {
        var worst = _reviews?.Where(r => r.Mark is MoveMark.Mistake or MoveMark.Inaccuracy).MaxBy(r => r.Loss);
        if (worst is null) return "Analiza: nijedna ozbiljna greška. Odlično odigrano!";
        return $"Ključni momenat: potez {worst.Ply + 1}. {_cfg.NameOf(worst.Mover)} je igrao kolonu {worst.Played + 1}, " +
               $"a bolje je bilo {worst.BestMove + 1}. Klikni na potez u listi da vidiš poziciju.";
    }

    void CancelAnalysis()
    {
        _analysisCts?.Cancel();
        _analysisTask = null;
        _analysisCts = null;
        _end.SetProgress(null);
    }

    // Posle kraja partije: prikaži poziciju posle `ply` poteza.
    void ShowPly(int ply)
    {
        if (!_board.IsOver) return;
        ply = Math.Clamp(ply, 0, _board.MoveCount);
        _viewPly = ply == _board.MoveCount ? -1 : ply;
        _end.Visible = false;

        var b = new Board();
        foreach (int c in _board.History.Take(ply)) b.Play(c);
        _view.ClearOverlays();
        _view.SetBoard(b, animate: false);

        // Ako je potez iz ove pozicije bio loš, pokaži bolji
        if (_reviews is not null && ply < _reviews.Count && _reviews[ply].Mark is MoveMark.Mistake or MoveMark.Inaccuracy)
            _view.SetHint(_reviews[ply].BestMove);
        UpdateUi();
    }

    // ===================== Stablo i Lab =====================

    Board CurrentlyShownBoard()
    {
        if (_viewPly < 0) return _board.Clone();
        var b = new Board();
        foreach (int c in _board.History.Take(_viewPly)) b.Play(c);
        return b;
    }

    void OpenOverlayScreen(Action<Board, Action>? request)
    {
        if (request is null) return;
        _search.Stop();
        _pendingMove = -1;
        _searchIsAiMove = false;
        request(CurrentlyShownBoard(), () => StartTurn());   // po povratku nastavi partiju
    }

    // ===================== Tastatura =====================

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        switch (k.Keycode)
        {
            case >= Key.Key1 and <= Key.Key7: OnColumnClicked((int)(k.Keycode - Key.Key1)); break;
            case Key.Space: PlayNow(); break;
            case Key.Backspace: Undo(); break;
            case Key.Z when k.CtrlPressed: Undo(); break;
            case Key.Escape: TogglePause(); break;
            case Key.T: OpenOverlayScreen(TreeRequested); break;
            case Key.L: OpenOverlayScreen(LabRequested); break;
            case Key.R when _board.IsOver: NewGame(); break;
            case Key.Left when _board.IsOver: ShowPly((_viewPly < 0 ? _board.MoveCount : _viewPly) - 1); break;
            case Key.Right when _board.IsOver: ShowPly((_viewPly < 0 ? _board.MoveCount : _viewPly) + 1); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }

    // ===================== Prikaz =====================

    void UpdateUi()
    {
        int shownMoves = _viewPly < 0 ? _board.MoveCount : _viewPly;
        _moveNo.Text = _viewPly < 0 ? $"potez {_board.MoveCount + (_board.IsOver ? 0 : 1)}" : $"pregled: posle {shownMoves}. poteza";

        var side = _board.ToMove;
        _statusDot.Color = _board.IsOver ? Palette.TextLo : Palette.Of(side);
        if (_board.IsOver) _status.Text = "Partija je završena  ·  ← → pregled poteza  ·  R revanš";
        else if (_paused) _status.Text = "Pauza";
        else if (_cfg.IsHuman(side))
            _status.Text = _cfg.Mode == GameMode.HumanVsHuman ? $"Na potezu: {_cfg.NameOf(side)} ({side.Name().ToLower()})" : "Tvoj potez";
        else _status.Text = $"{_cfg.NameOf(side)} razmišlja…";

        _thinkBar.Visible = _cfg.AiFor(side) is not null && !_board.IsOver;
        if (!_searchIsAiMove && _pendingMove < 0) _thinkBar.Value = 0;

        _playNow.Disabled = !(_cfg.AiFor(side) is not null && !_board.IsOver);
        _undo.Disabled = _cfg.Mode == GameMode.AiVsAi || _board.MoveCount == 0;
        _rematch.Visible = _board.IsOver;
        _treeBtn.Visible = TreeRequested is not null;
        _labBtn.Visible = LabRequested is not null;

        _view.InputEnabled = _cfg.IsHuman(side) && !_board.IsOver && !_paused && _viewPly < 0;
        _view.ReducedMotion = Settings.Current.ReducedMotion;
        _view.ColorBlindMarks = Settings.Current.ColorBlindMarks;
        if (Settings.Current.ShowThreats && _viewPly < 0 && !_board.IsOver)
            _view.SetThreats(Evaluator.ThreatCells(_board, Player.Red), Evaluator.ThreatCells(_board, Player.Yellow));

        RefreshGraphAndMoves();
    }

    void RefreshGraphAndMoves()
    {
        int selected = _viewPly < 0 ? _board.MoveCount : _viewPly;
        _graph.SetData(_evals, _reviews, selected);
        _moves.SetMoves(_board.History, _evals, _reviews, _viewPly < 0 ? -1 : _viewPly);
    }

    void ShowEnginePage() { _engineTab.ButtonPressed = true; _enginePage.Visible = true; _gamePage.Visible = false; }
    void ShowGamePage() { _gameTab.ButtonPressed = true; _enginePage.Visible = false; _gamePage.Visible = true; }

    void BuildUi()
    {
        AddChild(UiKit.Background(Palette.Bg0));
        var margin = UiKit.FullRect(UiKit.Margin(20, 16));
        AddChild(margin);
        var root = UiKit.VBox(14);
        margin.AddChild(root);

        // --- Gornja traka: meni, igrači, broj poteza, pauza ---
        var top = UiKit.HBox(12);
        root.AddChild(top);
        top.AddChild(UiKit.Button("‹  Meni", () => ExitRequested?.Invoke(), "GhostButton"));
        top.AddChild(new Dot(Palette.Red, 14));
        top.AddChild(UiKit.Label(_cfg.NameOf(Player.Red), Palette.FontLarge));
        top.AddChild(UiKit.Muted("protiv"));
        top.AddChild(new Dot(Palette.Yellow, 14));
        top.AddChild(UiKit.Label(_cfg.NameOf(Player.Yellow), Palette.FontLarge));
        if (_cfg.Mode != GameMode.HumanVsHuman) top.AddChild(UiKit.Muted($"·  {_cfg.TimeMs / 1000.0:0.0} s po potezu"));
        top.AddChild(UiKit.Spacer());
        _moveNo = UiKit.Muted("");
        top.AddChild(_moveNo);
        top.AddChild(UiKit.Button("Pauza  (Esc)", TogglePause, "GhostButton"));

        // --- Sredina: eval bar | tabla | panel ---
        var middle = UiKit.HBox(18);
        middle.SizeFlagsVertical = SizeFlags.ExpandFill;
        root.AddChild(middle);

        _evalBar = new EvalBar { Visible = _cfg.ShowThinking };
        middle.AddChild(_evalBar);

        _view = new BoardView { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        _view.ShowColumnScores = _cfg.ShowThinking;
        _view.ColumnClicked += OnColumnClicked;
        middle.AddChild(_view);

        var side = new PanelContainer { CustomMinimumSize = new Vector2(370, 0) };
        middle.AddChild(side);
        var sideBox = UiKit.VBox(12);
        side.AddChild(sideBox);

        var tabs = UiKit.HBox(6);
        var group = new ButtonGroup();
        _engineTab = new Button { Text = "Engine", ToggleMode = true, ButtonGroup = group, FocusMode = FocusModeEnum.None, ThemeTypeVariation = "GhostButton", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _gameTab = new Button { Text = "Partija", ToggleMode = true, ButtonGroup = group, FocusMode = FocusModeEnum.None, ThemeTypeVariation = "GhostButton", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _engineTab.Pressed += ShowEnginePage;
        _gameTab.Pressed += ShowGamePage;
        tabs.AddChild(_engineTab);
        tabs.AddChild(_gameTab);
        sideBox.AddChild(tabs);

        _engine = new EnginePanel { SizeFlagsVertical = SizeFlags.ExpandFill };
        _enginePage = _engine;
        sideBox.AddChild(_engine);

        var gamePage = UiKit.VBox(10);
        gamePage.SizeFlagsVertical = SizeFlags.ExpandFill;
        _gamePage = gamePage;
        _graph = new EvalGraph();
        _graph.PlyClicked += ShowPly;
        gamePage.AddChild(_graph);
        _moves = new MoveListView();
        _moves.PlyClicked += ShowPly;
        gamePage.AddChild(_moves);
        sideBox.AddChild(gamePage);

        // --- Donja traka: status i dugmad ---
        var bottom = UiKit.HBox(12);
        root.AddChild(bottom);
        _statusDot = new Dot(Palette.Red, 12);
        bottom.AddChild(_statusDot);
        _status = UiKit.Label("");
        bottom.AddChild(_status);
        _thinkBar = new ProgressBar { MinValue = 0, MaxValue = 1, Step = 0.001, ShowPercentage = false, CustomMinimumSize = new Vector2(140, 6), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        bottom.AddChild(_thinkBar);
        bottom.AddChild(UiKit.Spacer());
        _treeBtn = UiKit.Button("Stablo  (T)", () => OpenOverlayScreen(TreeRequested), "GhostButton");
        _labBtn = UiKit.Button("Lab  (L)", () => OpenOverlayScreen(LabRequested), "GhostButton");
        _undo = UiKit.Button("Vrati  (⌫)", Undo, "GhostButton");
        _playNow = UiKit.Button("Igraj sad  (Space)", PlayNow);
        _rematch = UiKit.Button("Revanš", NewGame, "PrimaryButton");
        foreach (var b in new[] { _treeBtn, _labBtn, _undo, _playNow, _rematch }) bottom.AddChild(b);

        // --- Prekrivači ---
        _end = new EndOverlay();
        _end.AnalyzeClicked += StartAnalysis;
        _end.RematchClicked += NewGame;
        _end.MenuClicked += () => ExitRequested?.Invoke();
        AddChild(_end);

        var pause = UiKit.FullRect(new Control { Visible = false, MouseFilter = MouseFilterEnum.Stop });
        pause.AddChild(UiKit.Background(new Color(0, 0, 0, 0.6f)));
        var pauseCenter = UiKit.FullRect(new CenterContainer());
        pause.AddChild(pauseCenter);
        var pauseCard = new PanelContainer();
        pauseCenter.AddChild(pauseCard);
        var pauseBox = UiKit.VBox(12);
        pauseCard.AddChild(pauseBox);
        pauseBox.AddChild(UiKit.Title("Pauza"));
        pauseBox.AddChild(UiKit.Button("Nastavi  (Esc)", TogglePause, "PrimaryButton"));
        pauseBox.AddChild(UiKit.Button("Nova partija", NewGame));
        pauseBox.AddChild(UiKit.Button("Glavni meni", () => ExitRequested?.Invoke(), "GhostButton"));
        _pauseOverlay = pause;
        AddChild(pause);

        _engine.SetThinkingVisible(_cfg.ShowThinking);
        var opponent = _cfg.Mode switch
        {
            GameMode.HumanVsAi => _cfg.AiFor(_cfg.HumanColor.Other()),
            GameMode.AiVsAi => null,
            _ => null,
        };
        if (opponent is not null) _engine.SetOpponent($"Protivnik: {opponent.Name}", opponent.Description);
        else if (_cfg.Mode == GameMode.AiVsAi) _engine.SetOpponent($"{_cfg.RedAi.Name} protiv {_cfg.YellowAi.Name}", "Pauza: Esc. Usred razmišljanja: Space.");
        else _engine.SetOpponent("Dva igrača", "Engine u pozadini ocenjuje poziciju dok razmišljate.");
        ShowEnginePage();
    }
}
