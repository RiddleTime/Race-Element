using RaceElement.Core.Jobs.Loop;

namespace RaceElement.HUD.Common.Overlays.Pitwall.AudioSpectrum;

/// <summary>
/// Worker job that drives the <see cref="SpectrumAnalyzer"/> at the configured refresh rate.
/// </summary>
internal sealed class SpectrumJob(SpectrumAnalyzer analyzer) : AbstractLoopJob
{
    /// <inheritdoc />
    public sealed override void RunAction() => analyzer.Process();

    /// <inheritdoc />
    public override void AfterCancel() => analyzer.Shutdown();
}