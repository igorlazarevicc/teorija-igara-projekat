using System;
using System.Collections.Generic;
using C4.Core.AI;
using C4.Core.Lab;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Views;

// Graf ocene kroz partiju. Tačka i = ocena posle i poteza (iz ugla crvenog).
// Iznad sredine = crveni bolji, ispod = žuti bolji. Klik na graf javlja broj poteza.
public partial class EvalGraph : Control
{
    public event Action<int>? PlyClicked;

    IReadOnlyList<int?> _values = Array.Empty<int?>();
    IReadOnlyList<MoveReview>? _reviews;
    int _selected = -1;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, 130);
        MouseFilter = MouseFilterEnum.Stop;
    }

    public void SetData(IReadOnlyList<int?> values, IReadOnlyList<MoveReview>? reviews, int selected)
    {
        _values = values;
        _reviews = reviews;
        _selected = selected;
        QueueRedraw();
    }

    // Ocena -> visina u [-1, 1]. tanh "spljošti" velike vrednosti da ne pobegnu iz grafa.
    static float Norm(int s) => Score.IsMate(s) ? Math.Sign(s) : MathF.Tanh(s / 500f);

    float X(int i) => _values.Count <= 1 ? Size.X / 2 : 8 + i * (Size.X - 16) / (_values.Count - 1);
    float Y(float n) => Size.Y / 2 - n * (Size.Y / 2 - 10);

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left && _values.Count > 0)
        {
            float step = _values.Count <= 1 ? 1 : (Size.X - 16) / (_values.Count - 1);
            int i = Mathf.Clamp((int)MathF.Round((mb.Position.X - 8) / step), 0, _values.Count - 1);
            PlyClicked?.Invoke(i);
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        DrawStyleBox(Palette.Box(Palette.Bg2, 10), new Rect2(Vector2.Zero, Size));
        float mid = Size.Y / 2;
        DrawLine(new Vector2(8, mid), new Vector2(Size.X - 8, mid), Palette.Line, 1);

        if (_values.Count < 2)
        {
            DrawString(Palette.UiFont, new Vector2(12, mid - 8), "Graf se popunjava tokom partije", HorizontalAlignment.Left, -1, 12, Palette.TextLo);
            return;
        }

        // Popunjena površina: deo iznad sredine crven, ispod žut
        float? prevN = null;
        for (int i = 0; i < _values.Count; i++)
        {
            float n = _values[i] is int v ? Norm(v) : prevN ?? 0f;
            if (prevN is float pn && i > 0) FillSegment(X(i - 1), pn, X(i), n);
            prevN = n;
        }

        // Linija
        var points = new List<Vector2>();
        float last = 0f;
        for (int i = 0; i < _values.Count; i++)
        {
            if (_values[i] is int v) last = Norm(v);
            points.Add(new Vector2(X(i), Y(last)));
        }
        DrawPolyline(points.ToArray(), Palette.TextHi, 2f, true);

        // Oznake grešaka iz analize (review i = potez koji je odigran iz pozicije i)
        if (_reviews is not null)
            foreach (var r in _reviews)
            {
                var color = r.Mark switch { MoveMark.Mistake => Palette.Bad, MoveMark.Inaccuracy => Palette.Warn, _ => (Color?)null };
                if (color is Color c && r.Ply + 1 < points.Count)
                    DrawCircle(points[r.Ply + 1], 4.5f, c, true, -1, true);
            }

        // Izabran potez
        if (_selected >= 0 && _selected < points.Count)
            DrawLine(new Vector2(points[_selected].X, 6), new Vector2(points[_selected].X, Size.Y - 6), Palette.Accent, 2);
    }

    // Jedan deo površine između dve tačke. Ako linija preseca sredinu, deli se na dva dela.
    void FillSegment(float x0, float n0, float x1, float n1)
    {
        float mid = Size.Y / 2;
        var red = new Color(Palette.Red, 0.35f);
        var yellow = new Color(Palette.Yellow, 0.30f);
        if (n0 >= 0 == n1 >= 0)
        {
            var c = n0 + n1 >= 0 ? red : yellow;
            Tri(new(x0, mid), new(x0, Y(n0)), new(x1, Y(n1)), c);
            Tri(new(x0, mid), new(x1, Y(n1)), new(x1, mid), c);
            return;
        }
        float t = n0 / (n0 - n1);                 // gde linija seče sredinu
        float xc = Mathf.Lerp(x0, x1, t);
        Tri(new(x0, mid), new(x0, Y(n0)), new(xc, mid), n0 >= 0 ? red : yellow);
        Tri(new(xc, mid), new(x1, Y(n1)), new(x1, mid), n1 >= 0 ? red : yellow);
    }

    // Trougao se crta samo ako nije "pljosnat" (Godot javlja grešku za polygon bez površine).
    void Tri(Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        float area = MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y));
        if (area > 0.5f) DrawColoredPolygon([a, b, c], color);
    }
}
