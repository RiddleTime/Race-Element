using RaceElement.Data.Common.SimulatorData;
using RaceElement.Data.Common.SimulatorData.LocalCar;
using RaceElement.Data.Common.SimulatorData.LocalShip;
using ROBdk97.ScLocalTelemetry.Client;
using ROBdk97.ScLocalTelemetry.Models;
using System.Diagnostics;

namespace RaceElement.Data.Games.StarCitizen;

/// <summary>
/// Reads Star Citizen's local gRPC telemetry service (enabled in the game under FOIP options &gt; Game Telemetry).
/// The client reconnects while the game isn't running, so Race Element can be started first.
/// </summary>
internal sealed class StarCitizenDataProvider : AbstractSimDataProvider
{
    private readonly Lock _lock = new();
    private LocalShipData _localShip = new();

    private StarCitizenTelemetryClient? _client;
    private CancellationTokenSource? _cts;
    private Task? _receiveTask;
    private long _lastFrameTickCount;

    /// <summary>Freshness window used by <see cref="HasTelemetry"/>: frames older than this count as disconnected.</summary>
    private const long TelemetryTimeoutMillis = 5000;

    internal sealed override int PollingRate() => 100;

    internal sealed override void Start()
    {
        var settings = new StarCitizenSettings().Get();
        if (string.IsNullOrWhiteSpace(settings.Passphrase))
        {
            Debug.WriteLine("Star Citizen telemetry: no passphrase configured (Settings > Games > Star Citizen).");
            return;
        }

        var options = new StarCitizenTelemetryOptions
        {
            Passphrase = settings.Passphrase.Trim(),
            // Race Element only reads telemetry; action discovery isn't needed.
            AutoDiscoverActions = false,
        };
        if (Uri.TryCreate(settings.Address, UriKind.Absolute, out var address))
            options.Address = address;

        _cts = new CancellationTokenSource();
        _client = new StarCitizenTelemetryClient(options, logger: null);
        _receiveTask = Task.Run(() => ReceiveLoopAsync(_cts.Token));
    }

    internal sealed override void Stop()
    {
        _cts?.Cancel();
        try
        {
            _receiveTask?.Wait(2000);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }

        _cts?.Dispose();
        _cts = null;
        _client?.Dispose();
        _client = null;
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        try
        {
            await foreach (var frame in _client!.ReadTelemetryWithReconnectAsync(cancellationToken: ct))
            {
                Interlocked.Exchange(ref _lastFrameTickCount, Environment.TickCount64);
                MapFrame(frame);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on Stop().
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Star Citizen telemetry receive loop stopped: {ex}");
        }
    }

    /// <summary>
    /// Copies the latest ship and player data into <paramref name="localShip"/> for consumers.
    /// </summary>
    public void UpdateShipData(ref LocalShipData localShip)
    {
        lock (_lock)
        {
            localShip = _localShip;
        }
    }

    /// <summary>
    /// Frames are partial: only the sections the game sent are mapped, everything else keeps its previous value.
    /// </summary>
    private void MapFrame(TelemetryFrame frame)
    {
        lock (_lock)
        {
            if (frame.Vehicle is { } vehicle)
                MapVehicle(vehicle);

            if (frame.Weapons is { } weapons)
                MapWeapons(weapons);

            if (frame.Actor is { } actor)
                MapActor(actor);
        }
    }

    private void MapVehicle(VehicleTelemetry vehicle)
    {
        _localShip.General.Name = vehicle.Name;
        _localShip.General.ClassName = vehicle.ClassName;
        _localShip.General.Manufacturer = vehicle.Manufacturer;
        _localShip.General.VehicleType = vehicle.Type.ToString();
        _localShip.General.LightsOn = vehicle.LightsOn;
        _localShip.General.Health = vehicle.ReportedHealth;
        if (vehicle.MasterMode is { } masterMode)
        {
            _localShip.General.MasterMode = masterMode.Mode.ToString();
            _localShip.General.MasterModeSpooled = masterMode.Spooled;
        }

        if (vehicle.Flight is { } flight)
        {
            _localShip.Flight.IsLanded = flight.IsLanded;
            _localShip.Flight.LandingGear = flight.LandingGear?.ToString();
            _localShip.Flight.Vtol = flight.Vtol?.ToString();
            _localShip.Flight.Transformation = flight.Transformation?.ToString();

            if (flight.Instruments is { } instruments)
            {
                _localShip.Physics.SpeedMps = instruments.Speed;
                _localShip.Physics.VerticalSpeedMps = instruments.VerticalSpeed;
                _localShip.Physics.HeadingDegrees = instruments.Heading;
                _localShip.Physics.AltitudeMeters = instruments.Altitude;
                _localShip.Physics.RadarAltitudeMeters = instruments.RadarAltitude;
                _localShip.Physics.AtmosphericDensity = instruments.AtmosphericDensity;

                _localShip.Fuel.HydrogenFuel = instruments.HydrogenFuel;
                _localShip.Fuel.QuantumFuel = instruments.QuantumFuel;
                _localShip.Fuel.ReportedQuantumFuel = instruments.ReportedQuantumFuel;

                if (instruments.GMeter is { } gMeter)
                {
                    _localShip.Physics.GForceCurrent = gMeter.Current;
                    _localShip.Physics.GForceMax = gMeter.Max;
                }

                if (instruments.Boost is { } boost)
                {
                    _localShip.Boost.Engaged = boost.Engaged;
                    _localShip.Boost.Output = boost.Output;
                    _localShip.Boost.Reserves = boost.Reserves;
                    _localShip.Boost.Critical = boost.Critical;
                }
            }
        }

        if (vehicle.Shields is { } shields)
        {
            _localShip.Shields.Level = shields.Level;
            _localShip.Shields.Faces = [.. shields.Faces];
        }

        if (vehicle.Power is { } power)
        {
            _localShip.Power.Powerplants = power.Powerplants;
            _localShip.Power.Engines = power.Engines;
            _localShip.Power.Weapons = power.Weapons;
            _localShip.Power.Coolers = power.Coolers;
            _localShip.Power.LifeSupport = power.LifeSupport;
            _localShip.Power.GravityGenerators = power.GravityGenerators;
            _localShip.Power.Sensors = power.Sensors;
            _localShip.Power.ShieldGenerators = power.ShieldGenerators;
            _localShip.Power.ShieldEmitters = power.ShieldEmitters;
        }

        if (vehicle.QuantumTravel is { } quantum)
        {
            _localShip.Quantum.State = quantum.State.ToString();
            _localShip.Quantum.SpoolRatio = quantum.SpoolRatio;
            _localShip.Quantum.CalibrationRatio = quantum.CalibrationRatio;
            _localShip.Quantum.Destination = quantum.Destination?.DisplayName ?? string.Empty;
            _localShip.Quantum.EtaSeconds = quantum.EtaSeconds;
            _localShip.Quantum.RemainingDistanceMeters = quantum.RemainingDistanceMeters;
        }
    }

    private void MapWeapons(WeaponsTelemetry weapons)
    {
        _localShip.Weapons.PresetIndex = weapons.PresetIndex;
        _localShip.Weapons.PresetName = weapons.PresetName;
        _localShip.Weapons.Items.Clear();
        foreach (var weapon in weapons.Weapons)
        {
            _localShip.Weapons.Items.Add(new ShipWeaponData
            {
                Name = weapon.Name,
                IsPowered = weapon.IsPowered,
                ReadyToFire = weapon.ReadyToFire,
                InPreset = weapon.InPreset,
            });
        }
        _localShip.Weapons.Countermeasures.Clear();
        foreach (var countermeasure in weapons.Countermeasures)
        {
            _localShip.Weapons.Countermeasures.Add(new ShipCountermeasureData
            {
                Type = countermeasure.Type.ToString(),
                Amount = countermeasure.Amount,
            });
        }
    }

    private void MapActor(ActorTelemetry actor)
    {
        if (actor.Vitals is { } vitals)
        {
            if (vitals.Health is { } health)
            {
                _localShip.Player.Vitals.Health = health.Current;
                _localShip.Player.Vitals.MaxHealth = health.Max;
            }
            if (vitals.Oxygen is { } oxygen)
            {
                _localShip.Player.Vitals.Oxygen = oxygen.Current;
                _localShip.Player.Vitals.MaxOxygen = oxygen.Max;
            }
            if (vitals.Hunger is { } hunger)
            {
                _localShip.Player.Vitals.Hunger = hunger.Current;
                _localShip.Player.Vitals.MaxHunger = hunger.Max;
            }
            if (vitals.Thirst is { } thirst)
            {
                _localShip.Player.Vitals.Thirst = thirst.Current;
                _localShip.Player.Vitals.MaxThirst = thirst.Max;
            }
            if (vitals.BodyTemperature is { } bodyTemperature)
            {
                _localShip.Player.Vitals.BodyTemperature = bodyTemperature.Current;
                _localShip.Player.Vitals.MaxBodyTemperature = bodyTemperature.Max;
            }
            _localShip.Player.Vitals.HeartRate = vitals.HeartRate;
            _localShip.Player.Vitals.Gravity = vitals.Gravity;
            _localShip.Player.Vitals.Pressure = vitals.Pressure;
            _localShip.Player.Vitals.IntoxicationLevel = vitals.IntoxicationLevel;
        }

        if (actor.State is { } state)
        {
            _localShip.Player.State.Locomotion = state.Locomotion.ToString();
            _localShip.Player.State.CrewRole = state.CrewRole.ToString();
            _localShip.Player.State.SeatName = state.SeatName;
            _localShip.Player.State.UecBalance = state.UecBalance;
            _localShip.Player.State.PlayerName = state.PlayerName;
            _localShip.Player.State.OperatorMode = state.OperatorMode?.ToString() ?? "Unknown";
            _localShip.Player.State.CrimeStat = state.CrimeStat;
        }

        if (actor.Environment is { } environment)
        {
            _localShip.Player.Environment.ExternalTemperature = environment.ExternalTemperature;
            _localShip.Player.Environment.AmbientRadiationRate = environment.AmbientRadiationRate;
            _localShip.Player.Environment.BreathableAtmosphere = environment.BreathableAtmosphere;
        }
    }

    /// <summary>
    /// Unused, as Star Citizen is a space sim and not a racing game.
    /// </summary>
    /// <param name="localCar"></param>
    /// <param name="sessionData"></param>
    /// <param name="gameData"></param>
    [Obsolete("Don't use as this data provider is a space simulator and not a racing game.")]
    public override void Update(ref LocalCarData localCar, ref SessionData sessionData, ref GameData gameData) { }

    [Obsolete]
    public override List<string> GetCarClasses() => [];

    public override bool HasTelemetry()
    {
        long lastFrame = Interlocked.Read(ref _lastFrameTickCount);
        return lastFrame > 0 && Environment.TickCount64 - lastFrame < TelemetryTimeoutMillis;
    }
}