using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using RaceElement.HUD.Overlay.OverlayUtil;
using CachedBitmap = RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap;
using Xunit;
using Xunit.Abstractions;

namespace RaceElement.Tests;

/// <summary>
/// Benchmarks the NowPlaying spectrum-bar blit at realistic geometry
/// (32 bands, ~6 px wide, up to 65 px tall, 260x100 frame) comparing:
///  1. current per-band source-rect DrawImage,
///  2. opaque 1:1 pixel copy via LockBits + Marshal.Copy,
///  3. solid FillRectangle per band.
/// No HUD code is changed; this only measures the options.
/// </summary>
public class NowPlayingBlitBenchmarkTests(ITestOutputHelper output)
{
    private const int Bands = 32;
    private const int FrameWidth = 260;
    private const int FrameHeight = 100;
    private const int Padding = 2;
    private const int BarAreaHeight = 65;
    private const int Frames = 500;
    private const int Warmup = 50;

    private static readonly Color[] ZoneColors = [Color.FromArgb(255, 208, 66, 38), Color.FromArgb(232, 131, 57), Color.FromArgb(255, 196, 76)];

    private readonly int[] _barX = BuildBarX();
    private readonly int[] _barWidth = BuildBarWidth();
    private readonly float[] _levels = new float[Bands];
    private readonly byte[] _clearBuffer = new byte[FrameHeight * FrameWidth * 4];

    private static int[] BuildBarX()
    {
        int available = FrameWidth - Padding * 2;
        int[] x = new int[Bands];
        for (int i = 0; i < Bands; i++)
            x[i] = Padding + (i * available) / Bands;
        return x;
    }

    private static int[] BuildBarWidth()
    {
        int available = FrameWidth - Padding * 2;
        int[] w = new int[Bands];
        for (int i = 0; i < Bands; i++)
        {
            int slotStart = Padding + (i * available) / Bands;
            int slotEnd = Padding + ((i + 1) * available) / Bands;
            w[i] = Math.Max(2, slotEnd - slotStart - 2);
        }
        return w;
    }

    [Fact]
    public void MeasureBarBlitOptions()
    {
        double current = MeasureSourceRectDrawImage();
        double lockBits = MeasureLockBitsCopy();
        double fill = MeasureSolidFill();
        double blit = MeasureCachedBitmapBlit();

        output.WriteLine($"Per-band source-rect DrawImage (old path):    {current:F4} ms/frame");
        output.WriteLine($"Opaque LockBits pixel copy:                   {lockBits:F4} ms/frame");
        output.WriteLine($"Solid FillRectangle per band:                 {fill:F4} ms/frame");
        output.WriteLine($"CachedBitmap.Blit (shipped integrated path):  {blit:F4} ms/frame");
        Assert.True(current > 0 && lockBits > 0 && fill > 0 && blit > 0);
    }

    private double MeasureCachedBitmapBlit()
    {
        CachedBitmap[] sprites = new CachedBitmap[3];
        for (int z = 0; z < 3; z++)
            sprites[z] = new CachedBitmap(6, BarAreaHeight, g =>
            {
                using SolidBrush brush = new(ZoneColors[z]);
                g.FillRectangle(brush, new Rectangle(0, 0, 6, BarAreaHeight));
            });

        using Bitmap frame = new(FrameWidth, FrameHeight, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(frame);

        for (int f = 0; f < Warmup; f++) BlitFrame(sprites, frame, g, f);

        Stopwatch sw = Stopwatch.StartNew();
        for (int f = 0; f < Frames; f++) BlitFrame(sprites, frame, g, f);
        sw.Stop();
        double ms = sw.Elapsed.TotalMilliseconds / Frames;

        foreach (CachedBitmap s in sprites) s.Dispose();
        return ms;
    }

    private void BlitFrame(CachedBitmap[] sprites, Bitmap frame, Graphics g, int f)
    {
        SetLevels(f);
        g.Clear(Color.Transparent);
        for (int i = 0; i < Bands; i++)
        {
            int barHeight = Math.Clamp((int)Math.Round(_levels[i] * BarAreaHeight), 1, BarAreaHeight);
            sprites[i % 3].Blit(frame, new Rectangle(0, BarAreaHeight - barHeight, _barWidth[i], barHeight), _barX[i], Padding + BarAreaHeight - barHeight, _barWidth[i], barHeight);
        }
    }

    private void SetLevels(int frame)
    {
        for (int i = 0; i < Bands; i++)
            _levels[i] = ((i * 7 + frame * 13) % 101) / 100f;
    }

    private static Bitmap[] BuildZoneBitmaps()
    {
        Bitmap[] zones = new Bitmap[3];
        for (int z = 0; z < 3; z++)
        {
            zones[z] = new Bitmap(6, BarAreaHeight, PixelFormat.Format32bppPArgb);
            using Graphics g = Graphics.FromImage(zones[z]);
            using SolidBrush brush = new(ZoneColors[z]);
            g.FillRectangle(brush, new Rectangle(0, 0, 6, BarAreaHeight));
        }
        return zones;
    }

    private double MeasureSourceRectDrawImage()
    {
        Bitmap[] zones = BuildZoneBitmaps();
        using Bitmap frame = new(FrameWidth, FrameHeight, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(frame);

        for (int f = 0; f < Warmup; f++) DrawFrameSourceRect(zones, g, f);

        Stopwatch sw = Stopwatch.StartNew();
        for (int f = 0; f < Frames; f++) DrawFrameSourceRect(zones, g, f);
        sw.Stop();
        double ms = sw.Elapsed.TotalMilliseconds / Frames;
        foreach (Bitmap z in zones) z.Dispose();
        return ms;
    }

    private void DrawFrameSourceRect(Bitmap[] zones, Graphics g, int frame)
    {
        SetLevels(frame);
        g.Clear(Color.Transparent);
        for (int i = 0; i < Bands; i++)
        {
            int barHeight = Math.Clamp((int)Math.Round(_levels[i] * BarAreaHeight), 1, BarAreaHeight);
            int x = _barX[i];
            int y = Padding + BarAreaHeight - barHeight;
            g.DrawImage(zones[i % 3], new Rectangle(x, y, _barWidth[i], barHeight), new Rectangle(0, BarAreaHeight - barHeight, _barWidth[i], barHeight), GraphicsUnit.Pixel);
        }
    }

    private double MeasureLockBitsCopy()
    {
        Bitmap[] zones = BuildZoneBitmaps();
        BitmapData[] src = new BitmapData[3];
        for (int z = 0; z < 3; z++)
            src[z] = zones[z].LockBits(new Rectangle(0, 0, 6, BarAreaHeight), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);

        using Bitmap frame = new(FrameWidth, FrameHeight, PixelFormat.Format32bppPArgb);
        BitmapData dst = frame.LockBits(new Rectangle(0, 0, FrameWidth, FrameHeight), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        byte[] buffer = new byte[6 * 4];

        for (int f = 0; f < Warmup; f++) CopyFrame(zones, src, dst, buffer, f);

        Stopwatch sw = Stopwatch.StartNew();
        for (int f = 0; f < Frames; f++) CopyFrame(zones, src, dst, buffer, f);
        sw.Stop();
        double ms = sw.Elapsed.TotalMilliseconds / Frames;

        frame.UnlockBits(dst);
        for (int z = 0; z < 3; z++)
        {
            zones[z].UnlockBits(src[z]);
            zones[z].Dispose();
        }
        return ms;
    }

    private void CopyFrame(Bitmap[] zones, BitmapData[] src, BitmapData dst, byte[] buffer, int frame)
    {
        SetLevels(frame);
        // Clear the frame once per frame: zero-fill + one bulk copy (stride == width*4 for PArgb).
        Array.Clear(_clearBuffer, 0, _clearBuffer.Length);
        Marshal.Copy(_clearBuffer, 0, dst.Scan0, _clearBuffer.Length);

        for (int i = 0; i < Bands; i++)
        {
            int barHeight = Math.Clamp((int)Math.Round(_levels[i] * BarAreaHeight), 1, BarAreaHeight);
            int x = _barX[i];
            int y = Padding + BarAreaHeight - barHeight;
            BitmapData s = src[i % 3];

            for (int row = 0; row < barHeight; row++)
            {
                IntPtr sRow = IntPtr.Add(s.Scan0, (BarAreaHeight - barHeight + row) * s.Stride);
                IntPtr dRow = IntPtr.Add(dst.Scan0, (y + row) * dst.Stride + x * 4);
                Marshal.Copy(sRow, buffer, 0, _barWidth[i] * 4);
                Marshal.Copy(buffer, 0, dRow, _barWidth[i] * 4);
            }
        }
    }

    private double MeasureSolidFill()
    {
        using Bitmap frame = new(FrameWidth, FrameHeight, PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(frame);
        SolidBrush[] brushes = [new(ZoneColors[0]), new(ZoneColors[1]), new(ZoneColors[2])];

        for (int f = 0; f < Warmup; f++) FillFrame(g, brushes, f);

        Stopwatch sw = Stopwatch.StartNew();
        for (int f = 0; f < Frames; f++) FillFrame(g, brushes, f);
        sw.Stop();
        double ms = sw.Elapsed.TotalMilliseconds / Frames;
        foreach (SolidBrush b in brushes) b.Dispose();
        return ms;
    }

    private void FillFrame(Graphics g, SolidBrush[] brushes, int frame)
    {
        SetLevels(frame);
        g.Clear(Color.Transparent);
        for (int i = 0; i < Bands; i++)
        {
            int barHeight = Math.Clamp((int)Math.Round(_levels[i] * BarAreaHeight), 1, BarAreaHeight);
            g.FillRectangle(brushes[i % 3], new Rectangle(_barX[i], Padding + BarAreaHeight - barHeight, _barWidth[i], barHeight));
        }
    }
}