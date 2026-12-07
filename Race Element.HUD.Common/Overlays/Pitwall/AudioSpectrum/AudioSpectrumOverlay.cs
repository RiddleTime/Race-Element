using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RaceElement.HUD.Common.Overlays.Pitwall.AudioSpectrum;

[Overlay(
    Name = "Audio Spectrum",
    Description = "Visualizes the frequency bands of the audio playing on your main output device and shows the currently playing track.",
    OverlayType = OverlayType.Pitwall,
    OverlayCategory = OverlayCategory.All,
    Authors = ["Reinier Klarenberg"]
)]
internal sealed class AudioSpectrumOverlay(Rectangle rectangle) : CommonAbstractOverlay(rectangle, "Audio Spectrum")
{
    private readonly AudioSpectrumConfiguration _config = new();

    // layout in unscaled design units, the render transform applies the scale factor
    private const int Padding = 8;
    private const int BarWidth = 6;
    private const int BarGap = 2;
    private const int BarAreaHeight = 60;
    private const int TextGap = 4;
    private const float TextFontSize = 10f;
    private const float ScrollSpeed = 40f;
    private const float RepeatGap = 24f;
    private const string ArtistSongSeparator = "  -  ";
    private const string SongAlbumSeparator = "  |  ";
    private static readonly Color TextColor = Color.FromArgb(235, 235, 235);

    private CachedBitmap? _cachedBackground;
    private Bitmap? _barSprite;
    private SpectrumAnalyzer? _analyzer;
    private SpectrumJob? _job;
    private float[]? _previewLevels;

    private Font? _textFont;
    private NowPlayingService? _nowPlaying;
    private CachedBitmap? _textBitmap;
    private NowPlayingInfo? _track;
    private long _scrollStartTimestamp;
    private int _textRowHeight;
    private NowPlayingInfo? _previewInfo;

    public sealed override void SetupPreviewData()
    {
        int bandCount = _config.Spectrum.BandCount;
        _previewLevels = new float[bandCount];

        for (int i = 0; i < bandCount; i++)
        {
            float t = bandCount > 1 ? i / (float)(bandCount - 1) : 0f;
            float level = (float)(0.8 * Math.Exp(-2.5 * t) + 0.18 + 0.1 * Math.Sin(t * 15.0));
            _previewLevels[i] = Math.Clamp(level, 0.05f, 1f);
        }

        _previewInfo = new NowPlayingInfo("Song Title", "Artist Name", "Album Name");
    }

    public sealed override void BeforeStart()
    {
        int bandCount = _config.Spectrum.BandCount;
        int refreshRate = _config.Spectrum.RefreshRate;

        RefreshRateHz = refreshRate;

        _textFont = FontUtil.FontSegoeMono(TextFontSize * Scale);
        _textRowHeight = (int)Math.Ceiling(_textFont.Height / Scale);

        Width = Padding * 2 + bandCount * (BarWidth + BarGap) - BarGap;
        Height = Padding * 2 + BarAreaHeight + TextGap + _textRowHeight;

        BuildBackground();
        BuildBarSprite();

        _analyzer = new SpectrumAnalyzer(bandCount, 1.0 / refreshRate);
        _job = new SpectrumJob(_analyzer)
        {
            IntervalMillis = Math.Max(2, 1000 / refreshRate),
        };

        if (!IsPreviewing)
        {
            _job.Run();

            _nowPlaying = new NowPlayingService();
            _nowPlaying.Start();
        }
    }

    private void BuildBackground()
    {
        int width = (int)(Width * Scale);
        int height = (int)(Height * Scale);
        int rounding = (int)(5 * Scale);

        _cachedBackground = new CachedBitmap(width, height, g =>
        {
            Rectangle panel = new(0, 0, width, height);
            using LinearGradientBrush brush = new(panel, Color.FromArgb(210, 12, 12, 12), Color.FromArgb(150, 26, 26, 26), LinearGradientMode.Vertical);
            g.FillRoundedRectangle(brush, panel, rounding);

            using Pen accent = new(Color.FromArgb(40, 255, 70, 45));
            g.DrawLine(accent, rounding, height - 1, width - rounding, height - 1);
        });
    }

    private void BuildBarSprite()
    {
        int width = (int)(BarWidth * Scale);
        int height = (int)(BarAreaHeight * Scale);

        _barSprite = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using Graphics g = Graphics.FromImage(_barSprite);
        using LinearGradientBrush brush = new(new Rectangle(0, 0, width, height), Color.FromArgb(255, 255, 196, 76), Color.FromArgb(255, 208, 66, 38), LinearGradientMode.Vertical);
        g.FillRectangle(brush, 0, 0, width, height);
    }

    public sealed override void BeforeStop()
    {
        _job?.CancelJoin();
        _analyzer?.Shutdown();
        _job = null;
        _analyzer = null;

        _nowPlaying?.Stop();
        _nowPlaying = null;

        _textBitmap?.Dispose();
        _textBitmap = null;
        _track = null;

        _textFont?.Dispose();
        _textFont = null;

        _cachedBackground?.Dispose();
        _cachedBackground = null;

        _barSprite?.Dispose();
        _barSprite = null;
    }

    public sealed override bool ShouldRender() =>
        _config.Visibility.Visibility switch
        {
            AudioSpectrumConfiguration.VisibilityOption.Always => true,
            AudioSpectrumConfiguration.VisibilityOption.AlwaysWhenGameRuns => GameManager.IsGameRunning,
            _ => base.ShouldRender(),
        };

    public sealed override void Render(Graphics g)
    {
        _cachedBackground?.Draw(g, Width, Height);

        if (IsPreviewing)
            DrawBars(g, _previewLevels);
        else
            DrawBars(g, _analyzer?.Levels);

        DrawNowPlaying(g);
    }

    /// <summary>
    /// Blits the bottom part of the pre-rendered gradient sprite per band, so the render
    /// thread only performs scaled image copies without any spectrum math.
    /// </summary>
    private void DrawBars(Graphics g, float[]? levels)
    {
        if (levels == null || _barSprite == null)
            return;

        int spriteWidth = _barSprite.Width;
        int spriteHeight = _barSprite.Height;

        for (int i = 0; i < levels.Length; i++)
        {
            float level = levels[i];
            if (level <= 0.01f)
                continue;

            int sourceHeight = Math.Max(1, (int)(level * spriteHeight));
            int barHeight = Math.Max(1, (int)(level * BarAreaHeight));

            Rectangle destination = new(Padding + i * (BarWidth + BarGap), Padding + BarAreaHeight - barHeight, BarWidth, barHeight);
            Rectangle source = new(0, spriteHeight - sourceHeight, spriteWidth, sourceHeight);
            g.DrawImage(_barSprite, destination, source, GraphicsUnit.Pixel);
        }
    }

    /// <summary>
    /// Draws the currently playing track below the spectrum. Nothing is drawn when no
    /// media is playing; long text either scrolls horizontally or is shortened to fit.
    /// </summary>
    private void DrawNowPlaying(Graphics g)
    {
        if (_textFont == null || !_config.NowPlaying.ShowText)
            return;

        NowPlayingInfo? info = IsPreviewing ? _previewInfo : _nowPlaying?.Current;
        if (info == null)
            return;

        // Building the text bitmap allocates, so it only happens when the track changes;
        // every frame then just blits the cached result.
        if (info != _track || _textBitmap == null)
        {
            RenderText(BuildTrackText(info));
            _track = info;
        }

        float visibleWidth = Width - Padding * 2;
        int textY = Padding + BarAreaHeight + TextGap;

        CachedBitmap bitmap = _textBitmap!;
        float bitmapWidth = bitmap.Width / Scale;
        int destWidth = (int)Math.Ceiling(bitmapWidth);
        int destHeight = (int)Math.Ceiling(bitmap.Height / Scale);

        if (!_config.NowPlaying.ScrollText || bitmapWidth <= visibleWidth)
        {
            bitmap.Draw(g, Padding, textY, destWidth, destHeight);
            return;
        }

        // Marquee: blit the cached text twice so it wraps around seamlessly. Drawing
        // beyond the overlay bounds is clipped by the offscreen surface automatically.
        float loopWidth = bitmapWidth + RepeatGap;
        float offset = (float)(TimeProvider.System.GetElapsedTime(_scrollStartTimestamp).TotalSeconds * ScrollSpeed) % loopWidth;
        int x = Padding - (int)Math.Round(offset);
        bitmap.Draw(g, x, textY, destWidth, destHeight);

        int secondX = x + (int)Math.Round(loopWidth);
        if (secondX < Padding + visibleWidth)
            bitmap.Draw(g, secondX, textY, destWidth, destHeight);
    }

    /// <summary>
    /// Builds the track text as "Artist  -  Song" and, when the album is enabled,
    /// appends "  |  Album". When scrolling is disabled the text is shortened with
    /// an ellipsis so it fits the visible width.
    /// </summary>
    private string BuildTrackText(NowPlayingInfo info)
    {
        string text = info.Artist.Length > 0
            ? $"{info.Artist}{ArtistSongSeparator}{info.Title}"
            : info.Title;

        if (_config.NowPlaying.ShowAlbum && info.Album.Length > 0)
            text = $"{text}{SongAlbumSeparator}{info.Album}";

        if (!_config.NowPlaying.ScrollText)
            text = TruncateToFit(text, (Width - Padding * 2) * Scale);

        return text;
    }

    /// <summary>
    /// Renders the text into a cached bitmap, only called when the track changes.
    /// </summary>
    private void RenderText(string text)
    {
        _textBitmap?.Dispose();
        _textBitmap = null;

        Font font = _textFont!;
        SizeF size = FontUtil.MeasureString(font, text);
        int width = (int)Math.Ceiling(size.Width) + 2;
        int height = font.Height;

        _textBitmap = new CachedBitmap(width, height, g =>
        {
            using SolidBrush brush = new(TextColor);
            g.DrawString(text, font, brush, PointF.Empty, StringFormat.GenericTypographic);
        });

        _scrollStartTimestamp = TimeProvider.System.GetTimestamp();
    }

    /// <summary>
    /// Shortens the text with an ellipsis until it fits within the given pixel width.
    /// </summary>
    private string TruncateToFit(string text, float maxWidth)
    {
        Font font = _textFont!;
        if (FontUtil.MeasureWidth(font, text) <= maxWidth)
            return text;

        const string ellipsis = "...";
        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int mid = low + (high - low + 1) / 2;
            if (FontUtil.MeasureWidth(font, string.Concat(text.AsSpan(0, mid), ellipsis)) <= maxWidth)
                low = mid;
            else
                high = mid - 1;
        }

        return low > 0 ? text[..low] + ellipsis : string.Empty;
    }
}