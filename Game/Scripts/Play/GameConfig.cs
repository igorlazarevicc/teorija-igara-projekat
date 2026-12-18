using C4.Core;
using C4.Core.AI;

namespace C4.Game.Play;

public enum GameMode { HumanVsAi, HumanVsHuman, AiVsAi }

// Sve što ekran igre treba da zna o partiji, izabrano na ekranu "Nova partija".
public sealed record GameConfig(
    GameMode Mode,
    Player HumanColor,       // važi samo za HumanVsAi
    Personality RedAi,       // AI koji igra crvenim (ako crvenim igra AI)
    Personality YellowAi,    // AI koji igra žutim (ako žutim igra AI)
    int TimeMs,              // vreme po potezu za AI
    bool ShowThinking)       // prikazuj eval bar, linije, ocene kolona…
{
    public static GameConfig Default =>
        new(GameMode.HumanVsAi, Player.Red, Personality.Lukavi, Personality.Lukavi, 1000, true);

    // Ličnost koja igra datom bojom, ili null ako tom bojom igra čovek.
    public Personality? AiFor(Player p) => Mode switch
    {
        GameMode.HumanVsHuman => null,
        GameMode.HumanVsAi when p == HumanColor => null,
        _ => p == Player.Red ? RedAi : YellowAi,
    };

    public bool IsHuman(Player p) => AiFor(p) is null;

    // Ime za prikaz: "Ti", "Igrač 1", ili ime ličnosti.
    public string NameOf(Player p) => AiFor(p) is { } ai ? ai.Name
        : Mode == GameMode.HumanVsHuman ? (p == Player.Red ? "Igrač 1" : "Igrač 2")
        : "Ti";
}
