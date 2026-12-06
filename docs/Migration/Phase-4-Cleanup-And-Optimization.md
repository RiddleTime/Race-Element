# Phase 4: Cleanup & Optimization

**Depends on:** Phase 3 complete (every screen runs on the custom UI)
**Produces:** a toolkit-free codebase, updated documentation, and a final audited release.

## Goal

Remove every trace of Material Design In XAML Toolkit from the codebase and verify the finished UI meets the quality bar.

## Work Items

### 4.1 Dependency Removal

- [ ] Remove `<PackageReference Include="MaterialDesignThemes" .../>` and `<PackageReference Include="MaterialDesignColors" .../>` from `Race Element.csproj`.
- [ ] Remove the `MaterialDesignColors` binding redirect from `App.config`.
- [ ] Build the solution and confirm no compile-time references remain.

### 4.2 Namespace & Resource Cleanup

- [ ] Remove every `xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes"` declaration from all XAML files.
- [ ] Remove every `pack://application:,,,/MaterialDesignThemes.Wpf;component/Themes/...` merged-dictionary import from all XAML files.
- [ ] Remove the now-redundant `Race_Element/MaterialDesignThemes.Overrides.xaml` (its DataGrid, TabItem, and HoverGrid content must already live in `RaceElementStyles.xaml`).
- [ ] Remove `using MaterialDesignThemes.Wpf;` from the 7 C# files that import it: `ContextMenuHelper.cs`, `LinkValueControl.cs`, `ColorValueControl.cs`, `RaceSessionBrowser.xaml.cs`, `AccServerListSettings.xaml.cs`, `LiveryBrowser.xaml.cs`, `SetupBrowser.xaml.cs`.
- [ ] Before removing the usings, replace any direct toolkit type usage in those files (e.g. `Snackbar`, `MessageQueue`) with the custom equivalents from Phase 2.
- [ ] Migrate remaining C# `Resources["MaterialDesign..."]` lookups to the Race Element key names, then delete the compatibility dictionary (`RaceElementCompatKeys.xaml`) and retire the old aliases.
- [ ] Final grep: `MaterialDesign` must return zero hits across the repo (excluding this documentation).

### 4.3 Documentation Updates

- [ ] Update `README.md` — remove the Material Design In XAML Toolkit dependency entry and describe the custom Race Element UI system.
- [ ] Update any contributor/development docs that reference the old resources.
- [ ] Keep this plan series (`docs/MigrationPlan.md` + `docs/Migration/`) as the historical record.

### 4.4 Final Visual Audit & Performance Profile

- [ ] Full UI audit: every tab and dialog in Light and Dark, all control states (hover, selected, disabled, error), and the snackbar behavior.
- [ ] Performance profile: DataGrid scroll (telemetry + setups), telemetry graph redraw, HUD overlay switching, and window startup time — compared against the pre-migration baseline.
- [ ] Accessibility audit: keyboard walkthrough + screen-reader pass of the whole app.
- [ ] Sign-off: record audit results and close out the plan.

## Acceptance Criteria

- Solution builds with zero MaterialDesign references (grep-verified).
- All functionality works identically to the pre-migration app.
- Light and Dark themes both work via the theme manager.
- Visual, performance, and accessibility audits pass.
- Documentation reflects the finished system.
