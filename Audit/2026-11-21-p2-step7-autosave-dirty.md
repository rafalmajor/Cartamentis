# 2026-11-21 - Phase 2 Step 7: Autosave, dirty tracking and close prompt

## Metadata
- **Agent/Prompt**: Copilot (Phase 2 step 7 per accepted plan)
- **Date**: 2026-11-21
- **Related Files**:
  - `src/Cartamentis.Application/Persistence/IMindMapRepository.cs`
  - `src/Cartamentis.Infrastructure/Persistence/JsonMindMapRepository.cs`
  - `tests/Cartamentis.Application.Tests/Fakes/InMemoryMindMapRepository.cs`
  - `src/Cartamentis.Application/Services/MindMapManager.cs`
  - `tests/Cartamentis.Application.Tests/Services/MindMapManagerTests.cs`
  - `tests/Cartamentis.Infrastructure.Tests/Persistence/JsonMindMapRepositoryTests.cs`
  - `src/Cartamentis.Wpf/MainWindow.xaml`, `MainWindow.xaml.cs`
  - `src/Cartamentis.Wpf/StartWindow.xaml.cs`, `App.xaml.cs`
- **Project Area**: Application / Infrastructure / WPF / Tests
- **Milestone**: Milestone 5 (Editing Experience) - Phase 2 step 7

## Changes Made
- [x] Modified: `IMindMapRepository.cs` - added `ExistsAsync` and `GetLastWriteTimeUtcAsync` for autosave-vs-file comparison
- [x] Modified: `JsonMindMapRepository.cs` - implements new members; `SaveAsync` now creates the target directory (needed for autosave under AppData)
- [x] Modified: `InMemoryMindMapRepository.cs` - fake extended with `LastWriteTimesUtc` + `SetLastWriteTimeUtc`
- [x] Modified: `MindMapManager.cs` - dirty tracking (`IsDirty`, `DirtyChanged`, `SetCurrentMap`, `AssignFilePath`, `MarkSaved`), `SaveCurrentAsync`, `AutosaveCurrentAsync` (to `{path}.autosave.json`, or `%AppData%/Cartamentis/autosave/{mapId}.json` for unsaved maps; no-op when clean), `DeleteAutosaveAsync`, `HasRecoverableAutosaveAsync`, `OpenWithRecoveryAsync` returning `OpenMapResult(MindMap, FilePath, RecoveredFromAutosave)`; decision logic lives here, UI only displays
- [x] Added: 13 tests in `MindMapManagerTests.cs` covering dirty transitions, autosave paths, recovery precedence, deletion after save
- [x] Modified: `JsonMindMapRepositoryTests.cs` - replaced `SaveAsync_InvalidPath_Throws...` with `SaveAsync_MissingDirectory_CreatesItAndSaves` (intentional contract change: SaveAsync now creates missing directories)
- [x] Modified: `MainWindow.xaml(.cs)` - `WindowTitle` DependencyProperty showing `●` when dirty; `DispatcherTimer` autosave every 30 s (best-effort); `OnClosing` + `ConfirmUnsavedChanges()` (Yes=save, No=discard, Cancel=abort) guarding Exit/New/Open/close; `OpenFile` uses `OpenWithRecoveryAsync` with Yes/No recover prompt; `SaveTo` goes through manager (`AssignFilePath` + `SaveCurrentAsync`)
- [x] Modified: `StartWindow.xaml.cs` - `MapOpened` now `Action<MindMap, string?, bool>`; open path uses recovery prompt
- [x] Modified: `App.xaml.cs` - handler passes `recoveredFromAutosave` to `LoadMindMap`

## Validation Results
- **Tests Passed**: Yes - 192/192 (Domain 72, Application 107, Infrastructure 13)
- **Build Status**: Success - 0 errors, 0 warnings
- **New Tests Added**: 13 (MindMapManager step 7) + 1 reworked repository test
- **Validation Notes**: Manual UI flow to verify: edit node -> title shows `●` -> autosave file appears within 30 s -> Ctrl+S clears `●` and deletes autosave -> crash simulation (kill app) -> reopen file -> recovery prompt -> Yes recovers, No opens last saved state. Unsaved map autosaves to AppData.

## Conclusions
- Dirty state and autosave/recovery are fully in the Application layer (manager); WPF only renders prompts and the dirty indicator
- Autosave file is removed after every successful explicit save
- Next step: step 8 - keyboard navigation (arrow keys between nodes)

## Related Documentation
- `docs/roadmap/2026-11-21-phase2-implementation-plan.md` (step 7 spec)
