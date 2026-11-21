# 2026-11-21 - Step 2: JSON File Persistence (Phase 1, M4)

## Metadata
- **Agent/Prompt**: GitHub Copilot (autopilot) executing approved Phase 1 plan
- **Date**: 2026-11-21
- **Related Files**:
  - `docs/decisions/ADR-005-Json-File-Persistence-Repository-Pattern.md` (new)
  - `src/Cartamentis.Domain/MindMaps/MindMap.cs` (added `Restore`)
  - `src/Cartamentis.Domain/Topics/Topic.cs` (added `AttachToMindMap`)
  - `src/Cartamentis.Application/Persistence/IMindMapRepository.cs` (new)
  - `src/Cartamentis.Application/Persistence/MindMapPersistenceException.cs` (new)
  - `src/Cartamentis.Application/Services/MindMapPersistenceService.cs` (new)
  - `src/Cartamentis.Infrastructure/Cartamentis.Infrastructure.csproj` (new)
  - `src/Cartamentis.Infrastructure/Persistence/MindMapDto.cs` (new)
  - `src/Cartamentis.Infrastructure/Persistence/TopicDto.cs` (new)
  - `src/Cartamentis.Infrastructure/Persistence/JsonMindMapRepository.cs` (new)
  - `src/Cartamentis.Wpf/App.xaml`, `App.xaml.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs`, `Cartamentis.Wpf.csproj`
  - `tests/Cartamentis.Infrastructure.Tests/` (new project, `Persistence/JsonMindMapRepositoryTests.cs`)
  - `tests/Cartamentis.Application.Tests/Services/MindMapPersistenceServiceTests.cs` (new)
  - `tests/Cartamentis.Domain.Tests/MindMapTests.cs`
- **Project Area**: Infrastructure / Application / WPF / Tests / Docs
- **Milestone**: M4 (Persistence), Phase 1 step 2 of `docs/roadmap/2026-11-21-phase1-implementation-plan.md`

## Changes Made
- [x] Created ADR-005: JSON file persistence behind repository pattern (System.Text.Json, DTOs, `version: 1`, positions not persisted)
- [x] Domain: `MindMap.Restore(id, title, root)` factory for rehydration; `Topic.AttachToMindMap` (recursive) so restored trees point at the final map
- [x] Application: `IMindMapRepository` contract + `MindMapPersistenceException` + thin async `MindMapPersistenceService`
- [x] Infrastructure: new project with `JsonMindMapRepository` (DTO mapping, version check, duplicate/empty-topic validation, all IO/JSON errors wrapped in `MindMapPersistenceException`)
- [x] WPF: File menu (New Ctrl+N, Open Ctrl+O, Save Ctrl+S, Save As Ctrl+Shift+S, Exit) with `OpenFileDialog`/`SaveFileDialog` (`*.mindmap.json`); fixed double-window bug by removing `StartupUri` (window now created in `OnStartup`); app starts with an untitled map; errors shown via MessageBox
- [x] Tests: 4 domain (Restore/AttachToMindMap), 9 service tests with in-memory fake, 5 repository round-trip/format tests using isolated temp dirs with cleanup (quality gate G5)

## Validation Results
- **Tests Passed**: Yes — Domain 69/69, Application 34/34, Infrastructure 5/5 (108 total)
- **Build Status**: Success (0 errors; 10 pre-existing warnings unchanged)
- **Quality gates**: G5 file round-trip in temp dir — covered; G4 architecture — project references verified manually (Domain←Application←Infrastructure←WPF), NetArchTest not added (would need new dependency requiring user approval)
- **New Tests Added**: `JsonMindMapRepositoryTests.cs` (5), `MindMapPersistenceServiceTests.cs` (9), +4 domain tests
- **Validation Notes**: Round-trip preserves `MindMap.Id`, title and full topic tree incl. topic ids; saved file verified to contain `"version": 1` and camelCase properties; save overwrites existing file; missing file raises `MindMapPersistenceException`

## Conclusions
- Repository pattern keeps the domain free of serialization concerns (domain purity preserved)
- Restore path via shell map + `AttachToMindMap` works and keeps parent references consistent
- Next step (step 3): corrupt/invalid file handling — repository already wraps these; remaining work is dedicated error-case tests + UX verification
- Window title binding follows the map title automatically

## Related Documentation
- `docs/roadmap/2026-11-21-phase1-implementation-plan.md`
- `docs/decisions/ADR-005-Json-File-Persistence-Repository-Pattern.md`
