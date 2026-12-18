using System;
using C4.Core;
using C4.Core.AI;
using C4.Game.Ui;
using Godot;

namespace C4.Game.Views;

// Crta tablu i hvata klikove. NE zna pravila igre: samo prikazuje Board koju dobije
// i javlja događajem ColumnClicked kad korisnik klikne kolonu.
//
// Sve se crta u _Draw() (Godot ga poziva kad tražimo QueueRedraw()).
public partial class BoardView : Control
{
    // Događaj (C# event): ko god se "pretplati", biće obavešten o kliku.
    public event Action<int>? ColumnClicked;

    public bool InputEnabled { get; set; } = true;
    public bool ReducedMotion { get; set; }
    public bool ColorBlindMarks { get; set; }
    public bool ShowColumnScores { get; set; } = true;
    public bool Animating => _dropTween is not null && _dropTween.IsRunning();

    Board? _board;
    int _hoverCol = -1;

    // Dodatni slojevi (svi opcioni)
    int[]? _colScores;            // ocena svake kolone za igrača na potezu (SearchInfo.Illegal = nema)
    int[] _ghosts = [];           // glavna varijanta: kolone budućih poteza
    ulong _threatsRed, _threatsYellow;
    int _hintCol = -1;            // strelica "bolje je bilo ovde" (analiza)

    // Animacija pada poslednjeg diska: 0 = iznad table, 1 = na svom mestu
    float _drop = 1f;
    Tween? _dropTween;

    // Treskanje pune kolone
    int _shakeCol = -1;
    double _shakeUntil;

    const float TopBand = 30f;     // prostor iznad table za ocene kolona
    const float BottomBand = 26f;  // prostor ispod table za brojeve kolona

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseExited += () => { _hoverCol = -1; QueueRedraw(); };
        Resized += QueueRedraw;
    }

    // Prikaži tablu. animate = animiraj pad poslednjeg diska.
    public void SetBoard(Board board, bool animate)
    {
        _board = board;
        _dropTween?.Kill();
        _drop = 1f;
        if (animate && !ReducedMotion && board.MoveCount > 0)
        {
            int col = board.LastMove;
            int row = board.ColumnHeight(col) - 1;
            int fall = Board.Height - row;                   // koliko redova disk pada
            _drop = 0f;
            _dropTween = CreateTween();
            _dropTween.TweenMethod(Callable.From<float>(v => { _drop = v; QueueRedraw(); }),
                                   0f, 1f, 0.16 + 0.045 * fall)
                      .SetTrans(Tween.TransitionType.Bounce)
                      .SetEase(Tween.EaseType.Out);
        }
        QueueRedraw();
    }

    public void Refresh() => QueueRedraw();

    public void SetColumnScores(int[]? scores) { _colScores = scores; QueueRedraw(); }
    public void SetGhosts(int[] cols) { _ghosts = cols; QueueRedraw(); }
    public void SetThreats(ulong red, ulong yellow) { _threatsRed = red; _threatsYellow = yellow; QueueRedraw(); }
    public void SetHint(int col) { _hintCol = col; QueueRedraw(); }

    public void ClearOverlays()
    {
        _colScores = null;
        _ghosts = [];
        _threatsRed = _threatsYellow = 0;
        _hintCol = -1;
        QueueRedraw();
    }

    // ---------- Geometrija ----------

    // Veličina jednog polja i gornji levi ugao table, tako da tabla stane i bude centrirana.
    (float cell, Vector2 origin) Layout()
    {
        float cell = Mathf.Min(Size.X / Board.Width,
                               (Size.Y - TopBand - BottomBand) / Board.Height);
        cell = Mathf.Max(cell, 8f);
        float w = cell * Board.Width, h = cell * Board.Height;
        var origin = new Vector2((Size.X - w) / 2f, TopBand + (Size.Y - TopBand - BottomBand - h) / 2f);
        return (cell, origin);
    }

    // Centar polja (red 0 je dno table).
    Vector2 CellCenter(int col, int row, float cell, Vector2 o) =>
        o + new Vector2((col + 0.5f) * cell, (Board.Height - 1 - row + 0.5f) * cell);

    int ColumnAt(Vector2 p)
    {
        var (cell, o) = Layout();
        if (p.X < o.X || p.X >= o.X + cell * Board.Width) return -1;
        return (int)((p.X - o.X) / cell);
    }

    // ---------- Ulaz ----------

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm)
        {
            int c = ColumnAt(mm.Position);
            if (c != _hoverCol) { _hoverCol = c; QueueRedraw(); }
        }
        else if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            int c = ColumnAt(mb.Position);
            if (c < 0 || _board is null || !InputEnabled) return;
            if (_board.CanPlay(c)) ColumnClicked?.Invoke(c);
            else Shake(c);
            AcceptEvent();
        }
    }

    public void Shake(int col)
    {
        _shakeCol = col;
        _shakeUntil = Time.GetTicksMsec() / 1000.0 + 0.25;
    }

    // _Process se poziva svaki frejm. Koristimo ga samo za stvari koje se stalno animiraju.
    public override void _Process(double delta)
    {
        bool animated = _shakeCol >= 0 || (_board?.IsOver ?? false) || _ghosts.Length > 0;
        if (animated) QueueRedraw();
        if (_shakeCol >= 0 && Time.GetTicksMsec() / 1000.0 > _shakeUntil) _shakeCol = -1;
    }

    // ---------- Crtanje ----------

    public override void _Draw()
    {
        var (cell, o) = Layout();
        float w = cell * Board.Width, h = cell * Board.Height;
        double t = Time.GetTicksMsec() / 1000.0;
        float holeR = cell * 0.40f;
        var font = Palette.UiFont;

        // 1) Senka i telo table (zaobljen pravougaonik sa gradijentom simuliranim kroz 2 sloja)
        var body = new Rect2(o - new Vector2(cell * 0.12f, cell * 0.12f), new Vector2(w, h) + new Vector2(cell * 0.24f, cell * 0.24f));
        var shadow = Palette.Box(new Color(0, 0, 0, 0.35f), (int)(cell * 0.3f));
        DrawStyleBox(shadow, new Rect2(body.Position + new Vector2(0, cell * 0.12f), body.Size));
        DrawStyleBox(Palette.Box(Palette.BoardBottom, (int)(cell * 0.3f)), body);
        var topHalf = Palette.Box(Palette.BoardTop, (int)(cell * 0.3f));
        DrawStyleBox(topHalf, new Rect2(body.Position, new Vector2(body.Size.X, body.Size.Y * 0.55f)));

        // 2) Isticanje kolone ispod miša
        bool canHover = InputEnabled && _board is not null && !_board.IsOver && _hoverCol >= 0;
        if (canHover)
            DrawRect(new Rect2(o.X + _hoverCol * cell, o.Y, cell, h), new Color(1, 1, 1, 0.07f));

        // 3) Rupe i diskovi
        for (int c = 0; c < Board.Width; c++)
        {
            float shakeX = c == _shakeCol ? Mathf.Sin((float)t * 60f) * cell * 0.05f : 0f;
            for (int r = 0; r < Board.Height; r++)
            {
                var center = CellCenter(c, r, cell, o) + new Vector2(shakeX, 0);
                DrawCircle(center, holeR, Palette.Bg0, true, -1, true);
                DrawArc(center, holeR, Mathf.Pi * 1.05f, Mathf.Pi * 1.95f, 24, new Color(0, 0, 0, 0.45f), cell * 0.05f, true);

                if (_board?.At(c, r) is not Player p) continue;
                bool isLast = _board.MoveCount > 0 && c == _board.LastMove && r == _board.ColumnHeight(c) - 1;
                if (isLast && _drop < 1f)
                {
                    // Disk koji pada: od iznad table do svog polja
                    float startY = o.Y - cell * 0.6f;
                    center = new Vector2(center.X, Mathf.Lerp(startY, center.Y, _drop));
                }
                DrawDisc(center, holeR * 0.96f, p, 1f);
                if (isLast && _drop >= 1f)
                    DrawArc(center, holeR * 1.08f, 0, Mathf.Tau, 48, Palette.Accent, cell * 0.04f, true);
            }
        }

        // 4) Pretnje: mala tačka na praznom polju koje bi nekome dovršilo četvorku
        DrawThreats(_threatsRed, Palette.Red, cell, o);
        DrawThreats(_threatsYellow, Palette.Yellow, cell, o);

        // 5) "Duhovi": budući potezi iz glavne varijante
        if (_board is not null && _ghosts.Length > 0 && !_board.IsOver)
        {
            var sim = _board.Clone();
            float pulse = 0.30f + 0.08f * Mathf.Sin((float)t * 3f);
            for (int i = 0; i < _ghosts.Length && i < 4; i++)
            {
                int c = _ghosts[i];
                if (!sim.CanPlay(c)) break;
                var who = sim.ToMove;
                var center = CellCenter(c, sim.ColumnHeight(c), cell, o);
                DrawDisc(center, holeR * 0.9f, who, pulse);
                DrawCenteredText(font, (i + 1).ToString(), center, (int)(cell * 0.28f), new Color(1, 1, 1, 0.85f));
                bool wins = sim.IsWinningMove(c);
                sim.Play(c);
                if (wins) break;
            }
        }

        // 6) Pregled poteza: gde bi disk pao
        if (canHover && _board!.CanPlay(_hoverCol))
        {
            var center = CellCenter(_hoverCol, _board.ColumnHeight(_hoverCol), cell, o);
            DrawDisc(center, holeR * 0.9f, _board.ToMove, 0.35f);
        }

        // 7) Pobednička linija: pulsira
        if (_board is not null && _board.IsOver && _drop >= 1f)
        {
            foreach (var p in new[] { Player.Red, Player.Yellow })
            {
                ulong cells = _board.WinningCells(p);
                if (cells == 0) continue;
                float a = 0.55f + 0.45f * Mathf.Sin((float)t * 5f);
                Vector2? first = null, last = null;
                for (int c = 0; c < Board.Width; c++)
                    for (int r = 0; r < Board.Height; r++)
                        if ((cells & Board.Bit(c, r)) != 0)
                        {
                            var center = CellCenter(c, r, cell, o);
                            DrawArc(center, holeR * 1.1f, 0, Mathf.Tau, 48, new Color(1, 1, 1, a), cell * 0.07f, true);
                            first ??= center;
                            last = center;
                        }
                if (first is Vector2 f && last is Vector2 l)
                    DrawLine(f, l, new Color(1, 1, 1, a * 0.8f), cell * 0.08f, true);
            }
        }

        // 8) Ocene kolona iznad table
        if (ShowColumnScores && _colScores is not null && _board is not null)
        {
            int best = int.MinValue;
            foreach (int s in _colScores) if (s != SearchInfo.Illegal) best = Math.Max(best, s);
            for (int c = 0; c < Board.Width; c++)
            {
                int s = _colScores[c];
                if (s == SearchInfo.Illegal) continue;
                var color = s == best ? Palette.Good : s <= -Score.MateThreshold ? Palette.Bad : Palette.TextLo;
                var pos = new Vector2(o.X + (c + 0.5f) * cell, TopBand * 0.5f);
                DrawCenteredText(Palette.Mono, Score.Format(s), pos, 13, color);
            }
        }

        // 9) Strelica "bolje je bilo ovde"
        if (_hintCol >= 0)
        {
            float x = o.X + (_hintCol + 0.5f) * cell;
            float y = o.Y - cell * 0.18f;
            Vector2[] tri = [new(x - cell * 0.18f, y - cell * 0.22f), new(x + cell * 0.18f, y - cell * 0.22f), new(x, y)];
            DrawColoredPolygon(tri, Palette.Good);
        }

        // 10) Brojevi kolona ispod table
        for (int c = 0; c < Board.Width; c++)
        {
            var pos = new Vector2(o.X + (c + 0.5f) * cell, o.Y + h + cell * 0.12f + BottomBand * 0.55f);
            var col = c == _hoverCol && canHover ? Palette.TextHi : Palette.TextLo;
            DrawCenteredText(font, (c + 1).ToString(), pos, 14, col);
        }
    }

    // Disk: osnovna boja + tamniji prsten + odsjaj gore levo.
    void DrawDisc(Vector2 center, float r, Player p, float alpha)
    {
        var baseC = Palette.Of(p);
        DrawCircle(center, r, new Color(baseC, alpha), true, -1, true);
        DrawArc(center, r * 0.78f, 0, Mathf.Tau, 40, new Color(baseC.Darkened(0.18f), alpha), r * 0.10f, true);
        DrawCircle(center + new Vector2(-r * 0.32f, -r * 0.34f), r * 0.22f, new Color(1, 1, 1, 0.22f * alpha), true, -1, true);

        if (ColorBlindMarks)
        {
            var mark = new Color(0, 0, 0, 0.45f * alpha);
            if (p == Player.Red) DrawCircle(center, r * 0.22f, mark, true, -1, true);
            else DrawArc(center, r * 0.30f, 0, Mathf.Tau, 32, mark, r * 0.10f, true);
        }
    }

    void DrawThreats(ulong mask, Color color, float cell, Vector2 o)
    {
        if (mask == 0 || _board is null) return;
        for (int c = 0; c < Board.Width; c++)
            for (int r = 0; r < Board.Height; r++)
                if ((mask & Board.Bit(c, r)) != 0 && _board.At(c, r) is null)
                    DrawCircle(CellCenter(c, r, cell, o), cell * 0.09f, new Color(color, 0.9f), true, -1, true);
    }

    void DrawCenteredText(Font font, string text, Vector2 center, int size, Color color)
    {
        var sz = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        DrawString(font, new Vector2(center.X - sz.X / 2f, center.Y + size * 0.36f), text,
                   HorizontalAlignment.Left, -1, size, color);
    }
}
