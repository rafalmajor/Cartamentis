# 2026-11-21 - Debug: app closes when clicking "New mind map"

## Metadata
- **Agent/Prompt**: Copilot App (GitHub Copilot)
- **Date**: 2026-11-21
- **Related Files**:
  - `src/Cartamentis.Wpf/Views/MindMapView.xaml` (root cause + fix)
  - `src/Cartamentis.Wpf/App.xaml.cs` (DispatcherUnhandledException handler added)
- **Project Area**: WPF
- **Milestone**: Milestone 5 (Phase 2, step 10 follow-up bugfix)

## Changes Made
- [x] Fixed: `src/Cartamentis.Wpf/Views/MindMapView.xaml` - the `<Canvas.LayoutTransform>` block inserted in step 10 (zoom) was placed between the `<Canvas>` attributes and its closing `>`, turning `AllowDrop="True"` and the remaining event-handler attributes into a raw text node inside the Canvas panel. At runtime WPF threw `XamlParseException: Cannot add instance of type 'String' to a collection of type 'UIElementCollection'` when `MainWindow` was constructed, so clicking "New mind map" on `StartWindow` killed the app (no unhandled-exception handler existed). Attributes moved back before `>`; `LayoutTransform` kept as a child element.
- [x] Modified: `src/Cartamentis.Wpf/App.xaml.cs` - added `DispatcherUnhandledException` handler that logs to debug output and shows an error dialog instead of silently terminating the process.

## Root Cause Analysis
- Repro harness (`C:\tmp\repro`, STA `App` + reflection-invoked `StartWindow.New_Click`) reproduced the exact crash with a full stack trace pointing at `MainWindow.InitializeComponent` -> BAML load -> `UIElementCollection.Add(String)`.
- The malformed XAML compiled fine (it is well-formed XML; the orphaned attributes are just text content), which is why `dotnet build` reported 0 errors and unit tests (219/219) were green - the bug only manifested at runtime when the view was instantiated.
- Earlier suspicion of stale/locked DLLs from zombie processes was ruled out for this crash: the harness built to a fresh output dir reproduced it deterministically from current sources.

## Validation Results
- **Tests Passed**: Yes - 72/72 Domain, 134/134 Application, 13/13 Infrastructure (219/219 total)
- **Build Status**: Success - `dotnet build src/Cartamentis.Wpf` 0 errors (only pre-existing CS8622 nullability warnings)
- **New Tests Added**: None (UI-layer XAML bug; covered by manual repro harness instead of a unit test)
- **Validation Notes**:
  - Repro harness after fix: `New_Click invoked OK`, `STILL ALIVE after New click - MainWindow opened without crash`, exit code 0, no crash log.
  - Real app launched from fresh build (`C:\tmp\app-run`): process RUNNING (pid 24808), no stderr output.

## Conclusions
- The "New mind map" crash was a XAML authoring bug from step 10 (zoom), not a stale-build issue.
- `DispatcherUnhandledException` handler now makes future UI crashes visible via dialog instead of a silent exit.
- Follow-up: zombie `dotnet.exe` processes still lock `src/Cartamentis.Wpf/bin/Debug` DLLs; builds of the WPF project need `-p:OutputPath` workaround until they are gone.

## Related Documentation
- `Audit/2026-11-21-p2-step10-zoom-pan.md` (step 10, where the bug was introduced)
