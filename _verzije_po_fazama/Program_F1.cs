using C4.Core;

// FAZA 1: dva igrača u terminalu (X = crveni, O = žuti). Proveravamo pravila pre AI-ja i grafike.
// Pokretanje: dotnet run --project Konzola

Console.OutputEncoding = System.Text.Encoding.UTF8;
var board = new Board();
Console.WriteLine("Četiri u red — dva igrača. Unesi kolonu 1–7, 'u' za undo, 'q' za kraj.\n");

while (!board.IsOver)
{
    Console.WriteLine(board);
    string who = board.ToMove == Player.Red ? "X (crveni)" : "O (žuti)";
    Console.Write($"Na potezu {who}: ");
    string? line = Console.ReadLine()?.Trim();
    if (line is null || line == "q") return;
    if (line == "u")
    {
        if (board.MoveCount > 0) board.Undo();
        continue;
    }
    if (!int.TryParse(line, out int col) || !board.CanPlay(col - 1))
    {
        Console.WriteLine("Nevažeća kolona.\n");
        continue;
    }
    board.Play(col - 1);
}

Console.WriteLine(board);
Console.WriteLine(board.Result switch
{
    GameResult.RedWins => "Pobedio je X (crveni)!",
    GameResult.YellowWins => "Pobedio je O (žuti)!",
    _ => "Nerešeno.",
});
