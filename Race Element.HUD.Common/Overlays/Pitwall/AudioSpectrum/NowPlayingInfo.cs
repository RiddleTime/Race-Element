namespace RaceElement.HUD.Common.Overlays.Pitwall.AudioSpectrum;

/// <summary>
/// Immutable snapshot of the track that is currently playing.
/// </summary>
/// <param name="Title">The title of the track.</param>
/// <param name="Artist">The artist of the track, possibly empty.</param>
/// <param name="Album">The album of the track, possibly empty.</param>
internal sealed record NowPlayingInfo(string Title, string Artist, string Album);