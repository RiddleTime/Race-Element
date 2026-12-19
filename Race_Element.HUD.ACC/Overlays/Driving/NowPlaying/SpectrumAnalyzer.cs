using NAudio.CoreAudioApi;
using NAudio.Dsp;
using NAudio.Wave;
using RaceElement.Util;
using System;
using System.Buffers.Binary;
using System.Threading;

namespace RaceElement.HUD.ACC.Overlays.Driving.NowPlaying;

/// <summary>
/// Captures loopback audio of the default render device and publishes smoothed
/// frequency band levels (0..1 per band) for the render thread.
/// </summary>
/// <remarks>
/// The recorder is created and disposed on the thread calling <see cref="Process"/>;
/// captured samples are converted to mono on the WASAPI capture thread and handed over
/// through a single-producer single-consumer ring buffer. Only <see cref="Levels"/> is
/// synchronized with the render thread, by swapping the published array reference.
/// The loopback capture is strictly passive: NAudio opens the default render device in
/// shared mode as a read-only capture client and never changes the device volume, the
/// mix format or any session state.
/// </remarks>
internal sealed class SpectrumAnalyzer
{
    private const int FftSize = 2048;
    private const int RingCapacity = 65536;
    private const int RingMask = RingCapacity - 1;
    private const int WindowMask = FftSize - 1;
    private const int CaptureBufferMilliseconds = 30;
    private const long RestartCooldownMillis = 2000;

    // The spectrum is only recomputed once at least this many new samples have
    // accumulated in the window. Below the threshold the previous spectrum is
    // reused while the smoothing keeps the bars moving, which cuts the transform
    // cost roughly in half at high tick rates without a visible difference.
    private const int FftThrottleSamples = FftSize / 2;

    private const float DbFloor = -80f;
    private const float DbCeiling = -15f;
    private const float AttackTauSeconds = 0.03f;
    private const float DecayTauSeconds = 0.22f;

    // The response is normally frame rate independent, but at high refresh rates the
    // bars can feel like they smear behind the music. Above the 40 Hz baseline the
    // time constants are scaled with the tick rate, up to a cap, so faster refresh
    // means a snappier rise and fall.
    private const float BaselineTickSeconds = 1f / 40f;
    private const float MaxResponseScale = 5f;

    private readonly int _bandCount;
    private readonly float _tickSeconds;
    private readonly float _minFrequency;
    private readonly float _maxFrequency;
    private readonly NowPlayingConfiguration.ZoneGrouping.BandAggregationOption _aggregation;

    // capture state, owned by the thread calling Process
    private WasapiRecorder? _recorder;
    private volatile bool _recorderStopped;
    private long _lastAttemptMillis;
    private bool _loggedStartFailure;

    // capture format, owned by the thread calling Process
    private int _sampleRate;
    private int _channels;
    private int _bytesPerSample;
    private int _bytesPerFrame;
    private bool _ieeeFloat;

    // ring buffer: written by the capture thread, drained by the thread calling Process
    private readonly float[] _ring = new float[RingCapacity];
    private long _writePos;
    private long _readPos;
    private readonly float[] _scratch = new float[16384];

    // analysis state, owned by the thread calling Process
    private readonly FftProcessor _fft = new(FftSize, FftWindowType.Hann);
    private readonly float[] _window = new float[FftSize];
    private readonly float[] _fftInput = new float[FftSize];
    private readonly Complex[] _spectrum = new Complex[FftSize / 2 + 1];
    private int _windowPos;
    private int _samplesSinceFft;
    private float[] _targets;
    private float[] _smoothed;
    private int[] _bandStartBin;
    private int[] _bandEndBin;
    private bool _hasNewSamples;

    // Publication ping-pongs between two preallocated buffers so publishing never
    // allocates. _swap is owned by the thread calling Process.
    private readonly float[] _bufferA;
    private readonly float[] _bufferB;
    private bool _swap;
    private float[] _published;

    /// <summary>
    /// Creates the analyzer.
    /// </summary>
    /// <param name="bandCount">Number of frequency bands to publish.</param>
    /// <param name="tickSeconds">Interval in seconds between <see cref="Process"/> calls, used for frame rate independent smoothing.</param>
    /// <param name="minFrequency">Lowest frequency covered by the first band in Hz.</param>
    /// <param name="maxFrequency">Highest frequency covered by the last band in Hz.</param>
    /// <param name="aggregation">How the FFT bins inside a band are combined into its level.</param>
    public SpectrumAnalyzer(int bandCount, double tickSeconds, float minFrequency, float maxFrequency, NowPlayingConfiguration.ZoneGrouping.BandAggregationOption aggregation)
    {
        _bandCount = bandCount;
        _tickSeconds = (float)tickSeconds;
        _minFrequency = minFrequency;
        _maxFrequency = maxFrequency;
        _aggregation = aggregation;
        _targets = new float[bandCount];
        _smoothed = new float[bandCount];
        _bufferA = new float[bandCount];
        _bufferB = new float[bandCount];
        _published = _bufferA;
        _bandStartBin = new int[bandCount];
        _bandEndBin = new int[bandCount];
    }

    /// <summary>
    /// The latest published band levels, each in the 0..1 range. The array is fully
    /// written before publication and is not touched again until two ticks later, so
    /// a reader always observes a consistent snapshot without any allocation.
    /// </summary>
    public float[] Levels => Volatile.Read(ref _published);

    /// <summary>
    /// Drains captured samples, runs the spectrum analysis and publishes new band levels.
    /// Call repeatedly from a single worker thread.
    /// </summary>
    public void Process()
    {
        EnsureRecorder();
        CollectSamples();

        if (!_hasNewSamples)
        {
            // Nothing was captured at all; let the bands decay to silence.
            Array.Clear(_targets, 0, _bandCount);
        }
        else if (_samplesSinceFft >= FftThrottleSamples)
        {
            // Enough new audio has arrived to justify another transform; below the
            // threshold the previous spectrum is reused while the smoothing keeps
            // the bars moving.
            Analyze();
            _samplesSinceFft = 0;
        }

        Smooth();
        Publish();
    }

    /// <summary>
    /// Stops the capture and releases the recorder. Safe to call multiple times.
    /// </summary>
    public void Shutdown() => DisposeRecorder();

    private void EnsureRecorder()
    {
        if (_recorder != null)
        {
            if (!_recorderStopped)
                return;

            DisposeRecorder();
            _recorderStopped = false;
        }

        long now = Environment.TickCount64;
        if (now - _lastAttemptMillis < RestartCooldownMillis)
            return;
        _lastAttemptMillis = now;

        WasapiRecorder? recorder = null;
        try
        {
            recorder = new WasapiRecorderBuilder()
                .WithLoopbackCapture()
                .WithBufferLength(CaptureBufferMilliseconds)
                .Build();
            recorder.DataAvailable += OnDataAvailable;
            recorder.RecordingStopped += OnRecordingStopped;
            ConfigureFormat(recorder.WaveFormat);
            ResetBuffers();
            recorder.StartRecording();
            _recorder = recorder;
            _loggedStartFailure = false;
        }
        catch (Exception ex)
        {
            recorder?.Dispose();
            if (!_loggedStartFailure)
            {
                _loggedStartFailure = true;
                LogWriter.WriteToLog($"Now Playing: loopback capture unavailable, retrying every {RestartCooldownMillis / 1000} second(s). {ex.Message}");
            }
        }
    }

    private void DisposeRecorder()
    {
        WasapiRecorder? recorder = _recorder;
        _recorder = null;
        if (recorder == null)
            return;

        recorder.DataAvailable -= OnDataAvailable;
        recorder.RecordingStopped -= OnRecordingStopped;
        recorder.Dispose();
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        _recorderStopped = true;
        if (e.Exception != null)
            LogWriter.WriteToLog($"Now Playing: capture stopped. {e.Exception.Message}");
    }

    private void ConfigureFormat(WaveFormat format)
    {
        _sampleRate = format.SampleRate > 0 ? format.SampleRate : 48000;
        _channels = Math.Max(1, format.Channels);
        _bytesPerSample = Math.Max(1, format.BlockAlign / _channels);
        _bytesPerFrame = _bytesPerSample * _channels;
        _ieeeFloat = format.Encoding == WaveFormatEncoding.IeeeFloat ||
                     format is WaveFormatExtensible extensible && extensible.SubFormat == AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT;

        BuildBandMap();
    }

    private void BuildBandMap()
    {
        float binWidth = _sampleRate / (float)FftSize;
        float maxFrequency = Math.Min(_maxFrequency, _sampleRate * 0.5f);
        float ratio = maxFrequency / _minFrequency;

        for (int i = 0; i < _bandCount; i++)
        {
            float low = _minFrequency * MathF.Pow(ratio, i / (float)_bandCount);
            float high = _minFrequency * MathF.Pow(ratio, (i + 1) / (float)_bandCount);

            int start = Math.Clamp((int)MathF.Round(low / binWidth), 1, _spectrum.Length - 2);
            int end = Math.Clamp((int)MathF.Round(high / binWidth), start + 1, _spectrum.Length);

            _bandStartBin[i] = start;
            _bandEndBin[i] = end;
        }
    }

    private void ResetBuffers()
    {
        _writePos = 0;
        _readPos = 0;
        _windowPos = 0;
        _samplesSinceFft = 0;
        Array.Clear(_window, 0, FftSize);
        Array.Clear(_targets, 0, _bandCount);
        Array.Clear(_smoothed, 0, _bandCount);
    }

    private void OnDataAvailable(ReadOnlySpan<byte> buffer, AudioClientBufferFlags flags, long devicePosition, long qpcPosition)
    {
        if (_bytesPerFrame <= 0)
            return;

        int frames = Math.Min(buffer.Length / _bytesPerFrame, _scratch.Length);
        if (frames <= 0)
            return;

        ConvertToMono(buffer.Slice(0, frames * _bytesPerFrame), frames);
        WriteToRing(frames);
    }

    private void ConvertToMono(ReadOnlySpan<byte> buffer, int frameCount)
    {
        int channels = _channels;
        bool float32 = _ieeeFloat && _bytesPerSample == 4;

        if (float32)
        {
            for (int f = 0; f < frameCount; f++)
            {
                float sum = 0f;
                int frame = f * _bytesPerFrame;
                for (int c = 0; c < channels; c++)
                    sum += BinaryPrimitives.ReadSingleLittleEndian(buffer.Slice(frame + c * 4, 4));
                _scratch[f] = sum / channels;
            }
            return;
        }

        switch (_bytesPerSample)
        {
            case 1:
                for (int f = 0; f < frameCount; f++)
                {
                    float sum = 0f;
                    int frame = f * _bytesPerFrame;
                    for (int c = 0; c < channels; c++)
                        sum += buffer[frame + c] - 128;
                    _scratch[f] = sum / (channels * 128f);
                }
                break;
            case 2:
                for (int f = 0; f < frameCount; f++)
                {
                    float sum = 0f;
                    int frame = f * _bytesPerFrame;
                    for (int c = 0; c < channels; c++)
                        sum += BinaryPrimitives.ReadInt16LittleEndian(buffer.Slice(frame + c * 2, 2));
                    _scratch[f] = sum / (channels * 32768f);
                }
                break;
            case 3:
                for (int f = 0; f < frameCount; f++)
                {
                    float sum = 0f;
                    int frame = f * _bytesPerFrame;
                    for (int c = 0; c < channels; c++)
                    {
                        int offset = frame + c * 3;
                        int sample = buffer[offset] | buffer[offset + 1] << 8 | buffer[offset + 2] << 16;
                        if ((sample & 0x800000) != 0)
                            sample |= unchecked((int)0xFF000000);
                        sum += sample;
                    }
                    _scratch[f] = sum / (channels * 8388608f);
                }
                break;
            case 4:
                for (int f = 0; f < frameCount; f++)
                {
                    float sum = 0f;
                    int frame = f * _bytesPerFrame;
                    for (int c = 0; c < channels; c++)
                        sum += BinaryPrimitives.ReadInt32LittleEndian(buffer.Slice(frame + c * 4, 4));
                    _scratch[f] = sum / (channels * 2147483648f);
                }
                break;
            default:
                Array.Clear(_scratch, 0, frameCount);
                break;
        }
    }

    private void WriteToRing(int count)
    {
        long write = Volatile.Read(ref _writePos);
        long free = RingCapacity - (write - Volatile.Read(ref _readPos));
        if (free <= 0)
            return;
        if (count > free)
            count = (int)free;

        int offset = (int)(write & RingMask);
        int first = Math.Min(count, RingCapacity - offset);
        Array.Copy(_scratch, 0, _ring, offset, first);
        if (count > first)
            Array.Copy(_scratch, first, _ring, 0, count - first);

        Volatile.Write(ref _writePos, write + count);
    }

    private void CollectSamples()
    {
        _hasNewSamples = false;

        long write = Volatile.Read(ref _writePos);
        long available = write - _readPos;
        if (available <= 0)
            return;

        if (available > RingCapacity)
        {
            _readPos = write - RingCapacity;
            available = RingCapacity;
        }

        long skip = available - FftSize;
        if (skip > 0)
            _readPos += skip;

        int count = (int)Math.Min(available, FftSize);
        CopyRingToWindow(_readPos, count);
        _readPos += count;
        _samplesSinceFft += count;
        _hasNewSamples = true;
    }

    private void CopyRingToWindow(long ringStart, int count)
    {
        int ringIndex = (int)(ringStart & RingMask);
        int remaining = count;

        while (remaining > 0)
        {
            int run = Math.Min(remaining, Math.Min(RingCapacity - ringIndex, FftSize - _windowPos));
            Array.Copy(_ring, ringIndex, _window, _windowPos, run);
            ringIndex = (ringIndex + run) & RingMask;
            _windowPos = (_windowPos + run) & WindowMask;
            remaining -= run;
        }
    }

    private void Analyze()
    {
        if (_windowPos == 0)
        {
            Array.Copy(_window, _fftInput, FftSize);
        }
        else
        {
            Array.Copy(_window, _windowPos, _fftInput, 0, FftSize - _windowPos);
            Array.Copy(_window, 0, _fftInput, FftSize - _windowPos, _windowPos);
        }

        _fft.RealForward(_fftInput, _spectrum);

        for (int i = 0; i < _bandCount; i++)
        {
            // Peak reports the loudest bin inside the band, average reports the mean
            // energy, which is more honest for bands that span many bins.
            float energy;
            if (_aggregation == NowPlayingConfiguration.ZoneGrouping.BandAggregationOption.Average)
            {
                float sum = 0f;
                for (int k = _bandStartBin[i]; k < _bandEndBin[i]; k++)
                {
                    Complex bin = _spectrum[k];
                    sum += bin.Real * bin.Real + bin.Imaginary * bin.Imaginary;
                }
                energy = sum / Math.Max(1, _bandEndBin[i] - _bandStartBin[i]);
            }
            else
            {
                float maxSquared = 0f;
                for (int k = _bandStartBin[i]; k < _bandEndBin[i]; k++)
                {
                    Complex bin = _spectrum[k];
                    float squared = bin.Real * bin.Real + bin.Imaginary * bin.Imaginary;
                    if (squared > maxSquared)
                        maxSquared = squared;
                }
                energy = maxSquared;
            }

            float decibels = 10f * MathF.Log10(energy + 1e-20f);
            float level = (decibels - DbFloor) / (DbCeiling - DbFloor);
            _targets[i] = level < 0f ? 0f : level > 1f ? 1f : level;
        }
    }

    private void Smooth()
    {
        // Scale the response with the refresh rate above the baseline so bars stay
        // snappy instead of smearing behind the music at high tick rates.
        float responseScale = Math.Clamp(BaselineTickSeconds / _tickSeconds, 1f, MaxResponseScale);
        float attack = 1f - MathF.Exp(-_tickSeconds * responseScale / AttackTauSeconds);
        float decay = 1f - MathF.Exp(-_tickSeconds * responseScale / DecayTauSeconds);

        for (int i = 0; i < _bandCount; i++)
        {
            float current = _smoothed[i];
            float target = _targets[i];
            float coefficient = target > current ? attack : decay;
            _smoothed[i] = current + (target - current) * coefficient;
        }
    }

    private void Publish()
    {
        // Ping-pong between the two buffers: fill the one that is not published
        // right now, then swap. The render thread therefore always reads a fully
        // written array, and the buffer it holds is not reused until two ticks
        // later, so publishing allocates nothing.
        float[] target = _swap ? _bufferA : _bufferB;
        Array.Copy(_smoothed, target, _bandCount);
        Volatile.Write(ref _published, target);
        _swap = !_swap;
    }
}