using C4.Core.AI;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Views;

// Uspravna traka "ko je bolji", kao u šah aplikacijama.
// Crveni deo raste odozdo, žuti odozgo. Sredina = izjednačeno.
public partial class EvalBar : Control
{
    float _shown = 0.5f;     // trenutno nacrtano (animira se ka cilju)
    float _target = 0.5f;    // udeo crvenog, 0..1
    string _text = "0.00";
    bool _redAhead = true;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(30, 0);
        SizeFlagsVertical = SizeFlags.ExpandFill;
    }

    public void SetScore(int scoreRed)
    {
        _target = ToFraction(scoreRed);
        _text = Score.Format(scoreRed);
        _redAhead = scoreRed >= 0;
        QueueRedraw();
    }

    public void ResetBar() => SetScore(0);

    // Ocena -> udeo trake. Logistička funkcija: male razlike pomeraju traku malo, velike skoro do kraja.
    static float ToFraction(int s)
    {
        if (Score.IsMate(s)) return s > 0 ? 1f : 0f;
        return 1f / (1f + Mathf.Exp(-s / 350f));
    }

    public override void _Process(double delta)
    {
        if (Mathf.Abs(_shown - _target) < 0.001f) return;
        // Glatko približavanje cilju, nezavisno od broja frejmova u sekundi
        _shown = Mathf.Lerp(_shown, _target, 1f - Mathf.Exp(-(float)delta * 8f));
        QueueRedraw();
    }

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawStyleBox(Palette.Box(Palette.Yellow, 8), r);
        float redH = Size.Y * _shown;
        if (redH > 0.5f)
            DrawStyleBox(Palette.Box(Palette.Red, 8), new Rect2(0, Size.Y - redH, Size.X, redH));
        DrawLine(new Vector2(0, Size.Y / 2), new Vector2(Size.X, Size.Y / 2), new Color(0, 0, 0, 0.25f), 1);

        // Tekst ide na stranu onoga ko vodi
        var font = Palette.Mono;
        int size = 11;
        var sz = font.GetStringSize(_text, HorizontalAlignment.Left, -1, size);
        float y = _redAhead ? Size.Y - 8 : 8 + size;
        var color = _redAhead ? new Color("ffffff") : new Color("2a1d00");
        DrawString(font, new Vector2((Size.X - sz.X) / 2, y), _text, HorizontalAlignment.Left, -1, size, color);
    }
}
