using C4.Core;
using C4.Core.AI;

namespace C4.Tests;

public class EvaluatorTests
{
    [Fact]
    public void Windows_Count_Is69()
    {
        Assert.Equal(69, Evaluator.Windows.Length);
    }

    [Fact]
    public void EmptyBoard_IsZero()
    {
        Assert.Equal(0, new Evaluator().Evaluate(new Board(), Player.Red));
    }

    [Fact]
    public void Evaluation_IsZeroSum()
    {
        var rng = new Random(2);
        var e = new Evaluator(new Weights(Attack: 150, Defense: 70));
        for (int i = 0; i < 200; i++)
        {
            var b = TestHelpers.RandomPosition(rng, rng.Next(1, 20));
            Assert.Equal(e.Evaluate(b, Player.Red), -e.Evaluate(b, Player.Yellow));
        }
    }

    [Fact]
    public void MirroredPosition_SameEvaluation()
    {
        var rng = new Random(3);
        var e = new Evaluator();
        for (int i = 0; i < 200; i++)
        {
            var b = TestHelpers.RandomPosition(rng, rng.Next(1, 20));
            var mirror = new Board();
            foreach (int c in b.History) mirror.Play(Board.Width - 1 - c);
            Assert.Equal(e.Evaluate(b, Player.Red), e.Evaluate(mirror, Player.Red));
        }
    }

    [Fact]
    public void CenterDisc_IsBetterThanEdgeDisc()
    {
        var e = new Evaluator();
        Assert.True(e.Evaluate(Board.FromMoves("4"), Player.Red) > e.Evaluate(Board.FromMoves("1"), Player.Red));
    }

    [Fact]
    public void ThreatCells_FindsTheMissingCell()
    {
        var b = Board.FromMoves("172737");                    // crveni: kolone 1, 2, 3 u redu 1
        ulong t = Evaluator.ThreatCells(b, Player.Red);
        Assert.Equal(Board.Bit(3, 0), t);
    }
}
