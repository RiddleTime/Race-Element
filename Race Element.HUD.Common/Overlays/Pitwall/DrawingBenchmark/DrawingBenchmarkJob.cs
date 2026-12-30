using RaceElement.Core.Jobs.Loop;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace RaceElement.HUD.Common.Overlays.Pitwall.DrawingBenchmark;

/// <summary>
/// Renders one benchmark frame off-screen per tick and times it.
/// Exercises the patterns real HUDs use: CachedBitmap layers, dynamic text,
/// rounded rectangles, paths, alpha blending and anti-aliasing.
/// </summary>
internal sealed class DrawingBenchmarkJob(int elementCount, int complexityPerElement, int dimension) : AbstractLoopJob
{
    public ConcurrentBag<double> FrameTimesMs = [];
    public int Frames => _frames;

    private int _frames;
    private RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap? _chrome;
    private SolidBrush? _fillBrush;
    private SolidBrush? _alphaBrush;
    private Pen? _pen;
    private Font? _font;

    public override void BeforeRun()
    {
        _fillBrush = new(Color.FromArgb(200, Color.LimeGreen));
        _alphaBrush = new(Color.FromArgb(80, Color.OrangeRed));
        _pen = new(Color.FromArgb(160, Color.White), 1);
        _font = FontUtil.FontSegoeMono(12);

        // Static chrome pre-rendered once through the CachedBitmap helper.
        _chrome = new RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap(dimension, dimension, g =>
        {
            g.Clear(Color.Transparent);
            using SolidBrush background = new(Color.FromArgb(120, Color.Black));
            g.FillRoundedRectangle(background, new Rectangle(0, 0, dimension, dimension), 6);
            using Pen border = new(Color.FromArgb(160, Color.White), 1);
            g.DrawRoundedRectangle(border, new Rectangle(0, 0, dimension - 1, dimension - 1), 6);
        });
    }

    public override void AfterCancel()
    {
        _chrome?.Dispose();
        _fillBrush?.Dispose();
        _alphaBrush?.Dispose();
        _pen?.Dispose();
        _font?.Dispose();
    }

    public override void RunAction()
    {
        using Bitmap frame = new(dimension, dimension, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(frame);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.CompositingQuality = CompositingQuality.GammaCorrected;

        Stopwatch stopwatch = Stopwatch.StartNew();
        RenderFrame(g);
        stopwatch.Stop();

        FrameTimesMs.Add(stopwatch.Elapsed.TotalMilliseconds);
        _frames++;
    }

    private void RenderFrame(Graphics g)
    {
        g.Clear(Color.Transparent);

        // Cached layer (DrawCachedBitmap fast path).
        _chrome?.Draw(g);

        // Dynamic element grid.
        int columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(elementCount)));
        int cellSize = Math.Max(2, (dimension - 8) / columns);

        for (int i = 0; i < elementCount; i++)
        {
            int x = 4 + (i % columns) * cellSize;
            int y = 4 + (i / columns) * cellSize;
            Brush brush = i % 2 == 0 ? _fillBrush : _alphaBrush;

            for (int c = 0; c < complexityPerElement; c++)
            {
                int size = Math.Max(2, cellSize - 2 - c * 2);
                g.FillRoundedRectangle(brush, new Rectangle(x, y, size, size), 2);
            }

            g.DrawString($"{i}", _font, Brushes.White, new Point(x, y));
        }

        // Anti-aliased path layer.
        using GraphicsPath path = new();
        path.AddEllipse(2, 2, dimension - 4, dimension - 4);
        g.DrawPath(_pen, path);
    }
}