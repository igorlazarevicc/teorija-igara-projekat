using C4.Core;
using C4.Core.AI;

// Igra u terminalu: ti si X (crveni, igraš prvi), AI je O (žuti).
// Služi da proveriš pravila i AI PRE nego što postoji ijedan piksel grafike.
// Pokretanje: dotnet run --project Konzola        (opciono: vreme u ms, npr. dotnet run --project Konzola 2000)

Console.OutputEncoding = System.Text.Encoding.UTF8;
int timeMs = args.Length > 0 && int.TryParse(args[0], out int t) ? t : 1000;

var board = new Board();
var ai = new Searcher();
Console.WriteLine($"Četiri u red — ti si X, AI je O ({timeMs} ms po potezu). Unesi kolonu 1–7, 'u' za undo, 'q' za kraj.\n");

while (!board.IsOver)
{
    Console.WriteLine(board);
    if (board.ToMove == Player.Red)
    {
        Console.Write("Tvoj potez: ");
        string? line = Console.ReadLine()?.Trim();
        if (line is null || line == "q") return;
        if (line == "u" && board.MoveCount >= 2) { board.Undo(); board.Undo(); continue; }
        if (!int.TryParse(line, out int col) || !board.CanPlay(col - 1))
        {
            Console.WriteLine("Nevažeća kolona.\n");
            continue;
        }
        board.Play(col - 1);
    }
    else
    {
        var info = ai.Run(board, new SearchLimits(timeMs), CancellationToken.None,
            i => { if (!i.IsFinal) Console.Write($"\r  dubina {i.Depth,2}  ocena {Score.Format(i.ScoreRed),7}  čvorova {i.Nodes,10:N0}"); });
        Console.WriteLine();
        Console.WriteLine($"AI igra kolonu {info.BestMove + 1}  (dubina {info.Depth}, {info.NodesPerSecond:N0} čvorova/s, " +
                          $"linija: {string.Join(" ", info.Pv.Select(c => c + 1))})\n");
        board.Play(info.BestMove);
    }
}

Console.WriteLine(board);
Console.WriteLine(board.Result switch
{
    GameResult.RedWins => "Pobedio si!",
    GameResult.YellowWins => "AI je pobedio.",
    _ => "Nerešeno.",
});
