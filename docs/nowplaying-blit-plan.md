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

## Recommended implementation (when approved)

1. In `NowPlayingOverlay.BuildZoneSprites`, additionally cache a `BitmapData` (ReadOnly) per zone
   sprite built from the sprite's underlying bitmap, plus the frame-side copy helper.
   `CachedBitmap` currently hides its bitmap — add an internal accessor or build the zone sprites
   as raw bitmaps owned by the overlay.
2. `DrawBars`: when the zone sprite opacity is 255 (default), copy each band slice with
   `LockBits` + `Marshal.Copy` into the frame bitmap (lock the frame once per frame, unlock after).
   Fall back to today's `DrawImage` when any zone opacity < 255 (blend path).
3. Keep `CachedBitmap`'s public API stable; the change is contained in `NowPlayingOverlay` (+ a
   small internal accessor if needed).
4. Verify: benchmark test stays as regression guard; visual check of the HUD (gradient bars look
   identical at defaults).

## Risks

- `LockBits` on the frame while overlays draw via `Graphics` elsewhere in the same frame — lock the
  frame only for the bar pass, unlock before text/progress draws.
- Stride assumption (PArgb stride == width×4) — assert/verify at implementation.
- Opacity<255 configs must keep the blend path correct.