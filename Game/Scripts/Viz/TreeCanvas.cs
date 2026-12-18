using System;
using System.Collections.Generic;
using System.Linq;
using C4.Core.AI;
using C4.Core.Lab;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Viz;

// Crta stablo alfa-beta pretrage "kao na vežbama": MAX = kvadrat, MIN = krug,
// vrednost u čvoru, (α, β) ispod, odsečene grane isprekidano sa ✕.
// Točkić = zum, prevlačenje = pomeranje, klik na čvor = detalji.
public partial class TreeCanvas : Control
{
    public event Action<TreeNode?>? NodeSelected;

    TreeNode? _root;
    readonly Dictionary<TreeNode, Vector2> _pos = new();                 // položaj u "koordinatama stabla"
    readonly List<(TreeNode Parent, int Col, Vector2 At)> _stubs = new(); // odsečeni potezi
    Vector2 _min, _max;

    float _zoom = 1f;
    Vector2 _pan;
    TreeNode? _selected;
    bool _pressed, _dragged;

    const float LevelH = 120f, LeafW = 70f, StubW = 30f, NodeR = 24f;

    public override void _Ready()
    {
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Stop;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
    }

    public void SetTree(TreeNode? root)
    {
        _root = root;
        _selected = null;
        LayoutTree();
        FitView();
    }

    // ---------- Raspored: listovi redom s leva na desno, roditelj iznad sredine svoje dece ----------

    void LayoutTree()
    {
        _pos.Clear();
        _stubs.Clear();
        if (_root is null) return;
        float x = 0;
        Place(_root, ref x);
        var all = _pos.Values.Concat(_stubs.Select(s => s.At)).ToList();
        _min = new Vector2(all.Min(p => p.X), all.Min(p => p.Y));
        _max = new Vector2(all.Max(p => p.X), all.Max(p => p.Y));
    }

    float Place(TreeNode n, ref float x)
    {
        float y = n.Depth * LevelH;
        if (n.Children.Count == 0 && n.Pruned.Count == 0)
        {
            _pos[n] = new Vector2(x, y);
            x += LeafW;
            return _pos[n].X;
        }
        float first = float.NaN, last = 0;
        foreach (var c in n.Children)
        {
            float cx = Place(c, ref x);
            if (float.IsNaN(first)) first = cx;
            last = cx;
        }
        foreach (int col in n.Pruned)
        {
            var at = new Vector2(x, y + LevelH * 0.62f);
            _stubs.Add((n, col, at));
            if (float.IsNaN(first)) first = x;
            last = x;
            x += StubW;
        }
        _pos[n] = new Vector2((first + last) / 2f, y);
        return _pos[n].X;
    }

    public void FitView()
    {
        if (_root is null || Size.X < 10) { QueueRedraw(); return; }
        var span = _max - _min + new Vector2(LeafW * 2, NodeR * 6);
        _zoom = Mathf.Clamp(Mathf.Min(Size.X / span.X, Size.Y / span.Y), 0.12f, 1.6f);
        var center = (_min + _max) / 2f;
        _pan = Size / 2f - center * _zoom;
        QueueRedraw();
    }

    Vector2 ToScreen(Vector2 p) => p * _zoom + _pan;

    // ---------- Ulaz ----------

    public override void _GuiInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel:
                float factor = wheel.ButtonIndex == MouseButton.WheelUp ? 1.15f : 1f / 1.15f;
                ZoomAt(wheel.Position, factor);
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } mb:
                if (mb.Pressed) { _pressed = true; _dragged = false; }
                else
                {
                    if (!_dragged) Select(HitTest(mb.Position));
                    _pressed = false;
                }
                AcceptEvent();
                break;
            case InputEventMouseMotion mm when _pressed:
                if (mm.Relative.Length() > 0.5f) _dragged = true;
                _pan += mm.Relative;
                QueueRedraw();
                AcceptEvent();
                break;
        }
    }

    public void ZoomAt(Vector2 screenPoint, float factor)
    {
        float newZoom = Mathf.Clamp(_zoom * factor, 0.08f, 3f);
        // Tačka ispod miša ostaje na mestu
        var treePoint = (screenPoint - _pan) / _zoom;
        _zoom = newZoom;
        _pan = screenPoint - treePoint * _zoom;
        QueueRedraw();
    }

    TreeNode? HitTest(Vector2 screen)
    {
        float r = NodeR * _zoom + 4;
        TreeNode? best = null;
        float bestD = r;
        foreach (var (n, p) in _pos)
        {
            float d = ToScreen(p).DistanceTo(screen);
            if (d < bestD) { bestD = d; best = n; }
        }
        return best;
    }

    void Select(TreeNode? n)
    {
        _selected = n;
        NodeSelected?.Invoke(n);
        QueueRedraw();
    }

    // ---------- Crtanje ----------

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Palette.Bg0);
        if (_root is null) return;

        float r = NodeR * _zoom;
        bool showText = _zoom > 0.32f;
        int valueSize = Math.Max(8, (int)(13 * _zoom));
        int smallSize = Math.Max(7, (int)(10 * _zoom));

        // 1) Grane
        foreach (var (n, p) in _pos)
            foreach (var c in n.Children)
            {
                bool pv = n.OnPv && c.OnPv;
                var a = ToScreen(p) + new Vector2(0, r);
                var b = ToScreen(_pos[c]) - new Vector2(0, r);
                DrawLine(a, b, pv ? Palette.Accent : Palette.Line, pv ? 3f : 1.5f, true);
                if (showText) Text($"{c.Col + 1}", a.Lerp(b, 0.55f) + new Vector2(6, 0), smallSize, pv ? Palette.Accent : Palette.TextLo, false);
            }

        // 2) Odsečene grane: isprekidano + ✕
        foreach (var (parent, col, at) in _stubs)
        {
            var a = ToScreen(_pos[parent]) + new Vector2(0, r);
            var b = ToScreen(at);
            DrawDashedLine(a, b, Palette.Pruned, 1.5f, 5f * Math.Max(_zoom, 0.4f));
            float s = 6f * Math.Max(_zoom, 0.5f);
            DrawLine(b + new Vector2(-s, -s), b + new Vector2(s, s), Palette.Bad, 2f, true);
            DrawLine(b + new Vector2(-s, s), b + new Vector2(s, -s), Palette.Bad, 2f, true);
            if (showText) Text($"{col + 1}", b + new Vector2(0, s + smallSize + 2), smallSize, Palette.Pruned, true);
        }

        // 3) Čvorovi
        foreach (var (n, p) in _pos)
        {
            var c = ToScreen(p);
            var fill = n.IsMax ? Palette.Red.Darkened(0.62f) : Palette.Yellow.Darkened(0.66f);
            var border = n == _selected ? Palette.TextHi : n.OnPv ? Palette.Accent : n.IsMax ? Palette.Red.Darkened(0.2f) : Palette.Yellow.Darkened(0.25f);
            float bw = n == _selected ? 3f : 2f;

            if (n.IsMax)
            {
                var rect = new Rect2(c - new Vector2(r, r), new Vector2(2 * r, 2 * r));
                DrawRect(rect, fill);
                DrawRect(rect, border, false, bw);
            }
            else
            {
                DrawCircle(c, r, fill, true, -1, true);
                DrawArc(c, r, 0, Mathf.Tau, 40, border, bw, true);
            }
            if (n.IsTerminal) DrawArc(c, r + 4 * _zoom, 0, Mathf.Tau, 40, Palette.Good, 1.5f, true);

            if (!showText) continue;
            Text(Short(n.Value), c + new Vector2(0, valueSize * 0.36f), valueSize, Palette.TextHi, true);
            if (n.IsCapped) Text("…", c + new Vector2(r * 0.7f, -r * 0.5f), valueSize, Palette.Warn, true);
            Text($"α {Short(n.Alpha)}  β {Short(n.Beta)}", c + new Vector2(0, r + smallSize + 3), smallSize, Palette.TextLo, true);
        }
    }

    void Text(string s, Vector2 pos, int size, Color color, bool centered)
    {
        var font = Palette.UiFont;   // Inter ima α, β i ∞ (mono font ih nema)
        float w = centered ? font.GetStringSize(s, HorizontalAlignment.Left, -1, size).X : 0;
        DrawString(font, new Vector2(pos.X - w / 2f, pos.Y), s, HorizontalAlignment.Left, -1, size, color);
    }

    // Kratak zapis vrednosti za čvor: +1.2, -0.4, #3, ∞
    public static string Short(int v)
    {
        if (v >= Score.Inf / 2) return "+∞";
        if (v <= -Score.Inf / 2) return "-∞";
        if (Score.IsMate(v)) return (v > 0 ? "#" : "-#") + Score.MovesToWin(v);
        double d = v / 100.0;
        return d.ToString("+0.0;-0.0;0.0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
