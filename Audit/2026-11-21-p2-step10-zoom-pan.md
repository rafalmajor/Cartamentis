# 2026-11-21 - Phase 2 Step 10: Zoom and Pan

## Metadata
- **Agent/Prompt**: Copilot (Phase 2 step 10 implementation)
- **Date**: 2026-11-21
- **Related Files**:
  - `src/Cartamentis.Application/ViewModels/MindMapViewModel.cs`
  - `src/Cartamentis.Wpf/Views/MindMapView.xaml`
  - `src/Cartamentis.Wpf/Views/MindMapView.xaml.cs`
  - `src/Cartamentis.Wpf/MainWindow.xaml`
  - `tests/Cartamentis.Application.Tests/ViewModels/MindMapViewModelTests.cs`
- **Project Area**: Application / WPF / Tests
- **Milestone**: Milestone 5 (Editing Experience)

## Changes Made
- [x] Modified: `MindMapViewModel.cs` - added `ZoomLevel` property (clamped to `MinZoomLevel`=0.5 / `MaxZoomLevel`=2.0 via `Math.Clamp`), constants `ZoomStep`=1.2, methods `ZoomIn()`/`ZoomOut()`/`ResetZoom()`, and `ZoomInCommand`/`ZoomOutCommand`/`ResetZoomCommand` (registered in `InitializeCommands` and `RefreshCommands`)
- [x] Modified: `MindMapView.xaml` - `MindMapCanvas` now has explicit `Width`/`Height` bound to `CanvasWidth`/`CanvasHeight` and a `LayoutTransform` = `ScaleTransform` bound to `ZoomLevel`; `ScrollViewer` got `PreviewMouseWheel`/`PreviewMouseDown`/`PreviewMouseMove`/`PreviewMouseUp` handlers
- [x] Modified: `MindMapView.xaml.cs` - layout now calculated from `ScrollViewer.ViewportWidth/Height` (hooked to `ScrollViewer.SizeChanged`, not canvas `SizeChanged`, so the zoom LayoutTransform does not feed back into layout); Ctrl+wheel zooms around the cursor (scroll offset adjusted by newZoom/oldZoom ratio to keep the point under the cursor stable); middle mouse button drag pans via `ScrollToHorizontalOffset`/`ScrollToVerticalOffset`
- [x] Modified: `MainWindow.xaml` - View menu (Zoom In/Out/Reset), key bindings Ctrl+Plus/Ctrl+Minus/Ctrl+0, and zoom controls (-, percentage, +, 100%) in the map title bar (Grid with 3 columns, zoom controls right-aligned)
- [x] Modified: `MindMapViewModelTests.cs` - 8 new zoom tests: default 1.0, ZoomIn ×1.2, ZoomOut ÷1.2, clamp at max/min, setter clamping, ResetZoom, commands execute + `PropertyChanged` for `ZoomLevel` + `CanExecute`

## Validation Results
- **Tests Passed**: Yes - 219/219 total (72 Domain + 134 Application + 13 Infrastructure); 8 new zoom tests in Application
- **Build Status**: Success (0 errors; only pre-existing warnings)
- **New Tests Added**: 8 zoom tests in `MindMapViewModelTests.cs`
- **Validation Notes**: VM-level zoom logic fully unit tested. WPF wiring (ScaleTransform binding, Ctrl+wheel at cursor, middle-button pan, View menu, toolbar buttons) compiles; manual check recommended: Ctrl+scroll zoom keeps cursor point stable, middle-drag pans, large map fits the window when zoomed out.
- **Startup crash investigation (resolved)**: after "Uruchom aplikację", the app crashed at startup with `XamlParseException` ("Cannot add instance of type 'String' to UIElementCollection", MainWindow.xaml ~line 86). Bisecting suggested the zoom KeyBindings, but the real root cause was **stale build artifacts**: several zombie `dotnet.exe` app instances from earlier runs held locks on `bin\Debug\...\*.dll`, so incremental builds failed with MSB3027/MSB3021 (file locked) and the app was launched from a half-copied/corrupt output. After killing the stale instances and rebuilding cleanly (full `dotnet build Cartamentis.sln` = 0 errors), the app with ALL zoom KeyBindings + View menu + title-bar zoom buttons **runs correctly** (verified: process stays alive, no stderr). Lesson: on MSB3027 "file is locked", kill leftover app processes before re-running; the XAML itself was never the problem. Final app run from repo `bin\Debug`: RUNNING (pid verified), stderr empty.

## Conclusions
- Zoom is pure presentation: domain and layout are untouched; `LayoutTransform` scales the canvas while layout stays in logical coordinates (drag/drop coordinates via `GetPosition` remain correct under zoom)
- Layout recalculation is driven by the viewport, not the zoomed canvas, preventing zoom→relayout feedback loops
- Phase 2 (steps 6-10) is now complete: undo/redo, autosave/dirty/recovery, keyboard navigation, drag&drop reorder, zoom/pan
- Next step: final validation summary; implementation commit awaits explicit user approval (AGENTS.md rule 7)

## Related Documentation
- `docs/roadmap/2026-11-21-phase2-implementation-plan.md` (step 10 spec)
