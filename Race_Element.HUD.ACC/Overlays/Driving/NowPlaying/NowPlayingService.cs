using System;
using System.Threading;
using Windows.Media.Control;

namespace RaceElement.HUD.ACC.Overlays.Driving.NowPlaying;

/// <summary>
/// Polls the Windows System Media Transport Controls for the track that is currently
/// playing and its playback position, and publishes both for the render thread. The
/// SMTC API requires an STA thread, so all calls happen on a dedicated background thread.
/// </summary>
internal sealed class NowPlayingService
{
    private const int TickIntervalMillis = 500;
    private const int PropertyRefreshTicks = 3;

    private Thread? _thread;
    private volatile bool _stopRequested;
    private NowPlayingInfo? _published;
    private PlaybackState? _publishedPlayback;

    /// <summary>
    /// The most recently published track info, or <see langword="null"/> when nothing is playing.
    /// </summary>
    public NowPlayingInfo? Current => Volatile.Read(ref _published);

    /// <summary>
    /// The most recently published playback state, or <see langword="null"/> when nothing is
    /// playing or the session does not expose a timeline.
    /// </summary>
    public PlaybackState? Playback => Volatile.Read(ref _publishedPlayback);

    /// <summary>
    /// Starts the background reader thread. Calling this twice is a no-op; starting
    /// again after <see cref="Stop"/> works as usual.
    /// </summary>
    public void Start()
    {
        // A second thread would orphan the first one's handle, making it impossible to join.
        if (_thread != null)
            return;

        _stopRequested = false;
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "NowPlayingService",
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    /// <summary>
    /// Signals the reader thread to stop and waits for it to finish.
    /// </summary>
    public void Stop()
    {
        _stopRequested = true;
        _thread?.Join(TimeSpan.FromSeconds(2));
        _thread = null;
    }

    private void Run()
    {
        // SMTC is only available on Windows 10 1809 and later; on older systems no track info is shown.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            return;

        GlobalSystemMediaTransportControlsSessionManager? manager = null;
        try
        {
            manager = GlobalSystemMediaTransportControlsSessionManager.RequestAsync().GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            // SMTC is unavailable (service disabled or unsupported OS build); no track info will be shown.
        }

        int tick = 0;
        while (manager != null && !_stopRequested)
        {
            try
            {
                // The timeline is cheap to poll and keeps the progress line smooth; the
                // media properties only refresh every PropertyRefreshTicks ticks.
                RefreshPlayback(manager);
                if (tick % PropertyRefreshTicks == 0)
                    RefreshTrack(manager);
            }
            catch (Exception)
            {
                // The active session can disappear between calls; treat it as "nothing playing" and retry.
                Publish(null);
                PublishPlayback(null);
            }

            tick++;

            for (int waited = 0; waited < TickIntervalMillis && !_stopRequested; waited += 50)
                Thread.Sleep(50);
        }

        Publish(null);
        PublishPlayback(null);
    }

    private void RefreshTrack(GlobalSystemMediaTransportControlsSessionManager manager)
    {
        GlobalSystemMediaTransportControlsSession? session = manager.GetCurrentSession();
        if (session == null)
        {
            Publish(null);
            return;
        }

        GlobalSystemMediaTransportControlsSessionMediaProperties properties = session.TryGetMediaPropertiesAsync().GetAwaiter().GetResult();

        string title = properties.Title?.Trim() ?? string.Empty;
        if (title.Length == 0)
        {
            Publish(null);
            return;
        }

        Publish(new NowPlayingInfo(title, properties.Artist?.Trim() ?? string.Empty, properties.AlbumTitle?.Trim() ?? string.Empty));
    }

    private void RefreshPlayback(GlobalSystemMediaTransportControlsSessionManager manager)
    {
        GlobalSystemMediaTransportControlsSession? session = manager.GetCurrentSession();
        if (session == null)
        {
            PublishPlayback(null);
            return;
        }

        GlobalSystemMediaTransportControlsSessionTimelineProperties timeline = session.GetTimelineProperties();
        double duration = timeline.EndTime.TotalSeconds;
        if (duration <= 0)
        {
            // The session does not expose a timeline (e.g. livestreams); hide the progress line.
            PublishPlayback(null);
            return;
        }

        bool isPlaying = session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

        // The timeline position is only current as of LastUpdatedTime: media apps update
        // it on seeks and state changes, not continuously while playing. Advance the
        // position by the time elapsed since that update so the progress line keeps moving.
        double positionSeconds = timeline.Position.TotalSeconds;
        if (isPlaying)
        {
            double sinceUpdate = (DateTimeOffset.UtcNow - timeline.LastUpdatedTime).TotalSeconds;
            if (sinceUpdate > 0)
                positionSeconds += sinceUpdate;
        }

        PublishPlayback(new PlaybackState(positionSeconds, duration, isPlaying, TimeProvider.System.GetTimestamp()));
    }

    private void Publish(NowPlayingInfo? info)
    {
        // Record equality is null-safe, so two "nothing playing" publishes compare equal.
        if (Volatile.Read(ref _published) == info)
            return;

        Volatile.Write(ref _published, info);
    }

    private void PublishPlayback(PlaybackState? state)
    {
        // The captured timestamp differs on every poll, so the state is always written.
        Volatile.Write(ref _publishedPlayback, state);
    }
}