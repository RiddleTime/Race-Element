using RaceElement.HUD.Overlay.Configuration;
using System.Drawing;

namespace RaceElement.HUD.Common.Overlays.Driving.NowPlaying;

/// <summary>
/// Configuration for the <see cref="NowPlayingOverlay"/>.
/// </summary>
internal sealed class NowPlayingConfiguration : OverlayConfiguration
{
    /// <summary>
    /// Controls when the HUD is shown.
    /// </summary>
    public enum VisibilityOption
    {
        /// <summary>Only shown while the engine is running.</summary>
        Default,

        /// <summary>Shown while the game is running.</summary>
        AlwaysWhenGameRuns,

        /// <summary>Always shown.</summary>
        Always,
    }

    public enum FontFamilyConfig
    {
        Roboto,
        SegoeMono,
        Conthrax,
        Orbitron,
    }

    public NowPlayingConfiguration()
    {
        // This HUD lays out in device pixels and prepares its cached bitmaps at the
        // exact window size, so generic rescaling is disabled on purpose.
        GenericConfiguration.AllowRescale = false;
    }

    [ConfigGrouping("Visibility", "Adjust when the Now Playing HUD is shown.")]
    public VisibilityGrouping Visibility { get; init; } = new();
    public sealed class VisibilityGrouping
    {
        [ToolTip("Default means the HUD only shows when the engine is running.\nAlwaysWhenGameRuns shows the HUD while the game is running.\nAlways shows the HUD regardless of the game state.")]
        public VisibilityOption Visibility { get; init; } = VisibilityOption.Always;
    }

    [ConfigGrouping("Layout", "Adjust the size of the HUD window.")]
    public LayoutGrouping Layout { get; init; } = new();
    public sealed class LayoutGrouping
    {
        [ToolTip("Width of the HUD window in pixels.\nThe spectrum bars are spread evenly across this width.")]
        [IntRange(60, 1280, 10)]
        public int Width { get; init; } = 260;

        [ToolTip("Height of the HUD window in pixels.")]
        [IntRange(40, 720, 10)]
        public int Height { get; init; } = 100;
    }

    [ConfigGrouping("Spectrum", "Adjust the frequency bands and how often the HUD redraws.")]
    public SpectrumGrouping Spectrum { get; init; } = new();
    public sealed class SpectrumGrouping
    {
        [ToolTip("Number of frequency bands shown by the visualizer.\nMore bands increase CPU cost.")]
        [IntRange(6, 120, 2)]
        public int BandCount { get; init; } = 76;

        [ToolTip("Render refresh rate of the HUD in Hz.\nLower values save CPU, higher values make the bars more responsive.")]
        [IntRange(10, 200, 2)]
        public int RefreshRate { get; init; } = 40;
    }

    [ConfigGrouping("Analysis", "Adjust the frequency zones, the band aggregation and the zone dividers.")]
    public AnalysisGrouping Analysis { get; init; } = new();
    public sealed class AnalysisGrouping
    {
        public enum BandAggregationOption
        {
            Peak,
            Average,
        }

        [ToolTip("Upper frequency of the bass zone in Hz.\nThe bass zone spans from the analyzer floor up to this cutoff.")]
        [FloatRange(50f, 1000f, 10f, 0)]
        public float LowCutoffHz { get; init; } = 250f;

        [ToolTip("Upper frequency of the mid zone in Hz.\nThe mid zone spans from the bass cutoff up to this cutoff.")]
        [FloatRange(1000f, 8000f, 100f, 0)]
        public float MidCutoffHz { get; init; } = 4000f;

        [ToolTip("Upper frequency of the treble zone in Hz.\nThis is also the highest frequency the visualizer covers.")]
        [FloatRange(8000f, 20000f, 500f, 0)]
        public float HighCutoffHz { get; init; } = 20000f;

        [ToolTip("Peak shows the loudest single frequency inside each band.\nAverage shows the mean energy of the band, which is more accurate for wide bands.")]
        public BandAggregationOption BandAggregation { get; init; } = BandAggregationOption.Peak;

        [ToolTip("Draws thin divider lines between the bass, mid and treble zones.")]
        public bool ShowZoneDividers { get; init; } = true;

        [ToolTip("Color of the zone divider lines.")]
        public Color ZoneDividerColor { get; init; } = Color.FromArgb(120, 255, 255, 255);
    }

    [ConfigGrouping("Text", "Adjust how the currently playing track is shown.")]
    public TextGrouping Text { get; init; } = new();
    public sealed class TextGrouping
    {
        [ToolTip("Shows the artist and title of the track playing on your main output device.\nNothing is shown when no media is playing.\nWhen disabled, the space it would take is given back to the spectrum bars.")]
        public bool ShowText { get; init; } = true;

        [ToolTip("Appends the album title to the track text, separated by a |.")]
        public bool ShowAlbum { get; init; } = true;

        [ToolTip("Scrolls the track text horizontally when it is too long for the HUD.\nWhen disabled the text is shortened to fit instead.")]
        public bool ScrollText { get; init; } = true;

        [ToolTip("Color of the currently playing track text.")]
        public Color TextColor { get; init; } = Color.FromArgb(235, 235, 235);
    }

    [ConfigGrouping("Font", "Adjust the font used for the track text.")]
    public FontGrouping Font { get; init; } = new();
    public sealed class FontGrouping
    {
        [ToolTip("Font family of the track text.")]
        public FontFamilyConfig FontFamily { get; init; } = FontFamilyConfig.Roboto;

        [ToolTip("Font size of the track text.")]
        [IntRange(5, 64, 1)]
        public int Size { get; init; } = 10;
    }

    [ConfigGrouping("Progress", "Adjust the playback progress line at the bottom of the HUD.")]
    public ProgressGrouping Progress { get; init; } = new();
    public sealed class ProgressGrouping
    {
        [ToolTip("Shows a thin line that grows with the playback position of the current track.\nThe line is hidden while nothing is playing.\nWhen disabled, the space it would take is given back to the spectrum bars.")]
        public bool ShowProgress { get; init; } = true;

        [ToolTip("Height of the progress line in pixels.")]
        [IntRange(1, 8, 1)]
        public int Height { get; init; } = 3;

        [ToolTip("Color of the filled part of the progress line.")]
        public Color ProgressColor { get; init; } = Color.FromArgb(255, 255, 122, 60);

        [ToolTip("Color of the unfilled track behind the progress line.")]
        public Color ProgressTrackColor { get; init; } = Color.FromArgb(80, 255, 255, 255);
    }

    [ConfigGrouping("Background", "Show and adjust the background panel behind the HUD.")]
    public BackgroundGrouping Background { get; init; } = new();
    public sealed class BackgroundGrouping
    {
        [ToolTip("Shows the dark rounded panel behind the spectrum and the track text.\nWhen disabled only the bars and the text are drawn.")]
        public bool ShowBackground { get; init; } = true;

        [ToolTip("Top color of the background panel gradient.")]
        public Color BackgroundColorTop { get; init; } = Color.FromArgb(210, 12, 12, 12);

        [ToolTip("Bottom color of the background panel gradient.")]
        public Color BackgroundColorBottom { get; init; } = Color.FromArgb(150, 26, 26, 26);

        [ToolTip("Color of the thin accent line at the bottom of the panel.\nOnly drawn while the background is shown.")]
        public Color AccentColor { get; init; } = Color.FromArgb(40, 255, 70, 45);
    }

    [ConfigGrouping("Zone Colors", "Adjust the gradient colors of the bass, mid and treble spectrum bars.")]
    public ColorGrouping Colors { get; init; } = new();
    public sealed class ColorGrouping
    {
        [ToolTip("Color at the peak (top) of the bass zone bars.")]
        public Color LowZoneColorTop { get; init; } = Color.FromArgb(255, 196, 76);

        [ToolTip("Color in the middle of the bass zone bars.")]
        public Color LowZoneColorMiddle { get; init; } = Color.FromArgb(232, 131, 57);

        [ToolTip("Color at the baseline (bottom) of the bass zone bars.")]
        public Color LowZoneColorBottom { get; init; } = Color.FromArgb(255, 208, 66, 38);

        [ToolTip("Color at the peak (top) of the mid zone bars.")]
        public Color MidZoneColorTop { get; init; } = Color.FromArgb(255, 196, 76);

        [ToolTip("Color in the middle of the mid zone bars.")]
        public Color MidZoneColorMiddle { get; init; } = Color.FromArgb(232, 131, 57);

        [ToolTip("Color at the baseline (bottom) of the mid zone bars.")]
        public Color MidZoneColorBottom { get; init; } = Color.FromArgb(255, 208, 66, 38);

        [ToolTip("Color at the peak (top) of the treble zone bars.")]
        public Color HighZoneColorTop { get; init; } = Color.FromArgb(255, 196, 76);

        [ToolTip("Color in the middle of the treble zone bars.")]
        public Color HighZoneColorMiddle { get; init; } = Color.FromArgb(232, 131, 57);

        [ToolTip("Color at the baseline (bottom) of the treble zone bars.")]
        public Color HighZoneColorBottom { get; init; } = Color.FromArgb(255, 208, 66, 38);
    }
}