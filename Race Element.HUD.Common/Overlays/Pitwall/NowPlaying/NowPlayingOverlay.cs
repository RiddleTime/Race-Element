using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RaceElement.HUD.Common.Overlays.Pitwall.NowPlaying;

[Overlay(
    Name = "Now Playing",
    Description = "Visualizes the frequency bands of the audio playing on your main output device and shows the currently playing track.",
    OverlayType = OverlayType.Pitwall,
    OverlayCategory = OverlayCategory.All,
    Authors = ["Reinier Klarenberg"]
)]
internal sealed class NowPlayingOverlay(Rectangle rectangle) : CommonAbstractOverlay(rectangle, "Now Playing")
{
    private readonly NowPlayingConfiguration _config = new();

    // layout in device pixels; this HUD does not rescale, so there is no design-unit conversion
    private const int Padding = 2;
    private const int BarGap = 2;
    private const int MinBarWidth = 2;
    private const int MinBarAreaHeight = 10;
    private const int TextGap = 4;
    private const float ScrollSpeed = 40f;
    private const float RepeatGap = 24f;
    private const string ArtistSongSeparator = "  -  ";
    private const string SongAlbumSeparator = "  |  ";

    private CachedBitmap? _cachedBackground;
    private CachedBitmap? _barSprite;
    private SpectrumAnalyzer? _analyzer;
    private SpectrumJob? _job;
    private float[]? _previewLevels;

    private Font? _textFont;
    private NowPlayingService? _nowPlaying;
    private CachedBitmap? _textBitmap;
    private NowPlayingInfo? _track;
    private long _scrollStartTimestamp;
    private int _textRowHeight;
    private int _barAreaHeight;
    private int[] _barX = [];
    private int[] _barWidths = [];
    private int _maxBarWidth;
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

        _textFont = _config.Font.FontFamily switch
        {
            NowPlayingConfiguration.FontFamilyConfig.Conthrax => FontUtil.FontConthrax(_config.Font.Size),
            NowPlayingConfiguration.FontFamilyConfig.Orbitron => FontUtil.FontOrbitron(_config.Font.Size),
            NowPlayingConfiguration.FontFamilyConfig.Roboto => FontUtil.FontRoboto(_config.Font.Size),
            _ => FontUtil.FontSegoeMono(_config.Font.Size),
        };
        _textRowHeight = _textFont.Height;

        // The text row and its gap are only reserved while the text is shown; when it
        // is disabled those pixels are handed back to the bar area instead of staying
        // as dead space.
        int textReservedHeight = _config.Text.ShowText ? TextGap + _textRowHeight : 0;

        // Enforce minimum sizes so all bands fit with at least MinBarWidth pixels and
        // a minimal bar area remains below the padding and the text row.
        Width = Math.Max(_config.Layout.Width, Padding * 2 + bandCount * (MinBarWidth + BarGap));
        Height = Math.Max(_config.Layout.Height, Padding * 2 + MinBarAreaHeight + textReservedHeight);

        _barAreaHeight = Height - Padding * 2 - textReservedHeight;

        // Spread the bands evenly across the full available width: slot boundaries are
        // integer-rounded so leftover pixels are distributed over the slots instead of
        // being left as dead side margins. Positions and widths are whole pixels, so
        // every blit below maps source pixels to destination pixels one-to-one.
        int available = Width - Padding * 2;
        _barX = new int[bandCount];
        _barWidths = new int[bandCount];
        _maxBarWidth = 0;
        for (int i = 0; i < bandCount; i++)
        {
            int slotStart = Padding + (i * available) / bandCount;
            int slotEnd = Padding + ((i + 1) * available) / bandCount;
            _barX[i] = slotStart;
            _barWidths[i] = Math.Max(MinBarWidth, slotEnd - slotStart - BarGap);
            _maxBarWidth = Math.Max(_maxBarWidth, _barWidths[i]);
        }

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
        if (!_config.Background.ShowBackground)
            return;

        int width = Width;
        int height = Height;
        int rounding = 5;

        _cachedBackground = new CachedBitmap(width, height, g =>
        {
            Rectangle panel = new(0, 0, width, height);
            using LinearGradientBrush brush = new(panel, _config.Background.BackgroundColorTop, _config.Background.BackgroundColorBottom, LinearGradientMode.Vertical);
            g.FillRoundedRectangle(brush, panel, rounding);

            using Pen accent = new(_config.Background.AccentColor);
            g.DrawLine(accent, rounding, height - 1, width - rounding, height - 1);
        });
    }

    private void BuildBarSprite()
    {
        int width = _maxBarWidth;
        int height = _barAreaHeight;

        // The framework CachedBitmap renders with anti-aliasing and high quality
        // interpolation, so the gradient matches the background and text bitmaps.
        _barSprite = new CachedBitmap(width, height, g =>
        {
            Rectangle sprite = new(0, 0, width, height);
            using LinearGradientBrush brush = new(sprite, _config.Colors.BarColorTop, _config.Colors.BarColorBottom, LinearGradientMode.Vertical)
            {
                // Three stops so a hot/cold ramp can be built: peak color at the top,
                // baseline color at the bottom and the middle color at 50%. With the
                // default colors this still renders as the original two color blend.
                InterpolationColors = new ColorBlend
                {
                    Colors = [_config.Colors.BarColorTop, _config.Colors.BarColorMiddle, _config.Colors.BarColorBottom],
                    Positions = [0f, 0.5f, 1f],
                },
            };
            g.FillRectangle(brush, sprite);
        });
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
            NowPlayingConfiguration.VisibilityOption.Always => true,
            NowPlayingConfiguration.VisibilityOption.AlwaysWhenGameRuns => GameManager.IsGameRunning,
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
    /// Blits the bottom part of the pre-rendered gradient sprite per band. Source and
    /// destination rectangles have identical pixel dimensions, so every blit is a 1:1
    /// copy without resampling.
    /// </summary>
    private void DrawBars(Graphics g, float[]? levels)
    {
        if (levels == null || _barSprite == null)
            return;

        int spriteHeight = _barSprite.Height;

        for (int i = 0; i < levels.Length; i++)
        {
            float level = levels[i];
            if (level <= 0.01f)
                continue;

            int barHeight = Math.Clamp((int)Math.Round(level * spriteHeight), 1, spriteHeight);
            int barWidth = _barWidths[i];
            int x = _barX[i];
            int y = Padding + spriteHeight - barHeight;

            Rectangle source = new(0, spriteHeight - barHeight, barWidth, barHeight);
            _barSprite.Draw(g, source, x, y, barWidth, barHeight);
        }
    }

    /// <summary>
    /// Draws the currently playing track below the spectrum. Nothing is drawn when no
    /// media is playing; long text either scrolls horizontally or is shortened to fit.
    /// </summary>
    private void DrawNowPlaying(Graphics g)
    {
        if (_textFont == null || !_config.Text.ShowText)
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
        int textY = Padding + _barAreaHeight + TextGap;

        CachedBitmap bitmap = _textBitmap!;

        // Identity transform plus exact bitmap size lets the cached bitmap blit
        // through the framework's pixel-perfect fast path.
        if (!_config.Text.ScrollText || bitmap.Width <= visibleWidth)
        {
            bitmap.Draw(g, Padding, textY, bitmap.Width, bitmap.Height);
            return;
        }

        // Marquee: blit the cached text twice so it wraps around seamlessly. Drawing
        // beyond the overlay bounds is clipped by the offscreen surface automatically.
        float loopWidth = bitmap.Width + RepeatGap;
        float offset = (float)(TimeProvider.System.GetElapsedTime(_scrollStartTimestamp).TotalSeconds * ScrollSpeed) % loopWidth;
        int x = Padding - (int)Math.Round(offset);
        bitmap.Draw(g, x, textY, bitmap.Width, bitmap.Height);

        int secondX = x + (int)Math.Round(loopWidth);
        if (secondX < Padding + visibleWidth)
            bitmap.Draw(g, secondX, textY, bitmap.Width, bitmap.Height);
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

        if (_config.Text.ShowAlbum && info.Album.Length > 0)
            text = $"{text}{SongAlbumSeparator}{info.Album}";

        if (!_config.Text.ScrollText)
            text = TruncateToFit(text, Width - Padding * 2);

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
            using SolidBrush brush = new(_config.Text.TextColor);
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