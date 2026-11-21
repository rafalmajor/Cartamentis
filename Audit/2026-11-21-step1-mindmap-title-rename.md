# 2026-11-21 - Step 1: Mind map title and rename (Phase 1)

## Metadata
- **Agent/Prompt**: Copilot (Phase 1 plan execution, step 1)
- **Date**: 2026-11-21
- **Related Files**:
  - `src/Cartamentis.Domain/MindMaps/MindMap.cs`
  - `src/Cartamentis.Application/ViewModels/MindMapViewModel.cs`
  - `src/Cartamentis.Wpf/MainWindow.xaml`
  - `tests/Cartamentis.Domain.Tests/MindMapTests.cs`
  - `tests/Cartamentis.Application.Tests/ViewModels/MindMapViewModelTests.cs`
- **Project Area**: Domain / Application / WPF / Tests
- **Milestone**: Milestone 4 (Persistence) - Phase 1, step 1

## Changes Made
- [x] Modified: `MindMap.cs` - added `Title` property, `MaxTitleLength` (200), `Rename(newTitle)` with validation (non-null, non-whitespace, max length), `Create(title, rootContent)` overload; `Create(rootContent)` now uses root content as title; `CreateFromRoot` gained optional `title` parameter
- [x] Modified: `MindMapViewModel.cs` - added `Title` (two-way, invalid values ignored), `EditingTitle`, `RenameMap(string)` returning bool, `RenameMapCommand`, PropertyChanged for Title
- [x] Modified: `MainWindow.xaml` - map title bar (editable TextBox bound to Title), window Title bound to map title with fallback
- [x] Tested: `MindMapTests.cs` - 8 new tests (title on create, validation, rename, max length boundary)
- [x] Tested: `MindMapViewModelTests.cs` - 8 new tests (Title getter/setter, RenameMap valid/invalid/same, PropertyChanged, RenameMapCommand)

## Validation Results
- **Tests Passed**: Yes (90/90 total: 65 Domain + 25 Application)
- **Build Status**: Success (0 errors, 10 pre-existing xUnit analyzer warnings)
- **New Tests Added**: 16 (8 domain + 8 view model)
- **Validation Notes**: TDD red-green-refactor followed: tests failed to compile (red) before implementation, green after. Domain remains framework-free. Invalid titles rejected in both domain (throws) and view model (ignored, keeps old title) so WPF bindings never throw.

## Conclusions
- Map title is now a first-class domain concept with invariants enforced in the domain layer
- Window title and title bar reflect the map title; renaming works via UI text box
- Next step: JSON persistence (save/load) with Infrastructure project + ADR-005 + quality gates

## Related Documentation
- `docs/roadmap/2026-11-21-phase1-implementation-plan.md` (committed as 55f7516)
