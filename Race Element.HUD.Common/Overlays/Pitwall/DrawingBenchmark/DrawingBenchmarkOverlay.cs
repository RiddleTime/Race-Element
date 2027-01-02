using RaceElement.HUD.Overlay.Internal;
using RaceElement.HUD.Overlay.Util;
using RaceElement.Util;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;

namespace RaceElement.HUD.Common.Overlays.Pitwall.DrawingBenchmark;

[Overlay(Name = "Drawing Benchmark",
Description = "Benches the drawing engine (System.Drawing.Managed).The benchmark rendering happens off-screen, lower times are better times.",
OverlayType = OverlayType.Pitwall,
Version = 1.00,
Authors = ["Reinier Klarenberg"])]
internal sealed class DrawingBenchmarkOverlay : CommonAbstractOverlay
{
    private readonly DrawingBenchmarkConfiguration _config = new();

    private DrawingBenchmarkJob _benchmarkJob;

    private InfoPanel _panel;

    public DrawingBenchmarkOverlay(Rectangle rectangle) : base(rectangle, "Drawing Benchmark")
    {
        this.RefreshRateHz = 1;
    }

    public sealed override void BeforeStart()
    {
        Width = 700;
        Height = 65;
        _panel = new(10, 700);
        if (IsPreviewing) return;

        _benchmarkJob = new(_config.Bench.ElementCount, _config.Bench.ComplexityPerElement, _config.Bench.DrawingDimension)
        {
            IntervalMillis = 1000 / _config.Bench.FramesPerSecond
        };
        _benchmarkJob.Run();
    }

    public sealed override void BeforeStop()
    {
        try
        {
            if (!IsPreviewing && _config.Bench.LogResults)
                WriteBenchmarkResults();
        }
        finally
        {
            _benchmarkJob?.Dispose();
            _benchmarkJob = null;
            _panel?.Dispose();
            _panel = null;
        }
    }

    private void WriteBenchmarkResults()
    {
        List<double> times = [.. _benchmarkJob.FrameTimesMs];
        if (times.Count == 0) return;

        var (min, max, mean, _, _) = CalculateMetrics(times);
        StringBuilder sb = new("-- Drawing Benchmark HUD results --");
        sb.Append($"\nElements: {_config.Bench.ElementCount}, Complexity/element: {_config.Bench.ComplexityPerElement}, Size: {_config.Bench.DrawingDimension}, FPS: {_config.Bench.FramesPerSecond}");
        sb.AppendLine($", Frames: {times.Count}.");
        sb.AppendLine($"Frame MS: Min: {min:F4}, Avg: {mean:F4}, Max: {max:F4}, FPS equivalent: {1000 / mean:F1}.");
        LogWriter.WriteToLog(sb.ToString());
    }

    public sealed override bool ShouldRender() => true;

    public sealed override void Render(Graphics g)
    {
        if (IsPreviewing) return;

        List<double> times = [.. _benchmarkJob.FrameTimesMs];
        if (times.Count > 5)
        {
            var (min, max, mean, median, std) = CalculateMetrics(times);
            _panel.AddLine("", $"Elements: {_config.Bench.ElementCount} x {_config.Bench.ComplexityPerElement} shapes, Size: {_config.Bench.DrawingDimension}");
            _panel.AddLine("Frame MS", $"Min: {min:F3}, Avg: {mean:F3}, Max: {max:F3}, StDev: {std:F3}");
            _panel.AddLine("FPS", $"{1000 / mean:F1} (median {median:F3} ms)");
            _panel.Draw(g);
        }
    }

    private static (double min, double max, double mean, double median, double std) CalculateMetrics(List<double> list)
    {
        double mean = list.Average();
        double std = Math.Sqrt(list.Aggregate(0.0, (a, x) => a + (x - mean) * (x - mean)) / list.Count);
        List<double> sorted = [.. list.OrderBy(x => x)];
        double median = sorted.Count % 2 == 0 ? (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2 : sorted[sorted.Count / 2];
        return (sorted[0], sorted[^1], mean, median, std);
    }
}