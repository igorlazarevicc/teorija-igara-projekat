using System.Collections.Concurrent;

namespace C4.Core.AI;

// Pokreće pretragu u POZADINSKOJ NITI, da se prozor igre ne zamrzne dok AI misli.
// Rezultati idu kroz red (ConcurrentQueue), a igra ih čita iz glavne niti, svaki frejm.
// Sve metode ove klase poziva SAMO glavna nit (igra).
public sealed class SearchManager : IDisposable
{
    readonly ConcurrentQueue<(int Id, SearchInfo Info)> _queue = new();
    CancellationTokenSource? _cts;
    Task? _task;
    int _id;

    // Searcher sme da se zameni samo kad pretraga ne radi (npr. drugi protivnik u AI vs AI).
    public Searcher Searcher { get; set; }

    public SearchManager(Searcher searcher) => Searcher = searcher;

    public bool IsRunning => _task is { IsCompleted: false };

    // Zaustavi staru pretragu i pokreni novu na KOPIJI table. Vraća broj (id) pretrage.
    public int Start(Board board, SearchLimits limits)
    {
        Stop();
        var copy = board.Clone();
        int id = ++_id;
        var cts = new CancellationTokenSource();
        var searcher = Searcher;
        _cts = cts;
        _task = Task.Run(() =>
        {
            try
            {
                searcher.Run(copy, limits, cts.Token, info => _queue.Enqueue((id, info)));
            }
            catch (Exception ex)
            {
                // Greška nikad ne sme da ostavi igru da čeka zauvek.
                _queue.Enqueue((id, SearchInfo.Empty(copy.ToMove, ex.Message)));
            }
        });
        return id;
    }

    // "Igraj sad": prekini pretragu, ali dozvoli da stigne konačan rezultat (najbolji do sada).
    public void PlayNow() => _cts?.Cancel();

    // Prekini pretragu, sačekaj da nit stane i baci sve neisporučene rezultate.
    public void Stop()
    {
        if (_cts is not null)
        {
            _cts.Cancel();
            try { _task?.Wait(); } catch (AggregateException) { }
            _cts.Dispose();
            _cts = null;
            _task = null;
        }
        _queue.Clear();
    }

    // Sledeći rezultat TEKUĆE pretrage (zastareli, od ranijih pretraga, se preskaču).
    public bool TryGet(out SearchInfo info)
    {
        while (_queue.TryDequeue(out var item))
        {
            if (item.Id == _id) { info = item.Info; return true; }
        }
        info = null!;
        return false;
    }

    public void Dispose() => Stop();
}
