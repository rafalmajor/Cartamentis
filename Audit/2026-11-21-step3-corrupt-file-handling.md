# 2026-11-21 - Step 3: Corrupt / Unsupported File Handling (Phase 1, M4)

## Metadata
- **Agent/Prompt**: GitHub Copilot (autopilot) executing approved Phase 1 plan
- **Date**: 2026-11-21
- **Related Files**:
  - `src/Cartamentis.Infrastructure/Persistence/JsonMindMapRepository.cs`
  - `src/Cartamentis.Application/Persistence/MindMapPersistenceException.cs`
  - `src/Cartamentis.Wpf/MainWindow.xaml.cs`
  - `tests/Cartamentis.Infrastructure.Tests/Persistence/JsonMindMapRepositoryTests.cs`
- **Project Area**: Infrastructure / WPF / Tests
- **Milestone**: M4 (Persistence), Phase 1 step 3 of `docs/roadmap/2026-11-21-phase1-implementation-plan.md`

## Changes Made
- [x] Added 8 error-case tests to `JsonMindMapRepositoryTests`: missing file, empty file, invalid JSON, unsupported version, null root, invalid map id, duplicate topic ids, empty topic content, invalid save path
- [x] Verified repository wraps all of these in `MindMapPersistenceException` with readable messages (implemented in step 2 per ADR-005)
- [x] Verified WPF `OpenMap`/`SaveTo` catch `MindMapPersistenceException` and show a MessageBox (no crash)

## Validation Results
- **Tests Passed**: Yes — Infrastructure 13/13 (was 5, +8 new error-case tests)
- **Build Status**: Success (0 errors)
- **Validation Notes**: Every corrupt-file scenario produces a controlled `MindMapPersistenceException`, not a raw `JsonException`/`IOException`; UI shows the message in a dialog

## Conclusions
- Schema validation (version, root presence, unique topic ids, non-empty content) is enforced at load time; cycles are rejected by the domain (`Topic.AddChild`)
- Step 3 complete without production-code changes — the design from step 2 already covered it; tests now lock the behavior in
- Next step (step 4): multi-map management — `RecentFilesService` + `MindMapManager` + `StartWindow`

## Related Documentation
- `docs/roadmap/2026-11-21-phase1-implementation-plan.md`
- `docs/decisions/ADR-005-Json-File-Persistence-Repository-Pattern.md`
