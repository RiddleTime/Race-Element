using System.Threading;
using Windows.Media.Control;

namespace RaceElement.HUD.Common.Overlays.Pitwall.AudioSpectrum;

/// <summary>
/// Polls the Windows System Media Transport Controls for the track that is currently
/// playing and publishes it for the render thread. The SMTC API requires an STA thread,
/// so all calls happen on a dedicated background thread.
/// </summary>
internal sealed class NowPlayingService
{
    private const int PollIntervalMillis = 1500;

    private Thread? _thread;
    private volatile bool _stopRequested;
    private NowPlayingInfo? _published;

    /// <summary>
    /// The most recently published track info, or <see langword="null"/> when nothing is playing.
    /// </summary>
    public NowPlayingInfo? Current => Volatile.Read(ref _published);

    /// <summary>
    /// Starts the background reader thread. Calling this twice is a no-op; starting
    /// again after <see cref="Stop"/> works as usual.
    /// </summary>
    public void Start()
    {
        // A second thread would orphan the first one's handle, making it impossible to join.
        if (_thread != null)
            return;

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

        while (manager != null && !_stopRequested)
        {
            try
            {
                Refresh(manager);
            }
            catch (Exception)
            {
                // The active session can disappear between calls; treat it as "nothing playing" and retry.
                Publish(null);
            }

            for (int waited = 0; waited < PollIntervalMillis && !_stopRequested; waited += 50)
                Thread.Sleep(50);
        }

        Publish(null);
    }

    private void Refresh(GlobalSystemMediaTransportControlsSessionManager manager)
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

    private void Publish(NowPlayingInfo? info)
    {
        // Record equality is null-safe, so two "nothing playing" publishes compare equal.
        if (Volatile.Read(ref _published) == info)
            return;

        Volatile.Write(ref _published, info);
    }
}