# 2026-11-21 - Phase 1 Implementation Plan (committed and approved for execution)

## Metadata
- **Agent/Prompt**: GitHub Copilot (session "Feature roadmap")
- **Date**: 2026-11-21 21:58:00
- **Related Files**:
  - `docs/roadmap/2026-11-21-phase1-implementation-plan.md`
  - `Audit/2026-11-21-phase1-implementation-plan.md`
- **Project Area**: Docs
- **Milestone**: M4 (Persistence) - Phase 1 of `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md`

## Changes Made
- [x] Created: `docs/roadmap/2026-11-21-phase1-implementation-plan.md` - Detailed implementation plan for Phase 1 steps 1-5 (map title/rename, JSON persistence, corrupt-file handling, multi-map management with start screen and MRU, full node management UI/shortcuts), each with implementation approach, tests, and validation criteria.
- [x] Created: `Audit/2026-11-21-phase1-implementation-plan.md` - This audit file.

## Validation Results
- **Tests Passed**: Yes (74/74: 57 Domain + 17 Application) - baseline verified before planning
- **Build Status**: Success (0 errors; 10 pre-existing warnings, unchanged)
- **Test Coverage**: N.A. (planning)
- **New Tests Added**: None (planning)
- **Validation Notes**: Baseline `dotnet build` + `dotnet test` green on clean tree. User explicitly approved: "Commit plan and execute it" - plan committed now; implementation commits will require explicit approval per AGENTS.md rule 7.

## Conclusions
- Plan is grounded in verified code state (Domain: MindMap/Topic without Title; Application: MindMapService with full node ops; WPF: InputBindings + context menu, no File menu; xUnit tests).
- Execution order: 1 -> 2 -> 3 -> 4 -> 5, each step a vertical slice with TDD, build+test+audit after each.
- Step 2 adds a new project (Cartamentis.Infrastructure) -> ADR-005 + quality gates from `docs/AI_AGENT_QUALITY_GATES.md` required first.

## Related Documentation
- `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md`
- `docs/roadmap/2026-11-21-phase1-implementation-plan.md`
