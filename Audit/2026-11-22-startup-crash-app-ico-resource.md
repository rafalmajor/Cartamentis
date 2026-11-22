# 2026-11-22 - Fixed startup crash caused by app.ico not embedded as WPF resource

## Metadata
- **Agent/Prompt**: Copilot App (startup crash debugging session)
- **Date**: 2026-11-22 (session time)
- **Related Files**:
  - `src/Cartamentis.Wpf/Cartamentis.Wpf.csproj`
  - `src/Cartamentis.Wpf/StartWindow.xaml`
  - `src/Cartamentis.Wpf/MainWindow.xaml`
  - `src/Cartamentis.Wpf/HelpWindow.xaml`
  - `src/Cartamentis.Wpf/App.xaml.cs`
- **Project Area**: WPF
- **Milestone**: Phase 3 (post-completion bugfix)

## Changes Made
- [x] Modified: `src/Cartamentis.Wpf/Cartamentis.Wpf.csproj` - changed `<None Include="app.ico" />` to `<Resource Include="app.ico" />` so the icon is embedded as a pack resource (`pack://application:,,,/app.ico`) required by `Icon="app.ico"` in XAML.

## Root Cause
- `StartWindow.xaml:5`, `MainWindow.xaml:8`, `HelpWindow.xaml:5` use `Icon="app.ico"`.
- WPF resolves that as `pack://application:,,,/app.ico`, which requires the file to be a `<Resource>` in the csproj.
- The csproj declared it as `<None Include="app.ico" />` (copied to output, not embedded), so window construction threw `XamlParseException` wrapping `System.IO.IOException: Cannot locate resource 'app.ico'`.
- Because `App.OnStartup` shows `StartWindow` first, the app crashed immediately at startup. The `DispatcherUnhandledException` handler showed a MessageBox and set `Handled=true`, so the process stayed alive but the user perceived it as a crash.
- Diagnosed with a repro harness (`C:\tmp\repro`, console app referencing Cartamentis.Wpf.csproj) that constructed each window: before the fix all three windows failed with `Cannot locate resource 'app.ico'`; after the fix `StartWindow OK` and `HelpWindow OK` (`MainWindow` NRE in the harness is an artifact — it needs `App.OnStartup` to initialize `App.Manager`, which the real app runs).

## Validation Results
- **Tests Passed**: Yes — 293/293 (Domain 89, Application 174, Infrastructure 26, Wpf.Tests 4)
- **Build Status**: Success — WPF build 0 errors (output to `C:\tmp\app-run3\`)
- **Repro harness**: `StartWindow OK`, `HelpWindow OK` after fix (previously FAIL with `Cannot locate resource 'app.ico'`)
- **Runtime check**: relaunched `Cartamentis.Wpf.exe` (PID 3140), process alive 40+ seconds, no new `.NET Runtime` / WER error entries in the Application event log in the last 10 minutes (old entries from 23:39–23:53 are pre-fix)
- **Validation Notes**: csproj change affects only resource embedding; all four test projects re-run green.

## Conclusions
- Startup crash eliminated: the app now starts and stays running without exceptions.
- `<ApplicationIcon>app.ico</ApplicationIcon>` (Win32 exe icon) was already correct and is unrelated to the XAML `Icon` resource lookup.
- Follow-up: none for this bug. Uncommitted working tree still contains Phase 2 + Phase 3 work plus this fix; commit awaits explicit user approval (AGENTS.md rule 7).

## Related Documentation
- `docs/roadmap/2026-11-22-phase3-implementation-plan.md` (committed 27f2871)
- `Audit/2026-11-22-phase3-completion-final-validation.md`
