using C4.Core;
using C4.Core.AI;
using C4.Core.Lab;

namespace C4.Tests;

public class SearchTests
{
    static readonly SearchOptions[] Variants =
    [
        new() { UseTT = false, UsePvs = false, UseOrdering = false },
        new() { UseTT = false, UsePvs = false, UseOrdering = true },
        new() { UseTT = true, StrictTTDepth = true, UsePvs = false },
        new() { UseTT = true, StrictTTDepth = true, UsePvs = true },
        new() { UseTT = true, StrictTTDepth = true, UsePvs = true, ExactRootScores = true },
    ];

    [Fact]
    public void AllAlgorithms_FindWinInOne()
    {
        var b = Board.FromMoves("112233");                    // crveni ima 3 u redu 1, na potezu je
        new Minimax().Search(b, 3, out int mm);
        new AlphaBeta().Search(b, 3, out int ab);
        var s = new Searcher().Run(b, new SearchLimits(500), CancellationToken.None);
        Assert.Equal(3, mm);
        Assert.Equal(3, ab);
        Assert.Equal(3, s.BestMove);
        Assert.Equal("+#1", Score.Format(s.ScoreRed));
    }

    [Fact]
    public void Searcher_BlocksWinInOne()
    {
        var b = Board.FromMoves("17273");                     // žuti mora da blokira kolonu 4
        var s = new Searcher().Run(b, new SearchLimits(500), CancellationToken.None);
        Assert.Equal(3, s.BestMove);
    }

    // NAJVAŽNIJI TEST: odsecanje ne menja vrednost.
    // Minimax, alfa-beta i sve varijante Searcher-a daju ISTU vrednost korena.
    [Fact]
    public void AlphaBeta_AndAllVariants_EqualMinimax()
    {
        var rng = new Random(4);
        for (int i = 0; i < 40; i++)
        {
            var b = TestHelpers.RandomPosition(rng, rng.Next(0, 24));
            int depth = rng.Next(1, 6);
            int mm = new Minimax().Search(b, depth, out _);
            int ab = new AlphaBeta().Search(b, depth, out _);
            Assert.Equal(mm, ab);
            foreach (var o in Variants)
            {
                var info = new Searcher(options: o).SearchFixedDepth(b, depth);
                Assert.Equal(mm, info.ScoreRed);
            }
        }
    }

    [Fact]
    public void AlphaBeta_VisitsFewerNodes_ThanMinimax()
    {
        var b = new Board();
        var mm = new Minimax();
        var ab = new AlphaBeta();
        mm.Search(b, 6, out _);
        ab.Search(b, 6, out _);
        Assert.True(ab.Nodes < mm.Nodes / 5);
    }

    [Fact]
    public void Run_RespectsTimeLimit_AndDeepens()
    {
        var depths = new List<int>();
        var s = new Searcher();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var final = s.Run(new Board(), new SearchLimits(300), CancellationToken.None, i => { if (!i.IsFinal) depths.Add(i.Depth); });
        Assert.True(sw.ElapsedMilliseconds < 900, $"trajalo {sw.ElapsedMilliseconds} ms");
        Assert.True(final.IsFinal);
        Assert.InRange(final.BestMove, 0, 6);
        Assert.True(depths.Count >= 5);
        for (int i = 1; i < depths.Count; i++) Assert.Equal(depths[i - 1] + 1, depths[i]);
    }

    [Fact]
    public void Run_StopsWhenCancelled_WithAMove()
    {
        using var cts = new CancellationTokenSource(100);
        var final = new Searcher().Run(new Board(), new SearchLimits(60_000), cts.Token);
        Assert.True(final.ElapsedMs < 1000);
        Assert.InRange(final.BestMove, 0, 6);
    }

    [Fact]
    public void Run_DoesNotChangeTheBoard_EvenWhenTimeRunsOut()
    {
        var b = Board.FromMoves("4453");
        ulong hash = b.Hash;
        new Searcher().Run(b, new SearchLimits(5), CancellationToken.None);
        Assert.Equal(hash, b.Hash);
        Assert.Equal(4, b.MoveCount);
        Assert.Equal(b.ComputeHash(), b.Hash);
    }

    [Fact]
    public void Run_OnFinishedGame_ReturnsNoMove()
    {
        var final = new Searcher().Run(Board.FromMoves("1122334"), new SearchLimits(100), CancellationToken.None);
        Assert.Equal(-1, final.BestMove);
    }

    [Fact]
    public void ExactRootScores_BestColumnHasBestScore()
    {
        var b = Board.FromMoves("4433");
        var info = new Searcher(options: new SearchOptions { ExactRootScores = true }).SearchFixedDepth(b, 6);
        Assert.NotNull(info.RootScores);
        Assert.Equal(info.Score, info.RootScores![info.BestMove]);
        Assert.Equal(info.RootScores.Where(s => s != SearchInfo.Illegal).Max(), info.Score);
        Assert.True(info.Lines.Count >= 3);
    }

    [Fact]
    public void Pripravnik_NeverMissesAWin()
    {
        var b = Board.FromMoves("112233");
        var info = new Searcher(options: new SearchOptions { ExactRootScores = true }).SearchFixedDepth(b, 3);
        var rng = new Random(5);
        for (int i = 0; i < 200; i++)
            Assert.Equal(3, MoveChooser.Choose(info, Personality.Pripravnik with { BlunderChance = 1.0 }, rng));
    }

    [Fact]
    public void TreeTracer_Value_EqualsAlphaBeta()
    {
        var rng = new Random(6);
        for (int i = 0; i < 20; i++)
        {
            var b = TestHelpers.RandomPosition(rng, rng.Next(0, 20));
            int depth = rng.Next(1, 4);
            var tree = TreeTracer.Build(b, depth, nodeCap: 100_000);
            int ab = new AlphaBeta().Search(b, depth, out _);
            Assert.Equal(ab, tree.Value);
            Assert.True(tree.OnPv);
        }
    }

    [Fact]
    public void TreeTracer_RespectsNodeCap()
    {
        var tree = TreeTracer.Build(new Board(), 5, nodeCap: 200);
        Assert.True(TreeTracer.CountNodes(tree) <= 200 + Board.Width * 5);
    }

    [Fact]
    public void Lab_AllRows_SameValue()
    {
        var rows = LabRunner.Run(Board.FromMoves("4453"), 5).ToList();
        Assert.Equal(5, rows.Count);
        Assert.All(rows, r => Assert.Equal(rows[0].ScoreRed, r.ScoreRed));
        Assert.True(rows[^1].Nodes < rows[0].Nodes);
    }

    [Fact]
    public void Analyzer_MarksABlunder()
    {
        // Žuti (potez 6) ne blokira kolonu 4, pa crveni dobija.
        int[] moves = "1727374".Select(ch => ch - '1').ToArray();
        var review = GameAnalyzer.Analyze(moves, 100, CancellationToken.None);
        Assert.Equal(MoveMark.Mistake, review[5].Mark);
        Assert.Equal(3, review[5].BestMove);
    }
}
