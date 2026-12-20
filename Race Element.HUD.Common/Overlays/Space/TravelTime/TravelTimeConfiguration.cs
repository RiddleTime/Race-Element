using RaceElement.HUD.Overlay.Configuration;
using System.Drawing;

namespace RaceElement.HUD.Common.Overlays.Space.TravelTime;

internal sealed class TravelTimeConfiguration : OverlayConfiguration
{
    /// <summary>
    /// Units used for the distance to destination.
    /// </summary>
    public enum DistanceUnitConfig
    {
        /// <summary>Metres, kilometres, megameters (MM) and gigameters (GM), like the game.</summary>
        StarCitizen,

        /// <summary>Metres, kilometres and astronomical units (AU).</summary>
        Astronomical,
    }

    public TravelTimeConfiguration() => GenericConfiguration.AllowRescale = false;

    [ConfigGrouping("General", "General options")]
    public GeneralGrouping General { get; init; } = new();
    public sealed class GeneralGrouping
    {
        [ToolTip("Size of the font")]
        [FloatRange(8.0f, 32.0f, 0.5f, 1)]
        public float FontSize { get; init; } = 12f;

        [ToolTip("Unit used for the distance to destination.\nStar Citizen: metres, kilometres, megameters (MM) and gigameters (GM).\nAstronomical: metres, kilometres and astronomical units (AU).")]
        public DistanceUnitConfig DistanceUnit { get; init; } = DistanceUnitConfig.StarCitizen;

        [ToolTip("Scrolls the destination and location text horizontally when it is too long for the HUD.\nWhen disabled the text is shortened to fit instead.")]
        public bool ScrollText { get; init; } = true;

        [ToolTip("How often the HUD redraws per second.")]
        [IntRange(1, 60, 1)]
        public int RefreshRateHz { get; init; } = 30;
    }

    [ConfigGrouping("Colors", "Adjust colors")]
    public ColorsGrouping Colors { get; init; } = new();
    public sealed class ColorsGrouping
    {
        [ToolTip("Color of the row labels and the location value.")]
        public Color TextColor { get; init; } = Color.FromArgb(255, 255, 255, 255);

        [ToolTip("Changes the opacity of all text in the HUD.")]
        [IntRange(75, 255, 1)]
        public int TextOpacity { get; init; } = 255;

        [ToolTip("Color of the panel background.")]
        public Color BackgroundColor { get; init; } = Color.FromArgb(255, 0, 0, 0);

        [ToolTip("Changes the background opacity, 0 is invisible.")]
        [IntRange(0, 255, 1)]
        public int BackgroundOpacity { get; init; } = 175;

        [ToolTip("Color of the quantum destination value.")]
        public Color DestinationColor { get; init; } = Color.FromArgb(255, 120, 200, 255);

        [ToolTip("Color of the ETA value.")]
        public Color EtaColor { get; init; } = Color.FromArgb(255, 255, 255, 255);

        [ToolTip("Color of the distance to destination value.")]
        public Color DistanceColor { get; init; } = Color.FromArgb(255, 240, 190, 90);
    }
}