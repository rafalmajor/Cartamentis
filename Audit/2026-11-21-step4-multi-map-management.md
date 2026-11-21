# 2026-11-21 - Step 4: Multi-Map Management — Start Screen + MRU + Delete (Phase 1, M4)

## Metadata
- **Agent/Prompt**: GitHub Copilot (autopilot) executing approved Phase 1 plan
- **Date**: 2026-11-21
- **Related Files**:
  - `src/Cartamentis.Application/Persistence/IMindMapRepository.cs` (added `DeleteAsync`)
  - `src/Cartamentis.Application/Services/IRecentFilesService.cs` (new)
  - `src/Cartamentis.Application/Services/RecentFilesService.cs` (new)
  - `src/Cartamentis.Application/Services/MindMapManager.cs` (new)
  - `src/Cartamentis.Infrastructure/Persistence/JsonMindMapRepository.cs` (`DeleteAsync`, idempotent)
  - `src/Cartamentis.Wpf/StartWindow.xaml(.cs)` (new), `App.xaml.cs`, `MainWindow.xaml.cs`
  - `tests/Cartamentis.Application.Tests/Fakes/InMemoryMindMapRepository.cs` (new, shared)
  - `tests/Cartamentis.Application.Tests/Services/RecentFilesServiceTests.cs` (new, 9 tests)
  - `tests/Cartamentis.Application.Tests/Services/MindMapManagerTests.cs` (new, 7 tests)
  - `tests/Cartamentis.Application.Tests/Services/MindMapPersistenceServiceTests.cs` (now uses shared fake)
- **Project Area**: Application / Infrastructure / WPF / Tests
- **Milestone**: M4 (Persistence), Phase 1 step 4 of `docs/roadmap/2026-11-21-phase1-implementation-plan.md`

## Changes Made
- [x] `IMindMapRepository.DeleteAsync` — idempotent delete (missing file is not an error); JSON repo wraps IO errors in `MindMapPersistenceException`
- [x] `RecentFilesService` (`%AppData%/Cartamentis/recent.json`, max 10, dedupe + move-to-front, OrdinalIgnoreCase, corrupt/missing file → empty list, path injectable for tests)
- [x] `MindMapManager`: `CreateNew()`, `OpenAsync(path)` (loads + records MRU only on success), `DeleteAsync(path)` (deletes file + removes MRU entry)
- [x] WPF `StartWindow`: recent files list (double-click to open), New / Open... / Delete (with confirmation); `App.xaml.cs` now shows the start screen first and opens `MainWindow` via `LoadMindMap(map, path)`
- [x] `MainWindow` File menu New/Open now go through `MindMapManager` (MRU updated); Save/Save As also record the path in the recent list

## Validation Results
- **Tests Passed**: Yes — Domain 69/69, Application 51/51 (9 RecentFiles + 7 MindMapManager new), Infrastructure 13/13 (133 total)
- **Build Status**: Success (0 errors; 9 warnings, all pre-existing)
- **New Tests Added**: `RecentFilesServiceTests.cs` (9), `MindMapManagerTests.cs` (7)
- **Validation Notes**: MRU dedupe/limit/persistence-across-instances covered; delete removes both file (fake store) and MRU entry, and is safe when the file is already gone

## Conclusions
- Start screen gives the "real app" feel: recent maps, new, open, delete
- MRU is only touched on successful operations (failed open does not pollute the list)
- Next step (step 5): node-management commands via the view model + shortcut consistency checks

## Related Documentation
- `docs/roadmap/2026-11-21-phase1-implementation-plan.md`
- `docs/decisions/ADR-005-Json-File-Persistence-Repository-Pattern.md`
