# Phase 2: Custom Component Development

**Depends on:** Phase 1 (design tokens + resource dictionaries + local verification foundation exist)
**Produces:** the bespoke controls that Phase 3 swaps in, one component at a time.

## Goal

Build the custom controls and styles that define the Race Element look and feel. Everything in this phase is built *alongside* the existing Material components; nothing is swapped yet — Phase 3 does the swap.

## Work Items

### 2.1 Icon System

- [ ] Develop a `RaceElementIcon` control to replace `materialDesign:PackIcon` (42 XAML usages; 50 distinct icons across XAML + C#).
- [ ] **Implementation approach (mirrors the toolkit, verified against 4.9.0 source):** `PackIcon` is a `Control` whose `Kind` resolves through an auto-generated `PackIconKind → SVG path` dictionary into a read-only `Data` property bound to `Path.Data` — no font involved. Build `RaceElementIcon : Control` the same way: a custom `Kind` enum (the 50 icons below) → geometry map → `Path.Data`. Extract the geometry strings from the toolkit's generated `PackIconDataFactory.cs` (tag `v4.9.0`) or the MDI SVG set (Apache 2.0) — visually identical output, zero runtime dependency.
- [ ] **The 50 icons to extract (audited worklist):** AccountGroupOutline, Alert, Analytics, ArchiveAddOutline, ArchiveOutline, ArchivePlusOutline, ArrowAll, Calculator, Camcorder, CarSelect, Chat, CloseBox, Cog, Compare, ContentCopy, Delete, EyeOff, Files, FileTree, FolderEye, FolderOpen, Fuel, FuelPump, Github, LanConnect, Link, MonitorDashboard, Paintbrush, PaintbrushOutline, QuestionMarkCircleOutline, RocketLaunchOutline, School, SpannerOutline, Steam, Steering, SwapVertical, TagMinusOutline, TagOutline, TagPlusOutline, TagRemoveOutline, TooltipImage, UsbPort, VideoWirelessOutline, Visibility, Web, WidgetHistogram, WindowMaximize, WindowMinimize, WindowRestore, WrenchClockOutline.
- [ ] Expose a drop-in property surface (e.g. `Kind`, `Foreground`, `Width`/`Height`) so XAML replacements are mechanical, not rewrites.
- [ ] License compliance: MDI icon geometry is **Apache 2.0** — keep attribution (e.g. a `NOTICE` file or README credits) when copying the path data into the app, and do the same for any bundled `Roboto-Medium.ttf` (Apache 2.0).
- [ ] **C# surface (audited — easy to miss):** the icon system must also serve code-behind, which currently uses toolkit types directly:
  - `ContextMenuHelper.DefaultMenuItem(string header, PackIconKind icon)` — a toolkit type in a public signature with ~22 call sites (`LiveryBrowser`, `SetupBrowser`, `RaceSessionBrowser`, `AccServerListSettings`); redesign the signature (custom enum or asset key) and migrate the call sites in one step.
  - `MainWindow.xaml.cs` swaps the title-bar min/max icon `Kind` at runtime (`PackIconKind.WindowMaximize` / `WindowRestore`) — the custom icon needs an equivalent settable `Kind`.
  - `RaceSessionBrowser.xaml.cs` and `LinkValueControl.cs` create `PackIcon` instances in code.
  - `HudOptions.xaml` uses the **markup-extension form** as ListBox item content (`{materialDesign:PackIcon Kind=ArrowAll, Size=48}` and `Kind=Visibility, Size=48`) — either support an equivalent extension or rewrite those two bindings.
- [ ] Keep icon sizing consistent with the existing 20×20 (title-bar status icons), 32×32 (tab headers, play button), and 48 (HUD toggle icons) usages.

### 2.2 Notification System

- [ ] Implement a custom `RaceElementSnackbar` control with the same public API the code already calls: a message queue, `Enqueue(message)`, `Enqueue(message, action, actionDelegate)`, and `Clear()`.
- [ ] **Expose a compatible `MessageQueue` property** on the control: `SetupBrowser.xaml.cs` accesses `MainWindow.Instance.snackbar.MessageQueue.Clear()/Enqueue(...)` directly (2×), and `LiveryBrowser.xaml.cs` calls `MainWindow.Instance.snackbar.MessageQueue.Enqueue(...)` directly (1×, save-livery notification), bypassing the `MainWindow` helpers. Either keep the property API-compatible or migrate those call sites to the helpers as part of Phase 3.5/3.6.
- [ ] Wire it to the existing `MainWindow.EnqueueSnackbarMessage` / `ClearSnackbar` helpers so no other call sites change.
- [ ] Match the current placement (centered, `Panel.ZIndex="4"`, `Margin="70,0,0,0"` in `MainWindow.xaml`).

### 2.3 Navigation System

- [ ] Create a custom-styled `TabControl` + `TabItem` supporting the existing **Uniform** left-strip layout (`TabStripPlacement="Left"`, 64 px tab height, 88 px width via `HoverGrid`).
- [ ] Reproduce the branded selected state — base `#A2FF4500` with gradient `#FFFF4500` → `#90000000` (as in `MaterialDesignThemes.Overrides.xaml`) — and the `HoverGrid` hover gradient (`#10FFFFFF`→`#45000000`, hover `#20FFFFFF`→`#80000000`).
- [ ] Preserve the Conthrax 14px tab labels and the header icon/text split (icon row + label row).

### 2.4 Data Display

- [ ] Build a high-performance `DataGrid` style incorporating the current overrides (right-aligned cells, `FontSize=15`, bold headers, `FontSize=16`, `Cursor="Hand"`).
- [ ] Cover **code-built columns** too: `RaceSessionBrowser.xaml.cs` aliases `MaterialDesignThemes.Wpf.DataGridTextColumn` and builds columns in code — the custom grid needs an equivalent column type (or the alias switches to `System.Windows.Controls.DataGridTextColumn` with the custom cell style applied).
- [ ] Confirm `VirtualizingStackPanel` + row virtualization are retained — this is a hard requirement for the telemetry and setup grids.
- [ ] Benchmark scroll/resize performance against the current Material grid before approving the style.

### 2.5 Card & Surface

- [ ] Build a custom `RaceElementCard` (or a `Card` style + container) to replace `materialDesign:Card` — **23 elements (46 tag occurrences)**: every tab root (`HudTab`, `TelemetryTab`, `ToolsTabs`, `SettingsTab`, `SetupsTab`, `LiveriesTab`), dialogs (`SetupImporter`, `SetupBrowser`, `LiveryTagger`, `LiveryTagCreator`, `DDSgenerator`, `RaceSessionBrowser`, `LiveryDeleter`, `AfterImport`), `GamePicker`, `HudOptions`, and more (`Info` ×3, `LiveryDisplayer` ×3).
- [ ] Match the current elevation/corner-radius treatment via tokens; keep it a lightweight `ContentControl` so layout behavior is identical.

### 2.6 Content Transitions

- [ ] Build a custom transition container to replace `materialDesign:TransitioningContent` + `materialDesign:TransitionEffect` (**50 + 11 usages**) — the most widely used toolkit control after PackIcon.
- [ ] Required effects (audited): `FadeIn`, `SlideInFromLeft` (LiveryTagger, LiveryTagCreator, DDSgenerator), `SlideInFromRight` (LiveryExporter), and a `DropShadowEffect`-based effect on `TitleBar.xaml` (OrangeRed glow, BlurRadius 15).
- [ ] Usage sites: `TitleBar.xaml`, `Info.xaml` (two nested transition blocks around the brand header), `SetupEditor.xaml` (full-panel edit overlay, `Panel.ZIndex="999"`), `RaceSessionBrowser.xaml` (plot panel), and 6 Liveries dialogs.
- [ ] Decision point: if animations are dropped instead of replaced, record that decision here and remove the `TransitioningContent` wrappers deliberately in Phase 3 — they also carry `Visibility`/`Background` state that code-behind depends on (`SetupEditor.transitionEditPanel`, `RaceSessionBrowser.transitionContentPlots`).

### 2.7 Text Field Assists

- [ ] Replace the toolkit attached properties with custom TextBox/PasswordBox styling or attached properties:
  - `HintAssist.Hint` — `Streaming.xaml` (×3), `FuelCalculator.xaml` (×3)
  - `TextFieldAssist.SuffixText` / `PrefixText` — `FuelCalculator.xaml` ("L"), `LiveryCreator.xaml` ("#")
  - `TextFieldAssist.CharacterCounterVisibility` — `FuelCalculator.xaml` (×4), `LiveryCreator.xaml` (×1)
- [ ] Include a placeholder/hint behavior that works with `PasswordBox` and keeps current validation behavior unchanged.

### 2.8 Complex HUD Controls

- [ ] Custom styles for the **"HUD Options"** configuration panel: the profile bar, the overlay/debug overlay tab systems, and the `MaterialDesignToolToggleFlatListBox` / `MaterialDesignNavigationListBoxItem` toggle-list patterns.
- [ ] Custom interaction styles for the multi-column layouts in `HudOptions.xaml` (drive/pitwall columns and nested toggle rows).
- [ ] Keep the existing `PackIcon Kind=ArrowAll` / `Kind=Visibility` affordances, now rendered through the new icon system.

### 2.9 Accessibility (A11y)

- [ ] All custom components must support: keyboard navigation (tab order, arrow keys), focus visuals, `AutomationProperties.Name`/`HelpText`, and screen-reader announcements for the snackbar and tab changes.
- [ ] `IsTabStop` behavior for `TabItem` (currently `False` in the override) must be revisited deliberately, not silently dropped.

### 2.10 Testing Suite

- [ ] Establish a **visual regression** harness: snapshot every tab and key control (light + dark, where supported) and diff against a golden set.
- [ ] Add unit tests for the new controls to `Race Element.Tests` (snackbar queue semantics, icon resolution, tab selection state, DataGrid virtualization behavior).
- [ ] **Test project gap (audited):** `Race Element.Tests` currently contains only `DependencyVersionTests`, is **not part of `Race Element.sln`**, targets `net9.0` (the app targets `net11.0-windows`), and has **no `ProjectReference` to the WPF app** — Phase 1.5 wires the solution/TFM first; then add the reference (or extract the custom controls into a testable assembly) so UI control tests can compile. WPF control tests also need STA threads.
- [ ] Wire the visual snapshots into the **per-step local verification checklist** (Phase 1.5) — there is no CI on `ux-refresh`, so a regression must block the commit, not just be noticed later.

## Acceptance Criteria

- Every custom control exists, is unit-tested, and is visually snapshotted.
- The `RaceElementSnackbar` is API-compatible with the existing `MainWindow` helpers **and** the direct `MessageQueue` access in `SetupBrowser.xaml.cs` / `LiveryBrowser.xaml.cs`.
- The custom transition container reproduces all four audited effects (or the drop decision is recorded).
- The custom `DataGrid` meets the virtualization and performance bar, including code-built columns.
- All controls pass the accessibility checklist.
- The visual regression suite runs green locally on every step (no CI on `ux-refresh`).
