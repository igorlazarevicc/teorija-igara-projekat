using C4.Core.AI;

namespace C4.Core.Lab;

public enum MoveMark { Best, Good, Inaccuracy, Mistake, Only }

// Ocena jednog odigranog poteza.
//   Loss = koliko je odigrani potez gori od najboljeg (iz ugla onoga ko je igrao)
public sealed record MoveReview(int Ply, Player Mover, int Played, int BestMove,
                                int ScoreBest, int ScorePlayed, int Loss, MoveMark Mark)
{
    // Ocena posle poteza, iz ugla crvenog (za graf).
    public int ScoreRedAfter => Mover == Player.Red ? ScorePlayed : -ScorePlayed;

    public string Symbol => Mark switch
    {
        MoveMark.Only => "‼",
        MoveMark.Best => "✓",
        MoveMark.Good => "○",
        MoveMark.Inaccuracy => "?!",
        _ => "??",
    };
}

// Analiza cele partije: za svaku poziciju ponovo traži sve kolone i poredi odigran potez sa najboljim.
public static class GameAnalyzer
{
    public static List<MoveReview> Analyze(int[] moves, int msPerMove, CancellationToken ct,
                                           Action<int, int>? progress = null)
    {
        var searcher = new Searcher(options: new SearchOptions { ExactRootScores = true, TTLog2 = 18 });
        var b = new Board();
        var result = new List<MoveReview>();
        for (int i = 0; i < moves.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Invoke(i, moves.Length);

            var info = searcher.Run(b, new SearchLimits(msPerMove), ct);
            int played = moves[i];
            int best = info.Score;
            int playedScore = info.RootScores is { } rs && rs[played] != SearchInfo.Illegal ? rs[played] : best;
            int loss = Math.Max(0, best - playedScore);
            result.Add(new MoveReview(i, b.ToMove, played, info.BestMove, best, playedScore, loss,
                                      Classify(info, played, best, playedScore, loss)));
            b.Play(played);
        }
        progress?.Invoke(moves.Length, moves.Length);
        return result;
    }

    static MoveMark Classify(SearchInfo info, int played, int best, int playedScore, int loss)
    {
        bool bestWins = best >= Score.MateThreshold;
        bool playedWins = playedScore >= Score.MateThreshold;
        bool playedLoses = playedScore <= -Score.MateThreshold;
        bool bestLoses = best <= -Score.MateThreshold;

        if ((bestWins && !playedWins) || (playedLoses && !bestLoses)) return MoveMark.Mistake;
        if (loss == 0)
        {
            // Jedini potez: svi ostali gube, a ovaj ne.
            bool othersLose = info.RootScores is { } rs && Enumerable.Range(0, Board.Width)
                .Where(c => c != played && rs[c] != SearchInfo.Illegal)
                .All(c => rs[c] <= -Score.MateThreshold);
            bool hasOthers = info.RootScores is { } rs2 && Enumerable.Range(0, Board.Width)
                .Count(c => rs2[c] != SearchInfo.Illegal) > 1;
            return !playedLoses && othersLose && hasOthers ? MoveMark.Only : MoveMark.Best;
        }
        if (loss < 50) return MoveMark.Good;
        if (loss < 200) return MoveMark.Inaccuracy;
        return MoveMark.Mistake;
    }
}
