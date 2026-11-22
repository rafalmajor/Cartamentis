# 2026-11-22 - Phase 3 Step 11: Window Title With File Name + App Icon

## Metadata
- **Agent/Prompt**: Copilot (Phase 3 execution, step 11 of 11->12->14->15->13)
- **Date**: 2026-11-22
- **Related Files**:
  - `src/Cartamentis.Application/Services/WindowTitleFormatter.cs` (new)
  - `tests/Cartamentis.Application.Tests/Services/WindowTitleFormatterTests.cs` (new)
  - `src/Cartamentis.Wpf/MainWindow.xaml.cs` (UpdateWindowTitle uses formatter + CurrentFilePath)
  - `src/Cartamentis.Wpf/MainWindow.xaml`, `src/Cartamentis.Wpf/StartWindow.xaml` (Icon="app.ico")
  - `src/Cartamentis.Wpf/Cartamentis.Wpf.csproj` (ApplicationIcon)
  - `src/Cartamentis.Wpf/app.ico` (new, generated 16/32/48px)
- **Project Area**: Application / WPF / Tests
- **Milestone**: Post-M5 polish (Phase 3, step 11, weight 3)

## Changes Made
- [x] Created: `WindowTitleFormatter.cs` - testable title builder: "Cartamentis - {fileName} - {mapTitle} [●]" when a file path exists, "Cartamentis - {title} (unsaved) [●]" otherwise; null/empty title -> "Untitled Map"
- [x] Created: `WindowTitleFormatterTests.cs` - 7 tests (file path + title, dirty marker, unsaved, fallbacks)
- [x] Modified: `MainWindow.xaml.cs` - UpdateWindowTitle now delegates to WindowTitleFormatter with `_currentFilePath ?? App.Manager.CurrentFilePath`
- [x] Created: `app.ico` + wired `ApplicationIcon` in csproj and `Icon` on MainWindow/StartWindow

## Validation Results
- **Tests Passed**: Yes - Application.Tests 141/141 (134 before + 7 new); TDD red confirmed first (CS0103 before formatter existed)
- **Build Status**: Success - WPF project 0 errors (only 3 pre-existing CS8622 warnings), built to C:\tmp\wpf-build-step11 to avoid zombie-locked bin\Debug
- **Test Coverage**: WindowTitleFormatter fully covered by unit tests
- **New Tests Added**: WindowTitleFormatterTests.cs (7 tests)
- **Validation Notes**: Manual check pending app run - title shows file name after Save As/Open, ● when dirty, icon in title bar/taskbar

## Conclusions
- Title logic extracted from WPF into Application layer -> unit-testable, WPF stays thin
- No commit made (rule 7: user approved only the plan commit 27f2871)
- Next step: 12 - UI flow tests (new tests/Cartamentis.Wpf.Tests project, quality gates G0-G4)

## Related Documentation
- `docs/roadmap/2026-11-22-phase3-implementation-plan.md` (committed as 27f2871)
