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

    /// <summary>Guards the one-shot clear when the game exits or telemetry goes stale; reset as soon as frames resume.</summary>
    private bool _cleared;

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
            // Clear stale data once when the game exits (process gone) or telemetry goes stale (frames stopped);
            // incoming frames repopulate it again, so consumers never render leftovers from a previous session.
            if (!_cleared && (!GameManager.IsGameRunning || !HasTelemetry()))
            {
                _localShip = new LocalShipData();
                _cleared = true;
            }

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
            _cleared = false;

            if (frame.Vehicle is { } vehicle)
                MapVehicle(vehicle);

            if (frame.Weapons is { } weapons)
                MapWeapons(weapons);

            if (frame.Actor is { } actor)
                MapActor(actor);

            if (frame.ForceFeedback is { } forceFeedback)
                MapForceFeedback(forceFeedback);

            if (frame.Turret is { } turret)
                MapTurret(turret);

            if (frame.Game is { } game)
                MapGame(game);

            // Events are transient per frame; always replace the list.
            MapEvents(frame.Events);

            if (frame.Header is { } header)
            {
                _localShip.Header.Sequence = header.Sequence;
                _localShip.Header.GameTimeUnixMilliseconds = header.GameTimeUnixMilliseconds;
            }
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

        if (vehicle.Doors is { } doors)
        {
            _localShip.General.Doors.OpenState = doors.OpenState.ToString();
            _localShip.General.Doors.LockState = doors.LockState.ToString();
        }

        if (vehicle.Annunciators is { } annunciators)
        {
            _localShip.General.Annunciators.Power = annunciators.Power.ToString();
            _localShip.General.Annunciators.Weapons = annunciators.Weapons.ToString();
            _localShip.General.Annunciators.Thrusters = annunciators.Thrusters.ToString();
            _localShip.General.Annunciators.Shields = annunciators.Shields.ToString();
            _localShip.General.Annunciators.Coolers = annunciators.Coolers.ToString();
            _localShip.General.Annunciators.QuantumDrive = annunciators.QuantumDrive.ToString();
            _localShip.General.Annunciators.Radar = annunciators.Radar.ToString();
            _localShip.General.Annunciators.Proximity = annunciators.Proximity.ToString();
            _localShip.General.Annunciators.Hit = annunciators.Hit.ToString();
            _localShip.General.Annunciators.Missile = annunciators.Missile.ToString();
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

            if (flight.Settings is { } settings)
                MapFlightSettings(settings);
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

        if (weapons.Settings is { } settings)
        {
            _localShip.Weapons.Settings.FallbackConvergenceDistance = settings.FallbackConvergenceDistance;
            _localShip.Weapons.Settings.MagnifiedUi = settings.MagnifiedUi;
            _localShip.Weapons.Settings.PrecisionLines = settings.PrecisionLines;
            _localShip.Weapons.Settings.StaggeredFire = settings.StaggeredFire;
            _localShip.Weapons.Settings.UseLagPips = settings.UseLagPips;
            _localShip.Weapons.Settings.UseSinglePips = settings.UseSinglePips;
            _localShip.Weapons.Settings.UseFadingPips = settings.UseFadingPips;
            _localShip.Weapons.Settings.GimbalsLocked = settings.GimbalsLocked;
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

            if (state.TrackedContract is { } contract)
            {
                _localShip.Player.State.Contract.Revision = contract.Revision;
                if (contract.Details is { } details)
                {
                    _localShip.Player.State.Contract.Title = details.Title;
                    _localShip.Player.State.Contract.GiverName = details.GiverName;
                    _localShip.Player.State.Contract.CurrentObjective = details.CurrentObjective ?? string.Empty;
                    _localShip.Player.State.Contract.ObjectivesCompleted = details.ObjectivesCompleted;
                    _localShip.Player.State.Contract.ObjectivesTotal = details.ObjectivesTotal;
                    _localShip.Player.State.Contract.EndsAtUnixMilliseconds = details.EndsAtUnixMilliseconds;
                }
                _localShip.Player.State.Contract.IsPending = contract.IsPending;
                _localShip.Player.State.Contract.DetailsRevision = contract.DetailsRevision;
            }

            if (state.Location is { } location)
            {
                _localShip.Player.State.Location.Hierarchy = [.. location.Hierarchy.Select(x => x.DisplayName)];
                _localShip.Player.State.Location.Jurisdiction = location.Jurisdiction?.DisplayName ?? string.Empty;
                _localShip.Player.State.Location.ArmisticeZone = location.ArmisticeZone;
            }
        }

        if (actor.Environment is { } environment)
        {
            _localShip.Player.Environment.ExternalTemperature = environment.ExternalTemperature;
            _localShip.Player.Environment.AmbientRadiationRate = environment.AmbientRadiationRate;
            _localShip.Player.Environment.BreathableAtmosphere = environment.BreathableAtmosphere;
        }
    }

    private void MapFlightSettings(FlightSettings settings)
    {
        var target = _localShip.Flight.Settings;
        MapAvailability(target.Coupled, settings.Coupled);
        MapAvailability(target.Esp, settings.Esp);
        MapAvailability(target.GravityCompensation, settings.GravityCompensation);
        MapAvailability(target.GSafe, settings.GSafe);
        MapAvailability(target.CruiseMode, settings.CruiseMode);
        MapAvailability(target.SpeedLimiter, settings.SpeedLimiter);
        MapAvailability(target.ProximityAssist, settings.ProximityAssist);
        MapAvailability(target.ProximityAssistLanding, settings.ProximityAssistLanding);
        MapAvailability(target.Stability, settings.Stability);
        MapAvailability(target.Core, settings.Core);
        MapAvailability(target.WindCompensation, settings.WindCompensation);
        MapAvailability(target.CommandBehaviour, settings.CommandBehaviour);

        target.SpacebrakeEnablesBoost = settings.SpacebrakeEnablesBoost;
        target.AdvancedHudScm = settings.AdvancedHudScm;
        target.AdvancedHudNav = settings.AdvancedHudNav;
        target.AdvancedHudLabels = settings.AdvancedHudLabels;
        target.CoursePrediction = settings.CoursePrediction;
        target.GSafeDisabledByBoost = settings.GSafeDisabledByBoost;
        target.LightAmplification = settings.LightAmplification;
    }

    private void MapForceFeedback(ForceFeedbackTelemetry forceFeedback)
    {
        var target = _localShip.ForceFeedback;
        MapAxis(target.Angular.X, forceFeedback.Angular?.X);
        MapAxis(target.Angular.Y, forceFeedback.Angular?.Y);
        MapAxis(target.Angular.Z, forceFeedback.Angular?.Z);
        MapAxis(target.Linear.X, forceFeedback.Linear?.X);
        MapAxis(target.Linear.Y, forceFeedback.Linear?.Y);
        MapAxis(target.Linear.Z, forceFeedback.Linear?.Z);
        target.Gunfire = forceFeedback.Gunfire;
        target.StickShaker = forceFeedback.StickShaker;
    }

    private void MapTurret(TurretTelemetry turret)
    {
        _localShip.Turret.LightAmplification = turret.LightAmplification;
    }

    private void MapGame(GameTelemetry game)
    {
        _localShip.Game.State = game.State.ToString();
        _localShip.Game.MenuOpen = game.MenuOpen;
        _localShip.Game.GameMode = game.GameMode;

        if (game.Debug is not { } debug) return;

        var target = _localShip.Game.Debug;
        target.Fps = debug.Fps;
        target.FrameTimeMs = debug.FrameTimeMs;
        target.MainThreadMs = debug.MainThreadMs;
        target.RenderThreadMs = debug.RenderThreadMs;
        target.GpuMs = debug.GpuMs;
        target.UniverseTimeUnixMilliseconds = debug.UniverseTimeUnixMilliseconds;
        target.ShardId = debug.ShardId ?? string.Empty;
        target.ShardName = debug.ShardName ?? string.Empty;

        if (debug.VideoMemory is { } videoMemory)
        {
            target.VideoMemory.UsedMb = videoMemory.UsedMb;
            target.VideoMemory.BudgetMb = videoMemory.BudgetMb;
        }
        if (debug.Network is { } network)
        {
            target.Network.PingMs = network.PingMs;
            target.Network.PacketLossPercent = network.PacketLossPercent;
            target.Network.BitsPerSecondIn = network.BitsPerSecondIn;
            target.Network.BitsPerSecondOut = network.BitsPerSecondOut;
        }
        if (debug.Server is { } server)
        {
            target.Server.Fps = server.Fps;
            target.Server.MinFrameTimeMs = server.MinFrameTimeMs;
            target.Server.MaxFrameTimeMs = server.MaxFrameTimeMs;
            target.Server.HitchCount = server.HitchCount;
        }
    }

    private void MapEvents(ValueList<GameEventType> events)
    {
        _localShip.Events.Clear();
        foreach (var eventType in events)
            _localShip.Events.Add(eventType.ToString());
    }

    private static void MapAvailability(ShipSettingAvailability target, Availability? source)
    {
        target.Enabled = source?.Enabled;
        target.Active = source?.Active;
    }

    private static void MapAxis(ShipAxisFeedbackData target, AxisFeedback? source)
    {
        target.Resistance = source?.Resistance ?? 0;
        target.Damping = source?.Damping ?? 0;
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