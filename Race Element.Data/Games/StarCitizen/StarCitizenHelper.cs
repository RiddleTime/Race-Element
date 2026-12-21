using RaceElement.Data.Common;

namespace RaceElement.Data.Games.StarCitizen;

/// <summary>Shared visibility checks for Star Citizen overlays.</summary>
public static class StarCitizenHelper
{
    /// <summary>Telemetry is live and the player is in-game with the menu closed.</summary>
    public static bool IsInGame()
    {
        if (!SimDataProvider.HasTelemetry())
            return false;

        var game = SimDataProvider.LocalShip.Game;
        return game.State == "InGame" && !game.MenuOpen;
    }

    /// <summary>Debug/performance telemetry is enabled (the game reports FPS).</summary>
    public static bool HasDebugTelemetry() => SimDataProvider.LocalShip.Game.Debug.Fps > 0;
}