# Phase 4: Cleanup & Optimization

**Depends on:** Phase 3 complete (every screen runs on the custom UI)
**Produces:** a toolkit-free codebase, updated documentation, and a final audited release.

## Goal

Remove every trace of Material Design In XAML Toolkit from the codebase and verify the finished UI meets the quality bar.

## Work Items

### 4.1 Dependency Removal

- [ ] Remove `<PackageReference Include="MaterialDesignThemes" .../>` and `<PackageReference Include="MaterialDesignColors" .../>` from `Race Element.csproj`.
- [ ] Remove the `MaterialDesignColors` binding redirect from `App.config`.
- [ ] Build the solution and confirm no compile-time references remain (local build + `dotnet test`, per the Phase 1.5 checklist).
- [ ] After the migration merges into `dev`/`release`, confirm the AppVeyor build + deploy pipeline stays green — it is the only CI that exists and the first machine check of the toolkit-free code.

### 4.2 Namespace & Resource Cleanup

- [ ] Remove every `xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes"` declaration from all XAML files (also `xmlns:materialDesignConverters` in `App.xaml`).
- [ ] Remove every `pack://application:,,,/MaterialDesignThemes.Wpf;component/Themes/...` merged-dictionary import from all XAML files.
- [ ] Remove the now-redundant `Race_Element/MaterialDesignThemes.Overrides.xaml` — **and its merge in both `MainWindow.xaml` and `GamePicker.xaml`** (its DataGrid, TabItem, and HoverGrid content must already live in `RaceElementStyles.xaml`). Note: despite its name the file is app-owned (merged via `pack://application:,,,/MaterialDesignThemes.Overrides.xaml`, not a toolkit pack URI) and it internally merges the toolkit's `MaterialDesignTheme.Defaults.xaml`, which disappears with it.
- [ ] Remove `using MaterialDesignThemes.Wpf;` from the 7 C# files that import it: `ContextMenuHelper.cs`, `LinkValueControl.cs`, `ColorValueControl.cs`, `RaceSessionBrowser.xaml.cs`, `AccServerListSettings.xaml.cs`, `LiveryBrowser.xaml.cs`, `SetupBrowser.xaml.cs`.
- [ ] **8th file without a `using`:** `MainWindow.xaml.cs` uses fully-qualified `MaterialDesignThemes.Wpf.PackIconKind` for the title-bar min/max icon swap — migrate it together with the icon system.
- [ ] Migrate `ContextMenuHelper.DefaultMenuItem(string, PackIconKind)` to the custom icon API and update its ~22 call sites (`LiveryBrowser` ×11, `SetupBrowser` ×8, `RaceSessionBrowser` ×2, `AccServerListSettings` ×1).
- [ ] Replace the `MaterialDesignThemes.Wpf.DataGridTextColumn` alias in `RaceSessionBrowser.xaml.cs` and the code-created `PackIcon`s in `RaceSessionBrowser.xaml.cs` / `LinkValueControl.cs`.
- [ ] Before removing the usings, replace any direct toolkit type usage in those files (e.g. `Snackbar`, `MessageQueue`) with the custom equivalents from Phase 2.
- [ ] `App.xaml` font/converter cleanup: the `RobotoMedium` resource points at the toolkit pack URI and is used by 4 Setup screens — either bundle `Roboto-Medium.ttf` (copy from the `MaterialDesignThemes` package's `build/Resources/Roboto/` before removing the package, then add to `Race Element.csproj` resources) or repoint the usages; delete the `InvertedBooleanToVisibilityConverter` (toolkit converter assembly; defined but currently unreferenced — confirm with a grep first).
- [ ] Delete the dead keyed `materialTheme` `ResourceDictionary` in `App.xaml` (unreferenced legacy).
- [ ] Migrate remaining C# `Resources["MaterialDesign..."]` lookups to the Race Element key names, then delete the compatibility dictionary (`RaceElementCompatKeys.xaml`) and retire the old aliases.
- [ ] Final grep: `MaterialDesign`, `MaterialDesignThemes.Wpf.Converters`, and the `Roboto-Medium` pack URI must all return zero hits across the repo (excluding this documentation).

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
