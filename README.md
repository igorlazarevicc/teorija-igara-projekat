# Četiri u red

Igra Četiri u red sa AI protivnikom koji „razmišlja naglas“.
Godot 4.8 (.NET) + C# · Windows · offline.

## Pokretanje
- **Igra:** Godot 4.8 .NET → Import → `Game/project.godot` → F5
- **Testovi:** `dotnet test` (34 testa)
- **Igra u terminalu:** `dotnet run --project Konzola`

Detaljno uputstvo za prezentaciju: `POKRENI_I_PREZENTUJ.md`.

## AI
Negamax alfa-beta + PVS, transpoziciona tabela (Zobrist heš), history heuristika,
iterative deepening sa vremenskim ograničenjem po potezu. Pet ličnosti protivnika.
Za poređenje postoje i Minimax i Alfa-beta tačno kao na slajdovima (`Core/AI/Minimax.cs`, `Core/AI/AlphaBeta.cs`).

## Struktura
- `Core/` – pravila i AI (čist C#, bez Godota)
- `Core.Tests/` – xUnit testovi
- `Konzola/` – igra u terminalu
- `Game/` – Godot projekat (prikaz i unos)
- `_verzije_po_fazama/` – fajlovi koji se menjaju kroz faze vodiča

Fontovi Inter i JetBrains Mono: SIL Open Font License (`Game/Fonts/OFL-*.txt`). Zvukovi su sintetizovani za ovaj projekat.
