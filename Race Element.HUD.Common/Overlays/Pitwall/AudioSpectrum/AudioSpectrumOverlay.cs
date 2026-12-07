using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RaceElement.HUD.Common.Overlays.Pitwall.AudioSpectrum;

[Overlay(
    Name = "Audio Spectrum",
    Description = "Visualizes the frequency bands of the audio playing on your main output device.",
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

    private CachedBitmap? _cachedBackground;
    private Bitmap? _barSprite;
    private SpectrumAnalyzer? _analyzer;
    private SpectrumJob? _job;
    private float[]? _previewLevels;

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
    }

    public sealed override void BeforeStart()
    {
        int bandCount = _config.Spectrum.BandCount;
        int refreshRate = _config.Spectrum.RefreshRate;

        RefreshRateHz = refreshRate;

        Width = Padding * 2 + bandCount * (BarWidth + BarGap) - BarGap;
        Height = Padding * 2 + BarAreaHeight;

        BuildBackground();
        BuildBarSprite();

        _analyzer = new SpectrumAnalyzer(bandCount, 1.0 / refreshRate);
        _job = new SpectrumJob(_analyzer)
        {
            IntervalMillis = Math.Max(2, 1000 / refreshRate),
        };

        if (!IsPreviewing)
            _job.Run();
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
        using (Graphics g = Graphics.FromImage(_barSprite))
        {
            using LinearGradientBrush brush = new(new Rectangle(0, 0, width, height), Color.FromArgb(255, 255, 196, 76), Color.FromArgb(255, 208, 66, 38), LinearGradientMode.Vertical);
            g.FillRectangle(brush, 0, 0, width, height);
        }
    }

    public sealed override void BeforeStop()
    {
        _job?.CancelJoin();
        _analyzer?.Shutdown();
        _job = null;
        _analyzer = null;

        _cachedBackground?.Dispose();
        _cachedBackground = null;

        _barSprite?.Dispose();
        _barSprite = null;
    }

    public sealed override bool ShouldRender()
    {
        return _config.Visibility.Visibility switch
        {
            AudioSpectrumConfiguration.VisibilityOption.Always => true,
            AudioSpectrumConfiguration.VisibilityOption.AlwaysWhenGameRuns => GameManager.IsGameRunning,
            _ => base.ShouldRender(),
        };
    }

    public sealed override void Render(Graphics g)
    {
        _cachedBackground?.Draw(g, Width, Height);

        if (IsPreviewing)
            DrawBars(g, _previewLevels);
        else
            DrawBars(g, _analyzer?.Levels);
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
}