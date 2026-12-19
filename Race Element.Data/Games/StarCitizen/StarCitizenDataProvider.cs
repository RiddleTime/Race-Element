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
                if (frame.Vehicle is not null)
                    MapVehicle(frame.Vehicle, frame.Weapons);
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
    /// Copies the latest vehicle frame into <paramref name="localShip"/> for consumers.
    /// </summary>
    public void UpdateShipData(ref LocalShipData localShip)
    {
        lock (_lock)
        {
            localShip = _localShip;
        }
    }

    private void MapVehicle(VehicleTelemetry vehicle, WeaponsTelemetry? weapons)
    {
        var ship = new LocalShipData();

        ship.General.Name = vehicle.Name;
        ship.General.ClassName = vehicle.ClassName;
        ship.General.Manufacturer = vehicle.Manufacturer;
        ship.General.VehicleType = vehicle.Type.ToString();
        ship.General.LightsOn = vehicle.LightsOn;
        ship.General.Health = vehicle.ReportedHealth;
        if (vehicle.MasterMode is { } masterMode)
        {
            ship.General.MasterMode = masterMode.Mode.ToString();
            ship.General.MasterModeSpooled = masterMode.Spooled;
        }

        if (vehicle.Flight is { } flight)
        {
            ship.Flight.IsLanded = flight.IsLanded;
            ship.Flight.LandingGear = flight.LandingGear?.ToString();
            ship.Flight.Vtol = flight.Vtol?.ToString();
            ship.Flight.Transformation = flight.Transformation?.ToString();

            if (flight.Instruments is { } instruments)
            {
                ship.Physics.SpeedMps = instruments.Speed;
                ship.Physics.VerticalSpeedMps = instruments.VerticalSpeed;
                ship.Physics.HeadingDegrees = instruments.Heading;
                ship.Physics.AltitudeMeters = instruments.Altitude;
                ship.Physics.RadarAltitudeMeters = instruments.RadarAltitude;
                ship.Physics.AtmosphericDensity = instruments.AtmosphericDensity;

                ship.Fuel.HydrogenFuel = instruments.HydrogenFuel;
                ship.Fuel.QuantumFuel = instruments.QuantumFuel;
                ship.Fuel.ReportedQuantumFuel = instruments.ReportedQuantumFuel;

                if (instruments.GMeter is { } gMeter)
                {
                    ship.Physics.GForceCurrent = gMeter.Current;
                    ship.Physics.GForceMax = gMeter.Max;
                }

                if (instruments.Boost is { } boost)
                {
                    ship.Boost.Engaged = boost.Engaged;
                    ship.Boost.Output = boost.Output;
                    ship.Boost.Reserves = boost.Reserves;
                    ship.Boost.Critical = boost.Critical;
                }
            }
        }

        if (vehicle.Shields is { } shields)
        {
            ship.Shields.Level = shields.Level;
            ship.Shields.Faces = [.. shields.Faces];
        }

        if (vehicle.Power is { } power)
        {
            ship.Power.Powerplants = power.Powerplants;
            ship.Power.Engines = power.Engines;
            ship.Power.Weapons = power.Weapons;
            ship.Power.Coolers = power.Coolers;
            ship.Power.LifeSupport = power.LifeSupport;
            ship.Power.GravityGenerators = power.GravityGenerators;
            ship.Power.Sensors = power.Sensors;
            ship.Power.ShieldGenerators = power.ShieldGenerators;
            ship.Power.ShieldEmitters = power.ShieldEmitters;
        }

        if (vehicle.QuantumTravel is { } quantum)
        {
            ship.Quantum.State = quantum.State.ToString();
            ship.Quantum.SpoolRatio = quantum.SpoolRatio;
            ship.Quantum.CalibrationRatio = quantum.CalibrationRatio;
            ship.Quantum.Destination = quantum.Destination?.DisplayName ?? string.Empty;
            ship.Quantum.EtaSeconds = quantum.EtaSeconds;
            ship.Quantum.RemainingDistanceMeters = quantum.RemainingDistanceMeters;
        }

        if (weapons is not null)
        {
            ship.Weapons.PresetIndex = weapons.PresetIndex;
            ship.Weapons.PresetName = weapons.PresetName;
            foreach (var weapon in weapons.Weapons)
            {
                ship.Weapons.Items.Add(new ShipWeaponData
                {
                    Name = weapon.Name,
                    IsPowered = weapon.IsPowered,
                    ReadyToFire = weapon.ReadyToFire,
                    InPreset = weapon.InPreset,
                });
            }
            foreach (var countermeasure in weapons.Countermeasures)
            {
                ship.Weapons.Countermeasures.Add(new ShipCountermeasureData
                {
                    Type = countermeasure.Type.ToString(),
                    Amount = countermeasure.Amount,
                });
            }
        }

        lock (_lock)
        {
            _localShip = ship;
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