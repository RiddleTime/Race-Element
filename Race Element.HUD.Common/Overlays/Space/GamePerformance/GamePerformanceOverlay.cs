using RaceElement.Data.Common;
using RaceElement.Data.Common.SimulatorData.LocalShip;
using RaceElement.Data.Games;
using RaceElement.Data.Games.StarCitizen;
using RaceElement.HUD.Overlay.Configuration;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.OverlayUtil;
using RaceElement.HUD.Overlay.Util;
using RaceElement.Util;
using RaceElement.Util.Settings;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RaceElement.HUD.Common.Overlays.Space.GamePerformance;

[Overlay(
    Name = "Game Performance",
    Description = "Client FPS, ping, packet loss, shard, VRAM, frame times and server hitches (Star Citizen). Requires debug telemetry enabled in the game's FOIP options.",
    OverlayType = OverlayType.Drive,
    SupportedGames = Game.StarCitizen,
    Authors = ["Reinier Klarenberg"])]
internal sealed class GamePerformanceOverlay : CommonAbstractOverlay
{
    private readonly GamePerformanceConfiguration _config = new();

    private Font? _font;
    private CachedBitmap? _cachedChrome;
    private CachedBitmap? _pingGraph;

    private const float ScrollSpeed = 40f;
    private const int RepeatGap = 24;

    /// <summary>A text row whose sprite is rebuilt when its text or color changes and can marquee.</summary>
    private sealed class ScrollRow
    {
        public CachedBitmap? Bitmap;
        public string? Text;
        public Color Color;
        public long ScrollStart;
    }

    // Layout, computed once in BeforeStart.
    private const int Padding = 10;
    private const int RowGap = 6;
    private int _labelWidth;
    private int _valueX;
    private int _rowHeight;
    private int _valueWidth;
    private int _sparkHeight;

    // Enabled rows in order. FPS and PING are always shown; the rest follow the config.
    // Every row scrolls like TravelTime's destination row when its text is too long.
    private string[] _labels = [];
    private ScrollRow[] _rows = [];

    // Ping bars: 1px per sample, ring buffer sized to the available bar width, sampled
    // five times a second and redrawn at sample rate.
    private double[] _pingBars = [];
    private int _barWidth;
    private int _barWrite = -1;
    private int _barCount;
    private readonly double[] _hitchHistory = new double[150];
    private int _hitchWrite = -1;
    private int _hitchCount;
    private bool _srvEnabled;
    private long _tick;
    private bool _liveStarted;
    private bool _barsDirty;

    // Last raw telemetry inputs, so steady frames reuse the cached formatted values.
    private double _rFps = -1, _rPing = -1, _rLoss = -1;
    private double _rVramUsed = -1, _rVramBudget = -1, _rMain = -1, _rRender = -1, _rGpu = -1;
    private double _rServerFps = -1;
    private long _rHitchDelta = -1;
    private string? _rShard;
    private (string[] Texts, Color[] Colors)? _cached;

    // Preview values used in the settings preview image.
    private static readonly Dictionary<string, string> _previewTexts = new()
    {
        ["FPS"] = "60 fps",
        ["PING"] = "42 ms",
        ["LOSS"] = "0.4 %",
        ["SHARD"] = "12 · Lorville",
        ["VRAM"] = "6144 / 8192 MB",
        ["FT"] = "CPU 8.2  GPU 4.1  RT 6.0",
        ["SRV"] = "30 fps · 2 hitches/30s",
    };

    // Widest expected value templates, used to size the value column.
    private static readonly Dictionary<string, string> _templates = new()
    {
        ["FPS"] = "999 fps",
        ["PING"] = "999 ms",
        ["LOSS"] = "99.9 %",
        ["VRAM"] = "99999 / 999999 MB",
        ["FT"] = "CPU 99.9  GPU 99.9  RT 99.9",
        ["SRV"] = "999 fps · 9999 hitches/30s",
    };

    private readonly StringFormat _formatNear = new()
    {
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Near
    };

    public GamePerformanceOverlay(Rectangle rectangle) : base(rectangle, "Game Performance")
    {
        RefreshRateHz = _config.General.RefreshRateHz;
    }

    public sealed override void SetupPreviewData()
    {
        // The bar buffer is sized and filled in BeforeStart.
    }

    /// <summary>
    /// Hide when Star Citizen exits, telemetry goes stale, the menu is open, or debug
    /// telemetry isn't enabled in the game (FPS stays 0).
    /// </summary>
    public sealed override bool ShouldRender()
    {
        if (HudSettings.Cached.DemoMode || IsRepositioning)
            return true;

        return StarCitizenHelper.IsInGame() && StarCitizenHelper.HasDebugTelemetry();
    }

    public sealed override void BeforeStart()
    {
        _font = FontUtil.FontSegoeMono(_config.General.FontSize);

        _labels = BuildLabels();
        _srvEnabled = Array.IndexOf(_labels, "SRV") >= 0;

        int widestLabel = 0;
        foreach (string label in _labels)
            widestLabel = Math.Max(widestLabel, (int)Math.Ceiling(FontUtil.MeasureWidth(_font, label)));
        _labelWidth = widestLabel + 8;

        // Sprite and row height come from the font's pixel height plus slack, so the
        // value sprites never clip ascenders or descenders.
        _rowHeight = Math.Max(12, (int)Math.Ceiling(FontUtil.MeasureHeight(_font, "0")) + 4);
        _valueX = Padding + _labelWidth + 6;

        // Value column sized from the widest enabled template.
        int widestTemplate = 0;
        foreach (string label in _labels)
            if (_templates.TryGetValue(label, out string template))
                widestTemplate = Math.Max(widestTemplate, (int)Math.Ceiling(FontUtil.MeasureWidth(_font, template)));
        _valueWidth = Math.Max(widestTemplate, 1);

        _sparkHeight = 2 * _rowHeight;

        Width = Padding * 2 + _labelWidth + 6 + _valueWidth;
        int rows = _labels.Length + (_config.Rows.PingGraph ? 1 : 0);
        Height = Padding * 2 + _labels.Length * _rowHeight + (_config.Rows.PingGraph ? _sparkHeight : 0)
            + (rows - 1) * RowGap;

        _rows = new ScrollRow[_labels.Length];
        for (int i = 0; i < _rows.Length; i++)
            _rows[i] = new ScrollRow();

        if (_config.Rows.PingGraph)
        {
            // Bars take the space left of the caption, 1px per sample.
            const int CaptionGap = 8;
            int available = Width - 2 * Padding;
            _barWidth = Math.Max(1, available);
            _pingBars = new double[_barWidth];
            _pingGraph = new CachedBitmap(_barWidth, _sparkHeight, _ => { });

            if (IsPreviewing)
            {
                // Deterministic pattern for the preview image.
                _barCount = _barWidth;
                _barWrite = _barWidth - 1;
                for (int i = 0; i < _barWidth; i++)
                    _pingBars[i] = 40 + 25 * Math.Sin(i * 0.2);
                _barsDirty = true;
            }
        }

        _cachedChrome = BuildChrome();
    }

    public sealed override void BeforeStop()
    {
        _cachedChrome?.Dispose();
        _cachedChrome = null;
        _pingGraph?.Dispose();
        _pingGraph = null;
        foreach (ScrollRow row in _rows)
            row.Bitmap?.Dispose();
        _rows = [];
        _formatNear.Dispose();
        _font?.Dispose();
        _font = null;
    }

    public sealed override void Render(Graphics g)
    {
        // BeforeStart failures leave the font unset; skip the frame instead of NRE-ing.
        if (_font == null || _rows.Length == 0)
            return;

        // Static chrome: background, border and row captions.
        _cachedChrome?.Draw(g);

        // 5 Hz sampling shared by the ping graph and the hitch window.
        if (!IsPreviewing && (_config.Rows.PingGraph || _srvEnabled))
        {
            int interval = Math.Max(1, (int)(RefreshRateHz / 5));
            if (++_tick % interval == 0)
                Sample();
        }

        (string[] Texts, Color[] Colors) values = IsPreviewing ? BuildPreview() : ReadValues();

        // Rows stack top-down; the bar strip sits directly under the PING row.
        int y = Padding;
        for (int i = 0; i < _labels.Length; i++)
        {
            UpdateRow(_rows[i], values.Texts[i], values.Colors[i]);
            DrawRow(g, _rows[i], y);
            y += _rowHeight + RowGap;
            if (_config.Rows.PingGraph && i == 1)
            {
                DrawBars(g, y);
                y += _sparkHeight + RowGap;
            }
        }
    }

    private string[] BuildLabels()
    {
        var labels = new List<string> { "FPS", "PING" };
        if (_config.Rows.PacketLoss) labels.Add("LOSS");
        if (_config.Rows.Shard) labels.Add("SHARD");
        if (_config.Rows.Vram) labels.Add("VRAM");
        if (_config.Rows.FrameTimes) labels.Add("FT");
        if (_config.Rows.Server) labels.Add("SRV");
        return [.. labels];
    }

    /// <summary>Preview texts and threshold colors for the settings preview image.</summary>
    private (string[], Color[]) BuildPreview()
    {
        string[] texts = new string[_labels.Length];
        Color[] colors = new Color[_labels.Length];
        for (int i = 0; i < _labels.Length; i++)
        {
            texts[i] = _previewTexts.GetValueOrDefault(_labels[i], "—");
            colors[i] = _labels[i] switch
            {
                "FPS" => FpsColor(60),
                "PING" => PingColor(42),
                "LOSS" => LossColor(0.4),
                _ => _config.Colors.TextColor,
            };
        }
        return (texts, colors);
    }

    /// <summary>
    /// Reads the current performance values from the live telemetry, rebuilding the
    /// formatted arrays only when a raw input actually changed; steady frames return the
    /// cached result and allocate nothing.
    /// </summary>
    private (string[], Color[]) ReadValues()
    {
        ShipGameDebugData dbg = SimDataProvider.LocalShip.Game.Debug;
        string shard = FormatShard(dbg);
        long delta = HitchDelta(dbg.Server.HitchCount);
        double gpu = dbg.GpuMs ?? -1;

        bool changed = dbg.Fps != _rFps || dbg.Network.PingMs != _rPing
            || dbg.Network.PacketLossPercent != _rLoss
            || dbg.VideoMemory.UsedMb != _rVramUsed || dbg.VideoMemory.BudgetMb != _rVramBudget
            || dbg.MainThreadMs != _rMain || dbg.RenderThreadMs != _rRender || gpu != _rGpu
            || dbg.Server.Fps != _rServerFps || delta != _rHitchDelta || shard != _rShard;

        if (!changed && _cached is not null)
            return _cached.Value;

        _rFps = dbg.Fps;
        _rPing = dbg.Network.PingMs;
        _rLoss = dbg.Network.PacketLossPercent;
        _rVramUsed = dbg.VideoMemory.UsedMb;
        _rVramBudget = dbg.VideoMemory.BudgetMb;
        _rMain = dbg.MainThreadMs;
        _rRender = dbg.RenderThreadMs;
        _rGpu = gpu;
        _rServerFps = dbg.Server.Fps;
        _rHitchDelta = delta;
        _rShard = shard;

        string[] texts = new string[_labels.Length];
        Color[] colors = new Color[_labels.Length];

        for (int i = 0; i < _labels.Length; i++)
        {
            switch (_labels[i])
            {
                case "FPS":
                    texts[i] = $"{dbg.Fps:0} fps";
                    colors[i] = FpsColor(dbg.Fps);
                    break;
                case "PING":
                    texts[i] = $"{dbg.Network.PingMs:0} ms";
                    colors[i] = PingColor(dbg.Network.PingMs);
                    break;
                case "LOSS":
                    texts[i] = $"{dbg.Network.PacketLossPercent:0.0} %";
                    colors[i] = LossColor(dbg.Network.PacketLossPercent);
                    break;
                case "SHARD":
                    texts[i] = shard;
                    colors[i] = _config.Colors.TextColor;
                    break;
                case "VRAM":
                    texts[i] = $"{dbg.VideoMemory.UsedMb} / {dbg.VideoMemory.BudgetMb} MB";
                    colors[i] = VramColor(dbg.VideoMemory.UsedMb, dbg.VideoMemory.BudgetMb);
                    break;
                case "FT":
                    texts[i] = $"CPU {dbg.MainThreadMs:0.0}  GPU {(dbg.GpuMs?.ToString("0.0") ?? "—")}  RT {dbg.RenderThreadMs:0.0}";
                    colors[i] = _config.Colors.TextColor;
                    break;
                case "SRV":
                    texts[i] = $"{dbg.Server.Fps:0} fps · {delta} hitches/30s";
                    colors[i] = _config.Colors.TextColor;
                    break;
            }
        }

        _cached = (texts, colors);
        return _cached.Value;
    }

    private static string FormatShard(ShipGameDebugData dbg)
    {
        string id = dbg.ShardId;
        string name = dbg.ShardName;
        if (id.Length == 0 && name.Length == 0)
            return "—";
        if (id.Length == 0)
            return name;
        if (name.Length == 0)
            return id;
        return $"{id} · {name}";
    }

    private Color FpsColor(double fps) =>
        fps >= 50 ? _config.Colors.GoodColor : fps >= 30 ? _config.Colors.WarnColor : _config.Colors.BadColor;

    private Color PingColor(double ms) =>
        ms <= 80 ? _config.Colors.GoodColor : ms <= 150 ? _config.Colors.WarnColor : _config.Colors.BadColor;

    private Color LossColor(double percent) =>
        percent <= 1 ? _config.Colors.GoodColor : percent <= 2 ? _config.Colors.WarnColor : _config.Colors.BadColor;

    private Color VramColor(uint usedMb, uint budgetMb) =>
        budgetMb == 0 ? _config.Colors.TextColor
            : usedMb * 100.0 / budgetMb >= 80 ? _config.Colors.WarnColor : _config.Colors.GoodColor;

    /// <summary>
    /// Rebuilds a row's sprite at its natural width when the text or threshold color
    /// changed. With scrolling enabled the full text is kept and the row marquees;
    /// otherwise it is truncated to fit the value column.
    /// </summary>
    private void UpdateRow(ScrollRow row, string text, Color color)
    {
        if (text == row.Text && color == row.Color && row.Bitmap != null)
            return;
        row.Text = text;
        row.Color = color;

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
        // Same vertical offset the row labels use, so values and headers align.
        float top = (_rowHeight - FontHeight()) / 2f;

        return new CachedBitmap(width, height, g =>
        {
            using SolidBrush brush = new(opaque);
            g.DrawStringWithShadow(text, font, brush, new RectangleF(0, top, width, height), StringFormat.GenericTypographic);
        });
    }

    /// <summary>
    /// Draws a row: a static blit while it fits, otherwise a marquee that wraps through
    /// the value column with a second copy behind the first, clipped to the column.
    /// </summary>
    private void DrawRow(Graphics g, ScrollRow row, int y)
    {
        CachedBitmap? bitmap = row.Bitmap;
        if (bitmap == null)
            return;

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

    /// <summary>
    /// Samples the ping and the cumulative hitch count five times a second into their
    /// ring buffers; the live start clears preview leftovers once.
    /// </summary>
    private void Sample()
    {
        ShipGameDebugData dbg = SimDataProvider.LocalShip.Game.Debug;

        if (!_liveStarted)
        {
            _liveStarted = true;
            Array.Clear(_pingBars);
            _barWrite = -1;
            _barCount = 0;
            Array.Clear(_hitchHistory);
            _hitchWrite = -1;
            _hitchCount = 0;
        }

        if (_config.Rows.PingGraph)
        {
            _barWrite = (_barWrite + 1) % _barWidth;
            _pingBars[_barWrite] = dbg.Network.PingMs;
            _barCount = Math.Min(_barCount + 1, _barWidth);
            _barsDirty = true;
        }

        if (_srvEnabled)
        {
            _hitchWrite = (_hitchWrite + 1) % _hitchHistory.Length;
            _hitchHistory[_hitchWrite] = dbg.Server.HitchCount;
            _hitchCount = Math.Min(_hitchCount + 1, _hitchHistory.Length);
        }
    }

    /// <summary>
    /// Hitches in the last 30 seconds: the cumulative counter minus the oldest sample
    /// in the window, clamped at zero.
    /// </summary>
    private long HitchDelta(uint hitch)
    {
        if (_hitchCount == 0)
            return 0;
        double oldest = _hitchHistory[(_hitchWrite - _hitchCount + 1 + _hitchHistory.Length * 4) % _hitchHistory.Length];
        return Math.Max(0, (long)hitch - (long)oldest);
    }

    /// <summary>
    /// Re-renders the bar bitmap at sample rate and blits only the filled bars, so the
    /// drawn length is accurate.
    /// </summary>
    private void DrawBars(Graphics g, int y)
    {
        if (_pingGraph == null)
            return;

        if (_barsDirty)
        {
            _barsDirty = false;
            double ping = SimDataProvider.LocalShip.Game.Debug.Network.PingMs;
            _pingGraph.SetRenderer(g2 => RenderBars(g2, Color.FromArgb(_config.Colors.TextOpacity, PingColor(ping))));
        }

        // Source rect keeps the blit at 1:1 over exactly the filled bars.
        _pingGraph.Draw(g, new Rectangle(0, 0, _barCount, _sparkHeight), Padding, y, _barCount, _sparkHeight);
    }

    /// <summary>Draws one 1px bar per sample, scaled to the buffer maximum.</summary>
    private void RenderBars(Graphics g, Color color)
    {
        int count = _barCount;
        if (count < 1)
            return;

        double max = 0;
        for (int i = 0; i < count; i++)
            max = Math.Max(max, _pingBars[(_barWrite - count + 1 + i + _pingBars.Length * 4) % _pingBars.Length]);
        if (max <= 0)
            max = 1;

        int height = _sparkHeight;
        using SolidBrush brush = new(color);
        for (int i = 0; i < count; i++)
        {
            double value = _pingBars[(_barWrite - count + 1 + i + _pingBars.Length * 4) % _pingBars.Length];
            int barHeight = Math.Max(1, (int)Math.Round(value / max * (height - 1)));
            g.FillRectangle(brush, i, height - barHeight, 1, barHeight);
        }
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
            int y = Padding;
            for (int i = 0; i < _labels.Length; i++)
            {
                DrawText(g, _labels[i], Padding, y + (_rowHeight - FontHeight()) / 2f, textBrush);
                y += _rowHeight + RowGap;
                if (_config.Rows.PingGraph && i == 1)
                    y += _sparkHeight + RowGap;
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