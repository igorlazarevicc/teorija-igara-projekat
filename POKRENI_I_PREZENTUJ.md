# Pokreni i prezentuj

## 1. Jednom: instalacija (≈10 min)
1. **.NET 10 SDK (x64)**: dotnet.microsoft.com/download. Provera: `dotnet --list-sdks` → `10.x`.
2. **Godot 4.8 – .NET verzija**: godotengine.org/download → *Godot Engine – .NET* (`Godot_v4.8-stable_mono_win64.zip`). Raspakuj i pokreni `.exe`. **Obična (ne-.NET) verzija ne radi sa C#.**

## 2. Pokretanje u Godotu
1. Raspakuj ovaj zip (npr. na `Desktop`).
2. Godot → **Import** → izaberi `CetiriURed/Game/project.godot` → **Import & Edit**.
3. Prvi put Godot uvozi fontove i zvukove i kompajlira C# (≈1 min; potreban je internet za Godot paket sa NuGet-a).
4. **F5**. Igra kreće od glavnog menija.

Ako nešto ne prođe: pogledaj panel **MSBuild** / **Output** dole u Godotu.
Najčešće je u pitanju .NET verzija (mora 10) ili ne-.NET Godot.

## 3. Pravljenje .exe (za prezentaciju na drugom računaru)
1. Godot → **Editor → Manage Export Templates → Download and Install** (jednom).
2. **Project → Export…** → preset *Windows Desktop* je već podešen → **Export Project…** → isključi *Export With Debug* → **Save**.
3. U folderu `CetiriURed/Build/` dobijaš `CetiriURed.exe`, `CetiriURed.pck` i folder `data_Game_windows_x86_64`. **Sva tri moraju zajedno.** Ne treba instalirati ništa na računaru na kom se pokreće.
4. Probaj `.exe` pre odbrane, po mogućstvu na drugom računaru.

## 4. Prečice u igri
| Taster | Akcija |
|---|---|
| 1–7 | ubaci disk u kolonu |
| Space | AI odmah igra najbolji potez do sada |
| Backspace / Ctrl+Z | vrati potez |
| Esc | pauza |
| T | stablo pretrage (alfa-beta, kao na vežbama) |
| L | Algoritam lab |
| ← → | pregled poteza posle kraja partije |
| R | revanš |

## 5. Scenario prezentacije (5–6 min)
1. **Klasična igra:** *Igraj protiv AI* → Lukavi, „Prikaži kako AI razmišlja“ **isključeno** → „ovo je igra po zadatku“.
2. **Kako misli:** nova partija sa razmišljanjem **uključenim** → eval bar, ocene iznad kolona, 3 linije, prozirni diskovi, dubina raste. **Space** usred razmišljanja → „iterative deepening uvek ima spreman potez“.
3. **T:** stablo, MAX kvadrati / MIN krugovi, α i β; klik na odsečeni čvor → objašnjenje „β ≤ α“.
4. **L:** *Pokreni sve*, dubina 6–7 → ista vrednost za minimax, alfa-betu, +redosled, +TT, +PVS; broj čvorova pada za redove veličine.
5. **AI protiv AI:** Jurišnik protiv Bedema → ista pretraga, drugačiji stil.
6. **Kraj partije → Analiziraj** → ključni momenat, klik na potez pokazuje poziciju i bolji potez.

Pitanja koja profesor verovatno postavlja, sa odgovorima: vodič, `Faza_7_Zavrsnica_i_odbrana.md`, deo 7.8.
