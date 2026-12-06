# Phase 1: Branding & Foundation

**Depends on:** — (start of migration)
**Produces:** the design tokens, resource dictionaries, and compatibility layer that Phases 2–4 build on.

## Goal

Establish the Race Element design system as a set of XAML resources — colors, typography, spacing, and base styles — plus a compatibility layer so the existing app keeps running while migration proceeds.

## Work Items

### 1.1 Define the Design System

- [ ] **Color palette (tokens):**
  - Primary: `RaceRed` — the existing brand red, `#E45000` (already used in tab gradients and `Info.xaml`).
  - Secondary: `RaceDeepOrange` (replaces `SecondaryColor="DeepOrange"`).
  - Surfaces: `RaceSurface`, `RaceSurfaceAlt`, `RaceBackground`, `RaceBackgroundAlt`.
  - Text: `RaceTextPrimary`, `RaceTextSecondary`, `RaceTextOnAccent`.
  - Accent/interactive: `RaceAccent` for buttons, links, and focus states.
  - Every token defined for **both Light and Dark** variants (the app currently ships Dark only).
- [ ] **Typography:** Conthrax as the display/brand font (existing `Conthrax` resource), plus a body font and a clear scale (e.g. 12/13/14/16/18/24/64 used today).
- [ ] **Sizing & spacing rules:** standard spacing scale (4/8/16/24/32 px) and control sizing rules (tab strip 64×88 today via `HoverGrid`), corner radii, and elevation.
- [ ] **Icon set & assets:** decide the icon source (glyph font vs. vector/SVG images), and define an asset management folder and naming convention under `Race_Element/Assets/`.
- [ ] **Document the tokens:** a short `docs/Migration/DesignTokens.md` so contributors don't hardcode values.

### 1.2 Resource Dictionaries

Create a `Race_Element/Themes/` folder and populate it:

- [ ] `RaceElementColors.xaml` — all color and theme tokens as `DynamicResource` keys.
- [ ] `RaceElementStyles.xaml` — base styles for `Button`, `TextBlock`, `DataGrid`, `DataGridCell`, `DataGridColumnHeader`, `TabControl`, `TabItem`, `ListBox`, `ComboBox`, `Slider`, `CheckBox`, `Card`, `Label`.
- [ ] `RaceElementThemeManager.xaml` — dynamic Light/Dark switching: a small set of theme variables (e.g. `RaceThemeLight`/`RaceThemeDark`) swapped by a resource manager, so the rest of the UI only references tokens.
- [ ] **Compatibility dictionary `RaceElementCompatKeys.xaml`** — the translation layer (see 1.3).

### 1.3 Resource Mapping (translation layer)

Create a dictionary that re-aliases **every MaterialDesign key the app still references**, so `StaticResource` / `DynamicResource` / C# `Resources["..."]` lookups keep resolving:

- [ ] Inventory all `MaterialDesign...` keys in use (search XAML and C# before implementing). Known ones so far:
  - `MaterialDesignPaper`, `MaterialDesignBody`, `MaterialDesignFont` (window-level attributes)
  - `MaterialDesignTabItem`, `MaterialDesignUniformTabControl` (shell)
  - `MaterialDesignButtonTextBlock`, `MaterialDesignSubtitle2TextBlock`, `MaterialDesignBody1TextBlock`, `MaterialDesignMenuItem` (XAML + C# lookups)
  - `MaterialDesignToolToggleFlatListBox`, `MaterialDesignNavigationListBoxItem` (HUD Options)
  - `MaterialDesignDataGridCell`, `MaterialDesignDataGridColumnHeader` (overrides)
- [ ] Each alias maps to the matching Race Element token/style (e.g. `MaterialDesignPaper` → `RaceBackground`).
- [ ] C# lookups (`MainWindow.Instance.Resources[...]`) resolve against the same merged resources, so they keep working without code changes.
- [ ] Write a one-off audit script/CI check that fails the build if any `MaterialDesign` key is referenced without a compatibility alias.

### 1.4 Integration Point Wiring

- [ ] Merge the new dictionaries into `App.xaml` (and `MainWindow.xaml` where the BundledTheme currently lives), ordered so compatibility keys override the Material defaults.
- [ ] Keep `BundledTheme` temporarily in place; it is removed only in Phase 4.
- [ ] Smoke test: launch the app, click through all 7 tabs, verify no `KeyNotFoundException` and no visual regression vs. the current build.

## Acceptance Criteria

- All design tokens documented and available for Light and Dark.
- The three core dictionaries (`Colors`, `Styles`, `ThemeManager`) plus the compatibility dictionary merged and building.
- Every MaterialDesign key referenced anywhere in the repo has a compatibility alias (verified by the audit check).
- The app runs with zero visual regression and zero resource lookup failures.
- Conthrax, the red brand color, and the selected-tab gradient are reproduced exactly in the new token set.
