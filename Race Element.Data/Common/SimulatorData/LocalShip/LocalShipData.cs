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