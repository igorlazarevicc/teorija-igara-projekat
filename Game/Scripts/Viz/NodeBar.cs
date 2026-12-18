using System;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Viz;

// Traka broja čvorova u logaritamskoj skali (inače bi sve osim minimaxa bilo nevidljivo).
public partial class NodeBar : Control
{
    readonly long _nodes;
    long _max = 1;

    public NodeBar() : this(0) { }

    public NodeBar(long nodes)
    {
        _nodes = nodes;
        CustomMinimumSize = new Vector2(160, 26);
    }

    public void SetMax(long max) { _max = Math.Max(1, max); QueueRedraw(); }

    public override void _Draw()
    {
        float frac = (float)(Math.Log10(_nodes + 1) / Math.Log10(_max + 1));
        float w = (Size.X - 90) * frac;
        DrawStyleBox(Palette.Box(Palette.Bg2, 5, 0, 0), new Rect2(0, 6, Size.X - 90, Size.Y - 12));
        DrawStyleBox(Palette.Box(Palette.Accent, 5, 0, 0), new Rect2(0, 6, Math.Max(w, 4), Size.Y - 12));
        DrawString(Palette.Mono, new Vector2(Size.X - 84, Size.Y / 2 + 5), $"{_nodes:N0}", HorizontalAlignment.Left, -1, 13, Palette.TextHi);
    }
}
