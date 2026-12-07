using RaceElement.HUD.Overlay.Configuration;

namespace RaceElement.HUD.Common.Overlays.Pitwall.AudioSpectrum;

/// <summary>
/// Configuration for the <see cref="AudioSpectrumOverlay"/>.
/// </summary>
internal sealed class AudioSpectrumConfiguration : OverlayConfiguration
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
        SegoeMono,
        Conthrax,
        Orbitron,
        Roboto,
    }

    public AudioSpectrumConfiguration()
    {
        // This HUD lays out in device pixels and prepares its cached bitmaps at the
        // exact window size, so generic rescaling is disabled on purpose.
        GenericConfiguration.AllowRescale = false;
    }

    [ConfigGrouping("Visibility", "Adjust when the Audio Spectrum HUD is shown.")]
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
        [IntRange(60, 3840, 4)]
        public int Width { get; init; } = 140;

        [ToolTip("Height of the HUD window in pixels.")]
        [IntRange(40, 2160, 4)]
        public int Height { get; init; } = 96;

        [ToolTip("Padding around the spectrum and the track text, in pixels.")]
        [IntRange(0, 64, 1)]
        public int Padding { get; init; } = 8;
    }

    [ConfigGrouping("Font", "Adjust the font used for the track text.")]
    public FontGrouping Font { get; init; } = new();
    public sealed class FontGrouping
    {
        [ToolTip("Font family of the track text.")]
        public FontFamilyConfig FontFamily { get; init; } = FontFamilyConfig.SegoeMono;

        [ToolTip("Font size of the track text.")]
        [IntRange(5, 32, 1)]
        public int Size { get; init; } = 10;
    }

    [ConfigGrouping("Spectrum", "Adjust the frequency bands and how often the HUD redraws.")]
    public SpectrumGrouping Spectrum { get; init; } = new();
    public sealed class SpectrumGrouping
    {
        [ToolTip("Number of frequency bands shown by the visualizer.")]
        [IntRange(5, 40, 1)]
        public int BandCount { get; init; } = 16;

        [ToolTip("Render refresh rate of the HUD in Hz.\nLower values save CPU, higher values make the bars more responsive.")]
        [IntRange(10, 120, 5)]
        public int RefreshRate { get; init; } = 60;
    }

    [ConfigGrouping("Now Playing", "Adjust how the currently playing track is shown.")]
    public NowPlayingGrouping NowPlaying { get; init; } = new();
    public sealed class NowPlayingGrouping
    {
        [ToolTip("Shows the artist and title of the track playing on your main output device.\nNothing is shown when no media is playing.")]
        public bool ShowText { get; init; } = true;

        [ToolTip("Appends the album title to the track text, separated by a |.")]
        public bool ShowAlbum { get; init; } = false;

        [ToolTip("Scrolls the track text horizontally when it is too long for the HUD.\nWhen disabled the text is shortened to fit instead.")]
        public bool ScrollText { get; init; } = true;
    }
}