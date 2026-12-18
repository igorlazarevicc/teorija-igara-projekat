namespace C4.Core.AI;

// MINIMAX tačno kao na slajdu sa vežbi: dve grane (MAX i MIN), bez ikakvog odsecanja.
// Crveni je MAX, žuti je MIN, a sve vrednosti su iz ugla crvenog.
// Služi za učenje i kao "istina" u Algoritam lab-u: alfa-beta mora dati ISTU vrednost.
public sealed class Minimax
{
    readonly Evaluator _eval;
    public long Nodes { get; private set; }

    public Minimax(Evaluator? eval = null) => _eval = eval ?? new Evaluator();

    // Vraća vrednost korena (iz ugla crvenog) i najbolju kolonu za igrača na potezu.
    public int Search(Board b, int depth, out int bestCol)
    {
        Nodes = 1;
        bool max = b.ToMove == Player.Red;
        int best = max ? -Score.Inf : Score.Inf;
        bestCol = -1;

        int terminal = Terminal(b, 0);
        if (terminal != NotTerminal)                    // tabla puna ili pobeda u jednom potezu
        {
            bestCol = Moves.FirstWinningMove(b);
            return terminal;
        }

        foreach (int col in Moves.CenterOrder)
        {
            if (!b.CanPlay(col)) continue;
            b.Play(col);
            int v = MinimaxRec(b, depth - 1, !max, 1);
            b.Undo();
            if (max ? v > best : v < best) { best = v; bestCol = col; }
        }
        return best;
    }

    // function minimax(node, depth, maximizingPlayer)
    int MinimaxRec(Board b, int depth, bool maximizingPlayer, int ply)
    {
        Nodes++;
        int terminal = Terminal(b, ply);
        if (terminal != NotTerminal) return terminal;   // terminalni čvor
        if (depth == 0) return _eval.Evaluate(b, Player.Red); // heuristička vrednost čvora

        if (maximizingPlayer)
        {
            int bestValue = -Score.Inf;
            foreach (int col in Moves.CenterOrder)
            {
                if (!b.CanPlay(col)) continue;
                b.Play(col);                            // "for each child of node"
                int v = MinimaxRec(b, depth - 1, false, ply + 1);
                b.Undo();
                bestValue = Math.Max(bestValue, v);
            }
            return bestValue;
        }
        else
        {
            int bestValue = Score.Inf;
            foreach (int col in Moves.CenterOrder)
            {
                if (!b.CanPlay(col)) continue;
                b.Play(col);
                int v = MinimaxRec(b, depth - 1, true, ply + 1);
                b.Undo();
                bestValue = Math.Min(bestValue, v);
            }
            return bestValue;
        }
    }

    const int NotTerminal = int.MinValue;

    // Isto pravilo kao u svim ostalim algoritmima (inače se vrednosti ne bi mogle porediti):
    // puna tabla = 0; ako igrač na potezu može odmah da pobedi, to je vrednost čvora.
    static int Terminal(Board b, int ply)
    {
        if (b.IsFull) return 0;
        if (b.CanWinNow())
        {
            int win = Score.Win - (ply + 1);
            return b.ToMove == Player.Red ? win : -win;
        }
        return NotTerminal;
    }
}
