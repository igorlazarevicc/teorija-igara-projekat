namespace C4.Core.AI;

// ALFA-BETA tačno kao na slajdu: minimax + granice α i β.
//   α = najbolje što MAX (crveni) sebi već može da garantuje na ovoj putanji
//   β = najbolje što MIN (žuti) sebi već može da garantuje na ovoj putanji
// Kad β ≤ α, ostatak dece ne može da promeni odluku iznad nas, pa ga preskačemo (odsecanje).
// Fiksna dubina, bez transpozicione tabele, fiksan redosled kolona (od centra).
public sealed class AlphaBeta
{
    readonly Evaluator _eval;
    public long Nodes { get; private set; }
    public long Cutoffs { get; private set; }

    public AlphaBeta(Evaluator? eval = null) => _eval = eval ?? new Evaluator();

    public int Search(Board b, int depth, out int bestCol)
    {
        Nodes = 1; Cutoffs = 0;
        bestCol = -1;
        if (b.IsFull) return 0;
        if (b.CanWinNow())
        {
            bestCol = Moves.FirstWinningMove(b);
            return b.ToMove == Player.Red ? Score.Win - 1 : -(Score.Win - 1);
        }

        bool max = b.ToMove == Player.Red;
        int alpha = -Score.Inf, beta = Score.Inf;
        int best = max ? -Score.Inf : Score.Inf;
        foreach (int col in Moves.CenterOrder)
        {
            if (!b.CanPlay(col)) continue;
            b.Play(col);
            int v = AlphaBetaRec(b, depth - 1, alpha, beta, !max, 1);
            b.Undo();
            if (max ? v > best : v < best) { best = v; bestCol = col; }
            if (max) alpha = Math.Max(alpha, best); else beta = Math.Min(beta, best);
            // U korenu nema odsecanja: β je uvek +∞ za MAX (i α je −∞ za MIN).
        }
        return best;
    }

    // function alphabeta(node, depth, α, β, maximizingPlayer)
    int AlphaBetaRec(Board b, int depth, int alpha, int beta, bool maximizingPlayer, int ply)
    {
        Nodes++;
        if (b.IsFull) return 0;
        if (b.CanWinNow())
        {
            int win = Score.Win - (ply + 1);
            return b.ToMove == Player.Red ? win : -win;
        }
        if (depth == 0) return _eval.Evaluate(b, Player.Red);

        if (maximizingPlayer)
        {
            int v = -Score.Inf;
            foreach (int col in Moves.CenterOrder)
            {
                if (!b.CanPlay(col)) continue;
                b.Play(col);
                v = Math.Max(v, AlphaBetaRec(b, depth - 1, alpha, beta, false, ply + 1));
                b.Undo();
                alpha = Math.Max(alpha, v);
                if (beta <= alpha) { Cutoffs++; break; }      // β odsecanje
            }
            return v;
        }
        else
        {
            int v = Score.Inf;
            foreach (int col in Moves.CenterOrder)
            {
                if (!b.CanPlay(col)) continue;
                b.Play(col);
                v = Math.Min(v, AlphaBetaRec(b, depth - 1, alpha, beta, true, ply + 1));
                b.Undo();
                beta = Math.Min(beta, v);
                if (beta <= alpha) { Cutoffs++; break; }      // α odsecanje
            }
            return v;
        }
    }
}
