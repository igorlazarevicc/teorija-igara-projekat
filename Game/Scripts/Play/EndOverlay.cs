using System;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Play;

// Kartica na kraju partije, preko table.
public partial class EndOverlay : Control
{
    public event Action? AnalyzeClicked, RematchClicked, MenuClicked;

    Label _title = null!, _subtitle = null!, _key = null!;
    ProgressBar _progress = null!;
    Button _analyze = null!;
    PanelContainer _card = null!;

    public override void _Ready()
    {
        UiKit.FullRect(this);
        MouseFilter = MouseFilterEnum.Stop;            // blokira klikove na tablu ispod
        AddChild(UiKit.Background(new Color(0, 0, 0, 0.55f)));

        var center = UiKit.FullRect(new CenterContainer());
        AddChild(center);

        _card = new PanelContainer { CustomMinimumSize = new Vector2(440, 0) };
        center.AddChild(_card);
        var box = UiKit.VBox(14);
        _card.AddChild(box);

        var top = UiKit.HBox();
        _title = UiKit.Title("");
        top.AddChild(_title);
        top.AddChild(UiKit.Spacer());
        top.AddChild(UiKit.Button("×", () => Visible = false, "GhostButton"));
        box.AddChild(top);

        _subtitle = UiKit.Muted("");
        box.AddChild(_subtitle);

        _key = UiKit.Label("", Palette.FontBody, Palette.TextHi);
        _key.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        box.AddChild(_key);

        _progress = new ProgressBar { MinValue = 0, MaxValue = 1, Step = 0.001, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) };
        box.AddChild(_progress);

        var buttons = UiKit.HBox();
        _analyze = UiKit.Button("Analiziraj partiju", () => AnalyzeClicked?.Invoke());
        buttons.AddChild(_analyze);
        buttons.AddChild(UiKit.Spacer());
        buttons.AddChild(UiKit.Button("Meni", () => MenuClicked?.Invoke(), "GhostButton"));
        buttons.AddChild(UiKit.Button("Revanš", () => RematchClicked?.Invoke(), "PrimaryButton"));
        box.AddChild(buttons);

        Visible = false;
    }

    public void ShowResult(string title, string subtitle, Color color, bool animate)
    {
        _title.Text = title;
        _title.AddThemeColorOverride("font_color", color);
        _subtitle.Text = subtitle;
        _key.Text = "";
        _key.Visible = false;
        _progress.Visible = false;
        _analyze.Disabled = false;
        Visible = true;

        if (animate)
        {
            // Mali "iskok": providnost 0 -> 1 i kartica 92% -> 100%
            Modulate = new Color(1, 1, 1, 0);
            _card.PivotOffset = _card.Size / 2;
            _card.Scale = new Vector2(0.92f, 0.92f);
            var tw = CreateTween().SetParallel();
            tw.TweenProperty(this, "modulate:a", 1f, 0.25);
            tw.TweenProperty(_card, "scale", Vector2.One, 0.3).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
    }

    public void SetProgress(float? value)
    {
        _progress.Visible = value is not null;
        _progress.Value = value ?? 0;
        _analyze.Disabled = value is not null;
    }

    public void SetKeyMoment(string text)
    {
        _key.Text = text;
        _key.Visible = text.Length > 0;
    }
}
