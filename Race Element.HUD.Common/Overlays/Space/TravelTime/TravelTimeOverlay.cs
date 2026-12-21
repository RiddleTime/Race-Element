using RaceElement.Data.Common;
using RaceElement.Data.Games;
using RaceElement.Data.Games.StarCitizen;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using RaceElement.Util.Settings;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RaceElement.HUD.Common.Overlays.Space.TravelTime;

[Overlay(
    Name = "Travel Time",
    Description = "Quantum destination, ETA, distance to destination and current location (Star Citizen). Only visible while quantum traveling or when a destination is set.",
    OverlayType = OverlayType.Drive,
    SupportedGames = Game.StarCitizen,
    Authors = ["Reinier Klarenberg"]
)]
internal sealed class TravelTimeOverlay : CommonAbstractOverlay
{
    private readonly TravelTimeConfiguration _config = new();

    private Font? _font;
    private CachedBitmap? _cachedChrome;
    private CachedBitmap? _etaText;
    private CachedBitmap? _distText;

    // Last rendered value per fixed row, so sprites only re-render when the text changes.
    private string? _lastEta;
    private string? _lastDist;

    // Destination and location can overflow the value column and scroll like NowPlaying.
    private readonly ScrollRow _destRow = new();
    private readonly ScrollRow _locRow = new();

    private const float ScrollSpeed = 40f;
    private const int RepeatGap = 24;

    /// <summary>A text row whose sprite is rebuilt when its text changes and can marquee.</summary>
    private sealed class ScrollRow
    {
        public CachedBitmap? Bitmap;
        public string? Text;
        public long ScrollStart;
    }

    // Layout, computed once in BeforeStart.
    private const int Padding = 10;
    private const int RowGap = 6;
    private int _labelWidth;
    private int _valueX;
    private int _rowHeight;
    private int _valueWidth;

    /// <summary>Row order: destination, ETA, distance and location.</summary>
    private static readonly string[] _labels = ["DEST", "ETA", "DIST", "LOC"];

    // Preview values used in the settings preview image.
    private (string Dest, string Eta, string Dist, string Loc)? _preview;

    private readonly StringFormat _formatNear = new()
    {
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Near
    };

    public TravelTimeOverlay(Rectangle rectangle) : base(rectangle, "Travel Time")
    {
        RefreshRateHz = _config.General.RefreshRateHz;
    }

    public sealed override void SetupPreviewData()
    {
        // The distance goes through the real formatter so switching the unit option in
        // the settings rebuilds the preview with the matching unit.
        _preview = ("MicroTech", "02:05", FormatDistance(149_600_000_000), "Lorville (UEE)");
    }

    /// <summary>
    /// Hide when Star Citizen exits, telemetry goes stale or the menu is open, and only show
    /// while quantum traveling or when a destination is set before the jump.
    /// </summary>
    public sealed override bool ShouldRender()
    {
        if (HudSettings.Cached.DemoMode || IsRepositioning)
            return true;

        if (!StarCitizenHelper.IsInGame())
            return false;

        var quantum = SimDataProvider.LocalShip.Quantum;
        return quantum.State is "Traveling" or "Aligning" or "Cooldown"
            || quantum.Destination.Length > 0;
    }

    public sealed override void BeforeStart()
    {
        _font = FontUtil.FontSegoeMono(_config.General.FontSize);

        _labelWidth = (int)Math.Ceiling(FontUtil.MeasureWidth(_font, "DEST")) + 8;
        // Sprite and row height come from the font's pixel height plus slack, so the
        // value sprites never clip ascenders or descenders.
        _rowHeight = Math.Max(12, (int)Math.Ceiling(FontUtil.MeasureHeight(_font, "0")) + 4);
        _valueX = Padding + _labelWidth + 6;

        // Value column sized from the widest expected templates; longer destination and
        // location text either truncates or scrolls through this width.
        string distanceTemplate = _config.General.DistanceUnit switch
        {
            TravelTimeConfiguration.DistanceUnitConfig.Astronomical => "149,597,870 km",
            _ => "999.99 GM",
        };
        _valueWidth = (int)Math.Ceiling(Math.Max(Math.Max(
            FontUtil.MeasureWidth(_font, "8:88:88"),
            FontUtil.MeasureWidth(_font, distanceTemplate)),
            Math.Max(
                FontUtil.MeasureWidth(_font, "Destination"),
                FontUtil.MeasureWidth(_font, "Location (UEE)"))));

        Width = Padding * 2 + _labelWidth + 6 + _valueWidth;
        Height = Padding * 2 + _labels.Length * _rowHeight + (_labels.Length - 1) * RowGap;

        _etaText = CreateValueSprite();
        _distText = CreateValueSprite();

        _cachedChrome = BuildChrome();
    }

    public sealed override void BeforeStop()
    {
        _cachedChrome?.Dispose();
        _cachedChrome = null;
        _etaText?.Dispose();
        _etaText = null;
        _distText?.Dispose();
        _distText = null;
        _destRow.Bitmap?.Dispose();
        _destRow.Bitmap = null;
        _locRow.Bitmap?.Dispose();
        _locRow.Bitmap = null;
        _formatNear.Dispose();
        _font?.Dispose();
        _font = null;
    }

    public sealed override void Render(Graphics g)
    {
        // Static chrome: background, border and row captions. One fast blit.
        _cachedChrome?.Draw(g);

        (string Dest, string Eta, string Dist, string Loc) values = IsPreviewing
            ? _preview ?? (string.Empty, string.Empty, string.Empty, string.Empty)
            : ReadValues();

        UpdateRow(_destRow, values.Dest, _config.Colors.DestinationColor);
        UpdateText(_etaText, ref _lastEta, values.Eta, _config.Colors.EtaColor);
        UpdateText(_distText, ref _lastDist, values.Dist, _config.Colors.DistanceColor);
        UpdateRow(_locRow, values.Loc, _config.Colors.TextColor);

        DrawRow(g, _destRow, 0);
        DrawFixedRow(g, _etaText, 1);
        DrawFixedRow(g, _distText, 2);
        DrawRow(g, _locRow, 3);
    }

    // Raw telemetry inputs behind the last formatted values, so the formatters and the
    // location interpolation only run when an input actually changed. Steady frames
    // allocate nothing.
    private (string Dest, string Eta, string Dist, string Loc) _values;
    private string? _rawDestination;
    private double? _rawEtaSeconds;
    private double? _rawDistanceMeters;
    private string? _rawPlace;
    private string? _rawJurisdiction;
    private bool _valuesValid;

    /// <summary>Reads the current quantum travel values from the live telemetry.</summary>
    private (string Dest, string Eta, string Dist, string Loc) ReadValues()
    {
        var ship = SimDataProvider.LocalShip;
        var quantum = ship.Quantum;

        var location = ship.Player.State.Location;
        string place = location.Hierarchy.Count > 0 ? location.Hierarchy[^1] : string.Empty;

        bool changed = !_valuesValid
            || quantum.Destination != _rawDestination
            || quantum.EtaSeconds != _rawEtaSeconds
            || quantum.RemainingDistanceMeters != _rawDistanceMeters
            || place != _rawPlace
            || location.Jurisdiction != _rawJurisdiction;

        if (!changed)
            return _values;

        _rawDestination = quantum.Destination;
        _rawEtaSeconds = quantum.EtaSeconds;
        _rawDistanceMeters = quantum.RemainingDistanceMeters;
        _rawPlace = place;
        _rawJurisdiction = location.Jurisdiction;
        _valuesValid = true;

        string loc = place.Length == 0
            ? string.Empty
            : location.Jurisdiction.Length > 0 ? $"{place} ({location.Jurisdiction})" : place;

        _values = (
            _rawDestination.Length > 0 ? _rawDestination : "—",
            FormatEta(_rawEtaSeconds),
            FormatDistance(_rawDistanceMeters),
            loc.Length > 0 ? loc : "—"
        );
        return _values;
    }

    /// <summary>
    /// Formats the ETA as mm:ss, or h:mm:ss beyond an hour; an em dash when the game
    /// doesn't report one.
    /// </summary>
    private static string FormatEta(double? etaSeconds)
    {
        if (etaSeconds is not { } seconds || seconds < 0)
            return "—";

        TimeSpan time = TimeSpan.FromSeconds(seconds);
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    /// <summary>
    /// Abbreviates the remaining distance in the configured unit system: the Star Citizen
    /// ladder metres, kilometres, megameters (MM) and gigameters (GM), or the astronomical
    /// ladder metres, kilometres and astronomical units (AU); an em dash when not reported.
    /// </summary>
    private string FormatDistance(double? meters)
    {
        if (meters is not { } value || value < 0)
            return "—";

        if (value < 1_000)
            return $"{value:0} m";

        if (_config.General.DistanceUnit == TravelTimeConfiguration.DistanceUnitConfig.Astronomical)
        {
            const double auMeters = 149_597_870_700;
            if (value < 10_000_000)
                return $"{value / 1_000:0.0} km";
            if (value < auMeters)
                return $"{value / 1_000:0,0} km";
            return $"{value / auMeters:0.00} AU";
        }

        if (value < 1_000_000)
            return $"{value / 1_000:0.0} km";
        if (value < 1_000_000_000)
            return $"{value / 1_000_000:0.0} MM";
        return $"{value / 1_000_000_000:0.00} GM";
    }

    /// <summary>Creates an empty fixed-size sprite for one value row.</summary>
    private CachedBitmap CreateValueSprite() => new(_valueWidth, _rowHeight, _ => { });

    /// <summary>
    /// Re-renders a value sprite only when the displayed text changed, so steady frames
    /// stay at pure blits instead of text rendering.
    /// </summary>
    private void UpdateText(CachedBitmap? sprite, ref string? last, string text, Color color)
    {
        if (sprite == null || text == last)
            return;
        last = text;

        Font font = _font!;
        int width = sprite.Width;
        int height = sprite.Height;
        Color opaque = Color.FromArgb(_config.Colors.TextOpacity, color);

        sprite.SetRenderer(g =>
        {
            using SolidBrush brush = new(opaque);
            // GenericTypographic has no line-spacing padding, so the text fits the
            // sprite exactly and columns stay aligned.
            g.DrawStringWithShadow(text, font, brush, new RectangleF(0, 0, width, height), StringFormat.GenericTypographic);
        });
    }

    /// <summary>
    /// Rebuilds a scroll row's sprite at its natural width when the text changed. With
    /// scrolling enabled the full text is kept and the row marquees; otherwise it is
    /// truncated to fit the value column.
    /// </summary>
    private void UpdateRow(ScrollRow row, string text, Color color)
    {
        if (text == row.Text && row.Bitmap != null)
            return;
        row.Text = text;

        row.Bitmap?.Dispose();
        row.Bitmap = CreateTextBitmap(_config.General.ScrollText ? text : TruncateToFit(text), color);
        row.ScrollStart = TimeProvider.System.GetTimestamp();
    }

    /// <summary>
    /// Renders text into its own cached bitmap at the natural width, so long rows can
    /// scroll; the shadow is baked in like in the NowPlaying HUD.
    /// </summary>
    private CachedBitmap CreateTextBitmap(string text, Color color)
    {
        Font font = _font!;
        int width = Math.Max(1, (int)Math.Ceiling(FontUtil.MeasureWidth(font, text)) + 2);
        int height = _rowHeight;
        Color opaque = Color.FromArgb(_config.Colors.TextOpacity, color);

        return new CachedBitmap(width, height, g =>
        {
            using SolidBrush brush = new(opaque);
            g.DrawStringWithShadow(text, font, brush, new RectangleF(0, 0, width, height), StringFormat.GenericTypographic);
        });
    }

    /// <summary>
    /// Draws a scroll row: a static blit while it fits, otherwise a marquee that wraps
    /// through the value column with a second copy behind the first, clipped to the column.
    /// </summary>
    private void DrawRow(Graphics g, ScrollRow row, int index)
    {
        CachedBitmap? bitmap = row.Bitmap;
        if (bitmap == null)
            return;

        int y = Padding + index * (_rowHeight + RowGap);
        if (bitmap.Width <= _valueWidth)
        {
            bitmap.Draw(g, _valueX, y, bitmap.Width, bitmap.Height);
            return;
        }

        float loopWidth = bitmap.Width + RepeatGap;
        float offset = (float)(TimeProvider.System.GetElapsedTime(row.ScrollStart).TotalSeconds * ScrollSpeed) % loopWidth;
        int x = _valueX - (int)Math.Round(offset);

        g.SetClip(new Rectangle(_valueX, y, _valueWidth, bitmap.Height));
        bitmap.Draw(g, x, y, bitmap.Width, bitmap.Height);

        int secondX = x + (int)Math.Round(loopWidth);
        if (secondX < _valueX + _valueWidth)
            bitmap.Draw(g, secondX, y, bitmap.Width, bitmap.Height);
        g.ResetClip();
    }

    /// <summary>Blits a fixed-width value sprite at its row position.</summary>
    private void DrawFixedRow(Graphics g, CachedBitmap? sprite, int index)
    {
        if (sprite == null)
            return;

        int y = Padding + index * (_rowHeight + RowGap);
        // Explicit width and height keep the blit on the pixel-perfect fast path.
        sprite.Draw(g, _valueX, y, sprite.Width, sprite.Height);
    }

    /// <summary>Renders everything that never changes per frame into a single cached bitmap.</summary>
    private CachedBitmap BuildChrome()
    {
        return new CachedBitmap(Width, Height, g =>
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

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
            }
        });
    }

    private void DrawText(Graphics g, string text, int x, float y, Brush brush) =>
        g.DrawStringWithShadow(text, _font, brush, new PointF(x, y), _formatNear);

    /// <summary>
    /// Shortens the text with an ellipsis until it fits within the value column width.
    /// </summary>
    private string TruncateToFit(string text)
    {
        Font font = _font!;
        if (FontUtil.MeasureWidth(font, text) <= _valueWidth)
            return text;

        const string ellipsis = "...";
        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int mid = low + (high - low + 1) / 2;
            if (FontUtil.MeasureWidth(font, string.Concat(text.AsSpan(0, mid), ellipsis)) <= _valueWidth)
                low = mid;
            else
                high = mid - 1;
        }
        return low > 0 ? text[..low] + ellipsis : string.Empty;
    }

    private float FontHeight() => _font == null ? 0 : FontUtil.MeasureHeight(_font, "0");
}