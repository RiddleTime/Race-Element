using RaceElement.Data.Common;
using RaceElement.Data.Games;
using RaceElement.Data.Games.StarCitizen;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using RaceElement.Util.Settings;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace RaceElement.HUD.Common.Overlays.Space.PlayerVitals;

[Overlay(
    Name = "Player Vitals",
    Description = "Health, oxygen, food, water and body temperature bars with heart rate (Star Citizen).",
    OverlayType = OverlayType.Drive,
    SupportedGames = Game.StarCitizen,
    Authors = ["Reinier Klarenberg"]
)]
internal sealed class PlayerVitalsOverlay : CommonAbstractOverlay
{
    private readonly PlayerVitalsConfiguration _config = new();

    private Font? _font;
    private CachedBitmap? _cachedChrome;
    private CachedBitmap? _heartRateText;
    private int _lastHeartRate = int.MinValue;

    private readonly List<SolidBrush> _fillBrushes = [];
    private readonly SolidBrush[] _trackBrushes = new SolidBrush[1];

    // Layout, computed once in BeforeStart.
    private const int Padding = 10;
    private const int RowGap = 6;
    private const int HeartRowGap = 10;
    private int _labelWidth;
    private int _trackX;
    private int _rowHeight;
    private int _contentWidth;
    private int _heartY;
    private int _digitsX;
    private int _bpmX;

    /// <summary>Bar order: health, oxygen, food, water, temperature.</summary>
    private static readonly string[] _labels = ["HEALTH", "OXYGEN", "FOOD", "WATER", "TEMP"];

    private readonly StringFormat _formatNear = new()
    {
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Near
    };

    private readonly StringFormat _formatFarCenter = new()
    {
        Alignment = StringAlignment.Far,
        LineAlignment = StringAlignment.Center
    };

    public PlayerVitalsOverlay(Rectangle rectangle) : base(rectangle, "Player Vitals")
    {
        RefreshRateHz = _config.General.RefreshRateHz;
    }

    /// <summary>Hide when Star Citizen exits or telemetry goes stale, so no leftover values are shown.</summary>
    public sealed override bool ShouldRender()
    {
        if (HudSettings.Cached.DemoMode || IsRepositioning)
            return true;

        return StarCitizenHelper.IsInGame();
    }

    public sealed override void BeforeStart()
    {
        _font = FontUtil.FontSegoeMono(_config.General.FontSize);

        _labelWidth = (int)Math.Ceiling(FontUtil.MeasureWidth(_font, "OXYGEN")) + 8;
        _trackX = Padding + _labelWidth + 6;
        _rowHeight = Math.Max(12, (int)Math.Round(_config.General.FontSize));

        int heartWidth = (int)Math.Ceiling(FontUtil.MeasureWidth(_font, "000"));
        int heartHeight = (int)Math.Ceiling(FontUtil.MeasureHeight(_font, "0")) + 4;
        _heartRateText = new CachedBitmap(heartWidth, heartHeight, _ => { }, preRender: true);

        int bpmWidth = (int)Math.Ceiling(FontUtil.MeasureWidth(_font, "BPM"));
        _contentWidth = Math.Max(_config.General.BarWidth, heartWidth + 6 + bpmWidth);
        _digitsX = _trackX;
        _bpmX = _trackX + heartWidth + 6;

        int rowsHeight = _labels.Length * _rowHeight + (_labels.Length - 1) * RowGap;
        _heartY = Padding + rowsHeight + HeartRowGap;
        Width = Padding * 2 + _labelWidth + 6 + _contentWidth;
        Height = Padding * 2 + rowsHeight + HeartRowGap + heartHeight;

        _trackBrushes[0] = new SolidBrush(Color.FromArgb(_config.Colors.TrackOpacity, _config.Colors.TrackColor));
        _fillBrushes.Add(new SolidBrush(_config.Colors.HealthColor));
        _fillBrushes.Add(new SolidBrush(_config.Colors.OxygenColor));
        _fillBrushes.Add(new SolidBrush(_config.Colors.FoodColor));
        _fillBrushes.Add(new SolidBrush(_config.Colors.WaterColor));
        _fillBrushes.Add(new SolidBrush(_config.Colors.TemperatureColor));

        _cachedChrome = BuildChrome();
    }

    public sealed override void BeforeStop()
    {
        _cachedChrome?.Dispose();
        _cachedChrome = null;
        _heartRateText?.Dispose();
        _heartRateText = null;
        _formatNear.Dispose();
        _formatFarCenter.Dispose();
        foreach (SolidBrush brush in _trackBrushes)
            brush?.Dispose();
        foreach (SolidBrush brush in _fillBrushes)
            brush.Dispose();
        _fillBrushes.Clear();
        _font?.Dispose();
        _font = null;
    }

    public sealed override void Render(Graphics g)
    {
        // Static chrome: background, labels, tracks, heart and BPM captions. One fast blit.
        _cachedChrome?.Draw(g);

        var vitals = SimDataProvider.LocalShip.Player.Vitals;

        // Dynamic part: five filled rectangles and one cached text blit.
        DrawBar(g, vitals.Health, vitals.MaxHealth, _fillBrushes[0], 0);
        DrawBar(g, vitals.Oxygen, vitals.MaxOxygen, _fillBrushes[1], 1);
        DrawBar(g, vitals.Hunger, vitals.MaxHunger, _fillBrushes[2], 2);
        DrawBar(g, vitals.Thirst, vitals.MaxThirst, _fillBrushes[3], 3);
        DrawBar(g, vitals.BodyTemperature, vitals.MaxBodyTemperature, _fillBrushes[4], 4);

        UpdateHeartRate((int)Math.Round(vitals.HeartRate));
        _heartRateText?.Draw(g, new Point(_digitsX, _heartY));
    }

    private void DrawBar(Graphics g, double current, double max, SolidBrush brush, int row)
    {
        double ratio = max > 0 ? Math.Clamp(current / max, 0, 1) : 0;
        int fillWidth = (int)(ratio * _config.General.BarWidth);
        if (fillWidth < 2) return;

        int y = Padding + row * (_rowHeight + RowGap);
        g.FillRectangle(brush, _trackX + 1, y + 1, fillWidth - 2, _rowHeight - 2);
    }

    /// <summary>
    /// Re-renders the heart rate bitmap only when the displayed value changes (about once per second),
    /// so per-frame cost stays at a single blit instead of text rendering.
    /// </summary>
    private void UpdateHeartRate(int value)
    {
        if (value == _lastHeartRate || _heartRateText == null)
            return;
        _lastHeartRate = value;

        Font font = _font;
        int width = _heartRateText.Width;
        int height = _heartRateText.Height;
        Color color = Color.FromArgb(_config.Colors.TextOpacity, _config.Colors.HeartRateColor);

        _heartRateText.SetRenderer(g =>
        {
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using SolidBrush brush = new(color);
            g.DrawStringWithShadow($"{value}", font, brush, new RectangleF(0, 0, width, height), _formatFarCenter);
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
                int y = Padding + i * (_rowHeight + RowGap);
                DrawText(g, _labels[i], Padding, y + (_rowHeight - FontHeight()) / 2f, textBrush);

                RectangleF track = new(_trackX, y, _config.General.BarWidth, _rowHeight);
                g.FillRectangle(_trackBrushes[0], Rectangle.Round(track));
                using Pen trackPen = new(Color.FromArgb(120, _config.Colors.TrackColor), 1);
                g.DrawRoundedRectangle(trackPen, Rectangle.Round(track), 3);
            }

            DrawText(g, "HEART", Padding, _heartY + (_heartRateText!.Height - FontHeight()) / 2f, textBrush);
            DrawText(g, "BPM", _bpmX, _heartY + (_heartRateText.Height - FontHeight()) / 2f, textBrush);
        });
    }

    private void DrawText(Graphics g, string text, int x, float y, Brush brush) =>
        g.DrawStringWithShadow(text, _font, brush, new PointF(x, y), _formatNear);

    private float FontHeight() => _font == null ? 0 : FontUtil.MeasureHeight(_font, "0");
}