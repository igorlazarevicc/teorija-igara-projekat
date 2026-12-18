using C4.Game.Screens;
using C4.Game.Ui;
using Godot;

namespace C4.Game;

// Koren igre (skripta zakačena na čvor Main u Main.tscn).
// Konačna verzija (od Faze 5): tema, podešavanja prozora, ruter ekrana, glavni meni.
public partial class Main : Control
{
    public override void _Ready()
    {
        Theme = Palette.BuildTheme();          // tema važi za Main i SVU njegovu decu
        Settings.Current.ApplyWindowMode();

        var router = new ScreenRouter();
        AddChild(router);
        App.Router = router;
        App.ShowMenu();
    }
}
