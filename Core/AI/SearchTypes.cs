namespace C4.Core.AI;

// Prekidači pretrage. U igri je sve uključeno; Algoritam lab ih pali jedan po jedan.
public sealed class SearchOptions
{
    public bool UseTT { get; init; } = true;            // transpoziciona tabela
    public bool UseOrdering { get; init; } = true;      // TT potez prvi + history heuristika
    public bool UsePvs { get; init; } = true;           // Principal Variation Search (nulti prozor)
    public bool ExactRootScores { get; init; } = false; // tačna ocena SVAKE kolone u korenu (sporije)
    public bool StrictTTDepth { get; init; } = false;   // TT koristi samo unose iste dubine (Lab: iste vrednosti kao minimax)
    public int TTLog2 { get; init; } = 20;
}

// Koliko pretraga sme da traje i koliko duboko sme da ide.
public sealed record SearchLimits(int TimeMs, int MaxDepth = Board.Size);

// Jedna linija nastavka: ocena (za igrača na potezu u korenu) i potezi (kolone 0–6).
public sealed record Line(int Score, int[] Moves);

// Izveštaj posle svake završene dubine (i jedan konačan, IsFinal = true).
public sealed record SearchInfo(
    int Depth,
    int Score,                 // za igrača na potezu u korenu
    Player Side,               // ko je na potezu u korenu
    int BestMove,              // kolona 0–6, ili -1 ako nema poteza
    int[] Pv,                  // glavna varijanta
    IReadOnlyList<Line> Lines, // do 3 najbolja nastavka (ako je ExactRootScores) ili samo PV
    int[]? RootScores,         // ocena svake kolone za igrača na potezu (int.MinValue = nelegalno)
    long Nodes,
    long Cutoffs,
    long TTProbes,
    long TTHits,
    long ElapsedMs,
    bool IsFinal,
    string? Error = null)
{
    public const int Illegal = int.MinValue;

    // Ocena iz ugla crvenog (za eval bar i graf, gde je "gore" uvek crveni).
    public int ScoreRed => Side == Player.Red ? Score : -Score;

    public int ColumnScoreRed(int col)
    {
        if (RootScores is null || RootScores[col] == Illegal) return Illegal;
        return Side == Player.Red ? RootScores[col] : -RootScores[col];
    }

    public long NodesPerSecond => Nodes * 1000 / Math.Max(1, ElapsedMs);

    public double TTHitRate => TTProbes == 0 ? 0 : (double)TTHits / TTProbes;

    public static SearchInfo Empty(Player side, string? error = null) =>
        new(0, 0, side, -1, [], [], null, 0, 0, 0, 0, 0, true, error);
}

// Baca se iz dubine rekurzije kad istekne vreme ili kad neko otkaže pretragu.
public sealed class SearchAbortedException : Exception;
