# 2026-11-21 - Phase 1 Step 5: Node Management Commands & UI Shortcut Consistency

## Metadata
- **Agent/Prompt**: Copilot App (Phase 1 plan execution, step 5)
- **Date**: 2026-11-21
- **Related Files**:
  - `tests/Cartamentis.Application.Tests/ViewModels/MindMapViewModelTests.cs`
  - `src/Cartamentis.Wpf/MainWindow.xaml`
  - `src/Cartamentis.Application/ViewModels/MindMapViewModel.cs`
- **Project Area**: Tests / WPF / Application
- **Milestone**: Milestone 4/5 (persistence + editing experience)

## Changes Made
- [x] Added: 12 unit tests in `MindMapViewModelTests.cs` covering node-management commands:
  - AddChild/AddSibling: CanExecute true when topic selected, execute adds node and selects it
  - RemoveLeaf: disabled when selected has children, enabled for leaf, execute removes leaf
  - RemoveSubtree: enabled when selected has children, execute removes whole subtree
  - Demote (Tab): moves selected under previous sibling; disabled at root
  - Promote (Shift+Tab): moves selected up one level; disabled at root
  - CloneSubtree (Ctrl+D): deep-clones selected subtree under itself
  - SelectRoot (Home): selects root topic
  - EditTopic (F2): sets `EditingTopic`/`EditingTopicContent` (not `IsEditing`)
- [x] Fixed: 2 test bugs found by red run — RemoveLeaf test selected a leaf grandchild instead of the child with children; EditTopic test asserted non-existent `IsEditing` property
- [x] Fixed: xUnit2013 warning (Assert.Equal on collection size → Assert.Single/Assert.Empty)
- [x] Verified: MainWindow.xaml InputBindings match plan step 5 (Enter/Ctrl+Enter/Insert=AddChild, Ctrl+Shift+Enter/Shift+Insert=AddSibling, Delete=RemoveLeaf, Ctrl+Delete=RemoveSubtree, Tab=Demote, Shift+Tab=Promote, Ctrl+D=Clone, F2=Edit, Home=SelectRoot) — no change needed

## Validation Results
- **Tests Passed**: Yes — full suite green: Domain 69/69, Application 63/63, Infrastructure 13/13 (145 total)
- **Build Status**: Success — 0 errors, only pre-existing warnings (4)
- **New Tests Added**: 12 command tests in MindMapViewModelTests.cs
- **Validation Notes**: All node commands behave per plan; CanExecute gating verified for root/leaf/children cases; shortcuts verified against MainWindow.xaml bindings

## Conclusions
- Step 5 of the Phase 1 plan is complete: node-management commands are covered by tests and wired to keyboard shortcuts
- All 5 Phase 1 steps are now implemented and green
- Follow-up: implementation is not yet committed — commit requires explicit user approval (AGENTS.md rule 7)

## Related Documentation
- `docs/roadmap/2026-11-21-phase1-implementation-plan.md` (step 5)
- `docs/roadmap/2026-11-21-feature-roadmap-with-weights.md`
