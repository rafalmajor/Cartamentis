# ADR-006: Undo/Redo via Undoable Commands + Command History

## Status
✅ Accepted

## Context
Phase 2 (M5) step 6 requires undo/redo for all mind-map mutations (add/remove/rename/move/promote/demote/clone/reorder). `MindMapService` currently exposes plain methods and only two marker commands (`UpdateTopicContentCommand`, `MoveChildToCommand`); the ViewModel calls service methods directly and patches the VM tree surgically. We need a history that (a) works for every mutation, (b) keeps domain and VM tree in sync, and (c) supports a dirty flag for step 7 (autosave).

## Decision
- New `IUndoableCommand : IApplicationCommand` with `Execute()` / `Undo()` / `Description`, implemented per operation in `Cartamentis.Application/Commands/Undoable/`.
- `CommandHistory` (Application/Services) owns undo/redo stacks (max 100), `CanUndo`/`CanRedo`, `IsDirty` (set on Execute/Undo/Redo, cleared by `MarkSaved()`/`Clear()`), and a `Changed` event. Exposed as `MindMapService.History`.
- Most commands capture the inverse data directly (old parent id + index, old content, created id). For removal, the command stores a **memento**: `Topic.ClonePreservingIds()` (new domain method) deep-clones the subtree keeping the same `TopicId`s, and `Undo()` re-inserts it at the captured index via the existing `Topic.InsertChild(index, child)`.
- The ViewModel routes every mutation through `History.Execute(command)` and then rebuilds the VM tree from the domain (`RebuildViewModel`), restoring selection by id. On `History.Changed` the VM rebuilds and refreshes command states. This guarantees domain/VM consistency instead of surgical VM patching (and fixes a double-execute bug in `CompleteDrag`).
- UI: Edit menu + Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z.

## Alternatives Considered
- **Full-map snapshot (memento) on every command instead of per-command inverse**: simpler and bulletproof, but O(n) per undo and loses per-command descriptions; rejected in favor of targeted commands with a snapshot only where the inverse is complex (removal).
- **Undo at the persistence/DTO level**: rejected — persistence layer must stay replaceable and unaware of editing history.
- **Storing inverse lambdas only (no command classes)**: rejected — no place for Description, harder to test per operation.

## Consequences
### Positive
- Every mutation becomes undoable uniformly; `IsDirty` falls out of the history for free (step 7).
- Domain/VM sync is centralized (rebuild on `Changed`); fewer state bugs.
- Commands are unit-testable without WPF.

### Negative
- `RebuildViewModel` after each command loses transient UI state (e.g. in-place edit box) — acceptable in v1; selection is preserved by id.
- `ClonePreservingIds` duplicates domain objects — bounded by subtree size, fine for v1 map sizes.

## Related
- `docs/roadmap/2026-11-21-phase2-implementation-plan.md` (step 6)
- ADR-005 (persistence; `Topic(id, content, mindMap)` ctor and `InsertChild` reused by undo)
