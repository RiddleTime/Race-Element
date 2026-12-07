# Phase 3: Component-by-Component Migration

**Depends on:** Phase 1 (tokens + compatibility layer) and Phase 2 (custom controls built and tested)
**Produces:** the running app, tab by tab, fully on the custom Race Element UI — with the Material toolkit still present but no longer referenced by migrated screens.

## Goal

Swap MaterialDesign resources and controls for the custom equivalents, tab by tab, keeping the build green and the app functional after every single step.

## Work Order (simplest → most complex)

The order is chosen so the risky, data-heavy, and structurally complex screens come last.

### 3.1 Application Shell — `App.xaml`, `MainWindow.xaml`, `TitleBar.xaml`, `GamePicker.xaml`

- [ ] Replace the `materialDesign:BundledTheme` merges in **`App.xaml` and `MainWindow.xaml`** with the Race Element token dictionaries (`RaceElementColors`, `RaceElementStyles`).
- [ ] Replace `MaterialDesignUniformTabControl` + `MaterialDesignTabItem` with the custom navigation styles (Phase 2.3); migrate the 7 tab headers' `PackIcon`s and `MaterialDesignButtonTextBlock` labels.
- [ ] Replace `materialDesign:Snackbar` with `RaceElementSnackbar`; migrate the play-button `PackIcon Kind="Steam"` and the `gridPlayACC` hover style (raw `#20FF4500` gradient → tokens).
- [ ] `TitleBar.xaml`: remove its local `BundledTheme` (`SecondaryColor="Yellow"`) and dictionary merges; replace `TransitioningContent` + `DropShadowEffect` (Phase 2.6), the 7 `PackIcon`s (status, help, min/max/close), and the 5 flat-button styles (`MaterialDesignFlatSecondaryMidBgButton`, `...DarkBgButton`, `...LightButton`, `MaterialDesignFlatButton`); migrate the runtime `Kind` swaps in `MainWindow.xaml.cs` / `TitleBar.xaml.cs`.
- [ ] `GamePicker.xaml`: remove its local `BundledTheme` (DeepOrange), its local copies of the 9 MaterialDesign dictionaries, **and the `MaterialDesignThemes.Overrides.xaml` merge**.
- [ ] Keep the compatibility dictionary in place — `MaterialDesignPaper`, `MaterialDesignBody`, `MaterialDesignFont` window attributes resolve through it until Phase 4.
- [ ] Verify: all 7 tabs render, title bar buttons + min/max icon swap work, snackbar still enqueues/clears.

### 3.2 Info — `Controls/Info/Info.xaml`, `Controls/Info/License.xaml`

- [ ] Replace MaterialDesign resources (root `materialDesign:Card`, body text blocks, `PackIcon` contact icons) with Race Element equivalents; migrate the two nested `TransitioningContent` blocks (Phase 2.6); migrate `Info.xaml.cs` lookups (`MaterialDesignBody1TextBlock`, `MaterialDesignDataGridTextColumnStyle`) or let them resolve via the compatibility layer until Phase 4.
- [ ] Remove `Info.xaml`'s local `MaterialDesignTheme.Defaults.xaml` + `Card` dictionary merges (this screen declares no `BundledTheme` but merges both — easy to miss).
- [ ] Preserve the large Conthrax `#FEE45000` brand title (64px) with its `DropShadowEffect Color="#FEE45000"` glow, and the `MaterialDesignHeadline5TextBlock` / `MaterialDesignScrollViewer` styles.
- [ ] Verify: tab renders identically, text wrapping unchanged.

### 3.3 Tools — `Controls/Tools/ToolsTabs.xaml`, `Controls/Tools/FuelCalculator.xaml`

- [ ] Replace the nested tab strip styles (`MaterialDesignTabItem`, `MaterialDesignButtonTextBlock`), the root `materialDesign:Card`, and `PackIcon`s with custom controls.
- [ ] `FuelCalculator.xaml`: replace the `MaterialDesignLabel` styles (×8), the `MaterialDesignTheme.Label` + `MaterialDesignTheme.GroupBox` dictionary merges (this screen declares no `BundledTheme` but merges both), and the `HintAssist.Hint` / `TextFieldAssist.SuffixText` / `CharacterCounterVisibility` assists (Phase 2.7).
- [ ] Verify: Fuel Calculator layout and interaction unchanged.

### 3.4 Settings — `Controls/Settings/` (11 files: `SettingsTab`, `Hardware`, `Streaming`, `GameSettings/GameSettingsTab`, `AccSettings/AccSettingsTab`, `AccSettings/AccCameraSettings`, `AccSettings/AccHudSettings`, `AccSettings/AccLiverySettings`, `AccSettings/AccServerListSettings`, `AccSettings/ReplaySettings`, `AccManagerSettings/AccManagerSettingsTab`)

- [ ] Migrate buttons, sliders, list boxes, and data-heavy sub-tabs to custom styles; replace the root `materialDesign:Card` and tab-header `PackIcon`s in `SettingsTab` / `AccSettingsTab`.
- [ ] `Streaming.xaml`: replace the 3 `HintAssist.Hint` assists (Phase 2.7).
- [ ] Pay special attention to `AccServerListSettings` (server list — builds `MenuItem`s via `ContextMenuHelper.DefaultMenuItem` with `PackIconKind.Delete` and looks up `MaterialDesignSubtitle1TextBlock` in code) and the hardware/streaming screens, which drive external integrations. Note: `AccManagerSettingsTab` is the ACC game/install manager, a separate screen.
- [ ] `AccServerListSettings.xaml` also declares a local `BundledTheme` (`SecondaryColor="Cyan"`) + dictionary merge — remove both.
- [ ] Verify: every settings screen loads and saves without behavioral change.

### 3.5 Setups — `Controls/Setup/` (6 files: `SetupsTab`, `SetupBrowser`, `SetupComparer`, `SetupEditor`, `SetupImporter`, `SetupRenderer`)

- [ ] Migrate browser, comparer, editor, importer, and renderer screens; these are `DataGrid`-heavy, so the Phase 2.4 grid style is the critical dependency.
- [ ] Remove each screen's local `BundledTheme` (`SecondaryColor="Cyan"`) and MaterialDesign dictionary merges (`SetupsTab`, `SetupBrowser`, `SetupComparer`, `SetupImporter`, `SetupRenderer`); `SetupComparer` additionally merges `TreeView` + `Menu` dictionaries.
- [ ] `SetupEditor.xaml`: replace `TransitioningContent` + `FadeIn` (the edit overlay, `Panel.ZIndex="999"`, `MaterialDesignDarkBackground` → token) and the `MaterialDesignHeadline6TextBlock` lookup in `SetupEditor.xaml.cs`; remove its local `Defaults` + `Card` dictionary merges (no local `BundledTheme` here, but both merges exist).
- [ ] `SetupRenderer.xaml`: replace `MaterialDesignFlatDarkBgButton`, the local `BundledTheme`, and the `RobotoMedium` font on its `FlowDocument` (Phase 1 typography decision).
- [ ] `SetupImporter` / `SetupComparer` / `SetupBrowser`: replace the `RobotoMedium` usages; `SetupImporter` keeps its snackbar usage via the unchanged `MainWindow` helper API.
- [ ] `SetupBrowser.xaml`: replace `MaterialDesignTreeView`, card, headline/subtitle styles — and migrate the **direct `MainWindow.Instance.snackbar.MessageQueue` access** (2× Clear+Enqueue) to the `MainWindow` helpers or the compatible custom queue; also its C# style lookups.
- [ ] Verify: import/compare/edit flows complete (including the editor overlay transition); grid virtualization holds under large setup lists.

### 3.6 Liveries — `Controls/Liveries/` (10 files: `LiveriesTab`, `LiveryBrowser`, `LiveryCreator`, `LiveryDisplayer`, `LiveryExporter`, `LiveryTagCreator`, `LiveryTagger`, `LiveryDeleter`, `AfterImport`, `DDSgenerator`)

- [ ] Migrate the browser/creator tooling and image-heavy display views; replace the root `materialDesign:Card`s and `MaterialDesignButtonTextBlock` labels.
- [ ] Remove local `BundledTheme` (`SecondaryColor="Cyan"`) + dictionary merges in `LiveryBrowser`, `LiveryDisplayer`, `LiveryExporter`, `LiveryTagger`, `LiveryTagCreator`, `DDSgenerator`. `LiveryDeleter`, `AfterImport`, and `LiveriesTab` declare no local theme but merge `Defaults` + `Card` dictionaries — remove those merges too.
- [ ] Replace `TransitioningContent` overlays (Phase 2.6): `LiveryTagger` / `LiveryTagCreator` / `DDSgenerator` (`FadeIn` + `SlideInFromLeft`), `LiveryExporter` (`FadeIn` + `SlideInFromRight`), `LiveryDeleter` and `AfterImport` (`FadeIn`).
- [ ] `LiveryCreator.xaml`: replace the `TextFieldAssist.PrefixText="#"` / `CharacterCounterVisibility` assists (Phase 2.7).
- [ ] `LiveryBrowser.xaml`: replace the 3 `MaterialDesignTreeView`s and migrate its 11 `PackIconKind`-based context-menu call sites + `MaterialDesignSubtitle1TextBlock` / `MaterialDesignDataGridTextColumnStyle` lookups (via `ContextMenuHelper` redesign, Phase 2.1). Also migrate the **direct `MainWindow.Instance.snackbar.MessageQueue.Enqueue` access** in `LiveryBrowser.xaml.cs` (save-livery notification) to the `MainWindow` helpers or the compatible custom queue — it bypasses the helpers just like the `SetupBrowser` ones.
- [ ] `LiveryDisplayer.xaml.cs`: migrate the `MaterialDesignLabel` lookup.
- [ ] Verify: create/import/export/delete/tag flows complete (including dialog open transitions); image display remains responsive.

### 3.7 Telemetry — `Controls/Telemetry/` (3 files: `TelemetryTab`, `RaceSessions/RaceSessionBrowser.xaml`, `RaceSessions/TrackMap/TrackMap.xaml`)

- [ ] Migrate data-heavy overlays, session browser, and graph displays; `TelemetryTab`'s root is a `materialDesign:Card` (Phase 2.5).
- [ ] `RaceSessionBrowser.xaml`: replace `TransitioningContent` (plot panel), the root `materialDesign:Card`, `MaterialDesignButtonTextBlock` labels, and the `#99FF4500` border accents (→ tokens).
- [ ] `RaceSessionBrowser.xaml.cs`: replace the `MaterialDesignThemes.Wpf.DataGridTextColumn` alias, the two code-created `PackIcon`s (fuel rows), the `PackIconKind` context-menu call sites, and the `Brushes.OrangeRed` row styling (→ token).
- [ ] Performance gate: scroll and graph-render benchmarks must match or beat the current Material-based UI before this step is marked done.
- [ ] Verify: session selection, track map interaction, and graph redraw all work.

### 3.8 HUD — `Controls/HUD/HudTab.xaml`, `Controls/HUD/HudOptions.xaml` (special focus)

- [ ] Migrate the HUD tab (its root is a `materialDesign:Card`) and the **HUD Options configuration system**: profile bar, overlay/debug overlay tabs, toggle list boxes, and complex multi-column layouts (Phase 2.8).
- [ ] `HudOptions.xaml` declares a local `BundledTheme` (`SecondaryColor="Cyan"`) and merges the `TreeView` dictionary — remove both as part of this step.
- [ ] Replace the two markup-extension `PackIcon`s (`{materialDesign:PackIcon Kind=ArrowAll/Visibility, Size=48}`) via the icon system's extension/rewrite decision (Phase 2.1); replace `MaterialDesignToolToggleFlatListBox` / `MaterialDesignNavigationListBoxItem` and the `MaterialDesignTheme.TreeView` merge.
- [ ] Keep the C# resource lookups (`MaterialDesignButtonTextBlock` in `HudOptions.xaml.cs`, `MaterialDesignSubtitle2TextBlock` in `LinkValueControl.cs`) resolving — these are served by the compatibility layer until Phase 4; `LinkValueControl.cs` also creates a `PackIcon` in code.
- [ ] Verify: overlay toggles, profile bar interaction, and debug overlay switching all work; keyboard navigation through the nested layout is complete.

## Continuous Verification (local — there is no CI on `ux-refresh`)

- [ ] Each step above lands as an independent, green commit.
- [ ] Each step removes **all** MaterialDesign references from its migrated screens — not just resource keys, but also toolkit elements (`PackIcon`, `Card`, `TransitioningContent`, `Snackbar`), attached properties (`HintAssist`, `TextFieldAssist`), local `BundledTheme` declarations, and merged theme dictionaries.
- [ ] Before each step is committed, run the **local verification checklist** from Phase 1.5: full solution build + `dotnet test` + smoke-test the migrated screens + visual regression snapshots for them.
- [ ] Any failing check blocks the next step — no feature is migrated "and fixed later". AppVeyor (`dev`/`release` only) is the first machine check after the migration merges.

## Rollback

- [ ] Because each step is its own commit on `ux-refresh`, any regression can be reverted with `git revert` without touching already-migrated screens.
- [ ] The Material toolkit remains a dependency until Phase 4, so rollback never removes a dependency mid-migration.

## Acceptance Criteria

- All 7 tabs + shell run on the custom UI with no MaterialDesign references (keys, controls, attached properties, local themes, dictionary merges) from migrated screens.
- All flows (import, compare, edit, create, export, delete, tag, settings save, HUD overlay toggle) work identically to before.
- Telemetry performance gate passed.
- Visual regression suite green (run locally per step); keyboard/SR checks green.
