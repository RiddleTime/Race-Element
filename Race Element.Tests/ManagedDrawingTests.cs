using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Xunit;

namespace RaceElement.Tests;

/// <summary>
/// Headless smoke tests for the System.Drawing.Managed (SystemDrawing-NT) migration.
/// Verifies the custom CachedBitmap helper and the drawing patterns real HUDs use.
/// </summary>
public class ManagedDrawingTests
{
    [Fact]
    public void CachedBitmap_FillRectangle_DrawsOpaquePixels()
    {
        using RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap cached = new(64, 64, g =>
        {
            g.Clear(Color.Transparent);
            using SolidBrush brush = new(Color.Red);
            g.FillRectangle(brush, new Rectangle(0, 0, 64, 64));
        });

        using Bitmap target = new(64, 64, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(target))
            cached.Draw(g);

        using Bitmap copy = new(target);
        Color center = copy.GetPixel(32, 32);
        Assert.Equal(255, center.R);
        Assert.Equal(255, center.A);
    }

    [Fact]
    public void CachedBitmap_OpacityPath_Blends()
    {
        using RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap cached = new(32, 32, g =>
        {
            g.Clear(Color.Transparent);
            using SolidBrush brush = new(Color.White);
            g.FillRectangle(brush, new Rectangle(0, 0, 32, 32));
        }, opacity: 0.5f);

        using Bitmap target = new(32, 32, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(target))
            cached.Draw(g);

        using Bitmap copy = new(target);
        Color center = copy.GetPixel(16, 16);
        Assert.Equal(255, center.R);            // white stays white
        Assert.InRange(center.A, 100, 160);     // alpha scaled to ~50%
    }

    [Fact]
    public void RoundedRectangle_AndText_Render()
    {
        using Bitmap target = new(128, 64, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(target))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using SolidBrush brush = new(Color.Blue);
            g.FillRoundedRectangle(brush, new Rectangle(0, 0, 128, 64), 8);
            using Font font = new("Arial", 14);
            using SolidBrush textBrush = new(Color.White);
            g.DrawString("Hello", font, textBrush, new Point(4, 20));
        }

        using Bitmap copy = new(target);
        Assert.Equal(255, copy.GetPixel(64, 32).B); // filled blue area
    }

    [Fact]
    public void FontUtil_LoadsPrivateFonts_AndMeasures()
    {
        using Font font = FontUtil.FontSegoeMono(13);
        Assert.NotNull(font);
        SizeF size = FontUtil.MeasureString(font, "12345");
        Assert.True(size.Width > 0);
        Assert.True(size.Height > 0);
    }

    [Fact]
    public void PngRoundTrip_Works()
    {
        using Bitmap source = new(16, 16, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(source))
        {
            using SolidBrush brush = new(Color.Lime);
            g.FillRectangle(brush, new Rectangle(0, 0, 16, 16));
        }

        using MemoryStream stream = new();
        source.Save(stream, ImageFormat.Png);
        stream.Position = 0;

        using Bitmap reloaded = new(stream);
        Assert.Equal(16, reloaded.Width);
        Assert.Equal(255, reloaded.GetPixel(8, 8).G);
    }
}