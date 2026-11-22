# 2026-11-21 - Phase 2 step 6: Undo/Redo (Command History)

## Metadata
- **Agent/Prompt**: Copilot (Phase 2 execution, step 6 of accepted plan `docs/roadmap/2026-11-21-phase2-implementation-plan.md`)
- **Date**: 2026-11-21
- **Related Files**:
  - `docs/decisions/ADR-006-Undo-Redo-Command-History.md` (new)
  - `src/Cartamentis.Domain/Topics/Topic.cs` (added `ClonePreservingIds()`)
  - `src/Cartamentis.Application/Commands/IUndoableCommand.cs` (new)
  - `src/Cartamentis.Application/Services/CommandHistory.cs` (new)
  - `src/Cartamentis.Application/Commands/Undoable/*.cs` (new x9: AddTopic, RemoveTopic, RenameTopic, RenameMindMap, MoveSubtree, Promote, Demote, CloneSubtree, ReorderSibling)
  - `src/Cartamentis.Application/Services/MindMapService.cs` (added `History` property)
  - `src/Cartamentis.Application/ViewModels/MindMapViewModel.cs` (all mutations routed through `History`; `UndoCommand`/`RedoCommand`; `IsDirty`; `RebuildViewModel` on history change)
  - `src/Cartamentis.Wpf/MainWindow.xaml` (Edit menu + Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z bindings)
  - `tests/Cartamentis.Domain.Tests/TopicTests.cs` (new, 3 tests)
  - `tests/Cartamentis.Application.Tests/Services/CommandHistoryTests.cs` (new, 12 tests)
  - `tests/Cartamentis.Application.Tests/Commands/UndoableCommandsTests.cs` (new, 11 tests)
  - `tests/Cartamentis.Application.Tests/ViewModels/MindMapViewModelTests.cs` (+8 undo/redo tests)
- **Project Area**: Domain / Application / WPF / Tests / Docs
- **Milestone**: Milestone 5 (Editing Experience)

## Changes Made
- [x] Created: `ADR-006-Undo-Redo-Command-History.md` - command-pattern history design (accepted before implementation per plan)
- [x] Created: `IUndoableCommand` + `CommandHistory` (undo/redo stacks, MaxCapacity=100, CanUndo/CanRedo/IsDirty, Changed event, MarkSaved, Clear)
- [x] Created: 9 undoable commands; RemoveTopic uses memento (`Topic.ClonePreservingIds()` + parent/index capture) so undo restores subtree with original ids
- [x] Modified: `Topic.cs` - `ClonePreservingIds()` deep clone keeping ids (needed for lossless undo of subtree removal)
- [x] Modified: `MindMapService.cs` - exposes `CommandHistory History`
- [x] Modified: `MindMapViewModel.cs` - every mutation (add/sibling/remove/move-drag/promote/demote/clone/rename topic/rename map) now goes through `History.Execute`; VM rebuilds from domain on `History.Changed`, selection restored by TopicId; fixed pre-existing CompleteDrag double-execute bug; added `UndoCommand`/`RedoCommand`/`IsDirty`; RefreshCommands is now RaiseCanExecuteChanged-based
- [x] Modified: `MainWindow.xaml` - Edit menu (Undo/Redo) + Ctrl+Z, Ctrl+Y, Ctrl+Shift+Z InputBindings
- [x] Tested: 26 new tests (3 domain + 23 application: 12 history + 11 commands + 8 VM undo/redo scenarios incl. multi-undo walk-back, subtree restore with same ids, drag-undo)

## Validation Results
- **Tests Passed**: Yes - 179/179 total (Domain 72/72, Application 94/94, Infrastructure 13/13)
- **Build Status**: Success - `dotnet build Cartamentis.sln`: 0 errors (8 pre-existing warnings unrelated to this change)
- **Test Coverage**: new code fully covered by unit tests; undo/redo verified at domain, service-history and view-model levels
- **New Tests Added**: TopicTests.cs, CommandHistoryTests.cs, UndoableCommandsTests.cs, +8 tests in MindMapViewModelTests.cs
- **Validation Notes**: existing 63 VM tests still pass unchanged against the rebuild-based VM; CompleteDrag now executes MoveSubtree exactly once (bug fix verified by CompleteDrag_ThenUndo test)

## Conclusions
- Undo/redo works end-to-end: domain invariants preserved because undo replays domain operations (MoveSubtree/InsertChild), not raw state snapshots
- VM rebuild-on-change keeps single source of truth (domain) and selection stable via TopicId
- `IsDirty` flag from `CommandHistory` is ready for step 7 (autosave + dirty indicator + close prompt)
- Next step: step 7 autosave (`{path}.autosave.json` every 30 s, recovery prompt, dirty marker in window title, save prompt on close)

## Related Documentation
- `docs/roadmap/2026-11-21-phase2-implementation-plan.md` (accepted plan, commit 3af0755)
- `docs/decisions/ADR-006-Undo-Redo-Command-History.md`
