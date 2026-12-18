using C4.Game.Ui;
using Godot;

namespace C4.Game;

// Koren igre (skripta zakačena na čvor Main u Main.tscn).
// FAZA 3 verzija: postavi temu i prikaži prvu igru.
public partial class Main : Control
{
    public override void _Ready()
    {
        Theme = Palette.BuildTheme();   // tema važi za Main i SVU njegovu decu
        AddChild(new FirstGame());
    }
}
