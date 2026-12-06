# Phase 2: Custom Component Development

**Depends on:** Phase 1 (design tokens + resource dictionaries exist)
**Produces:** the bespoke controls that Phase 3 swaps in, one component at a time.

## Goal

Build the custom controls and styles that define the Race Element look and feel. Everything in this phase is built *alongside* the existing Material components; nothing is swapped yet — Phase 3 does the swap.

## Work Items

### 2.1 Icon System

- [ ] Develop a `RaceElementIcon` control (or `Image`/`Path`-based alternative) to replace `materialDesign:PackIcon`.
- [ ] Support the ~30+ existing `Kind=` usages (tab headers, title bar, HUD, browser rows) — map each `PackIcon.Kind` to a brand asset.
- [ ] Expose a drop-in property surface (e.g. `Kind`, `Foreground`) so XAML replacements are mechanical, not rewrites.
- [ ] Keep icon sizing consistent with the existing 32×32 tab-header and 48×48 HUD usages.

### 2.2 Notification System

- [ ] Implement a custom `RaceElementSnackbar` control with the same public API the code already calls: a message queue, `Enqueue(message)`, `Enqueue(message, action, actionDelegate)`, and `Clear()`.
- [ ] Wire it to the existing `MainWindow.EnqueueSnackbarMessage` / `ClearSnackbar` helpers so no call sites change.
- [ ] Match the current placement (centered, `Panel.ZIndex="4"`, `Margin="70,0,0,0"` in `MainWindow.xaml`).

### 2.3 Navigation System

- [ ] Create a custom-styled `TabControl` + `TabItem` supporting the existing **Uniform** left-strip layout (`TabStripPlacement="Left"`, 64 px tab height, 88 px width via `HoverGrid`).
- [ ] Reproduce the branded selected state (red gradient `#E45000` → transparent) and the hover gradient already defined in `MaterialDesignThemes.Overrides.xaml`.
- [ ] Preserve the Conthrax 14px tab labels and the header icon/text split (icon row + label row).

### 2.4 Data Display

- [ ] Build a high-performance `DataGrid` style incorporating the current overrides (right-aligned cells, `FontSize=15`, bold headers, `FontSize=16`, `Cursor="Hand"`).
- [ ] Confirm `VirtualizingStackPanel` + row virtualization are retained — this is a hard requirement for the telemetry and setup grids.
- [ ] Benchmark scroll/resize performance against the current Material grid before approving the style.

### 2.5 Complex HUD Controls

- [ ] Custom styles for the **"HUD Options"** configuration panel: the profile bar, the overlay/debug overlay tab systems, and the `MaterialDesignToolToggleFlatListBox` / `MaterialDesignNavigationListBoxItem` toggle-list patterns.
- [ ] Custom interaction styles for the multi-column layouts in `HudOptions.xaml` (drive/pitwall columns and nested toggle rows).
- [ ] Keep the existing `PackIcon Kind=ArrowAll` / `Kind=Visibility` affordances, now rendered through the new icon system.

### 2.6 Accessibility (A11y)

- [ ] All custom components must support: keyboard navigation (tab order, arrow keys), focus visuals, `AutomationProperties.Name`/`HelpText`, and screen-reader announcements for the snackbar and tab changes.
- [ ] `IsTabStop` behavior for `TabItem` (currently `False` in the override) must be revisited deliberately, not silently dropped.

### 2.7 Testing Suite

- [ ] Establish a **visual regression** harness: snapshot every tab and key control (light + dark, where supported) and diff against a golden set.
- [ ] Add unit tests for the new controls to `Race Element.Tests` (snackbar queue semantics, icon resolution, tab selection state, DataGrid virtualization behavior).
- [ ] Wire the visual snapshots into CI so a regression fails the build.

## Acceptance Criteria

- Every custom control exists, is unit-tested, and is visually snapshotted.
- The `RaceElementSnackbar` is API-compatible with the existing `MainWindow` helpers.
- The custom `DataGrid` meets the virtualization and performance bar.
- All controls pass the accessibility checklist.
- The visual regression suite runs green on CI.
