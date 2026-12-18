using System.Diagnostics;
using C4.Core.AI;

namespace C4.Core.Lab;

// Jedan red tabele u Algoritam lab-u.
public sealed record LabRow(string Name, string Note, int BestCol, int ScoreRed, long Nodes, long Cutoffs, long TTHits, long Ms);

// Pokreće više algoritama na ISTOJ poziciji i ISTOJ dubini i meri ih.
// Svi koriste istu evaluaciju i ista pravila, pa MORAJU dati istu vrednost korena.
public static class LabRunner
{
    public const int MaxMinimaxDepth = 8;   // minimax obilazi sve: 7^8 ≈ 5,7 miliona listova

    public static IEnumerable<LabRow> Run(Board position, int depth, CancellationToken ct = default)
    {
        var b = position.Clone();
        var sw = new Stopwatch();

        if (depth <= MaxMinimaxDepth)
        {
            var mm = new Minimax();
            sw.Restart();
            int v = mm.Search(b, depth, out int col);
            yield return new LabRow("Minimax", "obilazi sve čvorove", col, v, mm.Nodes, 0, 0, sw.ElapsedMilliseconds);
        }
        ct.ThrowIfCancellationRequested();

        var ab = new AlphaBeta();
        sw.Restart();
        int abv = ab.Search(b, depth, out int abCol);
        yield return new LabRow("Alfa-beta", "kao na slajdu, fiksan redosled", abCol, abv, ab.Nodes, ab.Cutoffs, 0, sw.ElapsedMilliseconds);
        ct.ThrowIfCancellationRequested();

        yield return RunSearcher("+ redosled poteza", "history heuristika",
            new SearchOptions { UseTT = false, UsePvs = false, UseOrdering = true }, b, depth, ct);

        yield return RunSearcher("+ transpoziciona tabela", "pamti već viđene pozicije",
            new SearchOptions { UseTT = true, StrictTTDepth = true, UsePvs = false, UseOrdering = true }, b, depth, ct);

        yield return RunSearcher("+ PVS", "nulti prozor, kao u igri",
            new SearchOptions { UseTT = true, StrictTTDepth = true, UsePvs = true, UseOrdering = true }, b, depth, ct);
    }

    static LabRow RunSearcher(string name, string note, SearchOptions o, Board b, int depth, CancellationToken ct)
    {
        var s = new Searcher(options: o);
        var sw = Stopwatch.StartNew();
        var info = s.SearchFixedDepth(b, depth, ct);
        return new LabRow(name, note, info.BestMove, info.ScoreRed, info.Nodes, info.Cutoffs, info.TTHits, sw.ElapsedMilliseconds);
    }
}
