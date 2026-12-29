# NowPlaying HUD — spectrum bar blit speed-up plan

Scope: the NowPlaying HUD (`Race Element.HUD.Common/Overlays/Driving/NowPlaying`) draws its
spectrum bars by blitting ~32 small slices of pre-rendered zone-gradient sprites per frame.
This document analyses that blit path and measures alternatives. **No HUD code changed yet.**

## Current per-frame blit inventory (defaults 260×100, 32 bands, 60 Hz)

| Layer | Calls/frame | Path | Cost |
|---|---|---|---|
| Background | 1 | `DrawCachedBitmap` fast path | cheap |
| Spectrum bars | 32 | `DrawImage(dest, source, GraphicsUnit.Pixel)` per band | hot spot |
| Track text | 1–2 (marquee) | `DrawCachedBitmap` fast path | cheap |
| Progress line | 2 | track fast draw + 1 source-rect fill | cheap |

The bars are the only expensive part: 32 source-rect `DrawImage` dispatches × 60 Hz, each copying
a ~6×≤65 px slice. Zone sprite colors default to opacity 255 (fully opaque), so each slice is an
opaque 1:1 pixel copy — no alpha blending required at defaults.

## Measured options (xUnit benchmark, realistic geometry, 500 frames)

`Race Element.Tests/NowPlayingBlitBenchmarkTests.cs`:

| Option | ms/frame | vs current |
|---|---|---|
| Per-band source-rect `DrawImage` (current) | 0.0810 | 1× |
| **Opaque `LockBits` pixel copy (Marshal.Copy per row)** | **0.0133** | **~6× faster** |
| Solid `FillRectangle` per band (loses gradient) | 0.0175 | ~4.6× faster |

At 60 Hz the LockBits option saves ~0.068 ms/frame (~4 ms CPU/s) on the bar path and keeps the
gradient look. SDM `Bitmap.LockBits`/`BitmapData` works (verified by the benchmark).

## Implemented design (integrated into `CachedBitmap`)

The pixel blit lives in `CachedBitmap` itself, so any overlay can use it without touching
`LockBits` directly:

- `CachedBitmap.Blit(Bitmap dest, Rectangle source, int x, int y, int width, int height)`
  copies an opaque 1:1 region into `dest` via `LockBits` + `Marshal.Copy` (source locked
  once, lazily, read-only; destination locked per call). Falls back to the normal
  `Graphics.DrawImage` path for opacity < 1, scaled slices, out-of-bounds regions, or
  non-PArgb destinations — callers never need to check conditions.
- `FloatingWindow.FrameBitmap` exposes the current frame bitmap (set right before
  `PerformPaint`) so overlays can pass it to `Blit`.
- `NowPlayingOverlay.DrawBars`: opaque zones (default config) go through `Blit`;
  semi-transparent zones fall back to the blending `Draw` path.

Measured (benchmark, this machine):

| Path | ms/frame |
|---|---|
| Old per-band source-rect `DrawImage` | 0.083 |
| Raw `LockBits` copy (benchmark-only variant) | 0.013 |
| Solid `FillRectangle` per band (loses gradient) | 0.023 |
| **`CachedBitmap.Blit` (shipped)** | **0.026** (~3x faster than old) |

The shipped path is slightly slower than the raw benchmark variant because it locks/unlocks
the frame per band — the price of the contained API. Still a large win at 60 Hz.

## Risks

- `LockBits` on the frame while overlays draw via `Graphics` elsewhere in the same frame — lock the
  frame only for the bar pass, unlock before text/progress draws.
- Stride assumption (PArgb stride == width×4) — assert/verify at implementation.
- Opacity<255 configs must keep the blend path correct.