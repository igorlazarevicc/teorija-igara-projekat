using C4.Core;

namespace C4.Tests;

static class TestHelpers
{
    // Nasumična pozicija sa `moves` poteza u kojoj partija još traje i niko ne može odmah da pobedi.
    public static Board RandomPosition(Random rng, int moves)
    {
        while (true)
        {
            var b = new Board();
            bool ok = true;
            for (int i = 0; i < moves && ok; i++)
            {
                var legal = Enumerable.Range(0, Board.Width).Where(c => b.CanPlay(c) && !b.IsWinningMove(c)).ToList();
                if (legal.Count == 0) { ok = false; break; }
                b.Play(legal[rng.Next(legal.Count)]);
                if (b.IsOver) ok = false;
            }
            if (ok && !b.CanWinNow()) return b;
        }
    }

    // Nerešena partija od 42 poteza (pronađena pretragom, proverena testom).
    public const string DrawGame = "643426421252361677317153414534371522655677";
}
