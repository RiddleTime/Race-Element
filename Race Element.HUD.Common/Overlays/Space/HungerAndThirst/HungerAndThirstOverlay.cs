using Race_Element.Core.Jobs.Loop;
using RaceElement.Data.Common;
using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace RaceElement.HUD.Common.Overlays.Space.HungerAndThirst;

[Overlay(
    Name = "Hunger and Thirst",
    Description = "Hunger and thirst bars with a live countdown to the configurable warning threshold, estimated from recent drain rate (Star Citizen).",
    OverlayType = OverlayType.Drive,
    SupportedGames = Game.StarCitizen,
    Authors = ["Reinier Klarenberg"]
)]
internal sealed class HungerAndThirstOverlay : CommonAbstractOverlay
{
    private readonly HungerAndThirstConfiguration _config = new();

    private Font? _font;
    private CachedBitmap? _cachedChrome;

    // Layout, computed once in BeforeStart, every dimension derived from the font metrics.
    private int _padding;
    private int _rowGap;
    private int _labelWidth;
    private int _countdownWidth;
    private int _percentWidth;
    private int _barWidth;
    private int _rowHeight;
    private int _trackX;
    private int _countdownX;

    private static readonly string[] _labels = ["HUNGER", "THIRST"];

    private SolidBrush? _hungerBrush;
    private SolidBrush? _thirstBrush;
    private SolidBrush? _trackBrush;

    private readonly DrainEstimator _hungerEstimator;
    private readonly DrainEstimator _thirstEstimator;

    // One countdown sprite and one percentage sprite per row, re-rendered only on change.
    private readonly CachedBitmap[] _countdownSprites = new CachedBitmap[2];
    private readonly CachedBitmap[] _percentSprites = new CachedBitmap[2];
    private readonly string?[] _lastCountdown = [null, null];
    private readonly string?[] _lastPercent = [null, null];

    private VitalsCollectionJob? _collector;

    private readonly StringFormat _formatNear = new()
    {
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Near
    };

    private readonly StringFormat _formatCenter = new()
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center
    };

    public HungerAndThirstOverlay(Rectangle rectangle) : base(rectangle, "Hunger and Thirst")
    {
        RefreshRateHz = _config.General.RefreshRateHz;
        _hungerEstimator = new DrainEstimator(_config.General.WindowSeconds);
        _thirstEstimator = new DrainEstimator(_config.General.WindowSeconds);
    }

    /// <summary>Hide when Star Citizen exits or telemetry goes stale, so no leftover values are shown.</summary>
    public sealed override bool ShouldRender() => this.DefaultVisibility();

    public sealed override void BeforeStart()
    {
        _font = FontUtil.FontSegoeMono(_config.General.FontSize);

        // Row height from the font's pixel height plus slack, so text never clips.
        _rowHeight = Math.Max(12, (int)Math.Ceiling(FontUtil.MeasureHeight(_font, "0")) + 4);
        _padding = Math.Max(3, _rowHeight / 4);
        _rowGap = Math.Max(3, _rowHeight / 4);

        _labelWidth = (int)Math.Ceiling(FontUtil.MeasureWidth(_font, "THIRST")) + 4;
        _countdownWidth = (int)Math.Ceiling(Math.Max(
            FontUtil.MeasureWidth(_font, "--:--"),
            Math.Max(FontUtil.MeasureWidth(_font, "00:00"), FontUtil.MeasureWidth(_font, "9:59:59")))) + 4;
        _percentWidth = (int)Math.Ceiling(FontUtil.MeasureWidth(_font, "100")) + 4;

        // Bars scale with the font: ten font-widths wide.
        _barWidth = Math.Max(40, (int)(_config.General.FontSize * 10));

        _trackX = _padding + _labelWidth + _rowGap;
        _countdownX = _trackX + _barWidth + _rowGap;
        Width = _padding * 2 + _labelWidth + _rowGap + _barWidth + _rowGap + _countdownWidth;
        Height = _padding * 2 + _labels.Length * _rowHeight + (_labels.Length - 1) * _rowGap;

        _trackBrush = new SolidBrush(Color.FromArgb(_config.Colors.TrackOpacity, _config.Colors.TrackColor));
        _hungerBrush = new SolidBrush(_config.Colors.FoodColor);
        _thirstBrush = new SolidBrush(_config.Colors.WaterColor);

        for (int i = 0; i < 2; i++)
        {
            _countdownSprites[i] = new CachedBitmap(_countdownWidth, _rowHeight, _ => { });
            _percentSprites[i] = new CachedBitmap(_percentWidth, _rowHeight, _ => { });
        }

        _cachedChrome = BuildChrome();

        // Sampling runs on its own thread so the estimate window stays reliable even at
        // a very low render refresh rate.
        if (!IsPreviewing)
        {
            _collector = new VitalsCollectionJob
            {
                IntervalMillis = Math.Max(2, (int)(1000f / _config.General.SampleRateHz))
            };
            _collector.OnCollected += OnNewSample;
            _collector.Run();
        }
    }

    public sealed override void BeforeStop()
    {
        // Stop the collector first, while the rest is still alive; Dispose waits for the
        // worker thread to exit.
        if (!IsPreviewing && _collector is { } collector)
        {
            collector.OnCollected -= OnNewSample;
            collector.Dispose();
            _collector = null;
        }

        _cachedChrome?.Dispose();
        _cachedChrome = null;
        foreach (CachedBitmap? sprite in _countdownSprites) { sprite?.Dispose(); }
        foreach (CachedBitmap? sprite in _percentSprites) { sprite?.Dispose(); }
        _formatNear.Dispose();
        _formatCenter.Dispose();
        _trackBrush?.Dispose();
        _trackBrush = null;
        _hungerBrush?.Dispose();
        _hungerBrush = null;
        _thirstBrush?.Dispose();
        _thirstBrush = null;
        _font?.Dispose();
        _font = null;
    }

    /// <summary>The collector sampled one frame of vitals; feed the estimators.</summary>
    private void OnNewSample(object? sender, VitalsSample sample)
    {
        _hungerEstimator.Add(sample.Hunger, sample.HeartRate);
        _thirstEstimator.Add(sample.Thirst, sample.HeartRate);
    }

    public sealed override void Render(Graphics g)
    {
        // Static chrome: background, labels and empty tracks. One fast blit.
        _cachedChrome?.Draw(g);

        var vitals = SimDataProvider.LocalShip.Player.Vitals;
        double threshold = _config.General.WarningThreshold / 100.0;

        DrawRow(g, vitals.Hunger, vitals.MaxHunger, threshold, _hungerEstimator, 0, _hungerBrush!);
        DrawRow(g, vitals.Thirst, vitals.MaxThirst, threshold, _thirstEstimator, 1, _thirstBrush!);
    }

    private void DrawRow(Graphics g, double current, double max, double threshold,
                         DrainEstimator estimator, int row, SolidBrush fillBrush)
    {
        double ratio = max > 0 ? Math.Clamp(current / max, 0, 1) : 0;
        int y = _padding + row * (_rowHeight + _rowGap);

        int fillWidth = (int)(ratio * _barWidth);
        if (fillWidth >= 2)
            g.FillRectangle(fillBrush, _trackX + 1, y + 1, fillWidth - 2, _rowHeight - 2);

        // Percentage centered in the bar (number only, no percent sign), subtle shadow.
        string percent = $"{(int)Math.Round(ratio * 100)}";
        if (percent != _lastPercent[row])
        {
            _lastPercent[row] = percent;
            UpdateSprite(_percentSprites[row], percent, _config.Colors.TextColor, _formatCenter, 0.4f);
        }
        _percentSprites[row].Draw(g, _trackX + (_barWidth - _percentWidth) / 2, y, _percentWidth, _rowHeight);

        // Countdown to the warning level.
        string countdown = FormatCountdown(estimator.Estimate(threshold * max));
        if (countdown != _lastCountdown[row])
        {
            _lastCountdown[row] = countdown;
            Color color = countdown == "--:--" ? _config.Colors.TextColor
                : countdown == "00:00" || CountdownIsShort(countdown) ? _config.Colors.WarningColor
                : _config.Colors.TextColor;
            UpdateSprite(_countdownSprites[row], countdown, color, _formatCenter);
        }
        _countdownSprites[row].Draw(g, _countdownX, y, _countdownWidth, _rowHeight);
    }

    /// <summary>
    /// Countdown under two minutes counts as short and gets the warning color.
    /// </summary>
    private static bool CountdownIsShort(string text)
    {
        if (text.Length < 5 || text == "--:--")
            return false;
        return int.TryParse(text[..2], out int minutes) && minutes < 2;
    }

    /// <summary>mm:ss, h:mm:ss beyond an hour; "--:--" when not (yet) estimable.</summary>
    private static string FormatCountdown(double? seconds)
    {
        if (seconds is null)
            return "--:--";
        if (seconds.Value <= 0)
            return "00:00";

        TimeSpan time = TimeSpan.FromSeconds(Math.Min(seconds.Value, 9 * 3600 + 59 * 60 + 59));
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    /// <summary>
    /// Re-renders a sprite only when the displayed text changed, so steady frames stay at
    /// pure blits instead of text rendering. The shadow uses a light offset so it stays
    /// subtle over the bar fills instead of reading as a heavy halo.
    /// </summary>
    private void UpdateSprite(CachedBitmap sprite, string text, Color color, StringFormat format, float shadowDistance = 0.75f)
    {
        Font font = _font!;
        int width = sprite.Width;
        int height = sprite.Height;
        Color opaque = Color.FromArgb(_config.Colors.TextOpacity, color);
        Color shadow = Color.FromArgb(40, Color.Black);

        sprite.SetRenderer(g =>
        {
            using SolidBrush brush = new(opaque);
            using SolidBrush shadowBrush = new(shadow);
            // Shadow first, offset down-right; then the crisp foreground on top.
            g.DrawString(text, font, shadowBrush, new RectangleF(shadowDistance, shadowDistance, width, height), format);
            g.DrawString(text, font, brush, new RectangleF(0, 0, width, height), format);
        });
    }

    /// <summary>Renders everything that never changes per frame into a single cached bitmap.</summary>
    private CachedBitmap BuildChrome()
    {
        return new CachedBitmap(Width, Height, g =>
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            if (_config.Colors.BackgroundOpacity != 0)
            {
                RectangleF area = new(0, 0, Width - 1, Height - 1);
                using SolidBrush backgroundBrush = new(Color.FromArgb(_config.Colors.BackgroundOpacity, _config.Colors.BackgroundColor));
                g.FillRoundedRectangle(backgroundBrush, Rectangle.Round(area), 3);
                using Pen borderPen = new(backgroundBrush, 1);
                g.DrawRoundedRectangle(borderPen, Rectangle.Round(area), 3);
            }

            using SolidBrush textBrush = new(Color.FromArgb(_config.Colors.TextOpacity, _config.Colors.TextColor));
            for (int i = 0; i < _labels.Length; i++)
            {
                int y = _padding + i * (_rowHeight + _rowGap);
                DrawText(g, _labels[i], _padding, y + (_rowHeight - FontHeight()) / 2f, textBrush);

                RectangleF track = new(_trackX, y, _barWidth, _rowHeight);
                g.FillRectangle(_trackBrush!, Rectangle.Round(track));
                using Pen trackPen = new(Color.FromArgb(120, _config.Colors.TrackColor), 1);
                g.DrawRoundedRectangle(trackPen, Rectangle.Round(track), 3);
            }
        });
    }

    private void DrawText(Graphics g, string text, int x, float y, Brush brush) =>
        g.DrawStringWithShadow(text, _font, brush, new PointF(x, y), _formatNear);

    private float FontHeight() => _font == null ? 0 : FontUtil.MeasureHeight(_font, "0");

    /// <summary>
    /// Predictively estimates the drain rate of one vital from a rolling window of samples,
    /// fitting drain against heart rate so exertion (a rising heart rate) anticipates a
    /// faster drain. Samples are added on the collector thread and read on the render
    /// thread, so all access is locked.
    /// </summary>
    private sealed class DrainEstimator
    {
        private readonly double _windowSeconds;
        private readonly object _lock = new();
        private readonly List<(long Ticks, double Value, double HeartRate)> _samples = [];
        private double _lastValue = double.NaN;

        public DrainEstimator(double windowSeconds) => _windowSeconds = windowSeconds;

        /// <summary>Records one sample (collector thread).</summary>
        public void Add(double value, double heartRate)
        {
            lock (_lock)
            {
                // A jump up means the player ate/drunk: the old window is stale.
                if (!double.IsNaN(_lastValue) && value > _lastValue)
                    _samples.Clear();
                _lastValue = value;
                _samples.Add((TimeProvider.System.GetTimestamp(), value, heartRate));

                // Prune everything outside the rolling window.
                while (_samples.Count > 2 && ElapsedSince(_samples[0].Ticks) > _windowSeconds)
                    _samples.RemoveAt(0);
            }
        }

        /// <summary>Seconds until the value hits the target, or null when not (yet) estimable.</summary>
        public double? Estimate(double target)
        {
            lock (_lock)
            {
                if (double.IsNaN(_lastValue))
                    return null;
                if (_lastValue <= target)
                    return 0;
                if (_samples.Count < 2)
                    return null;

                double elapsed = ElapsedSince(_samples[0].Ticks);
                if (elapsed < _windowSeconds)
                    return null; // window not yet filled

                // Per-interval drain rate, tagged with that interval's average heart rate.
                List<(double Rate, double HeartRate)> points = [];
                double sumRate = 0;
                double maxRate = 0;
                double minHeart = double.PositiveInfinity;
                double maxHeart = double.NegativeInfinity;

                for (int i = 1; i < _samples.Count; i++)
                {
                    double dt = ElapsedSince(_samples[i - 1].Ticks) - ElapsedSince(_samples[i].Ticks);
                    if (dt <= 0)
                        continue;

                    double rate = (_samples[i - 1].Value - _samples[i].Value) / dt;
                    double heart = (_samples[i - 1].HeartRate + _samples[i].HeartRate) / 2;
                    points.Add((rate, heart));
                    sumRate += rate;
                    maxRate = Math.Max(maxRate, rate);
                    minHeart = Math.Min(minHeart, heart);
                    maxHeart = Math.Max(maxHeart, heart);
                }

                if (points.Count == 0)
                    return null;

                double predicted = sumRate / points.Count; // fallback: mean drain rate

                // Fit drain = a + b*heart when the heart rate varied enough to be meaningful.
                if (points.Count >= 2 && maxHeart - minHeart >= 10)
                {
                    double sumX = 0, sumY = 0, sumXY = 0, sumXX = 0;
                    foreach ((double rate, double heart) in points)
                    {
                        sumX += heart;
                        sumY += rate;
                        sumXY += heart * rate;
                        sumXX += heart * heart;
                    }
                    double n = points.Count;
                    double denom = n * sumXX - sumX * sumX;
                    if (Math.Abs(denom) > 1e-9)
                    {
                        double b = (n * sumXY - sumX * sumY) / denom;
                        double a = (sumY - b * sumX) / n;
                        // Predict at the current (latest) heart rate, bounded against extrapolation.
                        predicted = Math.Clamp(a + b * _samples[^1].HeartRate, 0, 3 * maxRate);
                    }
                }

                if (predicted <= 0)
                    return null; // no measurable drain

                return (_lastValue - target) / predicted;
            }
        }

        private static double ElapsedSince(long ticks) => TimeProvider.System.GetElapsedTime(ticks).TotalSeconds;
    }
}

/// <summary>One frame of hunger/thirst values and heart rate sampled by the collection job.</summary>
internal readonly record struct VitalsSample(double Hunger, double MaxHunger, double Thirst, double MaxThirst, double HeartRate);

/// <summary>
/// Samples the player vitals and heart rate on a background thread at the configured sample
/// rate, so the estimate window stays reliable independent of the render refresh rate.
/// </summary>
internal sealed class VitalsCollectionJob : AbstractCollectionJob<VitalsSample>
{
    public sealed override VitalsSample Collect
    {
        get
        {
            var vitals = SimDataProvider.LocalShip.Player.Vitals;
            return new(vitals.Hunger, vitals.MaxHunger, vitals.Thirst, vitals.MaxThirst, vitals.HeartRate);
        }
    }
}