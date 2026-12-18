namespace C4.Core;

// Zobrist heširanje: svako polje i svaki igrač dobijaju jedan slučajan 64-bitni broj.
// Heš pozicije = XOR brojeva svih diskova na tabli.
// Odigraj disk -> XOR njegov broj. Vrati disk -> isti XOR ga poništava (a ^ k ^ k == a).
public static class Zobrist
{
    // [igrač, indeks bita]; indeksa ima Width * H1 = 49
    static readonly ulong[,] Keys = Build();

    public static ulong Key(int player, int col, int row) => Keys[player, Board.BitIndex(col, row)];

    static ulong[,] Build()
    {
        var keys = new ulong[2, Board.Width * Board.H1];
        ulong state = 0x9E3779B97F4A7C15UL;          // fiksno seme: isti brojevi pri svakom pokretanju
        for (int p = 0; p < 2; p++)
            for (int i = 0; i < Board.Width * Board.H1; i++)
                keys[p, i] = SplitMix64(ref state);
        return keys;
    }

    // Mali, poznat generator pseudoslučajnih brojeva (SplitMix64).
    static ulong SplitMix64(ref ulong state)
    {
        ulong z = state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
