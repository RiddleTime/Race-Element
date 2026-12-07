# Phase 1: Branding & Foundation

**Depends on:** — (start of migration)
**Produces:** the design tokens, resource dictionaries, and compatibility layer that Phases 2–4 build on.

## Goal

Establish the Race Element design system as a set of XAML resources — colors, typography, spacing, and base styles — plus a compatibility layer so the existing app keeps running while migration proceeds.

## Work Items

### 1.1 Define the Design System

- [ ] **Color palette (tokens):**
  - Primary: `RaceRed` — the accent red actually used by the UI, `#FF4500` (tab-selection gradient `#A2FF4500` base and `#FFFF4500`→`#90000000` gradient in `MaterialDesignThemes.Overrides.xaml`, play-button hover `#20FF4500` in `MainWindow.xaml`, session-browser borders `#99FF4500`, title-bar `DropShadowEffect Color="OrangeRed"`).
  - Brand title red: `#E45000` — used **only** for the large 64px Conthrax title and its glow in `Info.xaml`; keep as a dedicated token (e.g. `RaceBrandTitle`) so both reds are preserved intentionally.
  - Secondary: `RaceDeepOrange` (replaces `SecondaryColor="DeepOrange"`). Note the screen-local `BundledTheme` instances also use `SecondaryColor="Yellow"` (`TitleBar.xaml`) and `"Cyan"` (13 screens: Setup, Liveries, HudOptions, AccServerListSettings) — decide whether those accents survive as tokens or are dropped in favour of the single brand palette.
  - Surfaces: `RaceSurface`, `RaceSurfaceAlt`, `RaceBackground`, `RaceBackgroundAlt`.
  - Text: `RaceTextPrimary`, `RaceTextSecondary`, `RaceTextOnAccent`.
  - Accent/interactive: `RaceAccent` for buttons, links, and focus states.
  - Every token defined for **both Light and Dark** variants (the app currently ships Dark only).
- [ ] **Typography:** Conthrax as the display/brand font (existing `Conthrax` resource), plus a body font and a clear scale (12/13/14/16/18/20/22/24/64 used today). Two toolkit-served fonts must be resolved: the `RobotoMedium` resource (toolkit pack URI, used by `SetupRenderer`, `SetupImporter`, `SetupComparer`, `SetupBrowser`) — either bundle `Roboto-Medium.ttf` under `Race_Element/Fonts/` (a copy ships inside the `MaterialDesignThemes` NuGet package under `build/Resources/Roboto/`) or repoint these usages to the new body font; and `MaterialDesignFont` (the window default font), which the compatibility layer must map to a real font.
- [ ] **Sizing & spacing rules:** standard spacing scale (4/8/16/24/32 px) and control sizing rules (tab strip 64×88 today via `HoverGrid`), corner radii, and elevation.
- [ ] **Icon set & assets:** **Audited decision input:** every `PackIcon.Kind` in the app is a **Material Design Icon (MDI)** — and in toolkit 4.9.0 `PackIcon` does **not** use a font; it renders **SVG path geometry** (`PackIconDataFactory` maps ~7,000 `PackIconKind` values to SVG `Data` strings, bound to `Path.Data`). MDI is **Apache 2.0** (Pictogrammers Free License, commercial use allowed), so the recommended path is: **keep MDI**, extract the **50 icon geometries the app actually uses** (list in Phase 2.1) into app-owned resources, and define the asset folder/naming convention under `Race_Element/Assets/Icons/`.
- [ ] **Document the tokens:** a short `docs/Migration/DesignTokens.md` so contributors don't hardcode values.

### 1.2 Resource Dictionaries

Create a `Race_Element/Themes/` folder and populate it:

- [ ] `RaceElementColors.xaml` — all color and theme tokens as `DynamicResource` keys.
- [ ] `RaceElementStyles.xaml` — base styles for every control actually styled today: `Button` (incl. the flat variants used by the title bar), `TextBlock` (headline/subtitle/body/button-text scales), `DataGrid`, `DataGridCell`, `DataGridColumnHeader`, `DataGridTextColumn`, `TabControl`, `TabItem`, `ListBox`/`ListBoxItem` (incl. the tool-toggle flat pattern), `TreeView`/`TreeViewItem` (5 usages), `ComboBox` (11), `Slider` (8), `GroupBox` (6), `ScrollViewer` (5), `TextBox`/`PasswordBox` (12 + 1, incl. hint/suffix/prefix support — see Phase 2.7), `Label`, `Card`, and `FlowDocument` page styling for `SetupRenderer`.
- [ ] `RaceElementThemeManager.xaml` — dynamic Light/Dark switching: a small set of theme variables (e.g. `RaceThemeLight`/`RaceThemeDark`) swapped by a resource manager, so the rest of the UI only references tokens.
- [ ] **Compatibility dictionary `RaceElementCompatKeys.xaml`** — the translation layer (see 1.3).

### 1.3 Resource Mapping (translation layer)

Create a dictionary that re-aliases **every MaterialDesign key the app still references**, so `StaticResource` / `DynamicResource` / C# `Resources["..."]` lookups keep resolving:

- [ ] Inventory all `MaterialDesign...` keys in use (search XAML and C# before implementing). **Audited inventory (Dec 2026)** — the compatibility dictionary must cover all of these:
  - Window-level attributes (`MainWindow.xaml`): `MaterialDesignPaper`, `MaterialDesignBody`, `MaterialDesignFont`
  - Shell: `MaterialDesignUniformTabControl`, `MaterialDesignTabItem`, `MaterialDesignButtonTextBlock`
  - DataGrid (`MaterialDesignThemes.Overrides.xaml` `BasedOn` + Info/SetupBrowser XAML + C# lookups): `MaterialDesignDataGridCell`, `MaterialDesignDataGridColumnHeader`, `MaterialDesignDataGridTextColumnStyle`
  - Typography styles: `MaterialDesignBody1TextBlock`, `MaterialDesignSubtitle1TextBlock`, `MaterialDesignSubtitle2TextBlock`, `MaterialDesignHeadline4TextBlock` (AfterImport), `MaterialDesignHeadline5TextBlock` (SetupImporter, Info), `MaterialDesignHeadline6TextBlock` (SetupImporter XAML + SetupEditor.xaml.cs)
  - Buttons (TitleBar, SetupRenderer): `MaterialDesignFlatButton`, `MaterialDesignFlatDarkBgButton`, `MaterialDesignFlatSecondaryLightButton`, `MaterialDesignFlatSecondaryMidBgButton`, `MaterialDesignFlatSecondaryDarkBgButton`
  - HUD Options: `MaterialDesignToolToggleFlatListBox`, `MaterialDesignNavigationListBoxItem`
  - Misc: `MaterialDesignLabel` (FuelCalculator XAML + LiveryDisplayer.xaml.cs), `MaterialDesignTreeView` (LiveryBrowser ×3, SetupBrowser), `MaterialDesignScrollViewer` (Info ×2), `MaterialDesignDarkBackground` (SetupEditor), `MaterialDesignMenuItem` (ContextMenuHelper.cs)
- [ ] Each alias maps to the matching Race Element token/style (e.g. `MaterialDesignPaper` → `RaceBackground`, `MaterialDesignFont` → the new body font, `MaterialDesignHeadline*` → the new type scale).
- [ ] C# lookups (`MainWindow.Instance.Resources[...]` / local `Resources[...]`) resolve against the same merged resources, so they keep working without code changes. Files performing lookups: `ContextMenuHelper.cs`, `LinkValueControl.cs`, `HudOptions.xaml.cs`, `LiveryDisplayer.xaml.cs`, `LiveryBrowser.xaml.cs`, `SetupBrowser.xaml.cs`, `Info.xaml.cs`, `SetupEditor.xaml.cs`, `AccServerListSettings.xaml.cs`.
- [ ] Write a one-off audit script/CI check that fails the build if any `MaterialDesign` key is referenced without a compatibility alias.

### 1.4 Integration Point Wiring

- [ ] Merge the new dictionaries into `App.xaml` and `MainWindow.xaml`, ordered so compatibility keys override the Material defaults.
- [ ] Account for **all** theme declaration sites: `App.xaml` (keyed `materialTheme` dictionary + `BundledTheme`), `MainWindow.xaml`, and the 15 screen-local `BundledTheme` instances (`GamePicker` DeepOrange, `TitleBar` Yellow, 13 screens Cyan). The new dictionaries must be merged where each local theme currently lives so those screens keep theming correctly during migration.
- [ ] Keep `BundledTheme` temporarily in place; it is removed per-screen during Phase 3 and the app-level ones in Phase 4.
- [ ] Smoke test: launch the app, click through all 7 tabs **and the Setup/Liveries dialog windows** (the ones with local themes), verify no `KeyNotFoundException` and no visual regression vs. the current build.

## Acceptance Criteria

- All design tokens documented and available for Light and Dark.
- The three core dictionaries (`Colors`, `Styles`, `ThemeManager`) plus the compatibility dictionary merged and building.
- Every MaterialDesign key referenced anywhere in the repo has a compatibility alias (verified by the audit check).
- The app runs with zero visual regression and zero resource lookup failures.
- Conthrax, both brand reds (`#FF4500` accent, `#E45000` Info title), and the selected-tab gradient are reproduced exactly in the new token set.
