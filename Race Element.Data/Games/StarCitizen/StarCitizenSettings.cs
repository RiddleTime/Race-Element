using RaceElement.Core.Settings;

namespace RaceElement.Data.Games.StarCitizen;

public sealed class StarCitizenSettingsJson : IGenericSettingsJson
{
    /// <summary>
    /// The telemetry passphrase from the game (FOIP options &gt; Game Telemetry &gt; Game Telemetry Passphrase).
    /// </summary>
    public string Passphrase { get; set; } = string.Empty;

    /// <summary>
    /// Address of the game's local telemetry service. Defaults to the loopback service on port 2942.
    /// </summary>
    public string Address { get; set; } = "http://127.0.0.1:2942";
}

public sealed class StarCitizenSettings : AbstractSettingsJson<StarCitizenSettingsJson>
{
    public override string Path => FileUtil.RaceElementSettingsPath;

    public override string FileName => "StarCitizen.json";

    public override StarCitizenSettingsJson Default() => new();
}