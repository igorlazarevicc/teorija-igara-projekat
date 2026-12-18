using System.Diagnostics;

namespace C4.Core.AI;

// Pretraga koju igra stvarno koristi:
//   negamax alfa-beta + (opciono) PVS + transpoziciona tabela + redosled poteza (history)
//   + iterative deepening + vremensko ograničenje.
//
// NEGAMAX: umesto dve grane (MAX/MIN) koristi jednu, jer važi max(a, b) = -min(-a, -b).
// Ocena je uvek iz ugla igrača NA POTEZU, pa se vrednost deteta samo okrene: -Negamax(dete).
public sealed class Searcher
{
    public SearchOptions Options { get; }
    public Evaluator Evaluator { get; }

    readonly TranspositionTable _tt;
    readonly long[,] _history = new long[2, Board.Width];
    readonly Stopwatch _sw = new();

    CancellationToken _ct;
    long _timeMs;
    int _iterDepth;
    long _nodes, _cutoffs;
    int _rootBest;

    public Searcher(Weights? weights = null, SearchOptions? options = null)
    {
        Options = options ?? new SearchOptions();
        Evaluator = new Evaluator(weights);
        _tt = new TranspositionTable(Options.TTLog2);
    }

    // Nova partija: zaboravi sve što je naučeno o prethodnoj.
    public void Reset()
    {
        _tt.Clear();
        Array.Clear(_history);
    }

    // ITERATIVE DEEPENING: pretraži do dubine 1, pa 2, pa 3… dok ne istekne vreme.
    // Posle svake završene dubine javlja rezultat (report). Nezavršena dubina se odbacuje.
    public SearchInfo Run(Board root, SearchLimits limits, CancellationToken ct, Action<SearchInfo>? report = null)
    {
        // Radimo na KOPIJI: kad istekne vreme, izuzetak prekida rekurziju usred poteza
        // (Undo se preskoči), pa bi originalna tabla ostala pokvarena.
        root = root.Clone();
        Begin(root, ct, limits.TimeMs);
        if (root.IsOver) return SearchInfo.Empty(root.ToMove);

        SearchInfo? last = null;
        int maxDepth = Math.Min(limits.MaxDepth, Board.Size - root.MoveCount);
        for (int depth = 1; depth <= maxDepth; depth++)
        {
            _iterDepth = depth;
            int score;
            int[]? rootScores;
            try { score = SearchRoot(root, depth, out rootScores); }
            catch (SearchAbortedException) { break; }

            last = MakeInfo(root, depth, score, rootScores, isFinal: false);
            report?.Invoke(last);

            if (Score.IsMate(score)) break;                    // pobeda ili poraz su dokazani
            if (_sw.ElapsedMilliseconds * 2 > _timeMs) break;  // sledeća dubina sigurno ne bi stigla
        }

        var final = (last ?? MakeInfo(root, 0, 0, null, false)) with { IsFinal = true, ElapsedMs = _sw.ElapsedMilliseconds };
        report?.Invoke(final);
        return final;
    }

    // Jedna pretraga tačno do zadate dubine, bez vremenskog limita (za Algoritam lab).
    public SearchInfo SearchFixedDepth(Board root, int depth, CancellationToken ct = default)
    {
        root = root.Clone();
        Begin(root, ct, long.MaxValue);
        _iterDepth = depth;
        int score = SearchRoot(root, depth, out int[]? rootScores);
        return MakeInfo(root, depth, score, rootScores, isFinal: true);
    }

    void Begin(Board root, CancellationToken ct, long timeMs)
    {
        _ct = ct;
        _timeMs = timeMs;
        _nodes = _cutoffs = 0;
        _rootBest = -1;
        _tt.NewSearch();
        Evaluator.Owner = root.ToMove;          // AI je igrač koji je na potezu u korenu
        for (int p = 0; p < 2; p++)             // history "stari": trend ostaje, detalji blede
            for (int c = 0; c < Board.Width; c++)
                _history[p, c] /= 2;
        _sw.Restart();
    }

    // Proverava se na svakih 1024 čvora (provera sata u svakom čvoru bi usporila pretragu).
    void CheckTime()
    {
        if (_iterDepth <= 1) return;            // dubina 1 se uvek završi: uvek postoji neki potez
        if (_ct.IsCancellationRequested || _sw.ElapsedMilliseconds >= _timeMs)
            throw new SearchAbortedException();
    }

    int SearchRoot(Board b, int depth, out int[]? rootScores)
    {
        rootScores = null;
        if (!Options.ExactRootScores)
            return Negamax(b, depth, -Score.Inf, Score.Inf, 0);

        // Svaka kolona dobija pun prozor, pa je njena ocena TAČNA (ne samo granica).
        _nodes++;
        int win = Moves.FirstWinningMove(b);
        if (win >= 0) { _rootBest = win; return Score.Win - 1; }

        var scores = new int[Board.Width];
        Array.Fill(scores, SearchInfo.Illegal);
        Span<int> moves = stackalloc int[Board.Width];
        int n = OrderMoves(b, TTMove(b), moves);
        int best = -Score.Inf;
        for (int i = 0; i < n; i++)
        {
            int col = moves[i];
            b.Play(col);
            int s = -Negamax(b, depth - 1, -Score.Inf, Score.Inf, 1);
            b.Undo();
            scores[col] = s;
            if (s > best) { best = s; _rootBest = col; }
        }
        if (Options.UseTT) _tt.Store(b.Hash, depth, Score.ToTT(best, 0), Bound.Exact, _rootBest);
        rootScores = scores;
        return best;
    }

    // Srce pretrage. Vraća ocenu za igrača na potezu u poziciji b.
    int Negamax(Board b, int depth, int alpha, int beta, int ply)
    {
        if ((++_nodes & 1023) == 0) CheckTime();

        if (b.IsFull) return 0;                                  // nerešeno
        int win = Moves.FirstWinningMove(b);
        if (win >= 0)                                            // pobeda u jednom potezu
        {
            if (ply == 0) _rootBest = win;
            return Score.Win - (ply + 1);
        }
        if (depth == 0) return Evaluator.Evaluate(b, b.ToMove);  // horizont: heuristika

        // 1) Transpoziciona tabela: da li smo ovu poziciju već računali?
        int alphaOrig = alpha;
        int ttMove = -1;
        if (Options.UseTT && _tt.Probe(b.Hash, out TTEntry e))
        {
            ttMove = e.BestMove;
            bool deepEnough = Options.StrictTTDepth ? e.Depth == depth : e.Depth >= depth;
            if (ply > 0 && deepEnough)                           // u korenu nam treba i potez, pa ne sečemo
            {
                int s = Score.FromTT(e.Score, ply);
                if (e.Flag == Bound.Exact) return s;
                if (e.Flag == Bound.Lower && s >= beta) return s;
                if (e.Flag == Bound.Upper && s <= alpha) return s;
            }
        }

        // 2) Redosled poteza: najverovatnije najbolji potez ide prvi -> više odsecanja.
        Span<int> moves = stackalloc int[Board.Width];
        int n = OrderMoves(b, ttMove, moves);

        int best = -Score.Inf;
        int bestMove = moves[0];
        for (int i = 0; i < n; i++)
        {
            int col = moves[i];
            b.Play(col);
            int s;
            if (!Options.UsePvs || i == 0)
            {
                s = -Negamax(b, depth - 1, -beta, -alpha, ply + 1);
            }
            else
            {
                // PVS: pretpostavljamo da prvi potez ostaje najbolji i ovaj samo PROVERAVAMO
                // nultim prozorom (alpha, alpha+1). Ako je ipak bolji, ponovo ga pretražujemo punim prozorom.
                s = -Negamax(b, depth - 1, -alpha - 1, -alpha, ply + 1);
                if (s > alpha && s < beta)
                    s = -Negamax(b, depth - 1, -beta, -alpha, ply + 1);
            }
            b.Undo();

            if (s > best) { best = s; bestMove = col; }
            if (s > alpha) alpha = s;
            if (alpha >= beta)                                   // β odsecanje
            {
                _cutoffs++;
                if (Options.UseOrdering) _history[(int)b.ToMove, col] += depth * depth;
                break;
            }
        }

        // 3) Zapamti rezultat i vrstu granice.
        if (Options.UseTT)
        {
            Bound flag = best <= alphaOrig ? Bound.Upper : best >= beta ? Bound.Lower : Bound.Exact;
            _tt.Store(b.Hash, depth, Score.ToTT(best, ply), flag, bestMove);
        }
        if (ply == 0) _rootBest = bestMove;
        return best;
    }

    int TTMove(Board b) => Options.UseTT && _tt.Probe(b.Hash, out TTEntry e) ? e.BestMove : -1;

    // Legalni potezi u redosledu: TT potez, pa po history vrednosti, pa od centra ka ivicama.
    int OrderMoves(Board b, int ttMove, Span<int> moves)
    {
        int n = 0;
        foreach (int c in Moves.CenterOrder)
            if (b.CanPlay(c)) moves[n++] = c;
        if (!Options.UseOrdering) return n;

        int side = (int)b.ToMove;
        for (int i = 1; i < n; i++)                              // stabilno sortiranje umetanjem
        {
            int cur = moves[i];
            long key = Key(cur);
            int j = i - 1;
            while (j >= 0 && Key(moves[j]) < key) { moves[j + 1] = moves[j]; j--; }
            moves[j + 1] = cur;
        }
        return n;

        long Key(int c) => c == ttMove ? long.MaxValue : _history[side, c];
    }

    SearchInfo MakeInfo(Board root, int depth, int score, int[]? rootScores, bool isFinal)
    {
        int best = _rootBest;
        if (best < 0) best = Moves.CenterOrder.FirstOrDefault(root.CanPlay, -1);
        int[] pv = best >= 0 ? ExtractPv(root, best, Math.Max(depth, 1)) : [];

        var lines = new List<Line>();
        if (rootScores is not null)
        {
            foreach (int c in Enumerable.Range(0, Board.Width)
                         .Where(c => rootScores[c] != SearchInfo.Illegal)
                         .OrderByDescending(c => rootScores[c]).Take(3))
                lines.Add(new Line(rootScores[c], ExtractPv(root, c, Math.Max(depth, 1))));
        }
        else if (pv.Length > 0)
        {
            lines.Add(new Line(score, pv));
        }

        return new SearchInfo(depth, score, root.ToMove, best, pv, lines, rootScores,
            _nodes, _cutoffs, _tt.Probes, _tt.Hits, _sw.ElapsedMilliseconds, isFinal);
    }

    // Glavna varijanta: prvi potez, pa najbolji potezi zapamćeni u TT-u, dok ima podataka.
    int[] ExtractPv(Board root, int first, int maxLen)
    {
        var b = root.Clone();
        var pv = new List<int>();
        int m = first;
        while (m >= 0 && pv.Count < maxLen && b.CanPlay(m))
        {
            bool wins = b.IsWinningMove(m);
            pv.Add(m);
            b.Play(m);
            if (wins || b.IsFull) break;
            int w = Moves.FirstWinningMove(b);
            if (w >= 0) { m = w; continue; }
            m = Options.UseTT && _tt.Peek(b.Hash, out TTEntry e) ? e.BestMove : -1;
        }
        return pv.ToArray();
    }
}
