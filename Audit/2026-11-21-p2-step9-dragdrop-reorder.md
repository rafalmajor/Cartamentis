# 2026-11-21 - Phase 2 Step 9: Drag & drop with sibling reorder

## Metadata
- **Agent/Prompt**: Copilot (Phase 2 step 9 per accepted plan)
- **Date**: 2026-11-21
- **Related Files**:
  - `src/Cartamentis.Application/ViewModels/MindMapViewModel.cs`
  - `src/Cartamentis.Wpf/Views/MindMapView.xaml`, `MindMapView.xaml.cs`
  - `tests/Cartamentis.Application.Tests/ViewModels/MindMapViewModelTests.cs`
- **Project Area**: Application / WPF / Tests
- **Milestone**: Milestone 5 (Editing Experience) - Phase 2 step 9

## Changes Made
- [x] Modified: `MindMapViewModel.cs` - added `CanDropBetween(target)` (true when dragged and target share the same parent) and `CompleteDrop(target, insertBefore)`: same-parent drop executes `ReorderSiblingCommand` (undoable, from step 6) with the index computed from the drop half (before/after target, adjusted for removal shift; no-op when the position doesn't change); different-parent drop keeps the existing `MoveSubtreeCommand` behavior; self-drop ignored. `CompleteDrag`/`CancelDrag` unchanged.
- [x] Modified: `MindMapView.xaml` - added `DropIndicator` (3px accent line, hit-test invisible) and made `DragAdorner` hit-test invisible so hit-testing reaches the topic borders underneath.
- [x] Modified: `MindMapView.xaml.cs` - drop now calls `CompleteDrop(target, insertBefore)` with `insertBefore` derived from the mouse Y within the target border (top half = before); `UpdateDropIndicator` shows the line at the top/bottom edge of a hovered sibling during drag; indicator hidden on drop/cancel.
- [x] Added: 8 tests - reorder before/after, domain order sync, undo restores order, no history entry on no-op/self drop (verified behaviorally via undo), move-as-child for non-sibling, `CanDropBetween` matrix.

## Validation Results
- **Tests Passed**: Yes - 211/211 (Domain 72, Application 126, Infrastructure 13)
- **Build Status**: Success - 0 errors (4 pre-existing warnings)
- **New Tests Added**: 8 drag/drop tests
- **Validation Notes**: Reorder is undoable via Ctrl+Z and marks the map dirty (autosave picks it up). Manual check: dragging a node onto its sibling shows the insertion line; dropping on a non-sibling still moves the subtree as a child.

## Conclusions
- Drop semantics split cleanly: sibling -> reorder (ReorderSiblingCommand), non-sibling -> move (MoveSubtreeCommand); both undoable
- Next step: step 10 - zoom (Ctrl+wheel, clamp 0.5-2.0) and pan (middle mouse button)

## Related Documentation
- `docs/roadmap/2026-11-21-phase2-implementation-plan.md` (step 9 spec)
