namespace C4.Core;

// Dva igrača. Crveni uvek igra prvi.
public enum Player { Red = 0, Yellow = 1 }

// Stanje partije.
public enum GameResult { Ongoing, RedWins, YellowWins, Draw }

public static class PlayerExtensions
{
    // Protivnik datog igrača.
    public static Player Other(this Player p) => p == Player.Red ? Player.Yellow : Player.Red;

    // Ime za prikaz u igri.
    public static string Name(this Player p) => p == Player.Red ? "Crveni" : "Žuti";
}
