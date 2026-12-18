namespace C4.Core.AI;

// Protivnik sa karakterom: ista pretraga, drugačije težine, vreme i sklonost greškama.
public sealed record Personality(
    string Id,
    string Name,
    string Tagline,
    string Description,
    int Stars,              // jačina 1–5, za prikaz
    Weights Weights,
    int TimeMs,             // podrazumevano vreme po potezu
    int MaxDepth,           // gornja granica dubine
    double BlunderChance,   // verovatnoća da namerno ne odigra najbolji potez
    int BlunderMargin)      // koliko lošiji potez sme da izabere (100 = jedna jedinica)
{
    public static readonly Personality Pripravnik = new(
        "pripravnik", "Pripravnik", "uči, greši",
        "Gleda samo nekoliko poteza unapred i ponekad odigra drugi ili treći najbolji potez.",
        1, new Weights(), 300, 4, 0.35, 120);

    public static readonly Personality Bedem = new(
        "bedem", "Bedem", "brani se",
        "Protivničke pretnje mu smetaju više nego što ga raduju sopstvene. Strpljivo zatvara.",
        2, new Weights(Attack: 70, Defense: 140), 800, Board.Size, 0, 0);

    public static readonly Personality Jurisnik = new(
        "jurisnik", "Jurišnik", "napada",
        "Gura sopstvene trojke i pretnje, čak i kad time otvori nešto protivniku.",
        3, new Weights(Three: 70, Attack: 150, Defense: 80), 800, Board.Size, 0, 0);

    public static readonly Personality Lukavi = new(
        "lukavi", "Lukavi", "postavlja zamke",
        "Zna pravilo parnih i neparnih redova: pravi pretnje koje će se aktivirati kad se tabla popuni.",
        4, new Weights(Center: 12, ThreatGood: 200, ThreatBad: 30), 1500, Board.Size, 0, 0);

    public static readonly Personality Orakl = new(
        "orakl", "Orakl", "najjači",
        "Sve optimizacije, najviše vremena, bez grešaka. Kad igra prvi, skoro ga je nemoguće pobediti.",
        5, new Weights(), 3000, Board.Size, 0, 0);

    public static readonly IReadOnlyList<Personality> All = [Pripravnik, Bedem, Jurisnik, Lukavi, Orakl];

    public static Personality ById(string id) => All.FirstOrDefault(p => p.Id == id) ?? Lukavi;
}

public static class MoveChooser
{
    // Konačan izbor poteza za ličnost. Ličnost sa greškama ponekad bira slabiji potez,
    // ali NIKAD ne propušta pobedu i nikad ne bira potez koji vodi u dokazan poraz.
    public static int Choose(SearchInfo info, Personality p, Random rng)
    {
        if (info.BestMove < 0 || info.RootScores is null || p.BlunderChance <= 0) return info.BestMove;
        if (info.Score >= Score.MateThreshold) return info.BestMove;
        if (rng.NextDouble() >= p.BlunderChance) return info.BestMove;

        var candidates = Enumerable.Range(0, Board.Width)
            .Where(c => c != info.BestMove)
            .Where(c => info.RootScores[c] != SearchInfo.Illegal)
            .Where(c => info.RootScores[c] > -Score.MateThreshold)
            .Where(c => info.RootScores[c] >= info.Score - p.BlunderMargin)
            .ToList();
        return candidates.Count == 0 ? info.BestMove : candidates[rng.Next(candidates.Count)];
    }
}
