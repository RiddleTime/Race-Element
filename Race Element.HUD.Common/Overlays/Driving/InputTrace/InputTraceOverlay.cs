using Race_Element.Core.Jobs.Loop;
using RaceElement.Data.Common;
using RaceElement.Data.Games;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.Util.SystemExtensions;
using System.Collections.Concurrent;
using System.Drawing;

namespace RaceElement.HUD.Common.Overlays.Driving.InputTrace;

[Overlay(
    Name = "Input Trace",
    Description = "Live graph of steering, throttle and brake inputs.",
    Version = 1.00,
    Authors = ["Reinier Klarenberg, Dirk Wolf"],
    OverlayType = OverlayType.Drive,
    OverlayCategory = OverlayCategory.Inputs,
    UnsupportedGames = Game.MicrosoftFlightSimulator2020 | Game.MicrosoftFlightSimulator2024 | Game.StarCitizen
)]
internal sealed class InputTraceOverlay(Rectangle rectangle) : CommonAbstractOverlay(rectangle, "Input Trace")
{
    private readonly InputTraceConfiguration _config = new();
    private readonly ConcurrentQueue<InputsData> _dataQueue = [];
    private DataCollector? _dataCollector;
    private InputGraph? _graph;

    public sealed override void BeforeStart()
    {
        this.Width = _config.Chart.Width;
        this.Height = _config.Chart.Height;
        this.RefreshRateHz = _config.Chart.HudRefreshRate;
        this.RefreshRateHz.ClipMax(_config.Data.Herz);

        _graph = new InputGraph(0, 0, _config.Chart.Width - 1, _config.Chart.Height - 1, this._config);

        for (int i = 0; i < _config.Chart.Width - 1; i++) _dataQueue.Enqueue(new(0, 0, 50, 0, 40, false, false));

        if (!IsPreviewing)
        {
            _dataCollector = new(_config) { IntervalMillis = (int)(1000f / _config.Data.Herz) };
            _dataCollector.OnCollected += OnNewData;
            _dataCollector.Run();
        }
    }

    private void OnNewData(object? sender, InputsData e)
    {
        if (_dataQueue.Count >= _config.Chart.Width - 1)
            _dataQueue.TryDequeue(out InputsData _);

        _dataQueue.Enqueue(e);
    }

    public sealed override void BeforeStop()
    {
        if (!IsPreviewing && _dataCollector != null)
        {
            _dataCollector.OnCollected -= OnNewData;
            _dataCollector.Dispose();
        }

        _graph?.Dispose();
    }

    public sealed override void Render(Graphics g) => _graph?.Draw(g, _dataQueue);
}

internal readonly record struct InputsData(int Throttle, int Brake, int Steering, int Clutch, int Speed, bool TractionControlActivation, bool AbsActivation);
internal sealed class DataCollector(InputTraceConfiguration InputTraceConfig) : AbstractCollectionJob<InputsData>
{
    public sealed override InputsData Collect
    {
        get
        {
            int speed = (int)SimDataProvider.LocalCar.Physics.Velocity;
            speed.Clip(0, InputTraceConfig.Data.MaxSpeed);
            int scaledSpeed = (int)(100f * speed / InputTraceConfig.Data.MaxSpeed);
            return new()
            {
                Throttle = (int)(SimDataProvider.LocalCar.Inputs.Throttle * 100f),
                Brake = (int)(SimDataProvider.LocalCar.Inputs.Brake * 100),
                Steering = (int)(((SimDataProvider.LocalCar.Inputs.Steering + 1.0f) / 2f) * 100f),
                Speed = scaledSpeed,
                Clutch = (int)(SimDataProvider.LocalCar.Inputs.Clutch * 100f),
                TractionControlActivation = SimDataProvider.LocalCar.Electronics.TractionControlActivation > 0,
                AbsActivation = SimDataProvider.LocalCar.Electronics.AbsActivation > 0,
            };
        }
    }
}
