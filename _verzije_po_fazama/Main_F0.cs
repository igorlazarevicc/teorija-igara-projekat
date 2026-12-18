using Godot;

namespace C4.Game;

// FAZA 0: "Zdravo, Godot". Proveravamo da C# radi i učimo kako se prave čvorovi iz koda.
public partial class Main : Control
{
    int _clicks;
    Label _label = null!;

    // Godot poziva _Ready jednom, kad čvor uđe u stablo scene.
    public override void _Ready()
    {
        var box = new VBoxContainer();      // slaže decu jedno ispod drugog
        box.Position = new Vector2(40, 40);
        AddChild(box);                      // bez AddChild čvor ne postoji u igri

        _label = new Label { Text = "Zdravo, Godot!" };
        box.AddChild(_label);

        var button = new Button { Text = "Klikni me" };
        button.Pressed += OnPressed;        // signal "pressed" kao C# događaj
        box.AddChild(button);

        GD.Print("Main je spreman.");       // ispis u Output panel editora
    }

    void OnPressed()
    {
        _clicks++;
        _label.Text = $"Kliknuto {_clicks} puta";
    }
}
