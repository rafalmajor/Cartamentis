# 2026-11-21 — Plan implementacji Fazy 1 (M4: fundament „prawdziwej aplikacji”)

## Metadata
- **Data**: 2026-11-21
- **Status**: ✅ Zaakceptowany przez użytkownika („Commit plan and execute it”)
- **Roadmapa źródłowa**: `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md` (Faza 1, kroki 1–5, waga 5/5/4/5/5)
- **Baseline**: build OK, 74 testy zielone (57 Domain + 17 Application)

## Zasady obowiązujące przy każdym kroku
- Każdy krok to pionowy slice: najpierw testy (red → green → refactor, `docs/red-green-refactor.md`), potem implementacja.
- Po każdym kroku: `dotnet build` + `dotnet test` (wszystko zielone) + plik `Audit/YYYY-MM-DD-*.md`.
- Commity tylko za wyraźną zgodą użytkownika (AGENTS.md, reguła 7).
- Nowy projekt `Cartamentis.Infrastructure` → quality gates z `docs/AI_AGENT_QUALITY_GATES.md` + ADR-005 (persistance JSON + repository pattern) przed implementacją.

## Stan wyjściowy (zweryfikowany)
- Domena: `MindMap` (tylko `Id` + `Root`, bez tytułu), `Topic` (pełna logika drzewa). Brak `Connection`, brak persistance.
- Application: `MindMapService` (add/remove/move/promote/demote/clone/extract/reorder), `LayoutService`, komendy (`RelayCommand`, `UpdateTopicContentCommand`, `MoveChildToCommand`), `MindMapViewModel` (komendy: AddChild/AddSibling/Remove/Promote/Demote/Clone/New/Select/Edit), `TopicViewModel`.
- WPF: `MainWindow` z `InputBindings` (Ctrl+Enter, Ctrl+Shift+Enter, Delete, Ctrl+Delete, Tab, Shift+Tab, Ctrl+D, F2, Home, Ctrl+N) i context menu w `MindMapView`; `App.xaml.cs` tworzy sample mapę. Brak menu File, brak dialogów plików, brak ekranu startowego.
- Testy: xUnit; projekty `Cartamentis.Domain.Tests`, `Cartamentis.Application.Tests`.

## Krok 1 — Tytuł mapy w domenie + zmiana nazwy (waga 5)
- **Implementacja**: `MindMap.Title` (w `Create`, max 200 znaków, niepusty) + `MindMap.Rename(string)` z walidacją; `MindMapViewModel.Title` + `RenameMapCommand`; edytowalny tytuł w UI (MainWindow).
- **Testy**: `MindMapTests` (Create ustawia tytuł, Rename zmienia, Rename(null/pusty/>200) rzuca); `MindMapViewModelTests` (Title ↔ domena, RenameMapCommand).
- **Walidacja**: build+test zielone; ręcznie: zmiana nazwy mapy w UI; po kroku 2 tytuł zapisuje się do pliku.

## Krok 2 — Zapis/odczyt JSON (New / Open / Save / Save As) (waga 5)
- **Implementacja**: ADR-005 + quality gates; nowy projekt `src/Cartamentis.Infrastructure` + `tests/Cartamentis.Infrastructure.Tests`; `IMindMapRepository` w Application, `JsonMindMapRepository` (System.Text.Json, DTO z polem `version`) w Infrastructure; `MindMapPersistenceService` w Application; WPF: menu File, `OpenFileDialog`/`SaveFileDialog`, `App.xaml.cs` (start od nowej/ostatniej mapy), `Window.Title` = tytuł + plik. Pozycje X/Y zostają w warstwie prezentacji.
- **Testy**: round-trip save→load (temp file) zachowuje Title, Id, drzewo; `MindMapPersistenceService` z fake repo.
- **Walidacja**: build+test; ręczny flow: utwórz → edytuj → Save As → zamknij → Open → mapa identyczna (definicja sukcesu v1 z README).

## Krok 3 — Obsługa uszkodzonych/nieobsługiwanych plików (waga 4)
- **Implementacja**: `version` w DTO; `MindMapPersistenceException` z czytelnym komunikatem; łapanie `JsonException`; walidacja schematu (root, unikalne Id; cykle odrzuca domena); `MessageBox` w UI.
- **Testy**: nieprawidłowy JSON, pusty plik, zła wersja, brak root, duplikaty Id → kontrolowane wyjątki.
- **Walidacja**: testy + ręczne otwarcie popsutych plików — komunikat, bez crash.

## Krok 4 — Zarządzanie wieloma mapami: ekran startowy + MRU + usuń mapę (waga 5)
- **Implementacja**: `RecentFilesService` (`recent.json` w `%AppData%/Cartamentis`, max 10, deduplikacja) + `MindMapManager` (New/Open/Delete) w Application; `StartWindow` w WPF (ostatnie mapy + New/Open); skróty Ctrl+N/Ctrl+O/Ctrl+S.
- **Testy**: `RecentFilesService` (add/dedupe/limit, brak pliku → pusta lista), `MindMapManager` z fake repo.
- **Walidacja**: ręczny flow: New → Save → zamknij → start screen → otwórz z listy → usuń (plik i wpis znikają).

## Krok 5 — Pełne zarządzanie węzłami w UI + skróty (waga 5)
- **Implementacja**: menu/toolbar z tytułem mapy (krok 1) i akcjami File (krok 2/4); spójne skróty mind-mapowe (Enter, Tab/Shift+Tab, Delete, F2).
- **Testy**: `MindMapViewModelTests` — komendy AddChild/AddSibling/Remove/Promote/Demote/Clone przez VM.
- **Walidacja**: build+test + ręczna obsługa klawiaturą bez myszy.

## Kolejność
**1 → 2 → 3 → 4 → 5** — każdy krok osobno budowalny, testowalny i uruchamialny.
