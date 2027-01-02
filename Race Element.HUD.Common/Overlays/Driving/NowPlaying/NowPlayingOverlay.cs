using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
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

    // State is grouped by concern instead of one flat field list.
    private readonly SpectrumState _spectrum = new();
    private readonly TextState _text = new();
    private readonly ProgressState _progress = new();
    private CachedBitmap? _cachedBackground;

    /// <summary>Spectrum analyzer, band layout and zone sprites.</summary>
    private sealed class SpectrumState
    {
        public SpectrumAnalyzer? Analyzer;
        public SpectrumJob? Job;
        public float[]? PreviewLevels;
        public int BarAreaHeight;
        public int[] BarX = [];
        public int[] BarWidths = [];
        public int[] BarZones = [];
        public int MaxBarWidth;
        public CachedBitmap[]? ZoneSprites;
        public bool OpaqueZones;
    }

    /// <summary>Track text service, font and cached text bitmap.</summary>
    private sealed class TextState
    {
        public Font? Font;
        public NowPlayingService? Service;
        public CachedBitmap? Bitmap;
        public NowPlayingInfo? Track;
        public NowPlayingInfo? PreviewInfo;
        public long ScrollStartTimestamp;
        public int RowHeight;
        public string CurrentText = string.Empty;
        public int CurrentShadowOffset;
        public CachedBitmap.Renderer? Renderer;
    }

    /// <summary>Pre-rendered progress track and fill sprites.</summary>
    private sealed class ProgressState
    {
        public CachedBitmap? TrackSprite;
        public CachedBitmap? FillSprite;
        public PlaybackState? PreviewPlayback;
    }

    public sealed override void SetupPreviewData()
    {
        int bandCount = _config.Spectrum.BandCount;
        _spectrum.PreviewLevels = new float[bandCount];

        for (int i = 0; i < bandCount; i++)
        {
            float t = bandCount > 1 ? i / (float)(bandCount - 1) : 0f;
            float level = (float)(0.8 * Math.Exp(-2.5 * t) + 0.18 + 0.1 * Math.Sin(t * 15.0));
            _spectrum.PreviewLevels[i] = Math.Clamp(level, 0.05f, 1f);
        }

        _text.PreviewInfo = new NowPlayingInfo("Song Title", "Artist Name", "Album Name");
        _progress.PreviewPlayback = new PlaybackState(73.5, 210, false, 0);
    }

    public sealed override void BeforeStart()
    {
        int bandCount = _config.Spectrum.BandCount;
        int refreshRate = _config.Spectrum.RefreshRate;

        RefreshRateHz = refreshRate;

        _text.Font = _config.Font.FontFamily switch
        {
            NowPlayingConfiguration.FontFamilyConfig.Conthrax => FontUtil.FontConthrax(_config.Font.Size),
            NowPlayingConfiguration.FontFamilyConfig.Orbitron => FontUtil.FontOrbitron(_config.Font.Size),
            NowPlayingConfiguration.FontFamilyConfig.Roboto => FontUtil.FontRoboto(_config.Font.Size),
            _ => FontUtil.FontSegoeMono(_config.Font.Size),
        };
        _text.RowHeight = _text.Font.Height;

        // One cached renderer delegate so a track change allocates no closure; it reads
        // the current text and shadow offset from state instead of capturing them.
        _text.Renderer = g =>
        {
            using SolidBrush brush = new(WithOpacity(_config.Text.TextColor, _config.Text.TextOpacity));

            // The shadow is baked into the same cached bitmap as the text, so every
            // frame still blits it 1:1 without extra drawing.
            if (_text.CurrentShadowOffset > 0)
                g.DrawStringWithShadow(_text.CurrentText, _text.Font!, brush, WithOpacity(_config.Text.TextShadowColor, _config.Text.TextShadowOpacity), PointF.Empty, _text.CurrentShadowOffset, StringFormat.GenericTypographic);
            else
                g.DrawString(_text.CurrentText, _text.Font!, brush, PointF.Empty, StringFormat.GenericTypographic);
        };

        // The text row and the progress row are only reserved while they are shown; when
        // either is disabled those pixels are handed back to the bar area instead of
        // staying as dead space.
        int textReservedHeight = _config.Text.ShowText ? TextGap + _text.RowHeight : 0;
        int progressReservedHeight = _config.Progress.ShowProgress ? ProgressGap + _config.Progress.Height : 0;

        // Enforce minimum sizes so all bands fit with at least MinBarWidth pixels and
        // a minimal bar area remains below the padding and the text row.
        Width = Math.Max(_config.Layout.Width, Padding * 2 + bandCount * (MinBarWidth + BarGap));
        Height = Math.Max(_config.Layout.Height, Padding * 2 + MinBarAreaHeight + textReservedHeight + progressReservedHeight);

        _spectrum.BarAreaHeight = Height - Padding * 2 - textReservedHeight - progressReservedHeight;

        // Spread the bands evenly across the full available width: slot boundaries are
        // integer-rounded so leftover pixels are distributed over the slots instead of
        // being left as dead side margins. Positions and widths are whole pixels, so
        // every blit below maps source pixels to destination pixels one-to-one.
        int available = Width - Padding * 2;
        _spectrum.BarX = new int[bandCount];
        _spectrum.BarWidths = new int[bandCount];
        _spectrum.MaxBarWidth = 0;
        for (int i = 0; i < bandCount; i++)
        {
            int slotStart = Padding + (i * available) / bandCount;
            int slotEnd = Padding + ((i + 1) * available) / bandCount;
            _spectrum.BarX[i] = slotStart;
            _spectrum.BarWidths[i] = Math.Max(MinBarWidth, slotEnd - slotStart - BarGap);
            _spectrum.MaxBarWidth = Math.Max(_spectrum.MaxBarWidth, _spectrum.BarWidths[i]);
        }

        AssignZones(bandCount);
        BuildBackground();
        BuildZoneSprites();

        if (_config.Progress.ShowProgress)
            BuildProgressSprites();

        _spectrum.Analyzer = new SpectrumAnalyzer(bandCount, 1.0 / refreshRate, SpectrumFloorHz, _config.Zone.HighCutoffHz, _config.Zone.BandAggregation);
        _spectrum.Job = new SpectrumJob(_spectrum.Analyzer)
        {
            IntervalMillis = Math.Max(2, 1000 / refreshRate),
        };

        if (!IsPreviewing)
        {
            _spectrum.Job.Run();

            _text.Service = new NowPlayingService();
            _text.Service.Start();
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

        _spectrum.BarZones = new int[bandCount];
        for (int i = 0; i < bandCount; i++)
        {
            // Same log spacing the analyzer uses to map bands to frequencies.
            float center = SpectrumFloorHz * MathF.Pow(high / SpectrumFloorHz, (i + 0.5f) / bandCount);
            _spectrum.BarZones[i] = center < low ? 0 : center < mid ? 1 : 2;
        }
    }

    /// <summary>
    /// Pre-renders one three-stop gradient sprite per frequency zone, each with its own
    /// top, middle and baseline color, so every zone keeps the original hot/cold ramp
    /// look while being grouped by bass, mid and treble.
    /// </summary>
    private void BuildZoneSprites()
    {
        int width = _spectrum.MaxBarWidth;
        int height = _spectrum.BarAreaHeight;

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
        _spectrum.ZoneSprites = new CachedBitmap[zoneGradients.Length];
        _spectrum.OpaqueZones = true;

        for (int zone = 0; zone < zoneGradients.Length; zone++)
        {
            Color[] gradient = zoneGradients[zone];
            _spectrum.OpaqueZones &= gradient[0].A == 255 && gradient[1].A == 255 && gradient[2].A == 255;

            // The framework CachedBitmap renders with anti-aliasing and high quality
            // interpolation, so the gradient matches the background and text bitmaps.
            _spectrum.ZoneSprites[zone] = new CachedBitmap(width, height, g =>
            {
                Rectangle sprite = new(0, 0, width, height);
                using LinearGradientBrush brush = new(sprite, gradient[0], gradient[2], LinearGradientMode.Vertical)
                {
                    // Three stops per zone: peak color at the top, baseline color at the
                    // bottom and the middle color at 50%, like the original bar gradient.
                    InterpolationColors = new ColorBlend
                    {
                        Colors = gradient,
                        Positions = [0f, 0.5f, 1f],
                    },
                };
                g.FillRectangle(brush, sprite);
            });
        }
    }

    /// <summary>
    /// Applies an opacity value to a color, replacing its alpha channel.
    /// </summary>
    private static Color WithOpacity(Color color, int opacity) => Color.FromArgb(opacity, color.R, color.G, color.B);

    /// <summary>
    /// Pre-renders the progress track and its filled part at the exact window size, so
    /// every frame only blits a 1:1 slice of the fill sprite without resampling.
    /// </summary>
    private void BuildProgressSprites()
    {
        int width = Width - Padding * 2;
        int height = _config.Progress.Height;
        int rounding = Math.Max(1, height / 2);

        _progress.TrackSprite = new CachedBitmap(width, height, g =>
        {
            Rectangle sprite = new(0, 0, width, height);
            using SolidBrush brush = new(WithOpacity(_config.Progress.TrackColor, _config.Progress.TrackOpacity));
            g.FillRoundedRectangle(brush, sprite, rounding);
        });

        _progress.FillSprite = new CachedBitmap(width, height, g =>
        {
            Rectangle sprite = new(0, 0, width, height);
            using SolidBrush brush = new(WithOpacity(_config.Progress.FillColor, _config.Progress.FillOpacity));
            g.FillRoundedRectangle(brush, sprite, rounding);
        });
    }

    public sealed override void BeforeStop()
    {
        _spectrum.Job?.Dispose();
        _spectrum.Analyzer?.Shutdown();
        _spectrum.Job = null;
        _spectrum.Analyzer = null;

        _text.Service?.Stop();
        _text.Service = null;

        _text.Bitmap?.Dispose();
        _text.Bitmap = null;
        _text.Track = null;

        _text.Font?.Dispose();
        _text.Font = null;

        _cachedBackground?.Dispose();
        _cachedBackground = null;

        if (_spectrum.ZoneSprites != null)
        {
            foreach (CachedBitmap sprite in _spectrum.ZoneSprites)
                sprite?.Dispose();
            _spectrum.ZoneSprites = null;
        }

        _progress.TrackSprite?.Dispose();
        _progress.TrackSprite = null;

        _progress.FillSprite?.Dispose();
        _progress.FillSprite = null;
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
            DrawBars(g, _spectrum.PreviewLevels);
        else
            DrawBars(g, _spectrum.Analyzer?.Levels);

        DrawNowPlaying(g);
        DrawProgress(g);
    }

    /// <summary>
    /// Blits the bottom part of the pre-rendered zone gradient sprite per band. When all
    /// zone colors are fully opaque (the default), the frame bitmap is locked once and
    /// every band is blitted into it as an opaque 1:1 pixel copy. Semi-transparent zones
    /// fall back to the blending <see cref="Graphics.DrawImage"/> path so their look is
    /// preserved.
    /// </summary>
    private void DrawBars(Graphics g, float[]? levels)
    {
        if (levels == null || _spectrum.ZoneSprites == null)
            return;

        Bitmap? frame = _spectrum.OpaqueZones ? FrameBitmap : null;
        int spriteHeight = _spectrum.BarAreaHeight;

        BitmapData? locked = null;
        if (frame != null && frame.PixelFormat == PixelFormat.Format32bppPArgb)
            locked = frame.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);

        try
        {
            for (int i = 0; i < levels.Length; i++)
            {
                float level = levels[i];
                if (level <= 0.01f)
                    continue;

                int barHeight = Math.Clamp((int)Math.Round(level * spriteHeight), 1, spriteHeight);
                int barWidth = _spectrum.BarWidths[i];
                int x = _spectrum.BarX[i];
                int y = Padding + spriteHeight - barHeight;

                Rectangle source = new(0, spriteHeight - barHeight, barWidth, barHeight);
                CachedBitmap sprite = _spectrum.ZoneSprites[_spectrum.BarZones[i]];

                if (locked != null)
                    sprite.BlitLocked(locked, source, x, y);
                else
                    sprite.Draw(g, source, x, y, barWidth, barHeight);
            }
        }
        finally
        {
            if (locked != null && frame != null)
                frame.UnlockBits(locked);
        }
    }

    /// <summary>
    /// Draws the currently playing track below the spectrum. Nothing is drawn when no
    /// media is playing; long text either scrolls horizontally or is shortened to fit.
    /// </summary>
    private void DrawNowPlaying(Graphics g)
    {
        if (_text.Font == null || !_config.Text.ShowText)
            return;

        NowPlayingInfo? info = IsPreviewing ? _text.PreviewInfo : _text.Service?.Current;
        if (info == null)
            return;

        // Building the text bitmap allocates, so it only happens when the track changes;
        // every frame then just blits the cached result.
        if (info != _text.Track || _text.Bitmap == null)
        {
            RenderText(BuildTrackText(info));
            _text.Track = info;
        }

        float visibleWidth = Width - Padding * 2;
        int textY = Padding + _spectrum.BarAreaHeight + TextGap;

        CachedBitmap bitmap = _text.Bitmap!;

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
        float offset = (float)(TimeProvider.System.GetElapsedTime(_text.ScrollStartTimestamp).TotalSeconds * ScrollSpeed) % loopWidth;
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
        if (_progress.TrackSprite == null || _progress.FillSprite == null)
            return;

        PlaybackState? state = IsPreviewing ? _progress.PreviewPlayback : _text.Service?.Playback;
        if (state is null || state.DurationSeconds <= 0)
            return;

        double position = state.PositionSeconds;
        if (state.IsPlaying)
            position += TimeProvider.System.GetElapsedTime(state.CapturedTimestamp).TotalSeconds;

        float fraction = (float)Math.Clamp(position / state.DurationSeconds, 0, 1);

        int height = _progress.TrackSprite.Height;
        int width = _progress.TrackSprite.Width;
        int x = Padding;
        int y = Height - Padding - height;

        _progress.TrackSprite.Draw(g, x, y, width, height);

        int fillWidth = (int)Math.Round(fraction * width);
        if (fillWidth > 0)
        {
            // The fill sprite is only a raw pixel copy when its color is fully opaque;
            // semi-transparent fills keep the blending DrawImage path.
            if (_config.Progress.FillOpacity == 255 && FrameBitmap != null)
                _progress.FillSprite.Blit(FrameBitmap, new Rectangle(0, 0, fillWidth, height), x, y, fillWidth, height);
            else
                _progress.FillSprite.Draw(g, new Rectangle(0, 0, fillWidth, height), x, y, fillWidth, height);
        }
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
    /// Renders the text into a cached bitmap, only called when the track changes. When the
    /// new text measures to the same pixel size, the existing bitmap is re-rendered in
    /// place via the cached renderer delegate, so no bitmap or closure is allocated.
    /// </summary>
    private void RenderText(string text)
    {
        Font font = _text.Font!;
        SizeF size = FontUtil.MeasureString(font, text);
        // Room for the drop shadow offset so it is not clipped at the right and bottom edge.
        int shadowOffset = _config.Text.ShowTextShadow ? TextShadowOffsetPx : 0;
        int width = (int)Math.Ceiling(size.Width) + 2 + shadowOffset;
        int height = font.Height + shadowOffset;

        _text.CurrentText = text;
        _text.CurrentShadowOffset = shadowOffset;

        if (_text.Bitmap != null && _text.Bitmap.Width == width && _text.Bitmap.Height == height)
            _text.Bitmap.Render();
        else
        {
            _text.Bitmap?.Dispose();
            _text.Bitmap = new CachedBitmap(width, height, _text.Renderer!);
        }

        _text.ScrollStartTimestamp = TimeProvider.System.GetTimestamp();
    }

    /// <summary>
    /// Shortens the text with an ellipsis until it fits within the given pixel width.
    /// </summary>
    private string TruncateToFit(string text, float maxWidth)
    {
        Font font = _text.Font!;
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