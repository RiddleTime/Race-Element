using RaceElement.HUD.Overlay.Configuration;
using System.Drawing;

namespace RaceElement.HUD.Common.Overlays.Space.HungerAndThirst;

internal sealed class HungerAndThirstConfiguration : OverlayConfiguration
{
    public HungerAndThirstConfiguration() => GenericConfiguration.AllowRescale = false;

    [ConfigGrouping("General", "General options")]
    public GeneralGrouping General { get; init; } = new();
    public sealed class GeneralGrouping
    {
        [ToolTip("Size of the font; every layout dimension scales around it")]
        [FloatRange(8.0f, 32.0f, 0.5f, 1)]
        public float FontSize { get; init; } = 12f;

        [ToolTip("Percentage of max hunger/thirst at which the warning countdown ends")]
        [IntRange(1, 90, 1)]
        public int WarningThreshold { get; init; } = 25;

        [ToolTip("Seconds of telemetry history used to estimate the drain rate")]
        [IntRange(15, 120, 1)]
        public int WindowSeconds { get; init; } = 45;

        [ToolTip("How often the HUD redraws, in hertz")]
        [FloatRange(0.25f, 2.0f, 0.25f, 1)]
        public float RefreshRateHz { get; init; } = 1f;

        [ToolTip("How often hunger/thirst are sampled for the estimate, in hertz")]
        [FloatRange(0.5f, 4.0f, 0.5f, 1)]
        public float SampleRateHz { get; init; } = 1f;
    }

    [ConfigGrouping("Colors", "Adjust colors")]
    public ColorsGrouping Colors { get; init; } = new();
    public sealed class ColorsGrouping
    {
        [ToolTip("Color of the labels, countdown and percentage text")]
        public Color TextColor { get; init; } = Color.FromArgb(255, 255, 255, 255);

        [ToolTip("Opacity of the labels, countdown and percentage text")]
        [IntRange(75, 255, 1)]
        public int TextOpacity { get; init; } = 255;

        [ToolTip("Color of the panel background")]
        public Color BackgroundColor { get; init; } = Color.FromArgb(255, 0, 0, 0);

        [ToolTip("Changes the background opacity, 0 is invisible.")]
        [IntRange(0, 255, 1)]
        public int BackgroundOpacity { get; init; } = 175;

        [ToolTip("Color of the empty bar tracks behind the fills")]
        public Color TrackColor { get; init; } = Color.FromArgb(255, 255, 255, 255);

        [ToolTip("Opacity of the empty bar tracks behind the fills.")]
        [IntRange(0, 255, 1)]
        public int TrackOpacity { get; init; } = 40;

        [ToolTip("Fill color of the hunger bar")]
        public Color FoodColor { get; init; } = Color.FromArgb(255, 240, 190, 90);

        [ToolTip("Fill color of the thirst bar")]
        public Color WaterColor { get; init; } = Color.FromArgb(255, 90, 160, 240);

        [ToolTip("Color of the countdown when it is short or at the warning level")]
        public Color WarningColor { get; init; } = Color.FromArgb(255, 240, 80, 80);
    }
}