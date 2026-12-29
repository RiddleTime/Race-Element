# Drawing Migration Plan: System.Drawing.Managed (SystemDrawing-NT)

**Branch:** `drawing-nt` (based on `dev`)
**Goal:** Replace the GDI+ drawing layer with [IceTeaGroup.SystemDrawing-NT](https://www.nuget.org/packages/IceTeaGroup.SystemDrawing-NT/)
(System.Drawing.Managed, "SDM"), staying fully CPU-only, and measure the impact with a dedicated benchmark HUD.

## Phase 1 research findings

### Current drawing architecture

- **Live HUD path:** `CommonAbstractOverlay` (extends WinForms `NativeWindow` via `FloatingWindow`) renders each
  overlay's `Render(Graphics g)` into a `Bitmap` (`Format32bppPArgb`), then presents it with
  `bitmap.GetHbitmap(...)` + `UpdateLayeredWindow` (Win32). `FloatingWindow.PerformWmPaint_WmPrintClient`
  additionally uses `Graphics.FromHdc(hdc)` for WM_PAINT/WM_PRINTCLIENT.
- **Preview path:** `PreviewCache` / `ImageControlCreator` render overlays into a `CachedBitmap`, save PNG,
  and feed a WPF `BitmapImage`.
- **Custom `CachedBitmap` helper** (`Race_Element.HUD/Overlay/OverlayUtil/CachedBitmap.cs`): pre-renders static
  content into a `Bitmap`, keeps a `System.Drawing.Imaging.CachedBitmap` for fast `Graphics.DrawCachedBitmap`
  redraws, and falls back to `DrawImage` for scaling/opacity (ColorMatrix). Used by ~15 overlays and utilities
  (InfoPanel, InfoTable, PanelText, progress bars, TravelTime, GamePerformance, PlayerVitals, HungerAndThirst,
  TwitchChat, MousePosition, StartScreen, Grid cells, FontUtil).
- **Fonts:** `FontUtil` loads embedded TTFs via `AddFontMemResourceEx` + `PrivateFontCollection.AddMemoryFont`.
- **Existing benchmark:** "CB Benchmark" HUD (`Race_Element.HUD.ACC/Overlays/Pitwall/CachedBitmapBenchmark`)
  already compares raw render vs `CachedBitmap` draw times.
- **Package references:** only `Race Element.Core` references `System.Drawing.Common` (11.0.1). All other
  projects get `System.Drawing` from the Windows Desktop framework (WinForms/WPF) or transitively from Core.

### SystemDrawing-NT (SDM) facts (verified)

- Latest prerelease: **4.2.1-beta.16**. Dependency groups: net8.0/net9.0/net10.0 (+ `-windows7.0`) and
  net48 — compatible with our `net11.0` / `net11.0-windows` targets. MIT, no native assets, no GPU package needed.
- Drop-in: same namespaces/types/members as System.Drawing.Common. It implements
  `System.Drawing.Imaging.CachedBitmap` and `Graphics.DrawCachedBitmap` (verified in its API docs),
  `PrivateFontCollection`, `Graphics.GetHdc`/Windows handle APIs, `GetHbitmap` (32bpp premultiplied DIB),
  `FillRoundedRectangle`/`DrawRoundedRectangle`, `ColorMatrix`/`ImageAttributes`, `MeasureString`.
- **Automatic replacement:** the package's MSBuild targets give `System.Drawing.Common` (framework or package)
  the extern alias `sdc` in every C# project that references it directly or transitively; plain `System.Drawing.*`
  names then bind to SDM. Opt-out via `SystemDrawingManagedReplacesSystemDrawing=false` if ever needed.
- Implicit casts exist only for `Image`/`Font`/`Icon` — **not** for `Graphics`.

### Compatibility risks found in this codebase

1. **`PaintEventArgs.Graphics` stays System.Drawing.Common** (WinForms type). `FloatingWindow` constructs
   `new PaintEventArgs(graphics, rect)` and `CommonAbstractOverlay.PerformPaint` uses `e.Graphics`.
   After the package swap, plain `Graphics` names bind to SDM, so passing an SDM `Graphics` into the
   WinForms `PaintEventArgs` will not compile. **Adaptation:** drop `PaintEventArgs` from the internal
   paint path — change `PerformPaint(PaintEventArgs e)` to `PerformPaint(Graphics g)` (SDM). The only
   override is `CommonAbstractOverlay` (sealed), so the change is contained.
2. **`Graphics.FromHdc` / `GetHbitmap`** — SDM implements these on Windows (verified in docs); keep unchanged.
3. **`PrivateFontCollection.AddMemoryFont`** — implemented by SDM; keep `FontUtil` unchanged, verify at runtime.
4. **Pixel formats / text metrics** — SDM claims GDI+-faithful output (1,300+ reference images); `Format32bppPArgb`
   is supported. Verify visually via the benchmark HUD and preview images.

### Migration plan

- **Package:** add `IceTeaGroup.SystemDrawing-NT` 4.2.1-beta.16 to `Race Element.Core`, replacing
  `System.Drawing.Common`. Transitive replacement covers all HUD/util projects and the WPF app
  (framework `System.Drawing.Common` gets the `sdc` alias automatically). CPU-only: no GPU package.
- **Code changes (expected minimal):**
  - `FloatingWindow.cs`: `PerformPaint(PaintEventArgs)` → `PerformPaint(Graphics)`; two call sites updated.
  - `CommonAbstractOverlay.cs`: `PerformPaint` override signature + `e.Graphics` → `g`.
  - `CachedBitmap`: unchanged (SDM implements `CachedBitmap`/`DrawCachedBitmap`); public API stays stable.
- **Benchmark HUD (Phase 3):** new `DrawingBenchmarkOverlay` under Pitwall, configurable element count and
  complexity; exercises `CachedBitmap`, dynamic text, shapes, alpha blending, anti-aliasing, repeated draws;
  shows min/avg/max ms + FPS on the HUD.
- **Smoke test:** headless xUnit tests (Race Element.Tests) rendering `CachedBitmap` + an overlay render and
  asserting non-empty pixels — runnable via `dotnet test`.
- **Success criteria:** solution builds (Debug + Release), `dotnet test` passes, benchmark HUD produces numbers.
- **Rollback:** revert the single package reference change in `Race Element.Core.csproj` and the two
  `PerformPaint` signature edits; the branch is never merged, so `dev` stays on GDI+.

## Results

### Build & test verification (this machine, .NET 11 SDK)

- `dotnet build "Race Element.sln" -c Debug` — **succeeded, 0 errors** after the adaptations below.
- `dotnet test "Race Element.Tests"` — **12/12 passed** (6 migration smoke tests + engine benchmarks +
  NowPlaying blit benchmark).

### Code changes made

- `Race Element.Core.csproj`: `System.Drawing.Common 11.0.1` → `IceTeaGroup.SystemDrawing-NT 4.2.1-beta.16`
  (transitive replacement covers all HUD/util projects and the WPF app).
- `FloatingWindow.cs` / `CommonAbstractOverlay.cs`: internal paint path no longer uses WinForms
  `PaintEventArgs` (`PerformPaint(Graphics g)`); SDM `Graphics` flows straight into `Render`.
- `AbstractTableOverlay.cs`: WinForms `TextRenderer.DrawText` → SDM `Graphics.DrawString`.
- `DDSutil.cs`: PaintDotNet `Surface.CopyFromBitmap` bridged through a PNG stream via the `sdc` alias
  (SDM bitmap → System.Drawing.Common bitmap implicit cast does not apply to PaintDotNet's overload).
- `CachedBitmap` helper: **unchanged** — SDM implements `System.Drawing.Imaging.CachedBitmap` and
  `Graphics.DrawCachedBitmap`; the fast path (`DrawCachedBitmap`) and the ColorMatrix opacity path both
  work. `FontUtil` (`PrivateFontCollection.AddMemoryFont`) also unchanged and verified by test.
- `Race Element.Tests`: now `net11.0-windows` (needed to reference `Race Element.HUD`), plus
  `ManagedDrawingTests.cs` (smoke) and `EngineBenchmarkTests.cs` (measurements).

### Measured numbers (latest run, xUnit, this machine)

| Workload | SDM (managed) | GDI+ |
|---|---|---|
| 128×128 render+build cached bitmap | 0.57 ms | 0.05 ms |
| 128×128 cached draw (steady-state HUD path) | 0.010 ms | 0.004 ms |
| 512×512 HUD-style frame (64 elements + text + path) | 0.67 ms | 0.65 ms |
| **Chained draws (240 consecutive calls, no state changes)** | **0.69 ms (0.0029 ms/call)** | **1.28 ms (0.0053 ms/call)** |
| MeasureString (HUD-style strings) | 0.0012 ms/call | 0.0001 ms/call |
| MeasureString metric fidelity (Consolas 13) | ΔW ≤ 0.03 px vs GDI+ | reference |
| NowPlaying bar blit (`CachedBitmap.Blit` vs old `DrawImage`) | 0.026 ms/frame | 0.083 ms/frame |

Observation: GDI+ wins on tiny single-call workloads and on `MeasureString` (native text-extent
measurement is ~9× faster per call); SDM wins decisively on dense chained draw calls (~46% faster
per call). The larger frame workload is close to a wash on this machine (an earlier run had SDM ~12%
faster; results vary run to run). The reliable SDM win is per-call dispatch overhead in dense draws,
plus the NowPlaying blit path (~3× faster).

**Text measurement stays on SDM — do not mix engines.** With an identical system font the metrics
agree (ΔW ≤ 0.03 px), but the HUD fonts come from `FontUtil` (`PrivateFontCollection`); casting the
SDM font to System.Drawing.Common loses the private font, so GDI+ would measure a *fallback* font and
report wrong widths (verified: Segoe UI Mono measured 16.49 px/glyph on SDM vs variable fallback
widths on GDI+). Mixing GDI+ measurement with SDM rendering would drift HUD layouts. The ~1 µs/call
measurement cost is negligible; if measurement ever becomes hot, cache results per string+font
instead of switching engines. In the live HUD path the hot operation is `CachedBitmap.Draw`
per frame (chrome pre-rendered once), where both are sub-0.01 ms — neither is a bottleneck. Numbers
are machine-specific; the in-app **Drawing Benchmark** HUD (Pitwall category) can re-measure with
configurable element count/complexity/dimension.

### Remaining limitations

- `Bitmap.GetHbitmap` / `Graphics.FromHdc` carry SDM obsolete warnings (SDM0002) — functional on
  Windows, kept as-is.
- The optional GPU package was deliberately NOT added (CPU-only requirement).
- Visual smoke of live HUDs (Hybrid Info, Damage, Speedometer) requires the app + a running sim;
  the headless tests cover the drawing primitives instead. Preview images in the HUD options screen
  use the same PNG pipeline and are exercised by the smoke tests.

## How to build/test this branch

1. `dotnet build "Race Element.sln" -c Release`
2. `dotnet test "Race Element.Tests"` (smoke tests + engine benchmark output with
   `--logger "console;verbosity=detailed"`)
3. In the app: enable the **Drawing Benchmark** pitwall HUD to measure live frame times.

Rollback: revert the Core package reference and the four adapted files; `dev` is untouched.