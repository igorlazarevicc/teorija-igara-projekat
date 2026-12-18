using System.Numerics;

namespace C4.Core.AI;

// Težine evaluacione funkcije. Različite težine daju AI-ju različit "karakter".
//   Two, Three  — nagrada za 2 ili 3 diska u slobodnom prozoru od 4 polja
//   Center      — nagrada za disk u srednjoj koloni (pola toga za kolone pored nje)
//   ThreatGood  — pretnja (prazno polje koje dovršava četvorku) u "dobrom" redu
//   ThreatBad   — pretnja u "lošem" redu
//   Attack      — koliko AI ceni SVOJE šanse (u procentima)
//   Defense     — koliko AI ceni protivnikove šanse (u procentima)
public sealed record Weights(
    int Two = 10, int Three = 50, int Center = 8,
    int ThreatGood = 120, int ThreatBad = 40,
    int Attack = 100, int Defense = 100);

// Heuristička procena pozicije, kad pretraga ne može da stigne do kraja partije.
public sealed class Evaluator
{
    public Weights W { get; }

    // Igrač iz čijeg ugla važe Attack/Defense (AI koji traži potez).
    public Player Owner { get; set; } = Player.Red;

    public Evaluator(Weights? weights = null) => W = weights ?? new Weights();

    // Svih 69 "prozora" od 4 polja na tabli 7×6 (24 horizontalna, 21 vertikalan, 12 + 12 dijagonalnih).
    public static readonly ulong[] Windows = BuildWindows();

    static readonly ulong Col3 = ColumnMask(3);
    static readonly ulong Cols24 = ColumnMask(2) | ColumnMask(4);

    // "Dobri" redovi za pretnje: prvom igraču (crveni) odgovaraju neparni redovi gledano od dna
    // (1, 3, 5 = indeksi 0, 2, 4), drugom igraču (žuti) parni (2, 4, 6 = indeksi 1, 3, 5).
    static readonly ulong RowsIdxEven = RowMask(0) | RowMask(2) | RowMask(4);
    static readonly ulong RowsIdxOdd = RowMask(1) | RowMask(3) | RowMask(5);

    // Ocena iz ugla igrača `perspective` (pozitivno = dobro za njega). Uvek je "nula-suma":
    // Evaluate(b, Crveni) == -Evaluate(b, Žuti). To je neophodno za minimax.
    public int Evaluate(Board b, Player perspective)
    {
        int s = ScoreForOwner(b);
        return perspective == Owner ? s : -s;
    }

    int ScoreForOwner(Board b)
    {
        int mine = SidePoints(b, Owner);
        int theirs = SidePoints(b, Owner.Other());
        int s = (W.Attack * mine - W.Defense * theirs) / 100;
        return Math.Clamp(s, -Score.HeuristicCap, Score.HeuristicCap);
    }

    // Poeni jednog igrača, bez obzira na protivnika.
    public int SidePoints(Board b, Player p)
    {
        ulong own = b.Discs(p), opp = b.Discs(p.Other());
        ulong empty = ~(own | opp);
        int points = 0;
        ulong threats = 0;

        foreach (ulong w in Windows)
        {
            if ((w & opp) != 0) continue;                 // protivnik je u prozoru: tu nema četvorke
            int k = BitOperations.PopCount(w & own);
            if (k == 2) points += W.Two;
            else if (k == 3) { points += W.Three; threats |= w & empty; }
        }

        points += W.Center * BitOperations.PopCount(own & Col3);
        points += W.Center / 2 * BitOperations.PopCount(own & Cols24);

        ulong good = p == Player.Red ? RowsIdxEven : RowsIdxOdd;
        points += W.ThreatGood * BitOperations.PopCount(threats & good);
        points += W.ThreatBad * BitOperations.PopCount(threats & ~good);
        return points;
    }

    // Prazna polja koja bi igraču p dovršila četvorku (za prikaz pretnji na tabli).
    public static ulong ThreatCells(Board b, Player p)
    {
        ulong own = b.Discs(p), opp = b.Discs(p.Other());
        ulong empty = ~(own | opp), t = 0;
        foreach (ulong w in Windows)
            if ((w & opp) == 0 && BitOperations.PopCount(w & own) == 3) t |= w & empty;
        return t;
    }

    static ulong ColumnMask(int col) => ((1UL << Board.Height) - 1) << (col * Board.H1);

    static ulong RowMask(int row)
    {
        ulong m = 0;
        for (int c = 0; c < Board.Width; c++) m |= Board.Bit(c, row);
        return m;
    }

    static ulong[] BuildWindows()
    {
        var list = new List<ulong>();
        (int dc, int dr)[] dirs = [(1, 0), (0, 1), (1, 1), (1, -1)];
        foreach (var (dc, dr) in dirs)
            for (int c = 0; c < Board.Width; c++)
                for (int r = 0; r < Board.Height; r++)
                {
                    int ec = c + 3 * dc, er = r + 3 * dr;     // poslednje polje prozora
                    if (ec < 0 || ec >= Board.Width || er < 0 || er >= Board.Height) continue;
                    ulong m = 0;
                    for (int i = 0; i < 4; i++) m |= Board.Bit(c + i * dc, r + i * dr);
                    list.Add(m);
                }
        return list.ToArray();
    }
}
