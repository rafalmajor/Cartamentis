# 2026-11-22 - Phase 3 Step 14: Export mind map to Markdown / plain text

## Metadata
- **Agent/Prompt**: GitHub Copilot (Phase 3 execution, step 14)
- **Date**: 2026-11-22
- **Related Files**:
  - `src/Cartamentis.Application/Services/MindMapExporter.cs` (new)
  - `tests/Cartamentis.Application.Tests/Services/MindMapExporterTests.cs` (new)
  - `src/Cartamentis.Wpf/MainWindow.xaml.cs` (ExportMarkdownCommand/ExportTextCommand/ExportTo)
  - `src/Cartamentis.Wpf/MainWindow.xaml` (File menu: Export as Markdown… / Export as Text…)
- **Project Area**: Application / WPF / Tests
- **Milestone**: Milestone 5 (Phase 3, step 14)

## Changes Made
- [x] Created: `MindMapExporter` (static, pure functions in Application): `ToMarkdown(map)` → `# Title` heading + nested `- ` bullets (2 spaces per depth, sibling order preserved, `\ # * - [ ]` escaped in content); `ToPlainText(map)` → title line + tab-indented topics, verbatim content
- [x] Created: `MindMapExporterTests.cs` — 6 tests (heading/root bullet, depth indentation + sibling order, markdown escaping, plain-text tabs, no escaping in plain text, root-only map); TDD red confirmed first (CS0103), then green
- [x] Modified: `MainWindow.xaml.cs` — `ExportMarkdownCommand` / `ExportTextCommand` with `SaveFileDialog` (`*.md` / `*.txt`), writes via `MindMapExporter`; export is read-only (does not touch dirty flag or autosave)
- [x] Modified: `MainWindow.xaml` — File menu entries "Export as _Markdown…" and "Export as _Text…" with separator before Exit

## Validation Results
- **Tests Passed**: Yes — Application.Tests 147/147 (141 + 6 new); Wpf.Tests 4/4 unaffected
- **Build Status**: Success — WPF builds with 0 errors (initial CS0103 for unqualified IOException fixed by full qualification)
- **New Tests Added**: MindMapExporterTests.cs (6 tests)
- **Validation Notes**: Export writes the file directly and never calls manager save/autosave, so the ● dirty marker is untouched (per plan validation criterion). Manual check (open exported .md in an editor) left to the user at runtime.

## Conclusions
- Map can now be exported to Markdown and plain text from the File menu without affecting save state.
- Exporter is a pure function over the domain model — no new dependencies, domain stays clean.
- Not committed (rule 7: commits only with explicit user approval).
- Next step: step 15 — settings (Light/Dark theme, font scale) + Help window (F1) with ShortcutCatalog.

## Related Documentation
- `docs/roadmap/2026-11-22-phase3-implementation-plan.md` (step 14)
