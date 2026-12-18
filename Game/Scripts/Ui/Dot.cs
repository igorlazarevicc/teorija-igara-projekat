using Godot;

namespace C4.Game.Ui;

// Mali obojeni krug (oznaka igrača).
public partial class Dot : Control
{
    Color _color;

    public Dot(Color color, float size = 12f)
    {
        _color = color;
        CustomMinimumSize = new Vector2(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public Dot() : this(Colors.White) { }     // Godot zahteva konstruktor bez parametara

    public Color Color
    {
        get => _color;
        set { _color = value; QueueRedraw(); }
    }

    public override void _Draw() => DrawCircle(Size / 2f, Mathf.Min(Size.X, Size.Y) / 2f, _color, true, -1, true);
}
