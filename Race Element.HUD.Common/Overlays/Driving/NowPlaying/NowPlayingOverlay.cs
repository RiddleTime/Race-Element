using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using CachedBitmap = RaceElement.HUD.Overlay.OverlayUtil.CachedBitmap;

namespace RaceElement.HUD.Common.Overlays.Driving.NowPlaying;

[Overlay(
    Name = "Now Playing",
    Description = "Visualizes the frequency bands of the audio playing on your main output device and shows the currently playing track.",
    OverlayType = OverlayType.Drive,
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
    private const int ProgressGap = 2;
    private const float ScrollSpeed = 40f;
    private const float RepeatGap = 24f;
    private const int TextShadowOffsetPx = 1;
    private const string ArtistSongSeparator = "  -  ";
    private const string SongAlbumSeparator = "  |  ";

    // Lowest frequency the visualizer covers; the zone cutoffs are layered on top.
    private const float SpectrumFloorHz = 30f;

    private CachedBitmap? _cachedBackground;
    private Bitmap[]? _zoneBitmaps;
    private BitmapData[]? _zoneData;
    private bool _opaqueZones;
    private byte[] _blitBuffer = [];
    private SpectrumAnalyzer? _analyzer;
    private SpectrumJob? _job;
    private float[]? _previewLevels;
    private PlaybackState? _previewPlayback;

    private Font? _textFont;
    private NowPlayingService? _nowPlaying;
    private CachedBitmap? _textBitmap;
    private NowPlayingInfo? _track;
    private long _scrollStartTimestamp;
    private int _textRowHeight;
    private int _barAreaHeight;
    private int[] _barX = [];
    private int[] _barWidths = [];
    private int[] _barZones = [];
    private int _maxBarWidth;
    private NowPlayingInfo? _previewInfo;
    private CachedBitmap? _progressTrackSprite;
    private CachedBitmap? _progressFillSprite;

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
        _previewPlayback = new PlaybackState(73.5, 210, false, 0);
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

        // The text row and the progress row are only reserved while they are shown; when
        // either is disabled those pixels are handed back to the bar area instead of
        // staying as dead space.
        int textReservedHeight = _config.Text.ShowText ? TextGap + _textRowHeight : 0;
        int progressReservedHeight = _config.Progress.ShowProgress ? ProgressGap + _config.Progress.Height : 0;

        // Enforce minimum sizes so all bands fit with at least MinBarWidth pixels and
        // a minimal bar area remains below the padding and the text row.
        Width = Math.Max(_config.Layout.Width, Padding * 2 + bandCount * (MinBarWidth + BarGap));
        Height = Math.Max(_config.Layout.Height, Padding * 2 + MinBarAreaHeight + textReservedHeight + progressReservedHeight);

        _barAreaHeight = Height - Padding * 2 - textReservedHeight - progressReservedHeight;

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

        AssignZones(bandCount);
        BuildBackground();
        BuildZoneSprites();

        if (_config.Progress.ShowProgress)
            BuildProgressSprites();

        _analyzer = new SpectrumAnalyzer(bandCount, 1.0 / refreshRate, SpectrumFloorHz, _config.Zone.HighCutoffHz, _config.Zone.BandAggregation);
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
            using LinearGradientBrush brush = new(panel, WithOpacity(_config.Background.BgColorTop, _config.Background.BgColorTopOpacity), WithOpacity(_config.Background.BgColorBottom, _config.Background.BgColorBottomOpacity), LinearGradientMode.Vertical);
            g.FillRoundedRectangle(brush, panel, rounding);

            using Pen accent = new(WithOpacity(_config.Background.AccentColor, _config.Background.AccentColorOpacity));
            g.DrawLine(accent, rounding, height - 1, width - rounding, height - 1);
        });
    }

    /// <summary>
    /// Maps every band to a bass, mid or treble zone using the configured cutoffs.
    /// </summary>
    private void AssignZones(int bandCount)
    {
        // Keep the cutoffs ordered: floor < low < mid < high.
        float high = Math.Max(_config.Zone.HighCutoffHz, SpectrumFloorHz * 2f);
        float mid = Math.Clamp(_config.Zone.MidCutoffHz, SpectrumFloorHz * 1.5f, high - 1f);
        float low = Math.Clamp(_config.Zone.LowCutoffHz, SpectrumFloorHz + 1f, mid - 1f);

        _barZones = new int[bandCount];
        for (int i = 0; i < bandCount; i++)
        {
            // Same log spacing the analyzer uses to map bands to frequencies.
            float center = SpectrumFloorHz * MathF.Pow(high / SpectrumFloorHz, (i + 0.5f) / bandCount);
            _barZones[i] = center < low ? 0 : center < mid ? 1 : 2;
        }
    }

    /// <summary>
    /// Pre-renders one three-stop gradient sprite per frequency zone, each with its own
    /// top, middle and baseline color, so every zone keeps the original hot/cold ramp
    /// look while being grouped by bass, mid and treble. The sprites are kept as raw
    /// bitmaps with a read-only lock so opaque bands can be blitted as plain pixel copies.
    /// </summary>
    private void BuildZoneSprites()
    {
        int width = _maxBarWidth;
        int height = _barAreaHeight;

        Color[][] zoneGradients =
        [
            [
                WithOpacity(_config.Colors.BassTopColor, _config.Colors.BassTopOpacity),
                WithOpacity(_config.Colors.BassMiddleColor, _config.Colors.BassMiddleOpacity),
                WithOpacity(_config.Colors.BassBottomColor, _config.Colors.BassBottomOpacity),
            ],
            [
                WithOpacity(_config.Colors.MidTopColor, _config.Colors.MidTopOpacity),
                WithOpacity(_config.Colors.MidMiddleColor, _config.Colors.MidMiddleOpacity),
                WithOpacity(_config.Colors.MidBottomColor, _config.Colors.MidBottomOpacity),
            ],
            [
                WithOpacity(_config.Colors.TrebleTopColor, _config.Colors.TrebleTopOpacity),
                WithOpacity(_config.Colors.TrebleMiddleColor, _config.Colors.TrebleMiddleOpacity),
                WithOpacity(_config.Colors.TrebleBottomColor, _config.Colors.TrebleBottomOpacity),
            ],
        ];
        _zoneBitmaps = new Bitmap[zoneGradients.Length];
        _zoneData = new BitmapData[zoneGradients.Length];
        _blitBuffer = new byte[width * 4];
        _opaqueZones = true;

        for (int zone = 0; zone < zoneGradients.Length; zone++)
        {
            Color[] gradient = zoneGradients[zone];
            _opaqueZones &= gradient[0].A == 255 && gradient[1].A == 255 && gradient[2].A == 255;

            Bitmap sprite = new(width, height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(sprite))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle spriteRect = new(0, 0, width, height);
                using LinearGradientBrush brush = new(spriteRect, gradient[0], gradient[2], LinearGradientMode.Vertical)
                {
                    // Three stops per zone: peak color at the top, baseline color at the
                    // bottom and the middle color at 50%, like the original bar gradient.
                    InterpolationColors = new ColorBlend
                    {
                        Colors = gradient,
                        Positions = [0f, 0.5f, 1f],
                    },
                };
                g.FillRectangle(brush, spriteRect);
            }

            _zoneBitmaps[zone] = sprite;
            _zoneData[zone] = sprite.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        }
    }

    /// <summary>
    /// Applies an opacity value to a color, replacing its alpha channel.
    /// </summary>
    private static Color WithOpacity(Color color, int opacity) => Color.FromArgb(opacity, color.R, color.G, color.B);

    /// <summary>
    /// Pre-renders the progress track and its filled part at the exact window size, so
    /// every frame only blits a 1:1 slice of the fill sprite without resampling, the same
    /// way the spectrum bars reuse <see cref="_barSprite"/>.
    /// </summary>
    private void BuildProgressSprites()
    {
        int width = Width - Padding * 2;
        int height = _config.Progress.Height;
        int rounding = Math.Max(1, height / 2);

        _progressTrackSprite = new CachedBitmap(width, height, g =>
        {
            Rectangle sprite = new(0, 0, width, height);
            using SolidBrush brush = new(WithOpacity(_config.Progress.TrackColor, _config.Progress.TrackOpacity));
            g.FillRoundedRectangle(brush, sprite, rounding);
        });

        _progressFillSprite = new CachedBitmap(width, height, g =>
        {
            Rectangle sprite = new(0, 0, width, height);
            using SolidBrush brush = new(WithOpacity(_config.Progress.FillColor, _config.Progress.FillOpacity));
            g.FillRoundedRectangle(brush, sprite, rounding);
        });
    }

    public sealed override void BeforeStop()
    {
        _job?.Dispose();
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

        if (_zoneBitmaps != null)
        {
            if (_zoneData != null)
                for (int zone = 0; zone < _zoneBitmaps.Length; zone++)
                    _zoneBitmaps[zone].UnlockBits(_zoneData[zone]);
            foreach (Bitmap sprite in _zoneBitmaps)
                sprite?.Dispose();
            _zoneBitmaps = null;
            _zoneData = null;
        }

        _progressTrackSprite?.Dispose();
        _progressTrackSprite = null;

        _progressFillSprite?.Dispose();
        _progressFillSprite = null;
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
        DrawProgress(g);
    }

    /// <summary>
    /// Blits the bottom part of the pre-rendered zone gradient sprite per band. When all
    /// zone colors are fully opaque (the default), each band is an opaque 1:1 pixel copy
    /// through <c>LockBits</c> + <c>Marshal.Copy</c>, which measures ~6x faster than the
    /// source-rect <see cref="Graphics.DrawImage"/> path. Semi-transparent zones fall back
    /// to the blending <see cref="Graphics.DrawImage"/> path so their look is preserved.
    /// </summary>
    private void DrawBars(Graphics g, float[]? levels)
    {
        if (levels == null || _zoneBitmaps == null)
            return;

        int spriteHeight = _barAreaHeight;
        Bitmap? frame = FrameBitmap;

        if (_opaqueZones && frame != null)
        {
            BitmapData dst = frame.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            try
            {
                int bytes = _blitBuffer.Length;
                for (int i = 0; i < levels.Length; i++)
                {
                    float level = levels[i];
                    if (level <= 0.01f)
                        continue;

                    int barHeight = Math.Clamp((int)Math.Round(level * spriteHeight), 1, spriteHeight);
                    int barWidth = _barWidths[i];
                    int x = _barX[i];
                    int y = Padding + spriteHeight - barHeight;

                    BitmapData src = _zoneData![i % 3];
                    for (int row = 0; row < barHeight; row++)
                    {
                        IntPtr sRow = IntPtr.Add(src.Scan0, (spriteHeight - barHeight + row) * src.Stride);
                        IntPtr dRow = IntPtr.Add(dst.Scan0, (y + row) * dst.Stride + x * 4);
                        Marshal.Copy(sRow, _blitBuffer, 0, bytes);
                        Marshal.Copy(_blitBuffer, 0, dRow, bytes);
                    }
                }
            }
            finally
            {
                frame.UnlockBits(dst);
            }
            return;
        }

        // Blending fallback for semi-transparent zone colors.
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
            g.DrawImage(_zoneBitmaps[_barZones[i]], new Rectangle(x, y, barWidth, barHeight), source, GraphicsUnit.Pixel);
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
    /// Draws the playback progress line at the bottom of the HUD by blitting the
    /// pre-rendered sprites. The filled part grows with the track position; the position
    /// is extrapolated from the captured timestamp while the track is playing so the line
    /// moves smoothly between service polls. Nothing is drawn while no track with a known
    /// duration is playing.
    /// </summary>
    private void DrawProgress(Graphics g)
    {
        if (_progressTrackSprite == null || _progressFillSprite == null)
            return;

        PlaybackState? state = IsPreviewing ? _previewPlayback : _nowPlaying?.Playback;
        if (state is null || state.DurationSeconds <= 0)
            return;

        double position = state.PositionSeconds;
        if (state.IsPlaying)
            position += TimeProvider.System.GetElapsedTime(state.CapturedTimestamp).TotalSeconds;

        float fraction = (float)Math.Clamp(position / state.DurationSeconds, 0, 1);

        int height = _progressTrackSprite.Height;
        int width = _progressTrackSprite.Width;
        int x = Padding;
        int y = Height - Padding - height;

        _progressTrackSprite.Draw(g, x, y, width, height);

        int fillWidth = (int)Math.Round(fraction * width);
        if (fillWidth > 0)
            _progressFillSprite.Draw(g, new Rectangle(0, 0, fillWidth, height), x, y, fillWidth, height);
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
        // Room for the drop shadow offset so it is not clipped at the right and bottom edge.
        int shadowOffset = _config.Text.ShowTextShadow ? TextShadowOffsetPx : 0;
        int width = (int)Math.Ceiling(size.Width) + 2 + shadowOffset;
        int height = font.Height + shadowOffset;

        _textBitmap = new CachedBitmap(width, height, g =>
        {
            using SolidBrush brush = new(WithOpacity(_config.Text.TextColor, _config.Text.TextOpacity));

            // The shadow is baked into the same cached bitmap as the text, so every
            // frame still blits it 1:1 without extra drawing.
            if (shadowOffset > 0)
                g.DrawStringWithShadow(text, font, brush, WithOpacity(_config.Text.TextShadowColor, _config.Text.TextShadowOpacity), PointF.Empty, shadowOffset, StringFormat.GenericTypographic);
            else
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