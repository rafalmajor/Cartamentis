# ADR-007: Connection Domain Model (cross-links between arbitrary topics)

## Status
✅ Accepted

## Context
A mind map so far is a pure tree: every `Topic` has exactly one parent (except the root) and the WPF canvas draws edges only between parent and child. Users often want to express relationships between *arbitrary* topics (e.g. "this idea relates to that one") without restructuring the tree. The roadmap marks sophisticated graph features as out of scope for v1, but a minimal, well-defined `Connection` concept is the natural next domain step (Phase 3, step 13).

Requirements:
- A connection links two topics of the *same* mind map (directed `From → To`, but treated as unordered for duplicate detection).
- Domain invariants must be enforced in the domain layer: both endpoints exist in the map, no self-loops, no duplicate connections (in either direction).
- Removing a topic (with its subtree) must cascade: all connections touching any removed topic disappear.
- Persistence must be backward compatible: old files without a `connections` field load as maps with zero connections.
- Operations must be undoable like all other edits (Phase 2 undo/redo, ADR-006).

## Decision
Introduce a new domain concept `Connection` in `Cartamentis.Domain/Connections/`:

- `ConnectionId` — strongly-typed id (`readonly record struct` over `Guid`, same pattern as `TopicId`/`MindMapId`).
- `Connection` — immutable value object with `Id`, `FromTopicId`, `ToTopicId`; factories `Create` (new id) and `Restore` (persisted id); helpers `Involves(TopicId)` and `Connects(a, b)` (order-insensitive).
- `MindMap` owns the connection list: `Connections`, `AddConnection(from, to)` (validates endpoints via tree search, rejects self-loop and duplicates in either order), `RestoreConnection(connection)` (same validation, preserves id — used by persistence and undo), `RemoveConnection(id)`, `ConnectionsInvolving(topic)` and `RemoveTopicSubtree(topicId)` (cascades connections before detaching the subtree).
- `MindMap.Restore` gets an optional `connections` parameter so the repository can rebuild a map with its connections in one call.

Application layer:
- `MindMapService` exposes `AddConnection` / `RemoveConnection` / `FindConnection` / `RestoreConnection` and routes topic removal through `MindMap.RemoveTopicSubtree` (cascade).
- New undoable commands `AddConnectionCommand` and `RemoveConnectionCommand`; `RemoveTopicCommand` snapshots the cascaded connections and restores them on undo.
- `MindMapViewModel` exposes `ExtraConnections` (an `ObservableCollection<ConnectionViewModel>` next to the existing tree-edge `Connections`), plus `AddConnection(from, to)` and `RemoveConnectionCommand`.

Persistence (Infrastructure):
- `MindMapDto` gains `connections: [{ id, fromTopicId, toTopicId }]`, serialized camelCase like the rest. Missing field deserializes to an empty list → fully backward compatible. Unknown/duplicate endpoint ids or duplicate connection ids produce `MindMapPersistenceException`, consistent with existing validation.

WPF:
- Extra connections are drawn as dashed lines (`ConnectionLineBrush` theme resource) between node centers, on top of the tree edges.
- Creation gesture: **Ctrl+drag** from one node onto another. Deletion: context menu on the extra-connection line → "Delete connection".

## Alternatives Considered
- **Option 1: Connections stored on `Topic`** (e.g. `Topic.OutgoingConnections`) — rejected: a connection is a relationship owned by the map, not by one endpoint; storing it on topics duplicates ownership and complicates cascade/undo.
- **Option 2: Only allow connections between non-adjacent topics / restrict to leaves** — rejected: arbitrary pairs are the point of the feature; adjacency restrictions add rules without user value.
- **Option 3: Store connections as part of the tree (edges in the JSON tree)** — rejected: breaks the clean tree DTO and backward compatibility; a flat top-level `connections` list is simpler and versionable.
- **Option 4: Defer connections entirely beyond v1** — considered (roadmap marks them weight 3); accepted as the last Phase 3 step so the rest of the phase ships independently, but the minimal model is implemented now because the domain already supports it cleanly.

## Consequences
### Positive
- The domain now models the graph nature of a mind map (topics as vertices, tree edges + connections as edges) while the tree remains the primary structure.
- All invariants live in the domain; persistence and UI are thin adapters.
- Undo/redo works for connections, including cascade-restore when a removed subtree is un-deleted.
- Old map files keep loading unchanged.

### Negative
- `MindMap` grows a second collection to keep consistent; cascade logic must be invoked on every topic-removal path (centralized in `MindMap.RemoveTopicSubtree`).
- Extra connections are drawn as straight lines (no routing/labels yet) — acceptable for v1.
- `RemoveTopicCommand.Undo` must restore cascaded connections in the right order (after the subtree is re-inserted) — handled by snapshotting `Connection` objects.

## Related
- [ADR-001](ADR-001-Technology-Stack-Selection.md)
- [ADR-005](ADR-005-Json-File-Persistence-Repository-Pattern.md)
- [ADR-006](ADR-006-Undo-Redo-Command-History.md)
- `docs/roadmap/2026-11-22-phase3-implementation-plan.md` (step 13)
