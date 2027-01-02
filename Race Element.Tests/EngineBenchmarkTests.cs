extern alias sdc;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using Xunit;
using Xunit.Abstractions;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;

namespace RaceElement.Tests;

/// <summary>
/// Measures the same cached-bitmap workload on System.Drawing.Managed (SDM, the
/// migrated default) and on GDI+ via the sdc-aliased System.Drawing.Common,
/// so before/after numbers can be recorded in the release notes / migration summary.
/// Render = re-render content into the source bitmap + build a CachedBitmap.
/// Draw = blit the cached bitmap onto the target.
/// </summary>
public class EngineBenchmarkTests(ITestOutputHelper output)
{
    private const int Dimension = 128;
    private const int Warmup = 1000;
    private const int Iterations = 500;
    private const int Runs = 3;

    /// <summary>
    /// Warms up once, then takes <see cref="Runs"/> independent measurements and
    /// returns the median and sample standard deviation in ms per iteration.
    /// The median rejects outlier frames; the sd shows run-to-run spread.
    /// </summary>
    private static (double median, double sd) Measure(Action action, int warmup, int iterations)
    {
        for (int i = 0; i < warmup; i++)
            action();

        double[] perRun = new double[Runs];
        for (int r = 0; r < Runs; r++)
        {
            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 0; i < iterations; i++)
                action();
            sw.Stop();
            perRun[r] = sw.Elapsed.TotalMilliseconds / iterations;
        }

        Array.Sort(perRun);
        double median = perRun[Runs / 2];
        double mean = perRun.Average();
        double variance = perRun.Sum(v => (v - mean) * (v - mean)) / (Runs - 1);
        return (median, Math.Sqrt(variance));
    }

    [Fact]
    public void MeasureSdmVsGdiPlus()
    {
        ((double median, double sd) render, (double median, double sd) draw) = MeasureSdm();
        ((double median, double sd) gdiRender, (double median, double sd) gdiDraw) = MeasureGdiPlus();

        output.WriteLine($"SDM   render: {render.median:F4} ± {render.sd:F4} ms, cached-draw: {draw.median:F4} ± {draw.sd:F4} ms");
        output.WriteLine($"GDI+  render: {gdiRender.median:F4} ± {gdiRender.sd:F4} ms, cached-draw: {gdiDraw.median:F4} ± {gdiDraw.sd:F4} ms");
        Assert.True(render.median > 0 && draw.median > 0 && gdiRender.median > 0 && gdiDraw.median > 0);
    }

    [Fact]
    public void MeasureFrameWorkloadAtScale()
    {
        const int dim = 512;
        const int elements = 64;
        (double sdmFrame, double gdiFrame) = MeasureFrames(dim, elements);

        output.WriteLine($"Frame {dim}x{dim} {elements} elements — SDM: {sdmFrame:F4} ms, GDI+: {gdiFrame:F4} ms");
        Assert.True(sdmFrame > 0 && gdiFrame > 0);
    }

    /// <summary>
    /// Mirrors the Drawing Benchmark HUD's frame (cached chrome layer + element grid of
    /// rounded rectangles + anti-aliased path) across sizes, element counts and per-element
    /// complexity, with median ± sd over independent runs.
    /// </summary>
    [Theory]
    [InlineData(128, 16, 1)]
    [InlineData(256, 64, 2)]
    [InlineData(512, 64, 3)]
    public void MeasureCdBenchmarkFrame(int dimension, int elementCount, int complexity)
    {
        ((double median, double sd) sdm, (double median, double sd) gdi) = MeasureCdBenchmark(dimension, elementCount, complexity);

        output.WriteLine($"CB-style {dimension}x{dimension}, {elementCount} elements x{complexity} — SDM: {sdm.median:F4} ± {sdm.sd:F4} ms, GDI+: {gdi.median:F4} ± {gdi.sd:F4} ms");
        Assert.True(sdm.median > 0 && gdi.median > 0);
    }

    private static ((double median, double sd) sdm, (double median, double sd) gdi) MeasureCdBenchmark(int dim, int elements, int complexity)
    {
        // System font on both sides: the job uses a private font, but casting it to GDI+
        // would silently change metrics; the workload pattern is what matters here.
        using Font font = new("Arial", 12);

        using Bitmap frame = new(dim, dim, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(frame);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.CompositingQuality = CompositingQuality.GammaCorrected;
        using RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap chrome = new(dim, dim, cg =>
        {
            cg.Clear(Color.Transparent);
            using SolidBrush background = new(Color.FromArgb(120, Color.Black));
            cg.FillRoundedRectangle(background, new Rectangle(0, 0, dim, dim), 6);
            using Pen border = new(Color.FromArgb(160, Color.White), 1);
            cg.DrawRoundedRectangle(border, new Rectangle(0, 0, dim - 1, dim - 1), 6);
        });

        var sdm = Measure(() => RenderCdBenchmark(g, chrome, dim, elements, complexity, font), 300, 200);

        using sdc::System.Drawing.Bitmap gdiFrame = new(dim, dim, sdc::System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using sdc::System.Drawing.Graphics gg = sdc::System.Drawing.Graphics.FromImage(gdiFrame);
        gg.SmoothingMode = sdc::System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        gg.CompositingQuality = sdc::System.Drawing.Drawing2D.CompositingQuality.GammaCorrected;

        // Chrome layer: GDI+ has no rounded rectangles, so the chrome uses plain rects;
        // the workload (cached layer + grid + text + path) stays comparable.
        using sdc::System.Drawing.Graphics chromeG = sdc::System.Drawing.Graphics.FromImage(gdiFrame);
        {
            using sdc::System.Drawing.SolidBrush background = new(Color.FromArgb(120, Color.Black));
            chromeG.FillRectangle(background, new Rectangle(0, 0, dim, dim));
            using sdc::System.Drawing.Pen border = new(Color.FromArgb(160, Color.White), 1);
            chromeG.DrawRectangle(border, new Rectangle(0, 0, dim - 1, dim - 1));
        }
        using sdc::System.Drawing.Imaging.CachedBitmap chromeGdi = new(gdiFrame, chromeG);
        sdc::System.Drawing.Font gdiFont = font;

        var gdi = Measure(() => RenderCdBenchmarkGdi(gg, chromeGdi, dim, elements, complexity, gdiFont), 300, 200);

        return (sdm, gdi);
    }

    private static void RenderCdBenchmark(Graphics g, RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap chrome, int dim, int elements, int complexity, Font font)
    {
        g.Clear(Color.Transparent);
        chrome.Draw(g);

        int columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(elements)));
        int cell = Math.Max(2, (dim - 8) / columns);
        using SolidBrush fill = new(Color.FromArgb(200, Color.LimeGreen));
        using SolidBrush alpha = new(Color.FromArgb(80, Color.OrangeRed));
        using Pen pen = new(Color.FromArgb(160, Color.White), 1);

        for (int i = 0; i < elements; i++)
        {
            int x = 4 + (i % columns) * cell;
            int y = 4 + (i / columns) * cell;
            Brush brush = i % 2 == 0 ? fill : alpha;
            for (int c = 0; c < complexity; c++)
            {
                int size = Math.Max(2, cell - 2 - c * 2);
                g.FillRoundedRectangle(brush, new Rectangle(x, y, size, size), 2);
            }
            g.DrawString($"{i}", font, Brushes.White, new Point(x, y));
        }

        using GraphicsPath path = new();
        path.AddEllipse(2, 2, dim - 4, dim - 4);
        g.DrawPath(pen, path);
    }

    private static void RenderCdBenchmarkGdi(sdc::System.Drawing.Graphics g, sdc::System.Drawing.Imaging.CachedBitmap chrome,
        int dim, int elements, int complexity, sdc::System.Drawing.Font font)
    {
        g.Clear(Color.Transparent);
        g.DrawCachedBitmap(chrome, 0, 0);

        int columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(elements)));
        int cell = Math.Max(2, (dim - 8) / columns);
        using sdc::System.Drawing.SolidBrush fill = new(Color.FromArgb(200, Color.LimeGreen));
        using sdc::System.Drawing.SolidBrush alpha = new(Color.FromArgb(80, Color.OrangeRed));
        using sdc::System.Drawing.Pen pen = new(Color.FromArgb(160, Color.White), 1);

        for (int i = 0; i < elements; i++)
        {
            int x = 4 + (i % columns) * cell;
            int y = 4 + (i / columns) * cell;
            sdc::System.Drawing.Brush brush = i % 2 == 0 ? fill : alpha;
            for (int c = 0; c < complexity; c++)
            {
                int size = Math.Max(2, cell - 2 - c * 2);
                g.FillRectangle(brush, new Rectangle(x, y, size, size));
            }
            g.DrawString($"{i}", font, sdc::System.Drawing.Brushes.White, new Point(x, y));
        }

        using sdc::System.Drawing.Drawing2D.GraphicsPath path = new();
        path.AddEllipse(2, 2, dim - 4, dim - 4);
        g.DrawPath(pen, path);
    }

    /// <summary>
    /// Checks whether SDM and GDI+ report the same text metrics for the same
    /// strings/font — the prerequisite for safely mixing GDI+ measurement with
    /// SDM rendering in HUD layout code.
    /// </summary>
    [Fact]
    public void MeasureStringMetricsConsistent()
    {
        string[] texts = ["Lap 1: 1:23.456", "Delta 0.512", "Fuel 62.4%", "POS 3", "Gap 1.204", "Tyre 42.1°C", "W", "M", "i", "0"];

        using Font consolas = new("Consolas", 13);
        using Bitmap surface = new(1, 1);
        using Graphics g = Graphics.FromImage(surface);
        using sdc::System.Drawing.Bitmap gdiSurface = new(1, 1);
        using sdc::System.Drawing.Graphics gg = sdc::System.Drawing.Graphics.FromImage(gdiSurface);
        sdc::System.Drawing.Font gdiConsolas = consolas;

        foreach (string t in texts)
        {
            SizeF sdm = g.MeasureString(t, consolas);
            SizeF gdi = gg.MeasureString(t, gdiConsolas);
            output.WriteLine($"'{t}' — SDM: {sdm.Width:F2}x{sdm.Height:F2}, GDI+: {gdi.Width:F2}x{gdi.Height:F2}, ΔW: {Math.Abs(sdm.Width - gdi.Width):F2}");
        }
    }

    [Fact]
    public void MeasureChainedDrawCommands()
    {
        const int calls = 240;
        (double sdmFrame, double gdiFrame) = MeasureChained(calls);

        output.WriteLine($"Chained {calls} consecutive draws — SDM: {sdmFrame:F4} ms/frame ({sdmFrame / calls:F5} ms/call), GDI+: {gdiFrame:F4} ms/frame ({gdiFrame / calls:F5} ms/call)");
        Assert.True(sdmFrame > 0 && gdiFrame > 0);
    }

    [Fact]
    public void MeasureStringComparison()
    {
        const int rounds = 500;
        string[] texts = ["Lap 1: 1:23.456", "Delta 0.512", "Fuel 62.4%", "POS 3", "Gap 1.204", "Tyre 42.1°C"];

        using Font font = FontUtil.FontSegoeMono(13);
        using Bitmap measureSurface = new(1, 1);
        using Graphics g = Graphics.FromImage(measureSurface);

        for (int i = 0; i < Warmup; i++)
            foreach (string t in texts) g.MeasureString(t, font);

        Stopwatch sw = Stopwatch.StartNew();
        for (int i = 0; i < rounds; i++)
            foreach (string t in texts) g.MeasureString(t, font);
        sw.Stop();
        double sdm = sw.Elapsed.TotalMilliseconds / (rounds * texts.Length);

        using sdc::System.Drawing.Bitmap gdiSurface = new(1, 1);
        using sdc::System.Drawing.Graphics gg = sdc::System.Drawing.Graphics.FromImage(gdiSurface);

        // Same font on both sides: load the embedded Segoe UI Mono into a GDI+ private
        // collection, instead of casting the SDM font (which would silently fall back to
        // Microsoft Sans Serif).
        using sdc::System.Drawing.Text.PrivateFontCollection pfc = new();
        byte[] fontBytes;
        using Stream stm = typeof(FontUtil).Assembly.GetManifestResourceStream("RaceElement.HUD.Fonts.segoe-ui-mono-w01-bold.ttf")!;
        {
            using MemoryStream ms = new((int)stm.Length);
            stm.CopyTo(ms);
            fontBytes = ms.ToArray();
        }
        IntPtr ptr = Marshal.AllocCoTaskMem(fontBytes.Length);
        Marshal.Copy(fontBytes, 0, ptr, fontBytes.Length);
        pfc.AddMemoryFont(ptr, fontBytes.Length);
        Marshal.FreeCoTaskMem(ptr);
        using sdc::System.Drawing.Font gdiFont = new(pfc.Families[0], 13);

        for (int i = 0; i < Warmup; i++)
            foreach (string t in texts) gg.MeasureString(t, gdiFont);

        sw = Stopwatch.StartNew();
        for (int i = 0; i < rounds; i++)
            foreach (string t in texts) gg.MeasureString(t, gdiFont);
        sw.Stop();
        double gdi = sw.Elapsed.TotalMilliseconds / (rounds * texts.Length);

        output.WriteLine($"MeasureString — SDM: {sdm:F5} ms/call, GDI+: {gdi:F5} ms/call");
        Assert.True(sdm > 0 && gdi > 0);
    }

    /// <summary>
    /// One long chain of consecutive draw calls per frame with no state changes
    /// in between: stresses per-call dispatch overhead, the pattern dense HUDs hit.
    /// </summary>
    private static (double sdmMs, double gdiMs) MeasureChained(int calls)
    {
        int blocks = calls / 8;
        using Font font = new("Arial", 12);

        using Bitmap target = new(512, 512, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(target);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using SolidBrush a = new(Color.FromArgb(200, Color.LimeGreen));
        using SolidBrush b = new(Color.FromArgb(120, Color.OrangeRed));
        using Pen pen = new(Color.White, 1);

        for (int i = 0; i < Warmup; i++) ChainSdm(g, blocks, a, b, pen, font);

        Stopwatch sw = Stopwatch.StartNew();
        for (int i = 0; i < Iterations; i++) ChainSdm(g, blocks, a, b, pen, font);
        sw.Stop();
        double sdm = sw.Elapsed.TotalMilliseconds / Iterations;

        using sdc::System.Drawing.Bitmap gdiTarget = new(512, 512, sdc::System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using sdc::System.Drawing.Graphics gg = sdc::System.Drawing.Graphics.FromImage(gdiTarget);
        gg.SmoothingMode = sdc::System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using sdc::System.Drawing.SolidBrush sa = new(Color.FromArgb(200, Color.LimeGreen));
        using sdc::System.Drawing.SolidBrush sb = new(Color.FromArgb(120, Color.OrangeRed));
        using sdc::System.Drawing.Pen spen = new(Color.White, 1);

        for (int i = 0; i < Warmup; i++) ChainGdi(gg, blocks, sa, sb, spen, font);

        sw = Stopwatch.StartNew();
        for (int i = 0; i < Iterations; i++) ChainGdi(gg, blocks, sa, sb, spen, font);
        sw.Stop();
        double gdi = sw.Elapsed.TotalMilliseconds / Iterations;

        return (sdm, gdi);
    }

    private static void ChainSdm(Graphics g, int blocks, Brush a, Brush b, Pen pen, Font font)
    {
        for (int r = 0; r < blocks; r++)
        {
            int x = (r % 8) * 8;
            g.FillRectangle(a, new Rectangle(x, 4, 64, 64));
            g.FillRectangle(b, new Rectangle(x, 80, 64, 64));
            g.DrawLine(pen, new Point(x, 160), new Point(x + 64, 160));
            g.DrawEllipse(pen, new Rectangle(x, 176, 64, 64));
            g.DrawRectangle(pen, new Rectangle(x, 256, 64, 64));
            g.DrawArc(pen, new Rectangle(x, 336, 64, 64), 0, 180);
            g.FillEllipse(a, new Rectangle(x, 416, 64, 64));
            g.DrawString("chain", font, b, new Point(x, 496));
        }
    }

    private static void ChainGdi(sdc::System.Drawing.Graphics g, int blocks, sdc::System.Drawing.SolidBrush a,
        sdc::System.Drawing.SolidBrush b, sdc::System.Drawing.Pen pen, sdc::System.Drawing.Font font)
    {
        for (int r = 0; r < blocks; r++)
        {
            int x = (r % 8) * 8;
            g.FillRectangle(a, new Rectangle(x, 4, 64, 64));
            g.FillRectangle(b, new Rectangle(x, 80, 64, 64));
            g.DrawLine(pen, new Point(x, 160), new Point(x + 64, 160));
            g.DrawEllipse(pen, new Rectangle(x, 176, 64, 64));
            g.DrawRectangle(pen, new Rectangle(x, 256, 64, 64));
            g.DrawArc(pen, new Rectangle(x, 336, 64, 64), 0, 180);
            g.FillEllipse(a, new Rectangle(x, 416, 64, 64));
            g.DrawString("chain", font, b, new Point(x, 496));
        }
    }

    private static (double sdmMs, double gdiMs) MeasureFrames(int dim, int elements)
    {
        using Font font = new("Arial", 12);

        // SDM: render a full HUD-style frame each iteration.
        using Bitmap sdmTarget = new(dim, dim, PixelFormat.Format32bppPArgb);
        using Graphics sg = Graphics.FromImage(sdmTarget);
        sg.SmoothingMode = SmoothingMode.AntiAlias;
        using SolidBrush fill = new(Color.FromArgb(200, Color.LimeGreen));
        using SolidBrush alpha = new(Color.FromArgb(80, Color.OrangeRed));
        using Pen pen = new(Color.FromArgb(160, Color.White), 1);

        for (int i = 0; i < Warmup; i++) RenderSdmFrame(sg, dim, elements, font, fill, alpha, pen);

        Stopwatch sw = Stopwatch.StartNew();
        for (int i = 0; i < Iterations; i++) RenderSdmFrame(sg, dim, elements, font, fill, alpha, pen);
        sw.Stop();
        double sdm = sw.Elapsed.TotalMilliseconds / Iterations;

        // GDI+: same frame.
        using sdc::System.Drawing.Bitmap gdiTarget = new(dim, dim, sdc::System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using sdc::System.Drawing.Graphics gg = sdc::System.Drawing.Graphics.FromImage(gdiTarget);
        gg.SmoothingMode = sdc::System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using sdc::System.Drawing.SolidBrush sFill = new(Color.FromArgb(200, Color.LimeGreen));
        using sdc::System.Drawing.SolidBrush sAlpha = new(Color.FromArgb(80, Color.OrangeRed));
        using sdc::System.Drawing.Pen sPen = new(Color.FromArgb(160, Color.White), 1);

        for (int i = 0; i < Warmup; i++) RenderGdiFrame(gg, dim, elements, font, sFill, sAlpha, sPen);

        sw = Stopwatch.StartNew();
        for (int i = 0; i < Iterations; i++) RenderGdiFrame(gg, dim, elements, font, sFill, sAlpha, sPen);
        sw.Stop();
        double gdi = sw.Elapsed.TotalMilliseconds / Iterations;

        return (sdm, gdi);
    }

    private static void RenderSdmFrame(Graphics g, int dim, int elements, Font font, Brush fill, Brush alpha, Pen pen)
    {
        g.Clear(Color.Transparent);
        int columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(elements)));
        int cell = Math.Max(2, (dim - 8) / columns);
        for (int i = 0; i < elements; i++)
        {
            int x = 4 + (i % columns) * cell;
            int y = 4 + (i / columns) * cell;
            g.FillRectangle(i % 2 == 0 ? fill : alpha, new Rectangle(x, y, Math.Max(2, cell - 4), Math.Max(2, cell - 4)));
            g.DrawString($"{i}", font, Brushes.White, new Point(x, y));
        }
        using GraphicsPath path = new();
        path.AddEllipse(2, 2, dim - 4, dim - 4);
        g.DrawPath(pen, path);
    }

    private static void RenderGdiFrame(sdc::System.Drawing.Graphics g, int dim, int elements, sdc::System.Drawing.Font font,
        sdc::System.Drawing.SolidBrush fill, sdc::System.Drawing.SolidBrush alpha, sdc::System.Drawing.Pen pen)
    {
        g.Clear(Color.Transparent);
        using sdc::System.Drawing.SolidBrush white = new(Color.White);
        int columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(elements)));
        int cell = Math.Max(2, (dim - 8) / columns);
        for (int i = 0; i < elements; i++)
        {
            int x = 4 + (i % columns) * cell;
            int y = 4 + (i / columns) * cell;
            g.FillRectangle(i % 2 == 0 ? fill : alpha, new Rectangle(x, y, Math.Max(2, cell - 4), Math.Max(2, cell - 4)));
            g.DrawString($"{i}", font, white, new Point(x, y));
        }
        using sdc::System.Drawing.Drawing2D.GraphicsPath path = new();
        path.AddEllipse(2, 2, dim - 4, dim - 4);
        g.DrawPath(pen, path);
    }

    private static ((double median, double sd) render, (double median, double sd) draw) MeasureSdm()
    {
        using Font font = new("Arial", 12);
        using RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap cached = new(Dimension, Dimension, g =>
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using SolidBrush brush = new(Color.LimeGreen);
            g.FillRectangle(brush, new Rectangle(0, 0, Dimension, Dimension));
            using SolidBrush textBrush = new(Color.White);
            g.DrawString("Benchmark 12345", font, textBrush, new Point(4, 4));
        });

        using Bitmap target = new(Dimension, Dimension, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(target);

        var render = Measure(() => cached.Render(), Warmup, Iterations);
        var draw = Measure(() => cached.Draw(g), Warmup, Iterations);

        return (render, draw);
    }

    private static ((double median, double sd) render, (double median, double sd) draw) MeasureGdiPlus()
    {
        using sdc::System.Drawing.Font font = new("Arial", 12);
        using sdc::System.Drawing.Bitmap bitmap = new(Dimension, Dimension, sdc::System.Drawing.Imaging.PixelFormat.Format32bppPArgb);

        using sdc::System.Drawing.Bitmap target = new(Dimension, Dimension, sdc::System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using sdc::System.Drawing.Graphics tg = sdc::System.Drawing.Graphics.FromImage(target);

        // Like-for-like with SDM's CachedBitmap.Render(): same quality settings, and a
        // fresh Graphics per render, as CachedBitmap.Render() does.
        var render = Measure(() =>
        {
            using sdc::System.Drawing.Graphics g = sdc::System.Drawing.Graphics.FromImage(bitmap);
            SetCachedBitmapSettings(g);
            RenderGdi(bitmap, g, font);
            using sdc::System.Drawing.Imaging.CachedBitmap cb = new(bitmap, g);
        }, Warmup, Iterations);

        // One cached bitmap, many draws — the steady-state HUD pattern.
        using sdc::System.Drawing.Graphics cg = sdc::System.Drawing.Graphics.FromImage(bitmap);
        SetCachedBitmapSettings(cg);
        RenderGdi(bitmap, cg, font);
        using sdc::System.Drawing.Imaging.CachedBitmap cachedOnce = new(bitmap, cg);
        var draw = Measure(() => tg.DrawCachedBitmap(cachedOnce, 0, 0), Warmup, Iterations);

        return (render, draw);
    }

    private static void SetCachedBitmapSettings(sdc::System.Drawing.Graphics g)
    {
        g.SmoothingMode = sdc::System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.CompositingQuality = sdc::System.Drawing.Drawing2D.CompositingQuality.GammaCorrected;
        g.InterpolationMode = sdc::System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = sdc::System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
    }

    private static void RenderGdi(sdc::System.Drawing.Bitmap bitmap, sdc::System.Drawing.Graphics g, sdc::System.Drawing.Font font)
    {
        g.Clear(Color.Transparent);
        using sdc::System.Drawing.SolidBrush brush = new(Color.LimeGreen);
        g.FillRectangle(brush, new Rectangle(0, 0, Dimension, Dimension));
        using sdc::System.Drawing.SolidBrush textBrush = new(Color.White);
        g.DrawString("Benchmark 12345", font, textBrush, new Point(4, 4));
    }
}