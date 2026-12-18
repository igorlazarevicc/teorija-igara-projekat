using System;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Screens;

// Podešavanja: menjaju se odmah i čuvaju u user://settings.cfg.
public partial class SettingsScreen : Control
{
    public override void _Ready()
    {
        var s = Settings.Current;
        UiKit.FullRect(this);
        AddChild(UiKit.Background(Palette.Bg0));

        var center = UiKit.FullRect(new CenterContainer());
        AddChild(center);
        var card = new PanelContainer { CustomMinimumSize = new Vector2(560, 0) };
        center.AddChild(card);
        var box = UiKit.VBox(16);
        card.AddChild(box);

        box.AddChild(UiKit.Title("Podešavanja"));

        // Jačina zvuka
        var volRow = UiKit.HBox(12);
        volRow.AddChild(UiKit.Label("Jačina zvuka"));
        volRow.AddChild(UiKit.Spacer());
        var vol = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = s.Volume, CustomMinimumSize = new Vector2(240, 24), FocusMode = FocusModeEnum.None };
        vol.ValueChanged += v => { s.Volume = (float)v; s.Save(); };
        vol.DragEnded += _ => Sfx.Play(this, "drop");
        volRow.AddChild(vol);
        box.AddChild(volRow);

        box.AddChild(Toggle("Smanjene animacije", s.ReducedMotion, v => s.ReducedMotion = v));
        box.AddChild(Toggle("Prikaži pretnje na tabli (tačke na poljima koja dovršavaju četvorku)", s.ShowThreats, v => s.ShowThreats = v));
        box.AddChild(Toggle("Oznake za daltoniste na diskovima", s.ColorBlindMarks, v => s.ColorBlindMarks = v));
        box.AddChild(Toggle("Ceo ekran", s.Fullscreen, v => { s.Fullscreen = v; s.ApplyWindowMode(); }));

        box.AddChild(new HSeparator());
        box.AddChild(UiKit.Muted("Prečice u igri: 1–7 kolone · Space igraj sad · Backspace vrati · Esc pauza · T stablo · L lab · ← → pregled posle partije"));

        var buttons = UiKit.HBox();
        buttons.AddChild(UiKit.Spacer());
        buttons.AddChild(UiKit.Button("Gotovo", App.Back, "PrimaryButton"));
        box.AddChild(buttons);
    }

    CheckButton Toggle(string text, bool value, Action<bool> set)
    {
        var t = new CheckButton { Text = text, ButtonPressed = value, FocusMode = FocusModeEnum.None };
        t.Toggled += v => { set(v); Settings.Current.Save(); };
        return t;
    }
}
