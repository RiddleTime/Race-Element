using RaceElement.HUD.Overlay.Configuration;
using System.Drawing;

namespace RaceElement.HUD.Common.Overlays.Space.GamePerformance;

internal sealed class GamePerformanceConfiguration : OverlayConfiguration
{
    public GamePerformanceConfiguration() => GenericConfiguration.AllowRescale = false;

    [ConfigGrouping("General", "General options")]
    public GeneralGrouping General { get; init; } = new();
    public sealed class GeneralGrouping
    {
        [ToolTip("Size of the font")]
        [FloatRange(8.0f, 32.0f, 0.5f, 1)]
        public float FontSize { get; init; } = 12f;

        [ToolTip("Scrolls the shard text horizontally when it is too long for the HUD.\nWhen disabled the text is shortened to fit instead.")]
        public bool ScrollText { get; init; } = true;

        [ToolTip("How often the HUD redraws per second.")]
        [IntRange(1, 60, 1)]
        public int RefreshRateHz { get; init; } = 30;
    }

    [ConfigGrouping("Rows", "Optional info rows")]
    public RowsGrouping Rows { get; init; } = new();
    public sealed class RowsGrouping
    {
        [ToolTip("Shows the packet loss percentage row.")]
        public bool PacketLoss { get; init; } = true;

        [ToolTip("Shows the shard id and name row.")]
        public bool Shard { get; init; } = true;

        [ToolTip("Shows the video memory usage row.")]
        public bool Vram { get; init; } = false;

        [ToolTip("Shows the main thread, render thread and GPU frame time row.")]
        public bool FrameTimes { get; init; } = false;

        [ToolTip("Shows the server frame rate and hitch count row.")]
        public bool Server { get; init; } = false;

        [ToolTip("Shows a ping sparkline of the last 30 seconds below the rows.")]
        public bool Sparkline { get; init; } = false;
    }

    [ConfigGrouping("Colors", "Adjust colors")]
    public ColorsGrouping Colors { get; init; } = new();
    public sealed class ColorsGrouping
    {
        [ToolTip("Color of the row labels and neutral values.")]
        public Color TextColor { get; init; } = Color.FromArgb(255, 255, 255, 255);

        [ToolTip("Changes the opacity of all text in the HUD.")]
        [IntRange(75, 255, 1)]
        public int TextOpacity { get; init; } = 255;

        [ToolTip("Color of the panel background.")]
        public Color BackgroundColor { get; init; } = Color.FromArgb(255, 0, 0, 0);

        [ToolTip("Changes the background opacity, 0 is invisible.")]
        [IntRange(0, 255, 1)]
        public int BackgroundOpacity { get; init; } = 175;

        [ToolTip("Color of values within healthy thresholds.")]
        public Color GoodColor { get; init; } = Color.FromArgb(255, 255, 255, 255);

        [ToolTip("Color of values within warning thresholds.")]
        public Color WarnColor { get; init; } = Color.FromArgb(255, 240, 190, 90);

        [ToolTip("Color of values beyond warning thresholds.")]
        public Color BadColor { get; init; } = Color.FromArgb(255, 240, 120, 90);
    }
}