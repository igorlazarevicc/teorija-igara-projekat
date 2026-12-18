namespace C4.Core.AI;

// Kakva je sačuvana vrednost:
//   Exact — tačna vrednost čvora
//   Lower — donja granica (pretraga je prekinuta β-odsecanjem: prava vrednost je ≥ Score)
//   Upper — gornja granica (nijedan potez nije podigao α: prava vrednost je ≤ Score)
public enum Bound : byte { None, Exact, Lower, Upper }

public struct TTEntry
{
    public ulong Key;
    public int Score;
    public sbyte Depth;
    public Bound Flag;
    public sbyte BestMove;
    public byte Generation;
}

// Transpoziciona tabela: heš tabela fiksne veličine (bez lista; jedno mesto po indeksu).
// Pamti već pretražene pozicije da se ne računaju ponovo kad se do njih stigne drugim redosledom.
public sealed class TranspositionTable
{
    readonly TTEntry[] _entries;
    readonly ulong _mask;
    byte _generation;

    // Politika zamene (dve šeme iz prezentacije o transpozicionim tabelama):
    //   false = "always replace": novi unos uvek zamenjuje stari
    //   true  = "replace if same depth or deeper": stari, dublji unos iz iste pretrage se čuva
    public bool DepthPreferred { get; set; } = true;

    public long Probes { get; private set; }
    public long Hits { get; private set; }

    // log2Size = 20 -> 2^20 ≈ 1 milion mesta (~24 MB)
    public TranspositionTable(int log2Size = 20)
    {
        _entries = new TTEntry[1 << log2Size];
        _mask = (ulong)(_entries.Length - 1);
    }

    public void Clear()
    {
        Array.Clear(_entries);
        _generation = 0;
    }

    // Nova pretraga: stari unosi ostaju korisni za redosled, ali smeju da se prepišu.
    public void NewSearch()
    {
        _generation++;
        Probes = Hits = 0;
    }

    public bool Probe(ulong key, out TTEntry e)
    {
        Probes++;
        e = _entries[key & _mask];
        if (e.Flag != Bound.None && e.Key == key) { Hits++; return true; }
        return false;
    }

    // Kao Probe, ali se ne broji u statistiku (koristi se za čitanje glavne varijante).
    public bool Peek(ulong key, out TTEntry e)
    {
        e = _entries[key & _mask];
        return e.Flag != Bound.None && e.Key == key;
    }

    public void Store(ulong key, int depth, int score, Bound flag, int bestMove)
    {
        ref TTEntry slot = ref _entries[key & _mask];
        bool replace = !DepthPreferred
                       || slot.Flag == Bound.None
                       || slot.Generation != _generation   // unos iz stare pretrage
                       || slot.Key == key                  // ista pozicija: noviji podatak je bolji
                       || depth >= slot.Depth;
        if (!replace) return;
        slot.Key = key;
        slot.Score = score;
        slot.Depth = (sbyte)depth;
        slot.Flag = flag;
        slot.BestMove = (sbyte)bestMove;
        slot.Generation = _generation;
    }
}
