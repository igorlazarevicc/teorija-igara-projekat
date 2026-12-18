namespace C4.Core.AI;

// Pomoćne stvari oko poteza koje koriste svi algoritmi.
public static class Moves
{
    // Kolone od centra ka ivicama: srednje kolone učestvuju u najviše četvorki,
    // pa su najčešće najbolji potezi. Dobar redosled = alfa-beta seče ranije.
    public static readonly int[] CenterOrder = [3, 2, 4, 1, 5, 0, 6];

    // Prva kolona kojom igrač na potezu odmah pobeđuje, ili -1.
    public static int FirstWinningMove(Board b)
    {
        foreach (int c in CenterOrder)
            if (b.IsWinningMove(c)) return c;
        return -1;
    }
}
