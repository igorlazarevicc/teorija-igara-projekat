using System;
using C4.Core;
using C4.Game.Play;
using C4.Game.Screens;
using C4.Game.Viz;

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
        game.TreeRequested += OpenTree;     // FAZA 6
        game.LabRequested += OpenLab;       // FAZA 6
        Router.Replace(game);
    }

    // FAZA 6: stablo pretrage i Algoritam lab idu PREKO trenutnog ekrana (Push).
    public static void OpenTree(Board board, Action? onClosed) => Router.Push(new TreeScreen(board), onClosed);

    public static void OpenLab(Board board, Action? onClosed) => Router.Push(new LabScreen(board), onClosed);

    public static void OpenLab(Board board) => OpenLab(board, null);
}
