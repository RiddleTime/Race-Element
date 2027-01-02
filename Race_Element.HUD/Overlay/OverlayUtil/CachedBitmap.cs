using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace RaceElement.HUD.Overlay.OverlayUtil;

public sealed class CachedBitmap : IDisposable
{
    private readonly System.Threading.Lock _lockObj = new();
    public int Width { get; init; }
    public int Height { get; init; }
    public float Opacity { get; set; }
    public delegate void Renderer(Graphics g);

    private Bitmap _bitmap;
    private Renderer _renderer;
    private System.Drawing.Imaging.CachedBitmap _internalCachedBitmap;
    private BitmapData _sourceData;
    private byte[] _blitBuffer = [];

    // Bytes per pixel for the Format32bppPArgb buffers used by the blit paths.
    private const int BytesPerPixel = 4;

    /// <summary>
    /// Creates a cached bitmap using the given renderer
    /// </summary>
    /// <param name="width">The Width of the bitmap</param>
    /// <param name="height">The Height of the bitmap</param>
    /// <param name="renderer">The render function</param>
    /// <param name="preRender">Default true, calls the renderer delegate</param>
    public CachedBitmap(int width, int height, Renderer renderer, float opacity = 1.0f, bool preRender = true)
    {
        this.Width = width;
        this.Height = height;
        this.Opacity = opacity;
        _renderer = renderer;

        if (preRender)
            Render();
    }

    /// <summary>
    /// Sets the renderer
    /// </summary>
    /// <param name="renderer">The render function</param>
    /// <param name="render">Default true, calls the renderer delegate</param>
    public void SetRenderer(Renderer renderer, bool render = true)
    {
        lock (_lockObj)
        {
            if (_renderer == renderer)
                return;

            _renderer = renderer;
        }

        if (render)
            Render();
    }

    public void Render()
    {
        lock (_lockObj)
        {
            _bitmap ??= new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            _internalCachedBitmap?.Dispose();

            using Graphics g = Graphics.FromImage(_bitmap);
            g.Clear(Color.Transparent);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.CompositingQuality = CompositingQuality.GammaCorrected;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            _renderer(g);

            _internalCachedBitmap = new(_bitmap, g);
        }
    }

    public void Draw(Graphics g)
    {
        Draw(g, 0, 0, Width, Height);
    }

    public void Draw(Graphics g, Point p)
    {
        Draw(g, p.X, p.Y, Width, Height);
    }

    public void Draw(Graphics g, int width, int height)
    {
        Draw(g, 0, 0, width, height);
    }

    public void Draw(Graphics g, int x, int y, int width, int height)
    {
        if (g == null || _bitmap == null)
            return;

        lock (_lockObj)
        {
            if (Opacity < 1f)
            {
                ColorMatrix colormatrix = new() { Matrix33 = Opacity };
                using ImageAttributes imgAttribute = new();
                imgAttribute.SetColorMatrix(colormatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                g.DrawImage(_bitmap, new Rectangle(x, y, width, height), 0, 0, Width, Height, GraphicsUnit.Pixel, imgAttribute);
            }
            else
            {
                if (g.Transform.IsIdentity && width == Width && height == Height)
                    g.DrawCachedBitmap(_internalCachedBitmap, x, y);
                else
                    g.DrawImage(_bitmap, new Rectangle(x, y, width, height));
            }
        }
    }

    /// <summary>
    /// Draws the given region of the bitmap into the destination rectangle.
    /// </summary>
    public void Draw(Graphics g, Rectangle source, int x, int y, int width, int height)
    {
        if (g == null || _bitmap == null)
            return;

        lock (_lockObj)
        {
            if (Opacity < 1f)
            {
                ColorMatrix colormatrix = new() { Matrix33 = Opacity };
                using ImageAttributes imgAttribute = new();
                imgAttribute.SetColorMatrix(colormatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                g.DrawImage(_bitmap, new Rectangle(x, y, width, height), source.X, source.Y, source.Width, source.Height, GraphicsUnit.Pixel, imgAttribute);
            }
            else
            {
                g.DrawImage(_bitmap, new Rectangle(x, y, width, height), source, GraphicsUnit.Pixel);
            }
        }
    }

    /// <summary>
    /// Blits a region of the cached bitmap into a destination bitmap as a raw pixel copy
    /// when the blit is opaque and 1:1 (no scaling, no alpha blending). Falls back to the
    /// normal <see cref="Graphics.DrawImage"/> path otherwise, so callers can always use
    /// this method without checking conditions themselves. The source is locked once,
    /// lazily, and stays locked until <see cref="Dispose"/>.
    /// </summary>
    /// <param name="dest">The destination bitmap (e.g. the floating window's frame).</param>
    /// <param name="source">The source rectangle within this bitmap.</param>
    /// <param name="x">Destination top-left x.</param>
    /// <param name="y">Destination top-left y.</param>
    /// <param name="width">Destination width; must equal source width for the fast path.</param>
    /// <param name="height">Destination height; must equal source height for the fast path.</param>
    public void Blit(Bitmap dest, Rectangle source, int x, int y, int width, int height)
    {
        if (dest == null || _bitmap == null)
            return;

        lock (_lockObj)
        {
            bool fastPath = Opacity >= 1f
                && width == source.Width && height == source.Height
                && source.X >= 0 && source.Y >= 0
                && source.Right <= Width && source.Bottom <= Height
                && x >= 0 && y >= 0
                && x + width <= dest.Width && y + height <= dest.Height
                && dest.PixelFormat == PixelFormat.Format32bppPArgb;

            if (!fastPath)
            {
                using Graphics g = Graphics.FromImage(dest);
                Draw(g, source, x, y, width, height);
                return;
            }

            _sourceData ??= _bitmap.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);

            BitmapData dst = dest.LockBits(new Rectangle(0, 0, dest.Width, dest.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            try
            {
                int bytes = source.Width * BytesPerPixel;
                if (_blitBuffer.Length < bytes)
                    _blitBuffer = new byte[bytes];
                for (int row = 0; row < source.Height; row++)
                {
                    IntPtr sRow = IntPtr.Add(_sourceData.Scan0, (source.Y + row) * _sourceData.Stride + source.X * BytesPerPixel);
                    IntPtr dRow = IntPtr.Add(dst.Scan0, (y + row) * dst.Stride + x * BytesPerPixel);
                    System.Runtime.InteropServices.Marshal.Copy(sRow, _blitBuffer, 0, bytes);
                    System.Runtime.InteropServices.Marshal.Copy(_blitBuffer, 0, dRow, bytes);
                }
            }
            finally
            {
                dest.UnlockBits(dst);
            }
        }
    }

    /// <summary>
    /// Blits a region into a destination that the caller has already locked, so many blits
    /// can share a single lock/unlock per frame. The source is locked lazily and stays
    /// locked until <see cref="Dispose"/>. The caller must ensure the fast-path conditions
    /// itself: opaque sprite, 1:1 scale and fully within the destination bounds.
    /// </summary>
    public void BlitLocked(BitmapData dest, Rectangle source, int x, int y)
    {
        if (dest == null || _bitmap == null)
            return;

        lock (_lockObj)
        {
            _sourceData ??= _bitmap.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);

            int bytes = source.Width * BytesPerPixel;
            if (_blitBuffer.Length < bytes)
                _blitBuffer = new byte[bytes];

            for (int row = 0; row < source.Height; row++)
            {
                IntPtr sRow = IntPtr.Add(_sourceData.Scan0, (source.Y + row) * _sourceData.Stride + source.X * BytesPerPixel);
                IntPtr dRow = IntPtr.Add(dest.Scan0, (y + row) * dest.Stride + x * BytesPerPixel);
                System.Runtime.InteropServices.Marshal.Copy(sRow, _blitBuffer, 0, bytes);
                System.Runtime.InteropServices.Marshal.Copy(_blitBuffer, 0, dRow, bytes);
            }
        }
    }

    public void Dispose()
    {
        lock (_lockObj)
        {
            if (_sourceData != null && _bitmap != null)
                _bitmap.UnlockBits(_sourceData);
            _sourceData = null;
            _bitmap?.Dispose();
            _internalCachedBitmap?.Dispose();
        }
        GC.SuppressFinalize(this);
    }
}
