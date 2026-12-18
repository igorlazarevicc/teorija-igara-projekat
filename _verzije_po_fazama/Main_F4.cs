using C4.Game.Play;
using C4.Game.Ui;
using Godot;

namespace C4.Game;

// FAZA 4 verzija: pravi ekran igre sa podrazumevanim podešavanjima (ti = crveni, protivnik = Lukavi).
public partial class Main : Control
{
    public override void _Ready()
    {
        Theme = Palette.BuildTheme();
        Settings.Current.ApplyWindowMode();
        AddChild(new GameScreen(GameConfig.Default));
    }
}
