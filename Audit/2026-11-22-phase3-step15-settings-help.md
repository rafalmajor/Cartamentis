# 2026-11-22 - Phase 3 Step 15: Settings (theme, font scale) + Help window (F1)

## Metadata
- **Agent/Prompt**: Copilot (Phase 3 plan execution, step 15)
- **Date**: 2026-11-22
- **Related Files**:
  - `src/Cartamentis.Application/Services/AppTheme.cs` (new)
  - `src/Cartamentis.Application/Services/AppSettings.cs` (new)
  - `src/Cartamentis.Application/Services/ISettingsService.cs` (new)
  - `src/Cartamentis.Infrastructure/Settings/JsonSettingsService.cs` (new)
  - `tests/Cartamentis.Application.Tests/Services/AppSettingsTests.cs` (new, 11 tests)
  - `tests/Cartamentis.Infrastructure.Tests/Settings/JsonSettingsServiceTests.cs` (new, 6 tests)
  - `src/Cartamentis.Wpf/Themes/LightTheme.xaml`, `DarkTheme.xaml` (new)
  - `src/Cartamentis.Wpf/ShortcutCatalog.cs` (new, single source of gesture strings)
  - `src/Cartamentis.Wpf/HelpWindow.xaml`, `HelpWindow.xaml.cs` (new)
  - `src/Cartamentis.Wpf/App.xaml`, `App.xaml.cs` (modified: theme/font-scale wiring)
  - `src/Cartamentis.Wpf/MainWindow.xaml`, `MainWindow.xaml.cs` (modified: View > Theme/Font size, Help menu, F1)
  - `src/Cartamentis.Wpf/Views/MindMapView.xaml` (modified: DynamicResource brushes + TopicFontSize)
  - `src/Cartamentis.Wpf/StartWindow.xaml` (modified: themed Background/Foreground)
- **Project Area**: Application / Infrastructure / WPF / Tests
- **Milestone**: Milestone 5 (Phase 3 of roadmap)

## Changes Made
- [x] Created: `AppTheme` enum (Light/Dark), `AppSettings` (Theme + FontSizeScale clamped 0.75–2.0, NaN→1.0, `Default()`), `ISettingsService` (Load/Save) in Application
- [x] Created: `JsonSettingsService` in Infrastructure — `%AppData%/Cartamentis/settings.json`, defaults on missing/corrupt/unauthorized file, unknown theme→Light, scale clamped on load, Save creates directory (System.Text.Json DTO)
- [x] Created: `LightTheme.xaml` / `DarkTheme.xaml` resource dictionaries (Window/Menu/Canvas/Node brush keys)
- [x] Created: `ShortcutCatalog` — 21 `ShortcutEntry(Gesture, Description)` entries with const gesture strings; menu `InputGestureText` now binds `{x:Static app:ShortcutCatalog.*}` (single source)
- [x] Created: `HelpWindow` (F1) listing all shortcuts from `ShortcutCatalog.All`
- [x] Modified: `App.xaml.cs` — loads settings at startup, `ApplyTheme`, `ApplyFontSizeScale` (`TopicFontSize = 12 * scale`), `SetTheme`/`SetFontSizeScale` persist via `ISettingsService`
- [x] Modified: `App.xaml` — implicit themed styles for Menu/MenuItem/ContextMenu/TextBlock
- [x] Modified: `MainWindow.xaml(.cs)` — View menu += Theme (Light/Dark checkable) + Font size (Larger/Smaller/Reset, ±0.25 clamped), Help menu with F1 `HelpCommand`; initial theme check state in ctor
- [x] Modified: `MindMapView.xaml` — hardcoded brushes replaced with `DynamicResource` theme brushes; node font size uses `{DynamicResource TopicFontSize}`
- [x] Modified: `StartWindow.xaml` — themed Background/Foreground
- [x] Tested: `AppSettingsTests` 11/11 (clamp, NaN, defaults, theme values); `JsonSettingsServiceTests` 6/6 (round-trip, missing→defaults, corrupt→defaults, unknown theme, clamp, dir creation)

## Validation Results
- **Tests Passed**: Yes — Application 158/158, Infrastructure 19/19 (incl. 6 settings), Wpf.Tests 4/4, Domain 72/72 (total 253)
- **Build Status**: Success — WPF build to `C:\tmp\wpf-build-step15\`: 0 errors, 0 warnings (WPF); fixed CS1503 by using `KeyGesture` for bare F1
- **Test Coverage**: settings logic fully covered by new unit tests
- **New Tests Added**: AppSettingsTests.cs (11), JsonSettingsServiceTests.cs (6)
- **Validation Notes**: Theme switching swaps the `/Themes/*` MergedDictionary at runtime; DynamicResource references update automatically. Font scale clamps to 0.75–2.0 both on set and on load.

## Conclusions
- Step 15 complete: app now has persistent Light/Dark theme, adjustable node font scale, and an F1 help window fed by the same `ShortcutCatalog` as the menus
- Menu gesture labels and help window can no longer drift apart
- Next step: step 13 (Connection domain model) — requires ADR-007 first per plan

## Related Documentation
- `docs/roadmap/2026-11-22-phase3-implementation-plan.md` (step 15 spec)
