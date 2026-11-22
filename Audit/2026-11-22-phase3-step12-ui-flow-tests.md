# 2026-11-22 - Phase 3 Step 12: UI flow tests (new Cartamentis.Wpf.Tests project)

## Metadata
- **Agent/Prompt**: GitHub Copilot (Phase 3 execution, step 12)
- **Date**: 2026-11-22
- **Related Files**:
  - `tests/Cartamentis.Wpf.Tests/Cartamentis.Wpf.Tests.csproj` (new)
  - `tests/Cartamentis.Wpf.Tests/MindMapFlowTests.cs` (new)
  - `Cartamentis.sln` (project added)
- **Project Area**: Tests
- **Milestone**: Milestone 5 (Phase 3, step 12)

## Changes Made
- [x] Created: `tests/Cartamentis.Wpf.Tests/` test project (net10.0, xunit 2.9.3, references Domain + Application + Infrastructure only — deliberately no WPF reference, per quality gate G4 on new ProjectReferences and to avoid locking WPF bin output)
- [x] Created: `MindMapFlowTests.cs` — 4 UI-level flow tests driving the same components the WPF shell wires up (MindMapManager + MindMapViewModel + JsonMindMapRepository against real temp files):
  1. Create → edit → save → reopen preserves map state (title, child, grandchild, recent files)
  2. Edit after save marks dirty + autosave allows recovery after "restart" (OpenWithRecoveryAsync → RecoveredFromAutosave)
  3. Save after autosave removes the recoverable autosave
  4. Open of a missing file throws MindMapPersistenceException
- [x] Modified: `Cartamentis.sln` — added the new test project via `dotnet sln add`

## Validation Results
- **Tests Passed**: Yes — Wpf.Tests 4/4; regression: Application.Tests 141/141
- **Build Status**: Success — new project builds with 0 warnings, 0 errors (quality gate G0)
- **New Tests Added**: MindMapFlowTests.cs (4 tests)
- **Validation Notes**: First compile failed with CS0021 because `Topic.Children` is `IEnumerable<Topic>` (no indexer) — fixed with `Single()`/`ElementAt`. Fallback plan (manager/VM-level tests only) was not needed; full flow tests pass at the manager+VM level without referencing WPF.

## Conclusions
- The critical user flows (create/edit/save/reopen, dirty tracking, autosave recovery, error on missing file) are now covered by automated tests using the real persistence stack.
- New test project adds no new framework dependencies (xunit already in use), satisfying quality gates G0–G4 for adding a project to the solution.
- Not committed (rule 7: commits only with explicit user approval).
- Next step: step 14 — export map as Markdown/TXT (MindMapExporter + File menu).

## Related Documentation
- `docs/roadmap/2026-11-22-phase3-implementation-plan.md` (step 12)
- `docs/AI_AGENT_QUALITY_GATES.md` (G0–G4)
