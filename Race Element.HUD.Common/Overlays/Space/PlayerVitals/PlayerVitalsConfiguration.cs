using RaceElement.HUD.Overlay.Configuration;
using System.Drawing;

namespace RaceElement.HUD.Common.Overlays.Space.PlayerVitals;

internal sealed class PlayerVitalsConfiguration : OverlayConfiguration
{
    public PlayerVitalsConfiguration() => GenericConfiguration.AllowRescale = false;

    [ConfigGrouping("General", "General options")]
    public GeneralGrouping General { get; init; } = new();
    public sealed class GeneralGrouping
    {
        [ToolTip("Size of the font")]
        [FloatRange(8.0f, 32.0f, 0.5f, 1)]
        public float FontSize { get; init; } = 12f;

        [ToolTip("Width of the vitals bars in pixels")]
        [IntRange(80, 320, 1)]
        public int BarWidth { get; init; } = 160;

        [IntRange(1, 60, 1)]
        public int RefreshRateHz { get; init; } = 30;
    }

    [ConfigGrouping("Colors", "Adjust colors")]
    public ColorsGrouping Colors { get; init; } = new();
    public sealed class ColorsGrouping
    {
        public Color TextColor { get; init; } = Color.FromArgb(255, 255, 255, 255);
        [IntRange(75, 255, 1)]
        public int TextOpacity { get; init; } = 255;

        public Color BackgroundColor { get; init; } = Color.FromArgb(255, 0, 0, 0);

        [ToolTip("Changes the background opacity, 0 is invisible.")]
        [IntRange(0, 255, 1)]
        public int BackgroundOpacity { get; init; } = 175;

        public Color TrackColor { get; init; } = Color.FromArgb(255, 255, 255, 255);

        [ToolTip("Opacity of the empty bar tracks behind the fills.")]
        [IntRange(0, 255, 1)]
        public int TrackOpacity { get; init; } = 40;

        public Color HealthColor { get; init; } = Color.FromArgb(255, 120, 220, 120);
        public Color OxygenColor { get; init; } = Color.FromArgb(255, 120, 180, 255);
        public Color FoodColor { get; init; } = Color.FromArgb(255, 240, 190, 90);
        public Color WaterColor { get; init; } = Color.FromArgb(255, 90, 160, 240);
        public Color TemperatureColor { get; init; } = Color.FromArgb(255, 240, 120, 90);
        public Color HeartRateColor { get; init; } = Color.FromArgb(255, 255, 255, 255);
    }
}