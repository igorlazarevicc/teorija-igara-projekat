using C4.Game.Play;
using C4.Game.Screens;

namespace C4.Game;

// Navigacija kroz aplikaciju na jednom mestu. Ekrani zovu App.X(), a ne prave jedni druge direktno.
public static class App
{
    public static ScreenRouter Router { get; set; } = null!;

    public static void ShowMenu() => Router.Replace(new MainMenu());

    public static void ShowNewGame(int mode) => Router.Replace(new NewGameScreen(mode));

    public static void ShowSettings() => Router.Push(new SettingsScreen());

    public static void Back() => Router.Pop();

    public static void StartGame(GameConfig cfg)
    {
        var game = new GameScreen(cfg);
        game.ExitRequested += ShowMenu;
        Router.Replace(game);
    }
}
