# 2026-11-21 — Plan implementacji Fazy 2 (M5: doświadczenie edycji)

## Metadata
- **Data**: 2026-11-21
- **Status**: ⚠️ Propozycja — oczekuje na akceptację użytkownika
- **Roadmapa źródłowa**: `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md` (Faza 2, kroki 6–10, wagi 4/4/4/4/3)
- **Baseline**: commit `c346f7f` — build 0 błędów, 145 testów zielonych (Domain 69 + Application 63 + Infrastructure 13), aplikacja uruchomiona i zweryfikowana dymnie

## Zasady obowiązujące przy każdym kroku
- Każdy krok to pionowy slice: najpierw testy (red → green → refactor), potem implementacja.
- Po każdym kroku: `dotnet build` + `dotnet test Cartamentis.sln` (wszystko zielone) + plik `Audit/YYYY-MM-DD-*.md`.
- Commity tylko za wyraźną zgodą użytkownika (AGENTS.md, reguła 7).
- Przed krokiem 6: ADR-006 (architektura undo/redo — decyzja istotna architektonicznie). Brak nowych projektów → quality gates nie mają zastosowania.
- Zakazane technologie bez zgody: EF/Dapper/SQLite teraz, chmura, web UI (AGENTS.md).

## Stan wyjściowy (zweryfikowany)
- Domena: `MindMap` (Id, Title, Root, Rename, Restore), `Topic` (drzewo, AddChild/RemoveChild, IsDescendantOf, PreviousSibling). Brak `Connection`.
- Application: `MindMapService` z pełną logiką (`AddChild`, `AddSibling`, `RemoveLeaf`, `RemoveSubtree`, `MoveSubtree`, `Promote`, `Demote`, `CloneSubtree`, `ReorderSibling(topicId, newIndex)`, `ExtractSubtree`); komendy `IApplicationCommand` (`UpdateTopicContentCommand`, `MoveChildToCommand`) — **ale tylko 2 typy komend, reszta operacji idzie metodami bezpośrednio**; `MindMapViewModel` (SelectedTopic, EditingTopic, komendy Add/Remove/Promote/Demote/Clone/Edit/SelectRoot, `CompleteDrag`/`CancelDrag`); `MindMapManager` + `MindMapPersistenceService` + `RecentFilesService`.
- WPF: `MainWindow` (menu File, InputBindings, pasek tytułu mapy), `MindMapView` (Canvas w ScrollViewer, ItemsControl dla węzłów i połączeń, drag&drop częściowo — `Canvas_Drop` → `CompleteDrag` = move jako dziecko, context menu, F2 edit), `StartWindow` (MRU).
- **Czego nie ma**: undo/redo, autosave/dirty, nawigacja strzałkami, reorder rodzeństwa przez drag, zoom/pan.

## Krok 6 — Undo/Redo (waga 4)
- **Implementacja**: ADR-006; `IUndoableCommand : IApplicationCommand` z `Execute()` + `Undo()`; `CommandHistory` w Application (stos undo + stos redo, limit np. 100, `CanUndo`/`CanRedo`, event `Changed`); konwersja wszystkich mutacji `MindMapService` na komendy undoowalne (AddChild, AddSibling, RemoveLeaf/Subtree z zapamiętaniem rodzica i indeksu, Promote, Demote, MoveSubtree, CloneSubtree, Rename, ReorderSibling, ExtractSubtree); `MindMapViewModel.UndoCommand`/`RedoCommand` (CanExecute z historii); WPF: menu Edit (Undo/Redo) + Ctrl+Z / Ctrl+Shift+Y (lub Ctrl+Y).
- **Testy**: `CommandHistoryTests` (push/undo/redo/limit/clear przy nowej mapie); per-komenda: undo przywraca dokładny stan domeny (rodzic, indeks, zawartość); `MindMapViewModelTests` (CanExecute Undo/Redo, wykonanie przez VM).
- **Walidacja**: build+test zielone; ręcznie: 3 akcje → Ctrl+Z ×3 wraca do stanu początkowego → Ctrl+Y ×3 przywraca.

## Krok 7 — Autosave + wskaźnik „niezapisane zmiany" + pytanie przy zamknięciu (waga 4)
- **Zależność**: krok 6 (najprościej `IsDirty` = historia ma wpisy od ostatniego zapisu).
- **Implementacja**: `IsDirty` w `MindMapManager` (ustawiane przy każdej wykonanej komendzie, zerowane po `SaveAsync`); autosave co 30 s do `{ścieżka}.autosave.json` (lub `%AppData%/Cartamentis/autosave/{mapId}.json` gdy mapa niezapisana) przez `MindMapPersistenceService`, kasowany po udanym Save; przy starcie, gdy autosave istnieje i jest nowszy → propozycja odzysku w `StartWindow`; wskaźnik ` ●` w `Window.Title` gdy IsDirty; przy Exit/New/Open/zamknięciu okna gdy IsDirty → MessageBox Tak/Nie/Anuluj. Logika decyzji ("czy pytać") w `MindMapManager`, UI tylko wyświetla.
- **Testy**: `MindMapManagerTests` (IsDirty true po mutacji, false po save; autosave zapisuje i usuwa po save; odzysk zwraca autosave gdy nowszy niż plik).
- **Walidacja**: ręczny flow — edytuj bez zapisu → zamknij → pytanie; autosave powstaje na dysku; symulowany crash → przy starcie propozycja odzysku; tytuł okna pokazuje ●.

## Krok 8 — Zaznaczanie węzłów i nawigacja klawiaturą (waga 4)
- **Implementacja**: `SelectedTopic` już istnieje; dodać komendy `NavigateUp/Down/Left/Right` w `MindMapViewModel`: Dół/Góra = następne/poprzednie rodzeństwo, Prawo = pierwsze dziecko, Lewo = rodzic; InputBindings strzałek w `MainWindow.xaml`.
- **Testy**: `MindMapViewModelTests` na zbudowanym drzewie — kolejność rodzeństwa, wejście w dzieci, wyjście do rodzica, zachowanie na root.
- **Walidacja**: ręczna nawigacja całej mapy tylko klawiaturą.

## Krok 9 — Drag & drop: przenoszenie + zmiana kolejności rodzeństwa (waga 4)
- **Stan**: drag częściowo działa (`CompleteDrag` = move jako dziecko). Brak: reorder między rodzeństwem i wizualny wskaźnik miejsca upuszczenia.
- **Implementacja**: `ReorderSibling(topicId, newIndex)` już w serwisie — podłączyć przez undoowalną komendę (krok 6); w `MindMapView` podczas `DragOver` rozróżnić drop „na węzeł" (move jako dziecko) vs „między rodzeństwem" (reorder — linia wskaźnika); `MindMapViewModel.CompleteDrop(target, insertBefore)`.
- **Testy**: VM/service — reorder zmienia kolejność `Children`, undo przywraca; CanExecute (nie na root, nie na samego siebie).
- **Walidacja**: ręcznie przeciągnij węzeł między rodzeństwa → kolejność się zmienia, Ctrl+Z cofa.

## Krok 10 — Zoom i przesuwanie płótna (waga 3)
- **Implementacja**: `LayoutTransform` = `ScaleTransform` na `MindMapCanvas` w `MindMapView`; `ZoomLevel` w VM (clamp 0.5–2.0, krok ×1.2); Ctrl+wheel = zoom wokół pozycji kursora, samo wheel = scroll (już działa), środkowy przycisk myszy (lub Spacja+drag) = pan; opcjonalnie przyciski Zoom In/Out/Reset w UI.
- **Testy**: `MindMapViewModelTests` — ZoomLevel clamp min/max, ZoomIn/ZoomOut/Reset komendy.
- **Walidacja**: ręcznie Ctrl+scroll zoom, środkowy przycisk pan, duża mapa mieści się w oknie.

## Kolejność
**6 → 7 → 8 → 9 → 10** — undo pierwsze (krok 7 bazuje na historii), nawigacja przed drag&drop (krok 9), zoom na końcu (najniższa waga). Każdy krok osobno budowalny, testowalny i uruchamialny.
