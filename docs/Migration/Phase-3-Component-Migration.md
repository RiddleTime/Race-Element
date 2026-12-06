# Phase 3: Component-by-Component Migration

**Depends on:** Phase 1 (tokens + compatibility layer) and Phase 2 (custom controls built and tested)
**Produces:** the running app, tab by tab, fully on the custom Race Element UI — with the Material toolkit still present but no longer referenced by migrated screens.

## Goal

Swap MaterialDesign resources and controls for the custom equivalents, tab by tab, keeping the build green and the app functional after every single step.

## Work Order (simplest → most complex)

The order is chosen so the risky, data-heavy, and structurally complex screens come last.

### 3.1 Application Shell — `MainWindow.xaml`, `TitleBar.xaml`, `GamePicker.xaml`

- [ ] Replace the `materialDesign:BundledTheme` merge with the Race Element token dictionaries (`RaceElementColors`, `RaceElementStyles`).
- [ ] Replace `MaterialDesignUniformTabControl` + `MaterialDesignTabItem` with the custom navigation styles (Phase 2.3).
- [ ] Replace `materialDesign:Snackbar` with `RaceElementSnackbar`; replace all `materialDesign:PackIcon` tab-header icons with `RaceElementIcon`.
- [ ] Keep the compatibility dictionary in place — `MaterialDesignPaper`, `MaterialDesignBody`, `MaterialDesignFont` window attributes resolve through it until Phase 4.
- [ ] Verify: all 7 tabs render, title bar buttons work, snackbar still enqueues/clears.

### 3.2 Info — `Controls/Info/Info.xaml`, `Controls/Info/License.xaml`

- [ ] Replace MaterialDesign resources (body text blocks, cards, `PackIcon` social/contact icons) with Race Element equivalents.
- [ ] Preserve the large Conthrax `#E45000` brand text treatment.
- [ ] Verify: tab renders identically, text wrapping unchanged.

### 3.3 Tools — `Controls/Tools/ToolsTabs.xaml`, `Controls/Tools/FuelCalculator.xaml`

- [ ] Replace the nested tab strip styles and `PackIcon`s with custom controls.
- [ ] Verify: Fuel Calculator layout and interaction unchanged.

### 3.4 Settings — `Controls/Settings/` (11 files: `SettingsTab`, `Hardware`, `Streaming`, `GameSettingsTab`, `AccSettingsTab`, `AccCameraSettings`, `AccHudSettings`, `AccLiverySettings`, `AccServerListSettings`, `ReplaySettings`, `AccManagerSettingsTab`)

- [ ] Migrate buttons, sliders, list boxes, and data-heavy sub-tabs to custom styles.
- [ ] Pay special attention to `AccManagerSettings` (server list) and the hardware/streaming screens, which drive external integrations.
- [ ] Verify: every settings screen loads and saves without behavioral change.

### 3.5 Setups — `Controls/Setup/` (6 files: `SetupsTab`, `SetupBrowser`, `SetupComparer`, `SetupEditor`, `SetupImporter`, `SetupRenderer`)

- [ ] Migrate browser, comparer, editor, importer, and renderer screens; these are `DataGrid`-heavy, so the Phase 2.4 grid style is the critical dependency.
- [ ] Preserve the snackbar usage in `SetupImporter.xaml.cs` (unchanged API, new control).
- [ ] Verify: import/compare/edit flows complete; grid virtualization holds under large setup lists.

### 3.6 Liveries — `Controls/Liveries/` (10 files: `LiveriesTab`, `LiveryBrowser`, `LiveryCreator`, `LiveryDisplayer`, `LiveryExporter`, `LiveryTagCreator`, `LiveryTagger`, `LiveryDeleter`, `AfterImport`, `DDSgenerator`)

- [ ] Migrate the browser/creator tooling and image-heavy display views.
- [ ] Verify: create/import/export/delete/tag flows complete; image display remains responsive.

### 3.7 Telemetry — `Controls/Telemetry/` (3 files: `TelemetryTab`, `RaceSessions/RaceSessionBrowser.xaml`, `RaceSessions/TrackMap/TrackMap.xaml`)

- [ ] Migrate data-heavy overlays, session browser, and graph displays.
- [ ] Performance gate: scroll and graph-render benchmarks must match or beat the current Material-based UI before this step is marked done.
- [ ] Verify: session selection, track map interaction, and graph redraw all work.

### 3.8 HUD — `Controls/HUD/HudTab.xaml`, `Controls/HUD/HudOptions.xaml` (special focus)

- [ ] Migrate the HUD tab and the **HUD Options configuration system**: profile bar, overlay/debug overlay tabs, toggle list boxes, and complex multi-column layouts (Phase 2.5).
- [ ] Keep the C# resource lookups (`MaterialDesignButtonTextBlock`, `MaterialDesignSubtitle2TextBlock`) resolving — these are served by the compatibility layer until Phase 4.
- [ ] Verify: overlay toggles, profile bar interaction, and debug overlay switching all work; keyboard navigation through the nested layout is complete.

## Continuous Integration

- [ ] Each step above lands as an independent, green commit.
- [ ] CI runs the full build + test suite + visual regression snapshots after every step.
- [ ] Any failing check blocks the next step — no feature is migrated "and fixed later".

## Rollback

- [ ] Because each step is its own commit on `ux-refresh`, any regression can be reverted with `git revert` without touching already-migrated screens.
- [ ] The Material toolkit remains a dependency until Phase 4, so rollback never removes a dependency mid-migration.

## Acceptance Criteria

- All 7 tabs + shell run on the custom UI with no MaterialDesign resources referenced from migrated screens.
- All flows (import, compare, edit, create, export, delete, tag, settings save, HUD overlay toggle) work identically to before.
- Telemetry performance gate passed.
- Visual regression suite green; keyboard/SR checks green.
