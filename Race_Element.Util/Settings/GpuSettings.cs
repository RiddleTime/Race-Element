namespace RaceElement.Util.Settings;

/// <summary>
/// Process-wide GPU acceleration for HUD drawing (SystemDrawing-NT GPU package).
/// Applied once at startup; <see cref="GpuAcceleration.Mode"/> Off is final per process,
/// so changes take effect on the next restart.
/// </summary>
public sealed class GpuSettingsJson : IGenericSettingsJson
{
    public bool GpuAccelerationEnabled { get; set; } = false;
}

public sealed class GpuSettings : AbstractSettingsJson<GpuSettingsJson>
{
    public override string Path => FileUtil.RaceElementSettingsPath;

    public override string FileName => "GpuSettings.json";

    public override GpuSettingsJson Default() => new()
    {
        GpuAccelerationEnabled = false,
    };
}