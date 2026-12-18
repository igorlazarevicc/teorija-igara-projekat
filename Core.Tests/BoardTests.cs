using C4.Core;

namespace C4.Tests;

public class BoardTests
{
    [Fact]
    public void NewBoard_IsEmpty_RedToMove()
    {
        var b = new Board();
        Assert.Equal(0, b.MoveCount);
        Assert.Equal(Player.Red, b.ToMove);
        Assert.Equal(0UL, b.Occupied);
        Assert.Equal(0UL, b.Hash);
        Assert.Equal(GameResult.Ongoing, b.Result);
    }

    [Fact]
    public void Play_LandsOnBottom_AndStacks()
    {
        var b = new Board();
        b.Play(3);
        b.Play(3);
        Assert.Equal(Player.Red, b.At(3, 0));
        Assert.Equal(Player.Yellow, b.At(3, 1));
        Assert.Null(b.At(3, 2));
        Assert.Equal(2, b.ColumnHeight(3));
        Assert.Equal(Player.Red, b.ToMove);
    }

    [Fact]
    public void FullColumn_CannotPlay()
    {
        var b = Board.FromMoves("111111");
        Assert.False(b.CanPlay(0));
        Assert.Throws<InvalidOperationException>(() => b.Play(0));
        Assert.True(b.CanPlay(1));
        Assert.False(b.CanPlay(-1));
        Assert.False(b.CanPlay(7));
    }

    [Fact]
    public void Undo_RestoresEverything()
    {
        var b = Board.FromMoves("4453");
        ulong red = b.Discs(Player.Red), yellow = b.Discs(Player.Yellow), hash = b.Hash;
        b.Play(1);
        b.Undo();
        Assert.Equal(red, b.Discs(Player.Red));
        Assert.Equal(yellow, b.Discs(Player.Yellow));
        Assert.Equal(hash, b.Hash);
        Assert.Equal(4, b.MoveCount);
        Assert.Equal(0, b.ColumnHeight(1));
    }

    [Theory]
    [InlineData("1122334")]      // horizontalno, crveni u redu 1
    [InlineData("1212121")]      // vertikalno u koloni 1
    [InlineData("12233434464")]  // dijagonala "/"
    [InlineData("76655454424")]  // dijagonala "\"
    public void FourInARow_RedWins(string moves)
    {
        var b = Board.FromMoves(moves);
        Assert.Equal(GameResult.RedWins, b.Result);
        Assert.Equal(4, System.Numerics.BitOperations.PopCount(b.WinningCells(Player.Red)));
    }

    [Fact]
    public void IsWinningMove_DoesNotChangeBoard()
    {
        var b = Board.FromMoves("112233");
        ulong hash = b.Hash;
        Assert.True(b.IsWinningMove(3));
        Assert.False(b.IsWinningMove(5));
        Assert.Equal(hash, b.Hash);
        Assert.Equal(6, b.MoveCount);
    }

    [Fact]
    public void NoWrapAround_BetweenColumns()
    {
        // Vrh kolone 1 (redovi 4, 5, 6 gledano od dna) + dno kolone 2: NIJE četvorka.
        ulong vertical = Board.Bit(0, 3) | Board.Bit(0, 4) | Board.Bit(0, 5) | Board.Bit(1, 0);
        Assert.False(Board.HasFour(vertical));
        // Prava četvorka radi.
        ulong real = Board.Bit(2, 0) | Board.Bit(3, 0) | Board.Bit(4, 0) | Board.Bit(5, 0);
        Assert.True(Board.HasFour(real));
    }

    [Fact]
    public void FullBoard_WithoutFour_IsDraw()
    {
        var b = Board.FromMoves(TestHelpers.DrawGame);
        Assert.True(b.IsFull);
        Assert.Equal(GameResult.Draw, b.Result);
    }

    [Fact]
    public void IncrementalHash_EqualsComputedHash()
    {
        var rng = new Random(1);
        for (int game = 0; game < 300; game++)
        {
            var b = new Board();
            while (!b.IsOver)
            {
                var legal = Enumerable.Range(0, Board.Width).Where(b.CanPlay).ToList();
                b.Play(legal[rng.Next(legal.Count)]);
                Assert.Equal(b.ComputeHash(), b.Hash);
            }
            while (b.MoveCount > 0)
            {
                b.Undo();
                Assert.Equal(b.ComputeHash(), b.Hash);
            }
            Assert.Equal(0UL, b.Hash);
        }
    }

    [Fact]
    public void Transposition_SamePosition_SameHash()
    {
        // Isti diskovi, drugačiji redosled poteza.
        Assert.Equal(Board.FromMoves("1234").Hash, Board.FromMoves("3214").Hash);
        Assert.NotEqual(Board.FromMoves("1234").Hash, Board.FromMoves("2143").Hash);
    }

    [Fact]
    public void Clone_IsIndependent()
    {
        var a = Board.FromMoves("44");
        var b = a.Clone();
        b.Play(0);
        Assert.Equal(2, a.MoveCount);
        Assert.Equal(3, b.MoveCount);
    }
}
