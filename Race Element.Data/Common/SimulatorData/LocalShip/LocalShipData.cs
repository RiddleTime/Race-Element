namespace RaceElement.Data.Common.SimulatorData.LocalShip;

/// <summary>
/// Star Citizen specific data for the vehicle the player is currently in.
/// Values keep the game's wire units unless noted otherwise.
/// </summary>
public sealed record LocalShipData
{
    public ShipGeneralData General { get; internal set; } = new();

    public ShipPhysicsData Physics { get; internal set; } = new();

    public ShipFlightData Flight { get; internal set; } = new();

    public ShipShieldData Shields { get; internal set; } = new();

    public ShipPowerData Power { get; internal set; } = new();

    public ShipFuelData Fuel { get; internal set; } = new();

    public ShipBoostData Boost { get; internal set; } = new();

    public ShipQuantumData Quantum { get; internal set; } = new();

    public ShipWeaponsData Weapons { get; internal set; } = new();

    /// <summary>The player character (actor), independent of the vehicle.</summary>
    public ShipPlayerData Player { get; internal set; } = new();

    /// <summary>The turret the player operates, when any.</summary>
    public ShipTurretData Turret { get; internal set; } = new();

    /// <summary>Controller force-feedback intensities.</summary>
    public ShipForceFeedbackData ForceFeedback { get; internal set; } = new();

    /// <summary>Game state and optional performance diagnostics.</summary>
    public ShipGameTelemetryData Game { get; internal set; } = new();

    /// <summary>One-off game events reported in the latest frame; transient, not accumulated.</summary>
    public List<string> Events { get; internal set; } = [];

    /// <summary>Per-frame metadata, when supplied.</summary>
    public ShipHeaderData Header { get; internal set; } = new();
}

/// <summary>Player character data: vitals, state and surrounding environment.</summary>
public sealed record ShipPlayerData
{
    public ShipPlayerVitalsData Vitals { get; internal set; } = new();

    public ShipPlayerStateData State { get; internal set; } = new();

    public ShipPlayerEnvironmentData Environment { get; internal set; } = new();
}

public sealed record ShipPlayerVitalsData
{
    public double Health { get; internal set; }
    public double MaxHealth { get; internal set; }

    /// <summary>Blood oxygen saturation, not the remaining suit oxygen.</summary>
    public double Oxygen { get; internal set; }
    public double MaxOxygen { get; internal set; }

    public double Hunger { get; internal set; }
    public double MaxHunger { get; internal set; }

    public double Thirst { get; internal set; }
    public double MaxThirst { get; internal set; }

    /// <summary>Degrees Celsius.</summary>
    public double BodyTemperature { get; internal set; }
    public double MaxBodyTemperature { get; internal set; }

    /// <summary>Beats per minute.</summary>
    public double HeartRate { get; internal set; }

    /// <summary>G.</summary>
    public double Gravity { get; internal set; }

    /// <summary>Atmospheres.</summary>
    public double Pressure { get; internal set; }

    /// <summary>0 sober, 1 mild, 2 intoxicated or 3 overdosed.</summary>
    public int IntoxicationLevel { get; internal set; }
}

public sealed record ShipPlayerStateData
{
    /// <summary>How the character is moving: OnFoot, Eva, Seated or Unknown.</summary>
    public string Locomotion { get; internal set; } = "Unknown";

    /// <summary>Pilot, Gunner, Crew or Unknown.</summary>
    public string CrewRole { get; internal set; } = "Unknown";

    /// <summary>Name of the occupied seat; empty when not seated.</summary>
    public string SeatName { get; internal set; } = string.Empty;

    /// <summary>aUEC balance.</summary>
    public long UecBalance { get; internal set; }

    public string PlayerName { get; internal set; } = string.Empty;

    /// <summary>Operator mode: Flight, Combat, Turret, Mining, QuantumNavigation, ... or Unknown.</summary>
    public string OperatorMode { get; internal set; } = "Unknown";

    public uint CrimeStat { get; internal set; }

    /// <summary>Currently tracked contract, when supplied.</summary>
    public ShipContractData Contract { get; internal set; } = new();

    /// <summary>Reported location, when supplied.</summary>
    public ShipLocationData Location { get; internal set; } = new();
}

public sealed record ShipContractData
{
    public uint Revision { get; internal set; }
    public string Title { get; internal set; } = string.Empty;
    public string GiverName { get; internal set; } = string.Empty;
    public string CurrentObjective { get; internal set; } = string.Empty;
    public uint ObjectivesCompleted { get; internal set; }
    public uint ObjectivesTotal { get; internal set; }
    public long? EndsAtUnixMilliseconds { get; internal set; }

    /// <summary>Whether the retained details are waiting for a newer revision.</summary>
    public bool IsPending { get; internal set; }

    public uint? DetailsRevision { get; internal set; }
}

public sealed record ShipLocationData
{
    /// <summary>Location hierarchy, outermost first.</summary>
    public List<string> Hierarchy { get; internal set; } = [];

    public string Jurisdiction { get; internal set; } = string.Empty;

    public bool ArmisticeZone { get; internal set; }
}

public sealed record ShipPlayerEnvironmentData
{
    /// <summary>Degrees Celsius.</summary>
    public double ExternalTemperature { get; internal set; }

    public double AmbientRadiationRate { get; internal set; }

    public bool BreathableAtmosphere { get; internal set; }
}

public sealed record ShipGeneralData
{
    /// <summary>Display name of the ship, for example "Arrow".</summary>
    public string Name { get; internal set; } = string.Empty;

    /// <summary>The game's internal class name.</summary>
    public string ClassName { get; internal set; } = string.Empty;

    public string Manufacturer { get; internal set; } = string.Empty;

    /// <summary>Kind of vehicle: Spaceship, Ground, Gravlev, Boat or Unknown.</summary>
    public string VehicleType { get; internal set; } = "Unknown";

    public bool LightsOn { get; internal set; }

    /// <summary>Vehicle health as a 0-1 ratio; null when the game didn't report it.</summary>
    public float? Health { get; internal set; }

    /// <summary>Master mode: Navigation, Scm, Stealth or Unknown.</summary>
    public string MasterMode { get; internal set; } = "Unknown";

    /// <summary>Whether the master mode has finished spooling up.</summary>
    public bool MasterModeSpooled { get; internal set; }

    /// <summary>Combined door state.</summary>
    public ShipDoorsData Doors { get; internal set; } = new();

    /// <summary>Cockpit warning lights.</summary>
    public ShipAnnunciatorData Annunciators { get; internal set; } = new();
}

public sealed record ShipDoorsData
{
    /// <summary>Open, Closed or Unknown.</summary>
    public string OpenState { get; internal set; } = "Unknown";

    /// <summary>Locked, Unlocked or Unknown.</summary>
    public string LockState { get; internal set; } = "Unknown";
}

public sealed record ShipAnnunciatorData
{
    /// <summary>Each state is Nominal, Off, MinorFlashing, MinorOn, MajorFlashing, MajorOn or Unknown.</summary>
    public string Power { get; internal set; } = "Unknown";
    public string Weapons { get; internal set; } = "Unknown";
    public string Thrusters { get; internal set; } = "Unknown";
    public string Shields { get; internal set; } = "Unknown";
    public string Coolers { get; internal set; } = "Unknown";
    public string QuantumDrive { get; internal set; } = "Unknown";
    public string Radar { get; internal set; } = "Unknown";
    public string Proximity { get; internal set; } = "Unknown";
    public string Hit { get; internal set; } = "Unknown";
    public string Missile { get; internal set; } = "Unknown";
}

public sealed record ShipPhysicsData
{
    /// <summary>Speed in metres per second.</summary>
    public double SpeedMps { get; internal set; }

    /// <summary>Vertical speed in metres per second.</summary>
    public double VerticalSpeedMps { get; internal set; }

    /// <summary>Heading in degrees.</summary>
    public float HeadingDegrees { get; internal set; }

    public double GForceCurrent { get; internal set; }

    public double GForceMax { get; internal set; }

    /// <summary>Altitude in metres; null when unavailable (for example in space).</summary>
    public double? AltitudeMeters { get; internal set; }

    /// <summary>Radar altitude in metres; null when unavailable.</summary>
    public double? RadarAltitudeMeters { get; internal set; }

    /// <summary>Atmospheric density in kg/m^3.</summary>
    public double AtmosphericDensity { get; internal set; }
}

public sealed record ShipFlightData
{
    public bool IsLanded { get; internal set; }

    /// <summary>Landing gear state: Retracted, Deploying, Deployed, Retracting or null when not reported.</summary>
    public string? LandingGear { get; internal set; }

    /// <summary>VTOL state, null when the ship has no VTOL.</summary>
    public string? Vtol { get; internal set; }

    /// <summary>Transformation state (for convertible ships), null when not reported.</summary>
    public string? Transformation { get; internal set; }

    /// <summary>Flight control (IFCS) and HUD settings.</summary>
    public ShipFlightSettingsData Settings { get; internal set; } = new();
}

/// <summary>A setting's reported enablement/availability and whether it is currently in effect.</summary>
public sealed record ShipSettingAvailability
{
    public bool? Enabled { get; internal set; }
    public bool? Active { get; internal set; }
}

public sealed record ShipFlightSettingsData
{
    public ShipSettingAvailability Coupled { get; internal set; } = new();
    public ShipSettingAvailability Esp { get; internal set; } = new();
    public ShipSettingAvailability GravityCompensation { get; internal set; } = new();
    public ShipSettingAvailability GSafe { get; internal set; } = new();
    public ShipSettingAvailability CruiseMode { get; internal set; } = new();
    public ShipSettingAvailability SpeedLimiter { get; internal set; } = new();
    public ShipSettingAvailability ProximityAssist { get; internal set; } = new();
    public ShipSettingAvailability ProximityAssistLanding { get; internal set; } = new();
    public ShipSettingAvailability Stability { get; internal set; } = new();
    public ShipSettingAvailability Core { get; internal set; } = new();
    public ShipSettingAvailability WindCompensation { get; internal set; } = new();
    public ShipSettingAvailability CommandBehaviour { get; internal set; } = new();

    public bool SpacebrakeEnablesBoost { get; internal set; }
    public bool AdvancedHudScm { get; internal set; }
    public bool AdvancedHudNav { get; internal set; }
    public bool AdvancedHudLabels { get; internal set; }
    public bool CoursePrediction { get; internal set; }
    public bool GSafeDisabledByBoost { get; internal set; }
    public bool LightAmplification { get; internal set; }
}

public sealed record ShipShieldData
{
    /// <summary>Overall shield level as a 0-1 ratio.</summary>
    public double Level { get; internal set; }

    /// <summary>Per-face 0-1 ratios in front, back, left, right order (1, 2 or 4 entries).</summary>
    public double[] Faces { get; internal set; } = [];
}

public sealed record ShipPowerData
{
    public bool Powerplants { get; internal set; }
    public bool Engines { get; internal set; }
    public bool Weapons { get; internal set; }
    public bool Coolers { get; internal set; }
    public bool LifeSupport { get; internal set; }
    public bool GravityGenerators { get; internal set; }
    public bool Sensors { get; internal set; }
    public bool ShieldGenerators { get; internal set; }
    public bool ShieldEmitters { get; internal set; }
}

public sealed record ShipFuelData
{
    /// <summary>Hydrogen fuel as a 0-1 ratio.</summary>
    public double HydrogenFuel { get; internal set; }

    /// <summary>Quantum fuel as a 0-1 ratio; zero also represents an absent value.</summary>
    public double QuantumFuel { get; internal set; }

    /// <summary>Quantum fuel when explicitly reported; null when absent.</summary>
    public double? ReportedQuantumFuel { get; internal set; }
}

public sealed record ShipBoostData
{
    public bool Engaged { get; internal set; }

    /// <summary>Current boost output as a 0-1 ratio.</summary>
    public double Output { get; internal set; }

    /// <summary>Remaining boost reserves as a 0-1 ratio.</summary>
    public double Reserves { get; internal set; }

    /// <summary>Whether reserves are critically low.</summary>
    public bool Critical { get; internal set; }
}

public sealed record ShipQuantumData
{
    /// <summary>Quantum travel state: Off, Idle, Aligning, Traveling, Cooldown or Unknown.</summary>
    public string State { get; internal set; } = "Unknown";

    /// <summary>Reported spool ratio as a 0-1 value.</summary>
    public double SpoolRatio { get; internal set; }

    /// <summary>Reported calibration ratio as a 0-1 value.</summary>
    public double CalibrationRatio { get; internal set; }

    public string Destination { get; internal set; } = string.Empty;

    /// <summary>ETA in seconds when supplied.</summary>
    public double? EtaSeconds { get; internal set; }

    /// <summary>Remaining distance in metres when supplied.</summary>
    public double? RemainingDistanceMeters { get; internal set; }
}

public sealed record ShipWeaponsData
{
    public uint PresetIndex { get; internal set; }

    public string PresetName { get; internal set; } = string.Empty;

    public List<ShipWeaponData> Items { get; internal set; } = [];

    public List<ShipCountermeasureData> Countermeasures { get; internal set; } = [];

    /// <summary>Weapon and targeting settings.</summary>
    public ShipWeaponSettingsData Settings { get; internal set; } = new();
}

public sealed record ShipWeaponSettingsData
{
    public bool FallbackConvergenceDistance { get; internal set; }
    public bool MagnifiedUi { get; internal set; }
    public bool PrecisionLines { get; internal set; }
    public bool StaggeredFire { get; internal set; }
    public bool UseLagPips { get; internal set; }
    public bool UseSinglePips { get; internal set; }
    public bool UseFadingPips { get; internal set; }
    public bool GimbalsLocked { get; internal set; }
}

public sealed record ShipWeaponData
{
    public string Name { get; internal set; } = string.Empty;
    public bool IsPowered { get; internal set; }
    public bool ReadyToFire { get; internal set; }
    public bool InPreset { get; internal set; }
}

public sealed record ShipCountermeasureData
{
    /// <summary>Countermeasure type: Decoy, Noise or Unknown.</summary>
    public string Type { get; internal set; } = "Unknown";

    public uint Amount { get; internal set; }
}

public sealed record ShipTurretData
{
    public bool LightAmplification { get; internal set; }
}

public sealed record ShipForceFeedbackData
{
    /// <summary>Rotational feedback: X pitch, Y roll, Z yaw.</summary>
    public ShipFeedbackAxesData Angular { get; internal set; } = new();

    /// <summary>Linear feedback: X lateral, Y longitudinal, Z vertical.</summary>
    public ShipFeedbackAxesData Linear { get; internal set; } = new();

    /// <summary>Gunfire vibration intensity, 0-1.</summary>
    public double Gunfire { get; internal set; }

    /// <summary>Stick shaker intensity, 0-1.</summary>
    public double StickShaker { get; internal set; }
}

public sealed record ShipFeedbackAxesData
{
    public ShipAxisFeedbackData X { get; internal set; } = new();
    public ShipAxisFeedbackData Y { get; internal set; } = new();
    public ShipAxisFeedbackData Z { get; internal set; } = new();
}

public sealed record ShipAxisFeedbackData
{
    /// <summary>Resistance (spring force), 0-1.</summary>
    public double Resistance { get; internal set; }

    /// <summary>Damping, 0-1.</summary>
    public double Damping { get; internal set; }
}

public sealed record ShipGameTelemetryData
{
    /// <summary>FrontEnd, Loading, InGame or Unknown.</summary>
    public string State { get; internal set; } = "Unknown";

    public bool MenuOpen { get; internal set; }

    public string GameMode { get; internal set; } = string.Empty;

    public ShipGameDebugData Debug { get; internal set; } = new();
}

public sealed record ShipGameDebugData
{
    public double Fps { get; internal set; }
    public double FrameTimeMs { get; internal set; }
    public double MainThreadMs { get; internal set; }
    public double RenderThreadMs { get; internal set; }
    public double? GpuMs { get; internal set; }

    public ShipVideoMemoryData VideoMemory { get; internal set; } = new();
    public ShipNetworkData Network { get; internal set; } = new();
    public ShipServerData Server { get; internal set; } = new();

    public long UniverseTimeUnixMilliseconds { get; internal set; }
    public string ShardId { get; internal set; } = string.Empty;
    public string ShardName { get; internal set; } = string.Empty;
}

public sealed record ShipVideoMemoryData
{
    /// <summary>MiB used.</summary>
    public uint UsedMb { get; internal set; }

    /// <summary>MiB budget.</summary>
    public uint BudgetMb { get; internal set; }
}

public sealed record ShipNetworkData
{
    public double PingMs { get; internal set; }
    public double PacketLossPercent { get; internal set; }
    public uint BitsPerSecondIn { get; internal set; }
    public uint BitsPerSecondOut { get; internal set; }
}

public sealed record ShipServerData
{
    public double Fps { get; internal set; }
    public double MinFrameTimeMs { get; internal set; }
    public double MaxFrameTimeMs { get; internal set; }
    public uint HitchCount { get; internal set; }
}

public sealed record ShipHeaderData
{
    public ulong? Sequence { get; internal set; }
    public long? GameTimeUnixMilliseconds { get; internal set; }
}