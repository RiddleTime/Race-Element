# Migration Plan: Transition to Custom "Race Element" UI

## Objective
To migrate the Race Element UI from the Material Design In XAML Toolkit to a custom, bespoke style and look and feel that defines the Race Element brand while maintaining core functionality and performance.

## Current State
- **Framework:** MaterialDesignInXamlToolkit.
- **Integration:** Handled via `App.xaml` (BundledTheme) and `MaterialDesignThemes.Overrides.xaml`.
- **Key Components:** `TabControl` (Uniform), `Snackbar`, `PackIcon`, and various `DataGrid` overrides.

## Migration Phases

### Phase 1: Branding & Foundation
- [ ] **Define Design System:** 
    - Establish comprehensive color palettes (Primary: Red, Secondary: DeepOrange, Surface, Background, Accent).
    - Standardize typography (Conthrax), sizing, and spacing rules.
    - Define icon set and asset management structure.
- [ ] **Create Resource Dictionaries:**
    - `RaceElementColors.xaml`: Core colors and dynamic theme variables.
    - `RaceElementStyles.xaml`: Base styles for `Button`, `TextBlock`, `DataGrid`, `TabControl`, `TabItem`, etc.
    - `RaceElementThemeManager.xaml`: Handle dynamic theme switching (Light/Dark) logic.
- [ ] **Resource Mapping:** Create a translation layer for existing MaterialDesign resource keys to minimize breaking changes during the transition.

### Phase 2: Custom Component Development
- [ ] **Icon System:** Develop a `RaceElementIcon` control to replace `PackIcon`.
- [ ] **Notification System:** Implement a custom `RaceElementSnackbar`.
- [ ] **Navigation System:** Create a custom-styled `TabControl` and `TabItem` that supports the "Uniform" layout with custom branding.
- [ ] **Data Display:** Create a high-performance `DataGrid` style incorporating current overrides and ensuring `VirtualizingStackPanel` support.
- [ ] **Complex HUD Controls:** 
    - Develop custom styles for the "HUD Options" configuration panel, including the profile bar and overlay/debug overlay tab systems.
    - Implement custom interaction styles for toggle list boxes and complex multi-column layouts.
- [ ] **Accessibility (A11y):** Ensure all custom components support standard WPF accessibility features (Keyboard navigation, Screen reader support).
- [ ] **Testing Suite:** Establish a visual regression testing suite and unit tests for new UI components.

### Phase 3: Component-by-Component Migration
- [ ] **MainWindow:** Replace MaterialDesign resources and the main `TabControl` in the core application shell.
- [ ] **HUD Tab:** Migrate HUD-specific controls and overlays. **Special focus on the "HUD Options" configuration system and its complex nested elements.**
- [ ] **Telemetry Tab:** Migrate data-heavy overlays and complex graph displays.
- [ ] **Setups & Liveries:** Migrate the complex browser and creator tools.
- [ ] **Settings & Info:** Migrate the remaining configuration screens.
- [ ] **Continuous Integration:** Ensure the build remains green throughout the migration by migrating features incrementally.

### Phase 4: Cleanup & Optimization
- [ ] **Dependency Removal:** Uninstall `MaterialDesignInXamlToolkit` and remove project references.
- [ ] **Namespace Cleanup:** Remove all `xmlns:materialDesign` declarations and resource imports from all XAML files.
- [ ] **Documentation Updates:** Update the project's `README.md` and other documentation to reflect the new UI system.
- [ ] **Final Visual Audit:** Complete a full UI audit and performance profile to ensure the new system meets requirements.

## Status
- **Current Status:** Planning
- **Owner:** [AI Agent / Developer]
- **Branch:** ux-refresh