using RaceElement.Core.Jobs.Loop;
using RaceElement.Data.Common;
using System;

namespace RaceElement.HUD.Common.Overlays.Space.GamePerformance;

/// <summary>
/// Samples the ping on its own loop at the provider rate and keeps the highest value per
/// 200 ms bucket, so brief spikes are never missed between samples.
/// </summary>
internal sealed class PingGraphJob : AbstractLoopJob
{
    public GamePerformanceOverlay Overlay { get; private init; }
    public readonly double[] Bars;
    public int Count;
    public int Write = -1;
    public bool Dirty;
    internal readonly object _lock = new();

    private double _bucketMax;
    private int _tick;

    public PingGraphJob(GamePerformanceOverlay overlay, int width)
    {
        Overlay = overlay;
        Bars = new double[width];
    }

    /// <summary>Deterministic pattern for the preview image.</summary>
    public void FillPreview()
    {
        lock (_lock)
        {
            Array.Clear(Bars);
            Count = Bars.Length;
            Write = Bars.Length - 1;
            for (int i = 0; i < Bars.Length; i++)
                Bars[i] = 40 + 25 * Math.Sin(i * 0.2);
            Dirty = true;
        }
    }

    public sealed override void RunAction()
    {
        if (!Overlay.ShouldRender())
            return;

        double ping = SimDataProvider.LocalShip.Game.Debug.Network.PingMs;
        _bucketMax = Math.Max(_bucketMax, ping);

        // 100 Hz loop, one bucket every 20 ticks (200 ms = 5 Hz).
        if (++_tick % 20 == 0)
        {
            lock (_lock)
            {
                Write = (Write + 1) % Bars.Length;
                Bars[Write] = _bucketMax;
                Count = Math.Min(Count + 1, Bars.Length);
                Dirty = true;
            }
            _bucketMax = 0;
        }
    }
}