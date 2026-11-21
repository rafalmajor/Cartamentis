# ADR-005: JSON File Persistence via Repository Pattern

## Status
✅ Accepted

## Context

Cartamentis is at milestone M4 (Persistence). To become a "real application" it must support
the v1 success flow from README: create → edit → save → close → reopen. We need to choose:

1. Where persistence code lives (which layer/project).
2. How the domain model is serialized without polluting the domain (domain purity rule).
3. The file format and its versioning strategy for future compatibility.
4. The abstraction that lets us swap persistence later (experiments must be replaceable).

Constraints from AGENTS.md:
- Domain must not depend on serialization libraries or storage.
- ORM (EF Core, Dapper) and external databases are prohibited for now; JSON files are the allowed initial persistence.
- `System.Text.Json` is an allowed technology.
- A new project added to the solution requires quality gates (`docs/AI_AGENT_QUALITY_GATES.md`).
- async/await for all I/O operations.

## Decision

1. **New project `src/Cartamentis.Infrastructure`** holds the concrete persistence adapter.
   It references `Cartamentis.Application` (for `IMindMapRepository`) and `Cartamentis.Domain`.
   Dependency direction stays inward: WPF → Application → Domain, Infrastructure → Application/Domain.

2. **Repository pattern**: `IMindMapRepository` lives in `Cartamentis.Application/Persistence`
   with async methods `SaveAsync(MindMap, string filePath, CancellationToken)` and
   `LoadAsync(string filePath, CancellationToken)`. `MindMapPersistenceService` in Application
   orchestrates save/load and is the single entry point for the WPF layer. Tests use a fake
   in-memory repository, so no file system is needed in application tests.

3. **DTO-based serialization**: `JsonMindMapRepository` in Infrastructure maps the domain model
   to plain DTO records (`MindMapDto`, `TopicDto`) and serializes with `System.Text.Json`
   (indented, camelCase). The domain gets a `MindMap.Restore(id, title, root)` factory so a
   persisted map can be rebuilt **with its original IDs** (round-trip equality). No serialization
   attributes or framework types touch the domain.

4. **Versioned file format**:

   ```json
   {
     "version": 1,
     "id": "guid",
     "title": "Map title",
     "root": { "id": "guid", "content": "...", "children": [ ... ] }
   }
   ```

   Unknown/unsupported `version`, malformed JSON, missing root, or duplicate topic IDs are
   rejected with `MindMapPersistenceException` (step 3 turns this into a friendly UI message).
   Topic X/Y positions stay in the presentation layer and are NOT persisted in v1.

## Alternatives Considered

- **System.Text.Json directly on domain types** — rejected: would put serialization concerns
  (attributes, DTO shape) into the domain, violating domain purity.
- **Newtonsoft.Json** — allowed but unnecessary; System.Text.Json is in-box, faster, and already allowed.
- **SQLite now** — prohibited for the initial phase by AGENTS.md; JSON first, SQLite later.
- **Repository interface in Infrastructure** — rejected: Application must not depend on concrete
  adapters; the interface belongs to Application so WPF and tests depend only on Application.
- **Persisting layout coordinates** — rejected for v1: positions are a presentation concern;
  layout is recalculated on load.

## Consequences

### Positive
- Domain stays pure; persistence is a replaceable adapter behind `IMindMapRepository`.
- Round-trip save→load preserves `MindMapId`, `TopicId`s, title, and tree structure.
- Version field allows future format evolution with explicit rejection of unsupported versions.
- Application-layer tests stay file-system-free via fake repository.

### Negative
- DTO mapping code must be maintained in parallel with the domain model (mitigated by round-trip tests).
- No schema migration tooling yet; version check + clear exception is the v1 strategy.

## Related
- ADR-001 (Technology Stack), ADR-003 (WPF Visualization), ADR-004 (MVVM)
- `docs/AI_AGENT_QUALITY_GATES.md` (applied when adding `Cartamentis.Infrastructure`)
- `docs/roadmap/2026-11-21-phase1-implementation-plan.md` (step 2)
