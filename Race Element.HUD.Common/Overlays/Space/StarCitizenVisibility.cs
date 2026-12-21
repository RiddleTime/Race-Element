using RaceElement.Data.Games.StarCitizen;
using RaceElement.HUD.Overlay.Internal;
using RaceElement.Util.Settings;

namespace RaceElement.HUD.Common.Overlays.Space;

/// <summary>
/// Shared visibility gate for Star Citizen overlays: honors the global always-visible
/// toggle and repositioning, then the in-game telemetry gate, plus the caller's extra.
/// </summary>
internal static class StarCitizenVisibility
{
    public static bool Default(CommonAbstractOverlay overlay, bool extra)
    {
        if (HudSettings.Cached.DemoMode || overlay.IsRepositioning)
            return true;

        return StarCitizenHelper.IsInGame() && extra;
    }

    /// <summary>Extension form so overlays can write <c>this.DefaultVisibility()</c>.</summary>
    public static bool DefaultVisibility(this CommonAbstractOverlay overlay, bool extra = true) =>
        Default(overlay, extra);
}