using System.Numerics;
using System.Text;

namespace C4.Core;

// Tabla 7×6 kao BITBOARD: svaki igrač ima jedan 64-bitni broj, a jedan bit = jedno polje.
//
// Raspored bitova: kolona ima 7 bitova (6 polja + 1 prazan "stražar" bit na vrhu).
//
//   red 6:  6 13 20 27 34 41 48   <- stražar, uvek 0
//   red 5:  5 12 19 26 33 40 47
//   red 4:  4 11 18 25 32 39 46
//   red 3:  3 10 17 24 31 38 45
//   red 2:  2  9 16 23 30 37 44
//   red 1:  1  8 15 22 29 36 43
//   red 0:  0  7 14 21 28 35 42   <- dno
//
// Zašto stražar: kad pomeramo bitove da bismo našli četvorku, linija ne može da
// "pređe" sa vrha jedne kolone na dno sledeće, jer je između uvek nula.
public sealed class Board
{
    public const int Width = 7, Height = 6, H1 = Height + 1, Size = Width * Height;

    readonly ulong[] _discs = new ulong[2];   // [0] = crveni, [1] = žuti
    readonly int[] _heights = new int[Width]; // broj diskova u svakoj koloni
    readonly int[] _history = new int[Size];  // kolone svih odigranih poteza, redom

    public int MoveCount { get; private set; }
    public ulong Hash { get; private set; }

    // Crveni igra na parnim potezima (0, 2, 4…), žuti na neparnim.
    public Player ToMove => (MoveCount & 1) == 0 ? Player.Red : Player.Yellow;

    public ulong Discs(Player p) => _discs[(int)p];
    public ulong Occupied => _discs[0] | _discs[1];
    public int ColumnHeight(int col) => _heights[col];
    public int LastMove => MoveCount == 0 ? -1 : _history[MoveCount - 1];
    public bool IsFull => MoveCount == Size;

    // Kolone odigranih poteza (kopija, da je niko spolja ne pokvari).
    public int[] History => _history[..MoveCount];

    public static int BitIndex(int col, int row) => col * H1 + row;
    public static ulong Bit(int col, int row) => 1UL << BitIndex(col, row);

    public bool CanPlay(int col) => col >= 0 && col < Width && _heights[col] < Height;

    // Ubacuje disk igrača na potezu u kolonu.
    public void Play(int col)
    {
        if (!CanPlay(col)) throw new InvalidOperationException($"Kolona {col} nije slobodna.");
        int p = (int)ToMove;
        int row = _heights[col];
        _discs[p] |= Bit(col, row);
        Hash ^= Zobrist.Key(p, col, row);
        _heights[col]++;
        _history[MoveCount++] = col;
    }

    // Vraća poslednji potez. Posle ovoga je na potezu igrač koji je taj potez odigrao.
    public void Undo()
    {
        if (MoveCount == 0) throw new InvalidOperationException("Nema poteza za vraćanje.");
        int col = _history[--MoveCount];
        int row = --_heights[col];
        int p = (int)ToMove;
        _discs[p] &= ~Bit(col, row);
        Hash ^= Zobrist.Key(p, col, row);
    }

    // Da li bi igrač na potezu ODMAH pobedio ubacivanjem u ovu kolonu? (Tabla se ne menja.)
    public bool IsWinningMove(int col)
    {
        if (!CanPlay(col)) return false;
        ulong after = _discs[(int)ToMove] | Bit(col, _heights[col]);
        return HasFour(after);
    }

    // Da li igrač na potezu ima bar jedan potez koji odmah dobija?
    public bool CanWinNow()
    {
        for (int c = 0; c < Width; c++)
            if (IsWinningMove(c)) return true;
        return false;
    }

    public bool HasWon(Player p) => HasFour(_discs[(int)p]);

    public GameResult Result
    {
        get
        {
            if (HasWon(Player.Red)) return GameResult.RedWins;
            if (HasWon(Player.Yellow)) return GameResult.YellowWins;
            return IsFull ? GameResult.Draw : GameResult.Ongoing;
        }
    }

    public bool IsOver => Result != GameResult.Ongoing;

    // Ko je na datom polju (null = prazno).
    public Player? At(int col, int row)
    {
        ulong bit = Bit(col, row);
        if ((_discs[0] & bit) != 0) return Player.Red;
        if ((_discs[1] & bit) != 0) return Player.Yellow;
        return null;
    }

    // Četiri pravca kao pomeranja bitova:
    // 1 = vertikalno, H1 = horizontalno, H1-1 = dijagonala "\", H1+1 = dijagonala "/".
    public static readonly int[] Directions = [1, H1, H1 - 1, H1 + 1];

    // Da li u skupu bitova postoje 4 uzastopna u nekom pravcu?
    // m = b & (b >> s): bit i je 1 ako su i i i+s oba zauzeta (par).
    // m & (m >> 2s):   bit i je 1 ako su i, i+s, i+2s, i+3s svi zauzeti (četvorka).
    public static bool HasFour(ulong b)
    {
        foreach (int s in Directions)
        {
            ulong m = b & (b >> s);
            if ((m & (m >> (2 * s))) != 0) return true;
        }
        return false;
    }

    // Maska 4 polja pobedničke linije igrača (0 ako je nema). Koristi se za isticanje u igri.
    public ulong WinningCells(Player p)
    {
        ulong b = _discs[(int)p];
        foreach (int s in Directions)
        {
            ulong m = b & (b >> s);
            m &= m >> (2 * s);
            if (m != 0)
            {
                ulong start = m & (~m + 1);          // najniži postavljen bit
                return start | (start << s) | (start << (2 * s)) | (start << (3 * s));
            }
        }
        return 0;
    }

    // Nezavisna kopija (pretraga radi na kopiji u drugoj niti).
    public Board Clone()
    {
        var b = new Board();
        Array.Copy(_discs, b._discs, 2);
        Array.Copy(_heights, b._heights, Width);
        Array.Copy(_history, b._history, MoveCount);
        b.MoveCount = MoveCount;
        b.Hash = Hash;
        return b;
    }

    // Pravi tablu iz niza kolona 1–7, npr. "4453". Zgodno za testove.
    public static Board FromMoves(string moves)
    {
        var b = new Board();
        foreach (char ch in moves) b.Play(ch - '1');
        return b;
    }

    // Heš izračunat ispočetka. Služi za proveru inkrementalnog heša u testovima.
    public ulong ComputeHash()
    {
        ulong h = 0;
        for (int c = 0; c < Width; c++)
            for (int r = 0; r < Height; r++)
                if (At(c, r) is Player p) h ^= Zobrist.Key((int)p, c, r);
        return h;
    }

    public int DiscCount(Player p) => BitOperations.PopCount(_discs[(int)p]);

    // Tekstualni prikaz za konzolu: X = crveni, O = žuti.
    public override string ToString()
    {
        var sb = new StringBuilder();
        for (int r = Height - 1; r >= 0; r--)
        {
            sb.Append('|');
            for (int c = 0; c < Width; c++)
                sb.Append(At(c, r) switch { Player.Red => " X", Player.Yellow => " O", _ => " ." });
            sb.AppendLine(" |");
        }
        sb.AppendLine("  1 2 3 4 5 6 7");
        return sb.ToString();
    }
}
