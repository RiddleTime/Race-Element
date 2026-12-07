# Migration Plan: Transition to Custom "Race Element" UI

## Objective

Migrate the Race Element UI from the Material Design In XAML Toolkit to a custom, bespoke style and look-and-feel that defines the Race Element brand — while maintaining core functionality, performance, and accessibility.

**Guiding principles**

- Functionality is preserved 1:1; only presentation changes.
- Incremental: the app builds, runs, and passes local verification (build + tests + smoke checks) at every step — CI only ever runs on `dev`/`release`, so the migration branch verifies locally (see Current State).
- Existing brand elements are carried forward, not thrown away: the accent red `#FF4500` (selected-tab gradient, play-button hover, session-browser borders, title-bar glow), the `#E45000` Conthrax title treatment in `Info.xaml`, and the Conthrax display font.
- C# code resolves resource keys **by name** (`Resources["MaterialDesign..."]`); a compatibility layer keeps these lookups working until the code is migrated.

## Current State (verified against the codebase)

- **Packages:** `MaterialDesignColors` 2.1.4 and `MaterialDesignThemes` 4.9.0 (`Race Element.csproj`), plus a `MaterialDesignColors` binding redirect in `App.config`.
- **App entry:** `App.xaml` — a `RobotoMedium` font resource served from the toolkit's pack URI (used by 4 Setup screens), the `Conthrax` font resource, a merged `MaterialDesignTheme.Defaults.xaml` inside a keyed `materialTheme` dictionary (currently unreferenced — dead code), a second `BundledTheme`, and a `MaterialDesignThemes.Wpf.Converters` converter (`InvertedBooleanToVisibilityConverter`, defined but currently unreferenced).
- **Main window shell:** `MainWindow.xaml` — `materialDesign:BundledTheme` (`BaseTheme="Dark"`, `PrimaryColor="Red"`, `SecondaryColor="DeepOrange"`), 9 MaterialDesign theme dictionaries, `MaterialDesignThemes.Overrides.xaml`, a `materialDesign:Snackbar` with `MessageQueue`, and a `MaterialDesignUniformTabControl` with 7 tabs: **HUD, Data (Telemetry), Setups, Liveries, Tools, Settings, Info**.
- **Theme declarations are fragmented (17 `BundledTheme` instances):** besides `App.xaml` and `MainWindow.xaml` (`SecondaryColor="DeepOrange"`), 15 screens declare their own local theme — `GamePicker.xaml` (DeepOrange), `TitleBar.xaml` (`SecondaryColor="Yellow"`), and 13 screens with `SecondaryColor="Cyan"` (`HudOptions`, `SetupsTab`, `SetupBrowser`, `SetupComparer`, `SetupImporter`, `SetupRenderer`, `LiveryBrowser`, `LiveryDisplayer`, `LiveryExporter`, `LiveryTagCreator`, `LiveryTagger`, `DDSgenerator`, `AccServerListSettings`). Many of these also merge their own copies of MaterialDesign theme dictionaries.
- **Overrides file:** `Race_Element/MaterialDesignThemes.Overrides.xaml` — `DataGridCell` / `DataGridColumnHeader` overrides, a branded `MaterialDesignTabItem` (red gradient on selection), and the `HoverGrid` style (64×88 hover card). Merged into **both** `MainWindow.xaml` and `GamePicker.xaml`.
- **C# resource lookups (critical):** styles are fetched by key from `MainWindow.Instance.Resources` or local `Resources` in 9 files: `MaterialDesignSubtitle2TextBlock` / `MaterialDesignMenuItem` (`ContextMenuHelper.cs`, `LinkValueControl.cs`, `SetupBrowser.xaml.cs`), `MaterialDesignButtonTextBlock` (`HudOptions.xaml.cs`), `MaterialDesignLabel` (`LiveryDisplayer.xaml.cs`), `MaterialDesignSubtitle1TextBlock` / `MaterialDesignDataGridTextColumnStyle` (`LiveryBrowser.xaml.cs`, `SetupBrowser.xaml.cs`, `AccServerListSettings.xaml.cs`), `MaterialDesignBody1TextBlock` / `MaterialDesignDataGridTextColumnStyle` (`Info.xaml.cs`), `MaterialDesignHeadline6TextBlock` (`SetupEditor.xaml.cs`).
- **Toolkit types used directly in C#:** `ContextMenuHelper.DefaultMenuItem(string, PackIconKind)` exposes a toolkit type in its public signature (~22 call sites across `LiveryBrowser`, `SetupBrowser`, `RaceSessionBrowser`, `AccServerListSettings`); `MainWindow.xaml.cs` swaps the title-bar minimize/maximize icon `Kind` at runtime via fully-qualified `MaterialDesignThemes.Wpf.PackIconKind` (an 8th file touching toolkit types); `RaceSessionBrowser.xaml.cs` creates `PackIcon` instances in code and aliases `MaterialDesignThemes.Wpf.DataGridTextColumn`; `LinkValueControl.cs` creates a `PackIcon` in code.
- **Snackbar API (critical):** `MainWindow.EnqueueSnackbarMessage` / `ClearSnackbar` call `snackbar.MessageQueue.Enqueue / Clear` — but `SetupBrowser.xaml.cs` (2× Clear+Enqueue) and `LiveryBrowser.xaml.cs` (1× Enqueue, save-livery notification) also touch `MainWindow.Instance.snackbar.MessageQueue` **directly**, bypassing the helpers. The custom snackbar must expose a compatible `MessageQueue` property or those call sites must be migrated.
- **Custom controls in use (audited counts):** `materialDesign:PackIcon` (42 XAML usages — 40 `Kind=` + 2 markup-extension in `HudOptions` — across tabs, title bar, HUD, browser rows, plus code-behind creation; 50 distinct **Material Design Icons**, rendered as SVG path geometry, not a font), `materialDesign:Card` (23 elements / 46 tag occurrences — every tab root and many dialogs), `materialDesign:TransitioningContent` + `materialDesign:TransitionEffect` (50 + 11 usages — title bar with `DropShadowEffect`, `SetupEditor`, `RaceSessionBrowser`, and 6 Liveries dialogs using `FadeIn` / `SlideInFromLeft` / `SlideInFromRight`), and `HintAssist` / `TextFieldAssist` attached properties (`Streaming`, `FuelCalculator`, `LiveryCreator`). `DataGrid` with overrides in telemetry/setup data views.
- **XAML surface:** 41 `.xaml` files across `Controls/HUD`, `Controls/Telemetry`, `Controls/Setup`, `Controls/Liveries`, `Controls/Settings`, `Controls/Tools`, `Controls/Info`, plus `MainWindow.xaml`, `TitleBar.xaml`, `GamePicker.xaml`, and `MaterialDesignThemes.Overrides.xaml` itself.
- **Themes today:** only a Dark theme is in use (light/dark support is a Phase 1 goal, not a current capability).
- **CI & test wiring (gap):** CI runs on AppVeyor and only builds the `dev` and `release` branches — it will never run on the `ux-refresh` migration branch, and the AppVeyor build script (`dotnet publish`) never runs tests anywhere. **All migration verification must therefore happen locally** (build + test + smoke/visual checks before each commit). `Race Element.Tests` (xUnit; only `DependencyVersionTests`) is **not part of `Race Element.sln`** and targets `net9.0` while the app targets `net11.0-windows`, so it is never built or tested even locally. Phase 1 fixes the local test foundation (1.5) before any migration code lands.

## Migration Phases

| Phase | File | Focus | Depends on |
|-------|------|-------|-----------|
| 1 | [Phase-1-Branding-And-Foundation](Migration/Phase-1-Branding-And-Foundation.md) | Local verification & test foundation, design tokens, resource dictionaries, compatibility key mapping, theme manager | — |
| 2 | [Phase-2-Custom-Components](Migration/Phase-2-Custom-Components.md) | Custom Icon, Snackbar, TabControl, DataGrid, Card, content transitions, text-field assists, HUD Options styles, a11y, tests | Phase 1 |
| 3 | [Phase-3-Component-Migration](Migration/Phase-3-Component-Migration.md) | Tab-by-tab swap of MaterialDesign resources to custom ones | Phase 1, 2 |
| 4 | [Phase-4-Cleanup-And-Optimization](Migration/Phase-4-Cleanup-And-Optimization.md) | Remove the toolkit, clean namespaces/docs, final audit & profiling | Phase 3 |

## Cross-Cutting Risks & Mitigations

| Risk | Mitigation |
|------|-----------|
| C# `Resources["MaterialDesign..."]` lookups break when the toolkit is removed | Compatibility dictionary re-aliases every still-used key (see Phase 1); C# lookups are migrated last (Phase 4). |
| Visual drift between tabs during migration | Visual regression snapshots after each tab migration (Phase 2/3); per-tab acceptance checks. |
| DataGrid performance regression in telemetry/setup views | Keep `VirtualizingStackPanel` + `IsItemContainerGenerator` behavior; benchmark scroll in the final audit (Phase 4). |
| HUD Options is the most complex control (nested overlays, toggle lists) | Migrated last in Phase 3; gets its own focused acceptance checklist. |
| Brand inconsistency mid-migration | Freeze the token set in Phase 1; all custom styles reference tokens only, never raw hex. |
| 17 screen-local `BundledTheme` instances and per-screen dictionary merges fragment theming | Every Phase 3 step removes its screen's local theme declarations and dictionary merges as part of the swap (all 24 merge sites are inventoried in Phase 1.4 — including 6 screens that merge dictionaries without a `BundledTheme`); tokens become the single source of truth. |
| `TransitioningContent` animations and the toolkit-served `RobotoMedium` font are easy to overlook | Dedicated Phase 2 transition component; Phase 1 typography decision (bundle `Roboto-Medium.ttf` or repoint the 4 Setup-screen usages). |
| Toolkit types leak into C# (`PackIconKind` signatures, `DataGridTextColumn` alias, runtime `Kind` swaps) | Phase 2 icon system exposes a C#-friendly surface; Phase 4 migrates `ContextMenuHelper.DefaultMenuItem` and the 8 code-behind files together. |
| Loss of work if a phase misbehaves | All work lands on the `ux-refresh` branch; each step is a separate commit so any step can be reverted. |
| `ux-refresh` has no CI (AppVeyor only builds `dev`/`release`) and the test project is orphaned (not in the solution, `net9.0` TFM vs the app's `net11.0-windows`) — "build stays green at every commit" cannot be machine-enforced during migration | Phase 1 fixes the local test foundation (solution wiring, TFM retarget, Phase 1.5) and defines a per-step local verification checklist (build + test + smoke) that must pass before each commit; AppVeyor keeps guarding `dev`/`release` after merges. |

## Overall Acceptance Criteria

- Build stays green at every commit (verified locally per the Phase 1.5 checklist — CI does not run on `ux-refresh`).
- Zero null resource lookups at runtime (audit `Resources[...]` results in code and XAML).
- Full keyboard navigation and screen-reader support in all custom components.
- Performance parity with the Material-based UI for DataGrid scrolling and telemetry graphs.
- Final visual audit confirms the brand system is applied consistently end to end.

## Status

- **Current Status:** Planning
- **Owner:** [AI Agent / Developer]
- **Branch:** ux-refresh
