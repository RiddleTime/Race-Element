using RaceElement.HUD.Overlay.Configuration;

namespace RaceElement.HUD.Common.Overlays.Pitwall.DrawingBenchmark;

internal sealed class DrawingBenchmarkConfiguration : OverlayConfiguration
{
    [ConfigGrouping("Benchmark Settings", "Configure the drawing workload")]
    public BenchGrouping Bench { get; init; } = new();

    public sealed class BenchGrouping
    {
        [ToolTip("Number of elements drawn per benchmark frame. More elements = more draw calls.")]
        [IntRange(1, 400, 1)]
        public int ElementCount { get; init; } = 64;

        [ToolTip("Shapes drawn per element (rounded rectangles of decreasing size).")]
        [IntRange(1, 8, 1)]
        public int ComplexityPerElement { get; init; } = 3;

        [ToolTip("Edge length of the off-screen benchmark bitmap in pixels.")]
        [IntRange(64, 512, 16)]
        public int DrawingDimension { get; init; } = 256;

        [ToolTip("Benchmark frames per second.")]
        [IntRange(1, 60, 1)]
        public int FramesPerSecond { get; init; } = 30;

        [ToolTip("Write results to the log when the overlay is stopped.")]
        public bool LogResults { get; init; } = true;
    }
}