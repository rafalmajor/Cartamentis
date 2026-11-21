# 2026-11-22 — Plan implementacji Fazy 3 („polerka" przed pierwszym release)

## Metadata
- **Data**: 2026-11-22
- **Status**: ⚠️ Propozycja — oczekuje na akceptację użytkownika
- **Roadmapa źródłowa**: `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md` (Faza 3, kroki 11–15, wagi 3/3/3/2/2)
- **Baseline**: aktualny working tree — Faza 2 (kroki 6–10) + fix crasha „New mind map" (`MindMapView.xaml`, `App.xaml.cs`); build 0 błędów, 219 testów zielonych (Domain 72 + Application 134 + Infrastructure 13), aplikacja uruchomiona i zweryfikowana

## Zasady obowiązujące przy każdym kroku
- Każdy krok to pionowy slice: najpierw testy (red → green → refactor), potem implementacja.
- Po każdym kroku: `dotnet build` + `dotnet test` (wszystko zielone) + plik `Audit/YYYY-MM-DD-*.md`.
- Commity tylko za wyraźną zgodą użytkownika (AGENTS.md, reguła 7).
- **Krok 12** dodaje nowy projekt testowy → obowiązują quality gates G0–G4 (restore/build green, zero nowych warningów, reguły architektury, kontrola nowego `ProjectReference`).
- **Krok 13** wprowadza nowy koncept domenowy (`Connection`) → wymagany ADR przed implementacją (AGENTS.md).
- Zakazane technologie bez zgody (AGENTS.md): brak EF/Dapper/SQLite, chmury, web UI.
- Domain pozostaje czysty (brak zależności od WPF/persistence) — `Connection` idzie do `Cartamentis.Domain/Connections/`.

## Stan wyjściowy (zweryfikowany)
- Domena: `MindMap` (Id, Title, Root, Rename, Restore), `Topic` (drzewo). **Brak `Connection`** — `MindMapViewModel.Connections` to obecnie krawędzie drzewa (parent→child).
- Application: `MindMapService` + undoowalne komendy + `CommandHistory`, `MindMapManager` (CurrentMap, CurrentFilePath, IsDirty, autosave/recovery), `MindMapPersistenceService`, `RecentFilesService`, `LayoutService`, `MindMapViewModel` (incl. zoom).
- WPF: `StartWindow` (MRU), `MainWindow` (menu File/Edit/View, InputBindings, pasek tytułu mapy, autosave timer, `WindowTitle` = tytuł mapy + ● gdy dirty), `MindMapView` (Canvas + ScrollViewer, zoom/pan, drag&drop). Brak ikony aplikacji, brak ekranu pomocy, brak eksportu, brak ustawień.
- Testy: tylko Domain/Application/Infrastructure — **brak projektu testów WPF**.

## Proponowana kolejność
**11 → 12 → 14 → 15 → 13** — najpierw szybki krok 11 i testy krytycznego przepływu (12, waga 3, żeby „zamrozić" flow create→edit→save→reopen przed kolejnymi ficzerami), potem eksport i ustawienia (wagi 2), a model `Connection` na końcu (największa zmiana domenowa; roadmapa pozwala odłożyć go poza v1).

## Krok 11 — Tytuł okna z nazwą pliku + ikona aplikacji (waga 3)
- **Implementacja**: logika tytułu wyciągnięta do testowalnego helpera w Application, np. `WindowTitleFormatter.Build(mapTitle, filePath, isDirty)` → `Cartamentis - {nazwa pliku} - {tytuł mapy} ●` (gdy jest plik) albo `Cartamentis - {tytuł mapy} ● (unsaved)` (gdy nie ma); `MainWindow.UpdateWindowTitle()` używa helpera i `App.Manager.CurrentFilePath`. Ikona: plik `app.ico` w projekcie WPF (`ApplicationIcon` w csproj + `Icon` na oknach Start/Main).
- **Testy**: `Application.Tests` — formatowanie tytułu: z/bez ścieżki, dirty/clean, sama nazwa pliku bez rozszerzenia, fallback gdy brak tytułu.
- **Walidacja**: build+test zielone; ręcznie: otwórz zapisany plik → w tytule nazwa pliku; edytuj → pojawia się ●; ikona widoczna w pasku tytułu/zadań.

## Krok 12 — Testy UI krytycznych przepływów: create → edit → save → reopen (waga 3)
- **Implementacja**: nowy projekt `tests/Cartamentis.Wpf.Tests` (net10.0-windows, UseWPF, xunit — zgodnie ze strukturą w AGENTS.md). Testy na wątku **STA**: pełny flow — utworzenie mapy, dodanie/zmiana nazwy węzła przez `MindMapViewModel`, zapis do pliku tymczasowego przez `MindMapManager`/`JsonMindMapRepository`, ponowne otwarcie i asercja stanu; plus flow odzysku z autosave. **Fallback**: jeśli WPF w `dotnet test` okaże się niestabilne, te same flow jako testy integracyjne na poziomie Manager+VM+repo w `Application.Tests` (bez okien).
- **Quality gates (nowy projekt)**: `dotnet restore` + `dotnet build` czyste, zero nowych warningów, `ProjectReference` tylko do WPF/Application/Domain, reguły architektury (G4) nie-naruszone.
- **Testy**: min. happy path create→edit→save→reopen; save→reopen zachowuje tytuł i drzewo; autosave nowszy niż plik → `OpenWithRecoveryAsync` zwraca autosave.
- **Walidacja**: `dotnet test` na całym sln zielone (łącznie z nowym projektem); ręczny smoke test aplikacji po kroku.

## Krok 14 — Eksport mapy do Markdown / czystego tekstu (waga 2)
- **Zależność**: żadna (używa tylko domeny); naturalnie po kroku 12.
- **Implementacja**: `MindMapExporter` w Application — czysta funkcja `MindMap → string`: Markdown (root jako `# Tytuł`, dzieci jako wcięte listy `-`, escapowanie znaków specjalnych `# * - [ ]` w treści) oraz wariant plain text (wcięcia tabulatorem). WPF: menu File → „Export as Markdown…" / „Export as Text…" z `SaveFileDialog` (`*.md` / `*.txt`). Eksport **nie** zmienia stanu dirty i nie rusza autosave.
- **Testy**: `Application.Tests` — mapowanie głębokości drzewa na poziomy wcięć, root = nagłówek, escapowanie znaków specjalnych, pusta/duża mapa, deterministyczna kolejność (kolejność rodzeństwa).
- **Walidacja**: testy zielone; ręcznie: wyeksportuj mapę, otwórz plik w edytorze, zweryfikuj strukturę; zapisz oryginał po eksporcie — brak ● w tytule.

## Krok 15 — Ustawienia (motyw, rozmiar czcionki) + ekran pomocy ze skrótami (waga 2)
- **Implementacja**: model `AppSettings` (Theme: Light/Dark, FontSizeScale: double z clestamp np. 0.75–2.0) w Application + interfejs `ISettingsService`; implementacja `JsonSettingsService` w Infrastructure (JSON w `%AppData%/Cartamentis/settings.json`, domyślne gdy brak pliku lub uszkodzony JSON — bez crasha). WPF: dwa słowniki zasobów (Light/Dark) w osobnych plikach XAML, przełączane w `App.xaml` przy starcie i przy zmianie ustawienia; rozmiar czcionki węzłów przez zasób `TopicFontSize` używany w stylach `MindMapView`. Ekran pomocy `HelpWindow` (F1) z tabelą skrótów z pojedynczego źródła `ShortcutCatalog` (to samo źródło używane przez `InputGestureText` w menu).
- **Testy**: Infrastructure — round-trip `settings.json`, brak pliku → domyślne, uszkodzony JSON → domyślne; Application — clamp/ walidacja `FontSizeScale` i dozwolone wartości motywu.
- **Walidacja**: testy zielone; ręcznie: F1 otwiera pomoc ze skrótami; zmiana motywu przełącza kolory natychmiast i jest pamiętana po restarcie; rozmiar czcionki skaluje węzły.

## Krok 13 — Model `Connection` (połączenia między dowolnymi węzłami) (waga 3, do odłożenia poza v1 wg roadmapy — dlatego ostatni)
- **ADR wymagany** przed implementacją (nowy koncept domenowy; format: `docs/decisions/ADR-007-...`).
- **Implementacja**: Domain — `Connection` (ConnectionId, FromTopicId, ToTopicId) w `Domain/Connections/` + `MindMap.AddConnection/RemoveConnection` z inwariantami: oba węzły należą do mapy, zakaz self-loop, zakaz duplikatów (niezależnie od kolejności), połączenie usuwane automatycznie przy usunięciu węzła. Persistence: pole `connections` w `MindMapDto` (odczyt wstecznie kompatybilny — brak pola = brak połączeń). Application: undoowalne komendy `AddConnectionCommand`/`RemoveConnectionCommand`, VM wystawia `ExtraConnections` obok istniejących krawędzi drzewa. WPF: rysowanie linii prostych między węzłami, tworzenie przez **Ctrl+drag** węzeł→węzeł, usuwanie z context menu połączenia.
- **Testy**: Domain — wszystkie inwarianty (self-loop, duplikat, węzeł spoza mapy, kaskadowe usunięcie); Infrastructure — round-trip z `connections` + stary plik bez pola; Application — komendy + undo/redo.
- **Walidacja**: testy zielone; ręcznie: Ctrl+drag tworzy połączenie (narysowane), zapis→zamknięcie→otwarcie zachowuje połączenia, Ctrl+Z cofa utworzenie.

## Kolejność i kryteria zakończenia Fazy 3
- **11 → 12 → 14 → 15 → 13** — każdy krok osobno budowalny, testowalny i uruchamialny (zasada z roadmapy).
- Faza 3 zakończona, gdy: wszystkie 5 kroków zrobione LUB użytkownik zdecyduje o odłożeniu kroku 13 poza v1; build 0 błędów, wszystkie testy zielone; aplikacja ręcznie zweryfikowana (tytuł+ikona, flow z testem UI, eksport, ustawienia+ pomoc, ewentualnie połączenia).
