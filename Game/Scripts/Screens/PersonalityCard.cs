using C4.Core.AI;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Screens;

// Kartica protivnika na ekranu "Nova partija". To je dugme (ToggleMode) sa sadržajem unutra.
public partial class PersonalityCard : Button
{
    public Personality Personality { get; }

    public PersonalityCard() : this(Personality.Lukavi) { }

    public PersonalityCard(Personality p)
    {
        Personality = p;
        ToggleMode = true;
        FocusMode = FocusModeEnum.None;
        CustomMinimumSize = new Vector2(168, 150);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;

        // Izgled: kartica, a izabrana dobija plavi okvir
        AddThemeStyleboxOverride("normal", Palette.Box(Palette.Bg2, 12));
        AddThemeStyleboxOverride("hover", Palette.Box(Palette.Bg3, 12));
        AddThemeStyleboxOverride("pressed", Palette.Box(Palette.Bg3, 12, border: Palette.Accent, borderWidth: 2));
        AddThemeStyleboxOverride("hover_pressed", Palette.Box(Palette.Bg3, 12, border: Palette.Accent, borderWidth: 2));
    }

    public override void _Ready()
    {
        var margin = UiKit.FullRect(UiKit.Margin(14, 12));
        AddChild(margin);
        var box = UiKit.VBox(6);
        margin.AddChild(box);

        var name = UiKit.Label(Personality.Name, Palette.FontLarge);
        name.AddThemeFontOverride("font", Palette.UiBold);
        box.AddChild(name);

        var stars = UiKit.HBox(4);
        for (int i = 1; i <= 5; i++)
            stars.AddChild(new Dot(i <= Personality.Stars ? Palette.Accent : Palette.Bg3, 9));
        box.AddChild(stars);

        box.AddChild(UiKit.Label(Personality.Tagline, Palette.FontSmall, Palette.TextHi));
        var about = UiKit.Muted(Personality.Description);
        about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        about.SizeFlagsVertical = SizeFlags.ExpandFill;
        box.AddChild(about);

        UiKit.IgnoreMouse(margin);   // klikovi idu dugmetu, ne natpisima
    }
}
