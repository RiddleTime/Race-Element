namespace RaceElement.HUD.Common.Overlays.Driving.NowPlaying;

/// <summary>
/// Immutable snapshot of the playback state of the current track. The render thread
/// extrapolates the position from <see cref="CapturedTimestamp"/> while the track is
/// playing, so the progress line keeps moving between service polls.
/// </summary>
/// <param name="PositionSeconds">Playback position at capture time, in seconds.</param>
/// <param name="DurationSeconds">Total track duration in seconds; never <= 0.</param>
/// <param name="IsPlaying">Whether playback was running at capture time.</param>
/// <param name="CapturedTimestamp"><see cref="TimeProvider.System"/> timestamp captured with the position.</param>
internal sealed record PlaybackState(double PositionSeconds, double DurationSeconds, bool IsPlaying, long CapturedTimestamp);