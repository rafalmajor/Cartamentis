# 2026-11-21 - Feature Roadmap with Weights and Ordering

## Metadata
- **Agent/Prompt**: GitHub Copilot (session "Feature roadmap")
- **Date**: 2026-11-21 21:40:00
- **Related Files**:
  - `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md`
  - `Audit/2026-11-21-feature-roadmap-with-weights.md`
- **Project Area**: Docs
- **Milestone**: General (planning across M4 Persistence and M5 Editing experience)

## Changes Made
- [x] Created: `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md` - Weighted, ordered feature roadmap answering the user's question about what the app needs to become a real application (map management: create/open/save/delete maps; single-map management: rename map, manage nodes; plus prioritized additions: persistence, MRU/recent files, undo/redo, autosave, shortcuts, drag & drop, zoom/pan, Connection model, export, settings). Written in Polish as a user-facing planning document; weights on a 1-5 scale and three phases (M4 foundation, M5 editing experience, pre-release polish).
- [x] Created: `Audit/2026-11-21-feature-roadmap-with-weights.md` - This audit file.
- [x] Renamed session to "Feature roadmap" and branch to `rafalmajor-feature-roadmap`.

## Validation Results
- **Tests Passed**: N.A. (documentation-only change; no code modified)
- **Build Status**: N.A. (documentation-only change)
- **Test Coverage**: N.A.
- **New Tests Added**: None
- **Validation Notes**: Verified current project state before writing the roadmap (Domain: MindMap/Topic only, no Connection, no Title; Application: MindMapService with full node operations, LayoutService, commands, ViewModels; WPF: MainWindow/MindMapView/converters; tests exist for Domain and Application). No persistence layer exists yet. Roadmap grounded in this state and in README milestones M1-M5.

## Conclusions
- The app is at M1-M3 (walking skeleton, minimal domain, first usable map). The critical gap for a "real application" is M4 persistence plus multi-map management (start screen, recent files).
- Suggested next step: add `MindMap.Title` + `Rename` in the domain (smallest step, unblocks saving the map name).
- The roadmap is a proposal, not yet an accepted decision; if the user accepts the priorities, consider recording it as an ADR in `docs/decisions/`.
- No commit was made; committing requires explicit user approval per AGENTS.md.

## Related Documentation
- `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md`
- `README.md` (milestones M1-M5, non-goals)
