using System;
using System.Collections.Generic;
using System.Linq;
using C4.Core;
using C4.Core.AI;
using C4.Game.Play;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Screens;

// Izbor režima, protivnika, boje, vremena i prikaza razmišljanja. Sve na jednom ekranu.
public partial class NewGameScreen : Control
{
    int _mode;                                     // 0 protiv AI, 1 dva igrača, 2 AI protiv AI
    readonly List<Button> _modeButtons = new();
    readonly List<PersonalityCard> _opponentCards = new(), _redCards = new(), _yellowCards = new();
    readonly List<Button> _colorButtons = new();
    Control _opponentSection = null!, _aiVsAiSection = null!, _colorSection = null!, _timeSection = null!;
    HSlider _time = null!;
    Label _timeLabel = null!;
    CheckButton _thinking = null!;

    public NewGameScreen() : this(0) { }

    public NewGameScreen(int mode) => _mode = mode;

    public override void _Ready()
    {
        var s = Settings.Current;
        UiKit.FullRect(this);
        AddChild(UiKit.Background(Palette.Bg0));

        var margin = UiKit.FullRect(UiKit.Margin(56, 36));
        AddChild(margin);
        var root = UiKit.VBox(18);
        margin.AddChild(root);

        // Naslov + izbor režima
        var header = UiKit.HBox(16);
        header.AddChild(UiKit.Title("Nova partija"));
        header.AddChild(UiKit.Spacer());
        var modeGroup = new ButtonGroup();
        string[] modeNames = ["Protiv AI", "Dva igrača", "AI protiv AI"];
        for (int i = 0; i < modeNames.Length; i++)
        {
            int m = i;
            var b = new Button { Text = modeNames[i], ToggleMode = true, ButtonGroup = modeGroup, FocusMode = FocusModeEnum.None, ThemeTypeVariation = "GhostButton" };
            b.Pressed += () => { _mode = m; UpdateSections(); };
            header.AddChild(b);
            _modeButtons.Add(b);
        }
        root.AddChild(header);

        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        root.AddChild(scroll);
        var content = UiKit.VBox(22);
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(content);

        // Protivnik (protiv AI)
        _opponentSection = Section(content, "Protivnik", CardRow(_opponentCards, s.LastOpponent, p => _time.Value = p.TimeMs / 1000.0));

        // AI protiv AI: dva reda kartica
        var aiBox = UiKit.VBox(10);
        aiBox.AddChild(RowLabel(Player.Red, "Crveni (igra prvi)"));
        aiBox.AddChild(CardRow(_redCards, s.LastRedAi, null));
        aiBox.AddChild(RowLabel(Player.Yellow, "Žuti"));
        aiBox.AddChild(CardRow(_yellowCards, s.LastYellowAi, null));
        _aiVsAiSection = Section(content, "Ko igra", aiBox);

        // Boja
        var colorRow = UiKit.HBox(10);
        var colorGroup = new ButtonGroup();
        string[] colorNames = ["Crveni — igraš prvi", "Žuti — igraš drugi", "Nasumično"];
        for (int i = 0; i < colorNames.Length; i++)
        {
            var b = new Button { Text = colorNames[i], ToggleMode = true, ButtonGroup = colorGroup, FocusMode = FocusModeEnum.None, ButtonPressed = i == s.LastColor };
            colorRow.AddChild(b);
            _colorButtons.Add(b);
        }
        _colorSection = Section(content, "Igraš kao", colorRow);

        // Vreme po potezu
        var timeRow = UiKit.HBox(14);
        _time = new HSlider { MinValue = 0.2, MaxValue = 5.0, Step = 0.1, Value = s.LastTimeMs / 1000.0, CustomMinimumSize = new Vector2(360, 24), FocusMode = FocusModeEnum.None };
        _timeLabel = UiKit.Mono("");
        _time.ValueChanged += v => _timeLabel.Text = $"{v:0.0} s";
        _timeLabel.Text = $"{_time.Value:0.0} s";
        timeRow.AddChild(_time);
        timeRow.AddChild(_timeLabel);
        _timeSection = Section(content, "Vreme po potezu (AI)", timeRow);

        // Prikaz razmišljanja
        _thinking = new CheckButton { Text = "Prikaži kako AI razmišlja (eval bar, linije, ocene kolona)", ButtonPressed = s.LastShowThinking, FocusMode = FocusModeEnum.None };
        Section(content, "Analiza", _thinking);

        // Dugmad
        var buttons = UiKit.HBox(12);
        buttons.AddChild(UiKit.Button("‹  Nazad", App.ShowMenu, "GhostButton"));
        buttons.AddChild(UiKit.Spacer());
        var play = UiKit.Button("Igraj", Start, "PrimaryButton");
        play.CustomMinimumSize = new Vector2(180, 46);
        buttons.AddChild(play);
        root.AddChild(buttons);

        _modeButtons[_mode].ButtonPressed = true;
        UpdateSections();
    }

    // Naslov sekcije + sadržaj
    static Control Section(VBoxContainer parent, string title, Control body)
    {
        var box = UiKit.VBox(10);
        box.AddChild(UiKit.Muted(title.ToUpper()));
        box.AddChild(body);
        parent.AddChild(box);
        return box;
    }

    static Control RowLabel(Player p, string text)
    {
        var row = UiKit.HBox(8);
        row.AddChild(new Dot(Palette.Of(p), 12));
        row.AddChild(UiKit.Label(text));
        return row;
    }

    // Red kartica svih ličnosti; jedna je izabrana.
    static HBoxContainer CardRow(List<PersonalityCard> list, string selectedId, Action<Personality>? onPick)
    {
        var row = UiKit.HBox(12);
        var group = new ButtonGroup();
        foreach (var p in Personality.All)
        {
            var card = new PersonalityCard(p) { ButtonGroup = group, ButtonPressed = p.Id == selectedId };
            if (onPick is not null) card.Pressed += () => onPick(p);
            row.AddChild(card);
            list.Add(card);
        }
        return row;
    }

    void UpdateSections()
    {
        _opponentSection.Visible = _mode == 0;
        _colorSection.Visible = _mode == 0;
        _aiVsAiSection.Visible = _mode == 2;
        _timeSection.Visible = _mode != 1;
    }

    static Personality Picked(List<PersonalityCard> cards) =>
        cards.FirstOrDefault(c => c.ButtonPressed)?.Personality ?? Personality.Lukavi;

    void Start()
    {
        var s = Settings.Current;
        int colorIndex = Math.Max(0, _colorButtons.FindIndex(b => b.ButtonPressed));
        var human = colorIndex switch
        {
            0 => Player.Red,
            1 => Player.Yellow,
            _ => Random.Shared.Next(2) == 0 ? Player.Red : Player.Yellow,
        };
        var opponent = Picked(_opponentCards);

        GameConfig cfg = _mode switch
        {
            0 => new GameConfig(GameMode.HumanVsAi, human, opponent, opponent, (int)(_time.Value * 1000), _thinking.ButtonPressed),
            1 => new GameConfig(GameMode.HumanVsHuman, Player.Red, opponent, opponent, 1000, _thinking.ButtonPressed),
            _ => new GameConfig(GameMode.AiVsAi, Player.Red, Picked(_redCards), Picked(_yellowCards), (int)(_time.Value * 1000), _thinking.ButtonPressed),
        };

        // Zapamti izbor za sledeći put
        s.LastMode = _mode;
        s.LastOpponent = opponent.Id;
        s.LastRedAi = Picked(_redCards).Id;
        s.LastYellowAi = Picked(_yellowCards).Id;
        s.LastColor = colorIndex;
        s.LastTimeMs = (int)(_time.Value * 1000);
        s.LastShowThinking = _thinking.ButtonPressed;
        s.Save();

        Sfx.Play(this, "click");
        App.StartGame(cfg);
    }
}
