namespace RaceElement.Data.Common.SimulatorData.LocalShip;

/// <summary>
/// Star Citizen specific data for the vehicle the player is currently in.
/// Values keep the game's wire units unless noted otherwise.
/// </summary>
public sealed record LocalShipData
{
    /// <summary>General vehicle state: name, manufacturer, health, doors and warning lights.</summary>
    public ShipGeneralData General { get; internal set; } = new();

    /// <summary>Flight instruments and physics values: speed, altitude and G-forces.</summary>
    public ShipPhysicsData Physics { get; internal set; } = new();

    /// <summary>Flight state: landed, landing gear, VTOL and flight settings.</summary>
    public ShipFlightData Flight { get; internal set; } = new();

    /// <summary>Overall and per-face shield state.</summary>
    public ShipShieldData Shields { get; internal set; } = new();

    /// <summary>Power state per group.</summary>
    public ShipPowerData Power { get; internal set; } = new();

    /// <summary>Hydrogen and quantum fuel.</summary>
    public ShipFuelData Fuel { get; internal set; } = new();

    /// <summary>Boost engagement, output and reserves.</summary>
    public ShipBoostData Boost { get; internal set; } = new();

    /// <summary>Quantum travel state, destination and progress.</summary>
    public ShipQuantumData Quantum { get; internal set; } = new();

    /// <summary>Weapons, countermeasures and targeting settings.</summary>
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
    /// <summary>Health, consumable and body values.</summary>
    public ShipPlayerVitalsData Vitals { get; internal set; } = new();

    /// <summary>Movement, role and seat of the character.</summary>
    public ShipPlayerStateData State { get; internal set; } = new();

    /// <summary>Surrounding environment of the character.</summary>
    public ShipPlayerEnvironmentData Environment { get; internal set; } = new();
}

/// <summary>Health, consumable and body values of the player character.</summary>
public sealed record ShipPlayerVitalsData
{
    /// <summary>Current health.</summary>
    public double Health { get; internal set; }
    /// <summary>Maximum health.</summary>
    public double MaxHealth { get; internal set; }

    /// <summary>Blood oxygen saturation, not the remaining suit oxygen.</summary>
    public double Oxygen { get; internal set; }
    /// <summary>Maximum blood oxygen saturation.</summary>
    public double MaxOxygen { get; internal set; }

    /// <summary>Current hunger (food) level.</summary>
    public double Hunger { get; internal set; }
    /// <summary>Maximum hunger (food) level.</summary>
    public double MaxHunger { get; internal set; }

    /// <summary>Current thirst (water) level.</summary>
    public double Thirst { get; internal set; }
    /// <summary>Maximum thirst (water) level.</summary>
    public double MaxThirst { get; internal set; }

    /// <summary>Degrees Celsius.</summary>
    public double BodyTemperature { get; internal set; }
    /// <summary>Maximum body temperature in degrees Celsius.</summary>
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

/// <summary>Movement, role and seat of the player character.</summary>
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

    /// <summary>Display name of the player character.</summary>
    public string PlayerName { get; internal set; } = string.Empty;

    /// <summary>Operator mode: Flight, Combat, Turret, Mining, QuantumNavigation, ... or Unknown.</summary>
    public string OperatorMode { get; internal set; } = "Unknown";

    /// <summary>Current crime stat level.</summary>
    public uint CrimeStat { get; internal set; }

    /// <summary>Currently tracked contract, when supplied.</summary>
    public ShipContractData Contract { get; internal set; } = new();

    /// <summary>Reported location, when supplied.</summary>
    public ShipLocationData Location { get; internal set; } = new();
}

/// <summary>The contract the player character currently tracks.</summary>
public sealed record ShipContractData
{
    /// <summary>Contract revision; details are sent once per revision.</summary>
    public uint Revision { get; internal set; }
    /// <summary>Contract title.</summary>
    public string Title { get; internal set; } = string.Empty;
    /// <summary>Name of the contract giver.</summary>
    public string GiverName { get; internal set; } = string.Empty;
    /// <summary>Text of the current objective.</summary>
    public string CurrentObjective { get; internal set; } = string.Empty;
    /// <summary>Number of completed objectives.</summary>
    public uint ObjectivesCompleted { get; internal set; }
    /// <summary>Total number of objectives.</summary>
    public uint ObjectivesTotal { get; internal set; }
    /// <summary>Deadline in Unix milliseconds when supplied.</summary>
    public long? EndsAtUnixMilliseconds { get; internal set; }

    /// <summary>Whether the retained details are waiting for a newer revision.</summary>
    public bool IsPending { get; internal set; }

    /// <summary>Revision the retained details actually belong to.</summary>
    public uint? DetailsRevision { get; internal set; }
}

/// <summary>Reported location of the player character.</summary>
public sealed record ShipLocationData
{
    /// <summary>Location hierarchy, outermost first.</summary>
    public List<string> Hierarchy { get; internal set; } = [];

    /// <summary>Jurisdiction display name when supplied.</summary>
    public string Jurisdiction { get; internal set; } = string.Empty;

    /// <summary>Whether the location is an armistice zone.</summary>
    public bool ArmisticeZone { get; internal set; }
}

/// <summary>Surrounding environment of the player character.</summary>
public sealed record ShipPlayerEnvironmentData
{
    /// <summary>Degrees Celsius.</summary>
    public double ExternalTemperature { get; internal set; }
    /// <summary>Ambient radiation rate.</summary>
    public double AmbientRadiationRate { get; internal set; }
    /// <summary>Whether the surrounding atmosphere is breathable.</summary>
    public bool BreathableAtmosphere { get; internal set; }
}

/// <summary>General state of the vehicle the player is in.</summary>
public sealed record ShipGeneralData
{
    /// <summary>Display name of the ship, for example "Arrow".</summary>
    public string Name { get; internal set; } = string.Empty;

    /// <summary>The game's internal class name.</summary>
    public string ClassName { get; internal set; } = string.Empty;

    /// <summary>Manufacturer display name.</summary>
    public string Manufacturer { get; internal set; } = string.Empty;

    /// <summary>Kind of vehicle: Spaceship, Ground, Gravlev, Boat or Unknown.</summary>
    public string VehicleType { get; internal set; } = "Unknown";

    /// <summary>Whether the lights are on.</summary>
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

/// <summary>Combined door state of the vehicle.</summary>
public sealed record ShipDoorsData
{
    /// <summary>Open, Closed or Unknown.</summary>
    public string OpenState { get; internal set; } = "Unknown";

    /// <summary>Locked, Unlocked or Unknown.</summary>
    public string LockState { get; internal set; } = "Unknown";
}

/// <summary>Cockpit warning lights; each state is Nominal, Off, MinorFlashing, MinorOn, MajorFlashing, MajorOn or Unknown.</summary>
public sealed record ShipAnnunciatorData
{
    /// <summary>Power annunciator.</summary>
    public string Power { get; internal set; } = "Unknown";
    /// <summary>Weapons annunciator.</summary>
    public string Weapons { get; internal set; } = "Unknown";
    /// <summary>Thrusters annunciator.</summary>
    public string Thrusters { get; internal set; } = "Unknown";
    /// <summary>Shields annunciator.</summary>
    public string Shields { get; internal set; } = "Unknown";
    /// <summary>Coolers annunciator.</summary>
    public string Coolers { get; internal set; } = "Unknown";
    /// <summary>Quantum drive annunciator.</summary>
    public string QuantumDrive { get; internal set; } = "Unknown";
    /// <summary>Radar annunciator.</summary>
    public string Radar { get; internal set; } = "Unknown";
    /// <summary>Proximity annunciator.</summary>
    public string Proximity { get; internal set; } = "Unknown";
    /// <summary>Hit annunciator.</summary>
    public string Hit { get; internal set; } = "Unknown";
    /// <summary>Missile annunciator.</summary>
    public string Missile { get; internal set; } = "Unknown";
}

/// <summary>Flight instruments and physics values of the vehicle.</summary>
public sealed record ShipPhysicsData
{
    /// <summary>Speed in metres per second.</summary>
    public double SpeedMps { get; internal set; }

    /// <summary>Vertical speed in metres per second.</summary>
    public double VerticalSpeedMps { get; internal set; }

    /// <summary>Heading in degrees.</summary>
    public float HeadingDegrees { get; internal set; }

    /// <summary>Current G-force.</summary>
    public double GForceCurrent { get; internal set; }

    /// <summary>Maximum recorded G-force.</summary>
    public double GForceMax { get; internal set; }

    /// <summary>Altitude in metres; null when unavailable (for example in space).</summary>
    public double? AltitudeMeters { get; internal set; }

    /// <summary>Radar altitude in metres; null when unavailable.</summary>
    public double? RadarAltitudeMeters { get; internal set; }

    /// <summary>Atmospheric density in kg/m^3.</summary>
    public double AtmosphericDensity { get; internal set; }
}

/// <summary>Flight state of the vehicle.</summary>
public sealed record ShipFlightData
{
    /// <summary>Whether the vehicle is landed.</summary>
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
    /// <summary>Whether the setting is enabled/available.</summary>
    public bool? Enabled { get; internal set; }
    /// <summary>Whether the setting is currently in effect.</summary>
    public bool? Active { get; internal set; }
}

/// <summary>Flight control (IFCS) and HUD settings of the vehicle.</summary>
public sealed record ShipFlightSettingsData
{
    /// <summary>Coupled (3D) mode.</summary>
    public ShipSettingAvailability Coupled { get; internal set; } = new();
    /// <summary>Enhanced pedestal (ESP) mode.</summary>
    public ShipSettingAvailability Esp { get; internal set; } = new();
    /// <summary>Gravity compensation.</summary>
    public ShipSettingAvailability GravityCompensation { get; internal set; } = new();
    /// <summary>G-Safe.</summary>
    public ShipSettingAvailability GSafe { get; internal set; } = new();
    /// <summary>Cruise mode.</summary>
    public ShipSettingAvailability CruiseMode { get; internal set; } = new();
    /// <summary>Speed limiter.</summary>
    public ShipSettingAvailability SpeedLimiter { get; internal set; } = new();
    /// <summary>Proximity assist.</summary>
    public ShipSettingAvailability ProximityAssist { get; internal set; } = new();
    /// <summary>Proximity assist during landing.</summary>
    public ShipSettingAvailability ProximityAssistLanding { get; internal set; } = new();
    /// <summary>Stability compensation.</summary>
    public ShipSettingAvailability Stability { get; internal set; } = new();
    /// <summary>Core mode.</summary>
    public ShipSettingAvailability Core { get; internal set; } = new();
    /// <summary>Wind compensation.</summary>
    public ShipSettingAvailability WindCompensation { get; internal set; } = new();
    /// <summary>Command behaviour.</summary>
    public ShipSettingAvailability CommandBehaviour { get; internal set; } = new();

    /// <summary>Whether the space brake enables boost.</summary>
    public bool SpacebrakeEnablesBoost { get; internal set; }
    /// <summary>Advanced HUD option for SCM.</summary>
    public bool AdvancedHudScm { get; internal set; }
    /// <summary>Advanced HUD option for NAV.</summary>
    public bool AdvancedHudNav { get; internal set; }
    /// <summary>Advanced HUD option for labels.</summary>
    public bool AdvancedHudLabels { get; internal set; }
    /// <summary>Course prediction.</summary>
    public bool CoursePrediction { get; internal set; }
    /// <summary>Whether G-Safe is disabled by boost.</summary>
    public bool GSafeDisabledByBoost { get; internal set; }
    /// <summary>Light amplification.</summary>
    public bool LightAmplification { get; internal set; }
}

/// <summary>Shield state of the vehicle.</summary>
public sealed record ShipShieldData
{
    /// <summary>Overall shield level as a 0-1 ratio.</summary>
    public double Level { get; internal set; }

    /// <summary>Per-face 0-1 ratios in front, back, left, right order (1, 2 or 4 entries).</summary>
    public double[] Faces { get; internal set; } = [];
}

/// <summary>Power state per group; one flag per group.</summary>
public sealed record ShipPowerData
{
    /// <summary>Powerplants group.</summary>
    public bool Powerplants { get; internal set; }
    /// <summary>Engines group.</summary>
    public bool Engines { get; internal set; }
    /// <summary>Weapons group.</summary>
    public bool Weapons { get; internal set; }
    /// <summary>Coolers group.</summary>
    public bool Coolers { get; internal set; }
    /// <summary>Life support group.</summary>
    public bool LifeSupport { get; internal set; }
    /// <summary>Gravity generators group.</summary>
    public bool GravityGenerators { get; internal set; }
    /// <summary>Sensors group.</summary>
    public bool Sensors { get; internal set; }
    /// <summary>Shield generators group.</summary>
    public bool ShieldGenerators { get; internal set; }
    /// <summary>Shield emitters group.</summary>
    public bool ShieldEmitters { get; internal set; }
}

/// <summary>Fuel state of the vehicle.</summary>
public sealed record ShipFuelData
{
    /// <summary>Hydrogen fuel as a 0-1 ratio.</summary>
    public double HydrogenFuel { get; internal set; }

    /// <summary>Quantum fuel as a 0-1 ratio; zero also represents an absent value.</summary>
    public double QuantumFuel { get; internal set; }

    /// <summary>Quantum fuel when explicitly reported; null when absent.</summary>
    public double? ReportedQuantumFuel { get; internal set; }
}

/// <summary>Boost state of the vehicle.</summary>
public sealed record ShipBoostData
{
    /// <summary>Whether boost is engaged.</summary>
    public bool Engaged { get; internal set; }

    /// <summary>Current boost output as a 0-1 ratio.</summary>
    public double Output { get; internal set; }

    /// <summary>Remaining boost reserves as a 0-1 ratio.</summary>
    public double Reserves { get; internal set; }

    /// <summary>Whether reserves are critically low.</summary>
    public bool Critical { get; internal set; }
}

/// <summary>Quantum travel state of the vehicle.</summary>
public sealed record ShipQuantumData
{
    /// <summary>Quantum travel state: Off, Idle, Aligning, Traveling, Cooldown or Unknown.</summary>
    public string State { get; internal set; } = "Unknown";

    /// <summary>Reported spool ratio as a 0-1 value.</summary>
    public double SpoolRatio { get; internal set; }

    /// <summary>Reported calibration ratio as a 0-1 value.</summary>
    public double CalibrationRatio { get; internal set; }

    /// <summary>Quantum destination display name when set.</summary>
    public string Destination { get; internal set; } = string.Empty;

    /// <summary>ETA in seconds when supplied.</summary>
    public double? EtaSeconds { get; internal set; }

    /// <summary>Remaining distance in metres when supplied.</summary>
    public double? RemainingDistanceMeters { get; internal set; }
}

/// <summary>Weapons and targeting state of the vehicle.</summary>
public sealed record ShipWeaponsData
{
    /// <summary>Active weapon preset index.</summary>
    public uint PresetIndex { get; internal set; }

    /// <summary>Active weapon preset name.</summary>
    public string PresetName { get; internal set; } = string.Empty;

    /// <summary>Weapons of the current vehicle.</summary>
    public List<ShipWeaponData> Items { get; internal set; } = [];

    /// <summary>Countermeasure ammunition of the current vehicle.</summary>
    public List<ShipCountermeasureData> Countermeasures { get; internal set; } = [];

    /// <summary>Weapon and targeting settings.</summary>
    public ShipWeaponSettingsData Settings { get; internal set; } = new();
}

/// <summary>Weapon and targeting settings of the vehicle.</summary>
public sealed record ShipWeaponSettingsData
{
    /// <summary>Fallback convergence distance.</summary>
    public bool FallbackConvergenceDistance { get; internal set; }
    /// <summary>Magnified UI.</summary>
    public bool MagnifiedUi { get; internal set; }
    /// <summary>Precision lines.</summary>
    public bool PrecisionLines { get; internal set; }
    /// <summary>Staggered fire.</summary>
    public bool StaggeredFire { get; internal set; }
    /// <summary>Use lag pips.</summary>
    public bool UseLagPips { get; internal set; }
    /// <summary>Use single pips.</summary>
    public bool UseSinglePips { get; internal set; }
    /// <summary>Use fading pips.</summary>
    public bool UseFadingPips { get; internal set; }
    /// <summary>Gimbals locked.</summary>
    public bool GimbalsLocked { get; internal set; }
}

/// <summary>A single weapon of the vehicle.</summary>
public sealed record ShipWeaponData
{
    /// <summary>Weapon display name.</summary>
    public string Name { get; internal set; } = string.Empty;
    /// <summary>Whether the weapon is powered.</summary>
    public bool IsPowered { get; internal set; }
    /// <summary>Whether the weapon is ready to fire.</summary>
    public bool ReadyToFire { get; internal set; }
    /// <summary>Whether the weapon is in the active preset.</summary>
    public bool InPreset { get; internal set; }
}

/// <summary>Countermeasure ammunition of the vehicle.</summary>
public sealed record ShipCountermeasureData
{
    /// <summary>Countermeasure type: Decoy, Noise or Unknown.</summary>
    public string Type { get; internal set; } = "Unknown";
    /// <summary>Remaining amount.</summary>
    public uint Amount { get; internal set; }
}

/// <summary>The turret the player operates.</summary>
public sealed record ShipTurretData
{
    /// <summary>Turret light amplification.</summary>
    public bool LightAmplification { get; internal set; }
}

/// <summary>Controller force-feedback intensities.</summary>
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

/// <summary>Force feedback per axis.</summary>
public sealed record ShipFeedbackAxesData
{
    /// <summary>X axis; pitch (angular) or lateral (linear).</summary>
    public ShipAxisFeedbackData X { get; internal set; } = new();
    /// <summary>Y axis; roll (angular) or longitudinal (linear).</summary>
    public ShipAxisFeedbackData Y { get; internal set; } = new();
    /// <summary>Z axis; yaw (angular) or vertical (linear).</summary>
    public ShipAxisFeedbackData Z { get; internal set; } = new();
}

/// <summary>Per-axis feedback intensities, 0-1.</summary>
public sealed record ShipAxisFeedbackData
{
    /// <summary>Resistance (spring force), 0-1.</summary>
    public double Resistance { get; internal set; }

    /// <summary>Damping, 0-1.</summary>
    public double Damping { get; internal set; }
}

/// <summary>Game state and optional performance diagnostics.</summary>
public sealed record ShipGameTelemetryData
{
    /// <summary>FrontEnd, Loading, InGame or Unknown.</summary>
    public string State { get; internal set; } = "Unknown";

    /// <summary>Whether the in-game menu is open.</summary>
    public bool MenuOpen { get; internal set; }

    /// <summary>Current game mode.</summary>
    public string GameMode { get; internal set; } = string.Empty;

    /// <summary>Performance diagnostics, when debug info is enabled.</summary>
    public ShipGameDebugData Debug { get; internal set; } = new();
}

/// <summary>Performance diagnostics reported by the game.</summary>
public sealed record ShipGameDebugData
{
    /// <summary>Client frames per second.</summary>
    public double Fps { get; internal set; }
    /// <summary>Client frame time in milliseconds.</summary>
    public double FrameTimeMs { get; internal set; }
    /// <summary>Main thread time in milliseconds.</summary>
    public double MainThreadMs { get; internal set; }
    /// <summary>Render thread time in milliseconds.</summary>
    public double RenderThreadMs { get; internal set; }
    /// <summary>GPU time in milliseconds when supplied.</summary>
    public double? GpuMs { get; internal set; }

    /// <summary>Video memory usage.</summary>
    public ShipVideoMemoryData VideoMemory { get; internal set; } = new();
    /// <summary>Network diagnostics.</summary>
    public ShipNetworkData Network { get; internal set; } = new();
    /// <summary>Server diagnostics.</summary>
    public ShipServerData Server { get; internal set; } = new();

    /// <summary>Universe clock in Unix milliseconds; distinct from the header game clock.</summary>
    public long UniverseTimeUnixMilliseconds { get; internal set; }
    /// <summary>Shard identifier.</summary>
    public string ShardId { get; internal set; } = string.Empty;
    /// <summary>Shard display name.</summary>
    public string ShardName { get; internal set; } = string.Empty;
}

/// <summary>Video memory usage.</summary>
public sealed record ShipVideoMemoryData
{
    /// <summary>MiB used.</summary>
    public uint UsedMb { get; internal set; }
    /// <summary>MiB budget.</summary>
    public uint BudgetMb { get; internal set; }
}

/// <summary>Network diagnostics.</summary>
public sealed record ShipNetworkData
{
    /// <summary>Round-trip ping in milliseconds.</summary>
    public double PingMs { get; internal set; }
    /// <summary>Packet loss percent.</summary>
    public double PacketLossPercent { get; internal set; }
    /// <summary>Incoming bits per second.</summary>
    public uint BitsPerSecondIn { get; internal set; }
    /// <summary>Outgoing bits per second.</summary>
    public uint BitsPerSecondOut { get; internal set; }
}

/// <summary>Server diagnostics.</summary>
public sealed record ShipServerData
{
    /// <summary>Server frames per second.</summary>
    public double Fps { get; internal set; }
    /// <summary>Minimum server frame time in milliseconds.</summary>
    public double MinFrameTimeMs { get; internal set; }
    /// <summary>Maximum server frame time in milliseconds.</summary>
    public double MaxFrameTimeMs { get; internal set; }
    /// <summary>Server hitches.</summary>
    public uint HitchCount { get; internal set; }
}

/// <summary>Per-frame metadata.</summary>
public sealed record ShipHeaderData
{
    /// <summary>Sequence of the built game frame when supplied.</summary>
    public ulong? Sequence { get; internal set; }
    /// <summary>Game clock time in Unix milliseconds when supplied.</summary>
    public long? GameTimeUnixMilliseconds { get; internal set; }
}