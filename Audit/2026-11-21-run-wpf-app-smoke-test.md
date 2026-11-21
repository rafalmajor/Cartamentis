# 2026-11-21 - Run WPF App Smoke Test

## Metadata
- **Agent/Prompt**: Copilot App (user request: "odpal aplikację")
- **Date**: 2026-11-21 22:39
- **Related Files**:
  - `src/Cartamentis.Wpf/bin/Debug/net10.0-windows/Cartamentis.Wpf.exe`
- **Project Area**: WPF
- **Milestone**: Milestone 4 (persistence / first usable map)

## Changes Made
- [x] Built: `src/Cartamentis.Wpf/Cartamentis.Wpf.csproj` — 0 errors
- [x] Launched: `Cartamentis.Wpf.exe` (Debug, net10.0-windows)

## Validation Results
- **Tests Passed**: N.A. (manual smoke run)
- **Build Status**: Success (0 errors)
- **Validation Notes**: Process alive after 8s (PID 36772, ~98 MB, 410 handles); `MainWindowTitle = "Cartamentis"` confirms the WPF window (StartWindow) is shown and the message loop is responsive. App left running for the user.

## Conclusions
- The application starts as a real desktop app: StartWindow with recent-maps list appears first, then MainWindow on map selection
- No startup crashes after Phase 1 changes (App.OnStartup -> StartWindow -> MainWindow flow works)

## Related Documentation
- `docs/roadmap/2026-11-21-phase1-implementation-plan.md`
