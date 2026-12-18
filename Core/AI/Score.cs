using System.Globalization;

namespace C4.Core.AI;

// Kako se predstavljaju ocene pozicija.
//
// Heuristička ocena je "obična" vrednost (oko ±100 po jedinici prednosti).
// Pobeda vredi Win - ply, gde je ply broj polupoteza od korena do pobede:
// brža pobeda daje veći broj, pa AI bira najbržu pobedu i najsporiji poraz.
public static class Score
{
    public const int Win = 1_000_000;
    public const int Inf = 10_000_000;            // veće od svake moguće ocene (za alfa/beta)
    public const int MateThreshold = Win - 1_000;  // sve iznad ovoga je dokazana pobeda
    public const int HeuristicCap = 50_000;        // heuristika nikad ne izgleda kao pobeda

    public static bool IsMate(int s) => Math.Abs(s) >= MateThreshold;

    // Za koliko SOPSTVENIH poteza strana sa pozitivnom ocenom dobija.
    public static int MovesToWin(int s) => (Win - Math.Abs(s) + 1) / 2;

    // Tekst za prikaz: "+1.25", "-0.40", "+#3" (crveni dobija za 3 poteza), "-#2".
    public static string Format(int scoreRed)
    {
        if (IsMate(scoreRed))
            return (scoreRed > 0 ? "+#" : "-#") + MovesToWin(scoreRed);
        return (scoreRed >= 0 ? "+" : "") + (scoreRed / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
    }

    // Ocene pobede zavise od ply-ja. U transpozicionoj tabeli ih čuvamo relativno u odnosu na čvor,
    // jer se ista pozicija može naći na drugoj dubini u stablu.
    public static int ToTT(int s, int ply) => s >= MateThreshold ? s + ply : s <= -MateThreshold ? s - ply : s;
    public static int FromTT(int s, int ply) => s >= MateThreshold ? s - ply : s <= -MateThreshold ? s + ply : s;
}
