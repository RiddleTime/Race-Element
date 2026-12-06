# Migration Plan: Transition to Custom "Race Element" UI

## Objective
To migrate the Race Element UI from the Material Design In XAML Toolkit to a custom, bespoke style and look and feel that defines the Race Element brand.

## Current State
- **Framework:** MaterialDesignInXamlToolkit.
- **Integration:** Handled via `App.xaml` (BundledTheme) and `MaterialDesignThemes.Overrides.xaml`.
- **Key Components:** `TabControl` (Uniform), `Snackbar`, `PackIcon`, and various `DataGrid` overrides.

## Migration Phases

### Phase 1: Branding & Foundation
- [ ] **Define Design System:** Establish color palettes, typography (Conthrax), and spacing rules.
- [ ] **Create Resource Dictionaries:**
    - `RaceElementColors.xaml`: Core colors (Primary: Red, Secondary: DeepOrange, Surface, Background, etc.).
    - `RaceElementStyles.xaml`: Base styles for `Button`, `TextBlock`, `DataGrid`, `TabControl`, and `TabItem`.
- [ ] **Resource Mapping:** Create a translation layer for existing MaterialDesign resource keys to minimize breaking changes during the transition.

### Phase 2: Custom Component Development
- [ ] **Icon System:** Develop a `RaceElementIcon` control to replace `PackIcon`.
- [ ] **Notification System:** Implement a custom `RaceElementSnackbar`.
- [ ] **Navigation System:** Create a custom-styled `TabControl` and `TabItem` that supports the "Uniform" layout with custom branding.
- [ ] **Data Display:** Create a high-performance `DataGrid` style incorporating current overrides.

### Phase 3: Component-by-Component Migration
- [ ] **MainWindow:** Replace MaterialDesign resources and the main `TabControl`.
- [ ] **HUD Tab:** Migrate HUD-specific controls and overlays.
- [ ] **Telemetry Tab:** Migrate data-heavy overlays and graphs.
- [ ] **Setups & Liveries:** Migrate the complex browser and creator tools.
- [ ] **Settings & Info:** Migrate the remaining configuration screens.

### Phase 4: Cleanup & Optimization
- [ ] **Remove Dependencies:** Uninstall `MaterialDesignInXamlToolkit` and remove project references.
- [ ] **Clean XAML:** Remove all `xmlns:materialDesign` declarations and resource imports.
- [ ] **Visual Regression:** Complete a full UI audit to ensure consistency and functionality.

## Status
- **Current Status:** Planning.
- **Owner:** [AI Agent / Developer]