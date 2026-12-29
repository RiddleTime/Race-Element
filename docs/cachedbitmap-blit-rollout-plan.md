# CachedBitmap.Blit rollout plan

`CachedBitmap.Blit` (opaque 1:1 pixel copy, ~4-6x faster than `DrawImage` source-rect blits)
applies **only** where a HUD blits a *partial slice* of a cached bitmap every frame. Full-size
opaque 1:1 draws already hit the native `DrawCachedBitmap` fast path inside `CachedBitmap.Draw`
and must NOT be converted (Blit adds lock/unlock overhead and would be slower or equal).

## Survey of all CachedBitmap draw patterns

### A. Per-frame source-rect slice blits — Blit applies

| HUD | Draw site | Calls/frame | Expected win |
|---|---|---|---|
| NowPlaying (Common) bars | `sprite.Draw(g, source, ...)` | 32 | **done** (~4x) |
| **NowPlaying (ACC) bars** | same pattern, `Race_Element.HUD.ACC/.../NowPlayingOverlay.cs:348` | 32 | ~4x — same fix as Common |
| NowPlaying progress fill (Common + ACC) | `_progressFillSprite.Draw(g, new Rectangle(0,0,fillWidth,height), ...)` | 1 | small (single call) |
| GamePerformance ping graph (Common) | `_pingGraph.Draw(g, new Rectangle(0,0,count,_sparkHeight), ...)` | 1 | small (single call) |

### B. Full-size opaque 1:1 draws — already native fast path, leave alone

ShiftBar, ShiftIndicator (background/rpm lines/pit limiter), InputBars, CurrentGear,
OversteerGraph/GForceGraph backgrounds, WheelSlip, Steering, TrackBar, Wind, Accelerometer,
NowPlaying background/text/marquee, StartScreen, TwitchChat background, NamePlate,
Damage outlines, BrakeTemp/TyreTemp/PressureHistory column backgrounds (full-size per column),
TyreInfo/InputValues cells, TravelTime/PlayerVitals/HungerAndThirst text sprites,
Opponents/RainPrediction/EcuMap/Speedometer/FuelInfo panels, Standings backgrounds.

### C. Scaled draws (destination size != bitmap size) — Blit does NOT apply

ShiftIndicator/ShiftBar color bars drawn at `(Width-1, Height-1)` (1px smaller than sprite),
HybridInfo energy stages (variable width), Wind text cell (`1f/Scale`), TrackCorners
(`Scale`), table overlays with `Scale`. These resample by design; converting would change
output. Skip.

### D. Opacity < 1 draws — Blit does NOT apply

CachedBitmap opacity path uses ColorMatrix blending; Blit's fast path requires opacity >= 1.
Any HUD with configurable opacity keeps the blend path.

## Recommended rollout (in order of value)

1. **ACC NowPlaying bars** — identical 32-band workload, biggest remaining win. Port the
   Common overlay's `Blit` change to the ACC copy (sprite build, `_opaqueZones` check,
   `DrawBars` via `FrameBitmap`).
2. **NowPlaying progress fill** (both projects) — 1 slice/frame; marginal but free.
3. **GamePerformance ping graph** — 1 slice/frame; marginal but free.

Everything in B/C/D stays as-is.

## Verification per change

- `dotnet build` Debug + Release, `dotnet test` suite.
- Benchmark test `MeasureBarBlitOptions` extended to cover the ACC path geometry if desired.
- Visual check in-app: gradient bars / progress bar / spark graph look identical at defaults.

## Risks

- Frame bitmap must be PArgb (FloatingWindow guarantees Format32bppPArgb).
- `Blit` falls back automatically for opacity < 1, scaled, or out-of-bounds slices — no
  correctness risk, only the fast path is skipped.
- ACC and Common NowPlaying are separate files; keep both in sync to avoid drift.