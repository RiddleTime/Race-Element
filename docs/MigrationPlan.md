# Migration Plan: Transition to Custom "Race Element" UI

## Objective

Migrate the Race Element UI from the Material Design In XAML Toolkit to a custom, bespoke style and look-and-feel that defines the Race Element brand — while maintaining core functionality, performance, and accessibility.

**Guiding principles**

- Functionality is preserved 1:1; only presentation changes.
- Incremental: the app builds, runs, and passes CI at every step of the migration.
- Existing brand elements are carried forward, not thrown away: the red accent (`#E45000`), the selected-tab gradient, and the Conthrax display font.
- C# code resolves resource keys **by name** (`Resources["MaterialDesign..."]`); a compatibility layer keeps these lookups working until the code is migrated.

## Current State (verified against the codebase)

- **Packages:** `MaterialDesignColors` 2.1.4 and `MaterialDesignThemes` 4.9.0 (`Race Element.csproj`), plus a `MaterialDesignColors` binding redirect in `App.config`.
- **App entry:** `App.xaml` — Roboto font pack, `Conthrax` font resource, and merged `MaterialDesignTheme.Defaults.xaml`.
- **Main window shell:** `MainWindow.xaml` — `materialDesign:BundledTheme` (`BaseTheme="Dark"`, `PrimaryColor="Red"`, `SecondaryColor="DeepOrange"`), 9 MaterialDesign theme dictionaries, `MaterialDesignThemes.Overrides.xaml`, a `materialDesign:Snackbar` with `MessageQueue`, and a `MaterialDesignUniformTabControl` with 7 tabs: **HUD, Data (Telemetry), Setups, Liveries, Tools, Settings, Info**.
- **Overrides file:** `Race_Element/MaterialDesignThemes.Overrides.xaml` — `DataGridCell` / `DataGridColumnHeader` overrides, a branded `MaterialDesignTabItem` (red gradient on selection), and the `HoverGrid` style (64×88 hover card).
- **C# resource lookups (critical):** styles are fetched by key from `MainWindow.Instance.Resources`, e.g. `MaterialDesignSubtitle2TextBlock` and `MaterialDesignMenuItem` (`ContextMenuHelper.cs`, `LinkValueControl.cs`) and `MaterialDesignButtonTextBlock` (`HudOptions.xaml.cs`).
- **Snackbar API (critical):** `MainWindow.EnqueueSnackbarMessage` / `ClearSnackbar` call `snackbar.MessageQueue.Enqueue / Clear`.
- **Custom controls in use:** `PackIcon` (≈30+ usages across tabs, title bar, and HUD), `DataGrid` with overrides in telemetry/setup data views.
- **XAML surface:** ~42 `.xaml` files across `Controls/HUD`, `Controls/Telemetry`, `Controls/Setup`, `Controls/Liveries`, `Controls/Settings`, `Controls/Tools`, `Controls/Info`, plus `MainWindow.xaml`, `TitleBar.xaml`, and `GamePicker.xaml`.
- **Themes today:** only a Dark theme is in use (light/dark support is a Phase 1 goal, not a current capability).

## Migration Phases

| Phase | File | Focus | Depends on |
|-------|------|-------|-----------|
| 1 | [Phase-1-Branding-And-Foundation](Migration/Phase-1-Branding-And-Foundation.md) | Design tokens, resource dictionaries, compatibility key mapping, theme manager | — |
| 2 | [Phase-2-Custom-Components](Migration/Phase-2-Custom-Components.md) | Custom Icon, Snackbar, TabControl, DataGrid, HUD Options styles, a11y, tests | Phase 1 |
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
| Loss of work if a phase misbehaves | All work lands on the `ux-refresh` branch; each step is a separate commit so any step can be reverted. |

## Overall Acceptance Criteria

- Build stays green at every commit.
- Zero null resource lookups at runtime (audit `Resources[...]` results in code and XAML).
- Full keyboard navigation and screen-reader support in all custom components.
- Performance parity with the Material-based UI for DataGrid scrolling and telemetry graphs.
- Final visual audit confirms the brand system is applied consistently end to end.

## Status

- **Current Status:** Planning
- **Owner:** [AI Agent / Developer]
- **Branch:** ux-refresh
