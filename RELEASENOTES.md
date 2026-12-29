# Race Element 2.9.2.5 — release notes

_Beta build — things are moving fast, expect more speed and new effects soon ;)_

## Highlights

- The whole HUD rendering layer now runs on a fully managed drawing engine (System.Drawing.Managed) instead of native GDI+. Same look, no native dependency, and room to grow.

## New

- **Drawing Benchmark** HUD (Pitwall): watch live render times right in the app — element count, complexity and size are configurable.
- Spectrum bars in **Now Playing** can go up to 128 bands.

## Improved

- Dense draw-heavy HUDs get noticeably faster: ~46% cheaper per draw call in chained-draw tests.
- Now Playing's spectrum bars blit ~3x faster via direct pixel copies (and the progress bar and ping spark too).
- Cleaner internals: the Now Playing overlay's state is grouped and tidy, and both its variants stay in sync.

## Performance

- Measured on this machine: chained draws 0.69 ms vs 1.28 ms on GDI+; full HUD frames are a wash for now, but the per-call wins compound in dense HUDs.
- Every branch and PR build now produces the real single-file artifact, so what you test is what you ship.

## Coming soon

- Direct pixel access opens the door to glow/bloom, blur and per-pixel tinting effects on HUDs.
- An optional GPU backend exists in the managed engine — CPU-only for now, but the door is open.

## Fixed

- Build pipeline: single-file publish restored properly for the win-x64 target (the earlier `--no-restore` breakage is gone).

## Known issues

- Visual smoke of the live HUDs still needs the app + a running sim; headless tests cover the drawing primitives.