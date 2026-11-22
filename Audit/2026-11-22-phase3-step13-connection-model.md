# 2026-11-22 - Phase 3 Step 13: Connection Domain Model (cross-topic links)

## Metadata
- **Agent/Prompt**: GitHub Copilot (phase 3 plan execution, step 13)
- **Date**: 2026-11-22 00:52:19
- **Related Files**:
  - `docs/decisions/ADR-007-Connection-Domain-Model.md` (new)
  - `src/Cartamentis.Domain/Connections/ConnectionId.cs` (new)
  - `src/Cartamentis.Domain/Connections/Connection.cs` (new)
  - `src/Cartamentis.Domain/MindMaps/MindMap.cs` (extended: Connections, AddConnection, RestoreConnection, RemoveConnection, ConnectionsInvolving, RemoveTopicSubtree, FindTopic, Restore overload)
  - `src/Cartamentis.Infrastructure/Persistence/ConnectionDto.cs` (new)
  - `src/Cartamentis.Infrastructure/Persistence/MindMapDto.cs` (Connections field, backward compatible)
  - `src/Cartamentis.Infrastructure/Persistence/JsonMindMapRepository.cs` (BuildConnections, ToDto, LoadAsync overload)
  - `src/Cartamentis.Application/Services/MindMapService.cs` (cascade via RemoveTopicSubtree; AddConnection/RemoveConnection/RestoreConnection/FindConnection)
  - `src/Cartamentis.Application/Commands/Undoable/AddConnectionCommand.cs` (new)
  - `src/Cartamentis.Application/Commands/Undoable/RemoveConnectionCommand.cs` (new)
  - `src/Cartamentis.Application/Commands/Undoable/RemoveTopicCommand.cs` (cascaded-connection snapshot/restore on undo)
  - `src/Cartamentis.Application/ViewModels/ConnectionViewModel.cs` (new)
  - `src/Cartamentis.Application/ViewModels/MindMapViewModel.cs` (ExtraConnections, AddConnection, CanConnect, RemoveConnectionCommand, RebuildExtraConnections)
  - `src/Cartamentis.Wpf/Views/MindMapView.xaml` (dashed ExtraConnections ItemsControl + "Delete connection" context menu)
  - `src/Cartamentis.Wpf/Views/MindMapView.xaml.cs` (Ctrl+drag -> AddConnection, `_isConnectionDrag`)
  - `src/Cartamentis.Wpf/Themes/LightTheme.xaml`, `src/Cartamentis.Wpf/Themes/DarkTheme.xaml` (`ConnectionLineBrush`)
  - `src/Cartamentis.Wpf/ShortcutCatalog.cs` (Ctrl+Drag entry)
  - Tests: `tests/Cartamentis.Domain.Tests/Connections/MindMapConnectionTests.cs` (17), `tests/Cartamentis.Infrastructure.Tests/Persistence/ConnectionPersistenceTests.cs` (7), `tests/Cartamentis.Application.Tests/Commands/ConnectionCommandsTests.cs` (8), `tests/Cartamentis.Application.Tests/ViewModels/MindMapViewModelConnectionTests.cs` (7)
- **Project Area**: Domain / Infrastructure / Application / WPF / Tests / Docs
- **Milestone**: Milestone 3-5 (Phase 3, step 13 of `docs/roadmap/2026-11-22-phase3-implementation-plan.md`)

## Changes Made
- [x] Created: `ADR-007-Connection-Domain-Model.md` - Connection as first-class domain concept (ConnectionId, FromTopicId, ToTopicId), invariants (no self-loop, no duplicates in either order), cascade delete with topic subtree, `connections` DTO field (backward compatible), UI via Ctrl+drag
- [x] Created: Domain `ConnectionId` + `Connection` (Create/Restore factories, `Involves`, order-insensitive `Connects`)
- [x] Modified: `MindMap.cs` - `_connections` list, `Connections`, `AddConnection` (endpoint validation, self-loop/dup guards), `RestoreConnection`, `RemoveConnection`, `ConnectionsInvolving(topic)` (topic + descendants), `RemoveTopicSubtree` (cascades connections), public `FindTopic`, `Restore` overload with connections
- [x] Modified: persistence - `ConnectionDto`, `MindMapDto.Connections`, `JsonMindMapRepository.BuildConnections` (guid/duplicate-id validation -> MindMapPersistenceException; endpoint validation deferred to `MindMap.Restore`), ToDto round-trip; legacy files without `connections` still load
- [x] Modified: `MindMapService` - RemoveLeaf/RemoveSubtree cascade through `RemoveTopicSubtree`; new AddConnection/RemoveConnection/RestoreConnection/FindConnection
- [x] Created: undoable `AddConnectionCommand` (stores CreatedConnectionId, Undo removes) and `RemoveConnectionCommand` (Undo restores snapshot); `RemoveTopicCommand` now snapshots and restores cascaded connections on undo
- [x] Created: `ConnectionViewModel`; `MindMapViewModel.ExtraConnections` + `AddConnection`/`CanConnect`/`RemoveConnectionCommand` + `RebuildExtraConnections()` (called on init and full rebuild)
- [x] Modified: WPF - dashed `ExtraConnections` lines (ConnectionLineBrush, StrokeDashArray 4 2) with "Delete connection" context menu; Ctrl+drag from node to node creates connection (`_isConnectionDrag`, drop indicator suppressed during connection drag)
- [x] Modified: themes (Light/Dark `ConnectionLineBrush`), `ShortcutCatalog` (+Ctrl+Drag entry in help)
- [x] Tested: 39 new tests (17 domain + 7 infrastructure + 8 command + 7 VM)

## Validation Results
- **Tests Passed**: Yes - Domain 89/89, Application 174/174, Infrastructure 26/26, Wpf.Tests 4/4 (293/293 total)
- **Build Status**: Success - WPF build 0 errors (3 pre-existing warnings: CS8618 MindMap.Root, CS8622 x2 in MindMapViewModel, untouched)
- **Test Coverage**: new code fully covered by the 39 new tests
- **New Tests Added**: MindMapConnectionTests (17), ConnectionPersistenceTests (7), ConnectionCommandsTests (8), MindMapViewModelConnectionTests (7)
- **Validation Notes**: persistence round-trip verified incl. legacy file without `connections`; duplicate/self-loop/unknown-endpoint rejected; cascade delete removes connections; undo of topic removal restores connections; VM rebuild repopulates ExtraConnections. Manual validation checklist for the user: (1) Ctrl+drag node->node draws a dashed line, (2) right-click line -> Delete connection removes it, (3) save -> close -> open preserves connections, (4) Ctrl+Z undoes connection creation/removal.

## Conclusions
- Connection is a pure domain concept (ADR-007); domain layer still has zero framework dependencies
- Persistence stays backward compatible (old .cmm files load unchanged)
- Undo/redo fully covers connections incl. cascades from topic removal
- WPF interaction is a single gesture (Ctrl+drag) + context menu; documented in Help (F1)
- Next: final phase validation (full build + all tests + phase audit)

## Related Documentation
- `docs/decisions/ADR-007-Connection-Domain-Model.md`
- `docs/roadmap/2026-11-22-phase3-implementation-plan.md` (step 13)
