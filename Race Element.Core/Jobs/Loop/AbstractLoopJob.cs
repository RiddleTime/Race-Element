using System;
using System.Threading;

namespace RaceElement.Core.Jobs.Loop;

public abstract partial class AbstractLoopJob : IJob, IDisposable
{
    /// <summary>Used by the cancel method to wait until job finish.</summary>
    private readonly ManualResetEvent _workerExitEvent = new(false);

    /// <summary>Used by worker thread to sleep until next tick or wake up on cancel.</summary>
    private readonly ManualResetEvent _jobSleepEvent = new(false);

    /// <summary>Tick interval. At what pace "RunAction" is executed.</summary>
    private volatile int _intervalMillis = 1;

    /// <summary>Test if the job is running. A job is running when it has been started and has not been canceled yet.</summary>
    /// <returns>true if the job is active, false otherwise</returns>
    public bool IsRunning { get; private set; } = false;

    private readonly Guid _id = Guid.NewGuid();
    public Guid JobId => _id;

    /// <summary>Set at what interval <see cref="RunAction"/> is executed. If the execution
    /// time is less than the interval it will wait until the next interval,
    /// otherwise it will be executed immediately.
    /// 
    /// Throws <see cref="ArgumentOutOfRangeException"/> when set at less than 2.
    /// </summary>
    public int IntervalMillis
    {
        get { return _intervalMillis; }
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 2);
            _intervalMillis = value;
        }
    }

    /// <summary>
    /// Callback method executed when calling <see cref="Run"/>. Executed ahead of job execution.
    /// </summary>
    public virtual void BeforeRun() { }

    /// <summary>
    /// Callback method executed by the job at the certain time in future. This method is executed from another thread, you may require synchronization mechanism.
    /// </summary>
    public abstract void RunAction();

    /// <summary>
    ///    Callback method used by the job to notify it has been canceled. This method is executed from another thread, you may require synchronization mechanism.
    /// </summary>
    public virtual void AfterCancel() { }

    /// <summary>Callback used to notify the client that <see cref="RunAction"/> takes longer time than expected.</summary>
    /// <param name="millis">Number of milliseconds exceeded from <see cref="IntervalMillis"/>.</param>
    protected virtual void ExecutionIntervalOverflow(TimeSpan millis) { }

    /// <summary>Cancel @ execution of the job if <see cref="IsRunning"/> without waiting for finish confirmation(no synchronization).</summary>
    public void Cancel()
    {
        if (IsRunning)
        {
            IsRunning = false;
            _jobSleepEvent.Set();
        }
    }

    /// <summary>Cancel execution of the job if <see cref="IsRunning"/> and wait for the finish confirmation(synchronization method).</summary>
    public void CancelJoin()
    {
        if (!IsRunning)
            return;

        Cancel();
        _workerExitEvent.WaitOne();
    }

    /// <summary>
    /// Cancels the job if it is still running, waits for the worker thread to exit and
    /// releases the synchronization handles. A no-op for a job that never ran; safe to
    /// call more than once.
    /// </summary>
    public void Dispose()
    {
        CancelJoin();
        _workerExitEvent.Dispose();
        _jobSleepEvent.Dispose();
    }

    /// <summary>
    ///  Causes the job to begin executing. The result is a thread calling "RunAction()" method which is implemented by the child. 
    ///  If the job is executing and the method all calls to this method will be ignored.
    /// </summary>
    public void Run()
    {
        if (IsRunning)
            return;

        _jobSleepEvent.Reset();
        _workerExitEvent.Reset();

        BeforeRun();
        IsRunning = true;
        new Thread(WorkerThread) { IsBackground = true }.Start();
    }

    /// <summary>Worker thread, loop until "Cancel()" is executed.</summary>
    private void WorkerThread()
    {
        var time = TimeProvider.System;
        TimeSpan interval = TimeSpan.FromMilliseconds(IntervalMillis);
        TimeSpan waitTime;

        long lastStartTime;
        while (IsRunning)
        {
            lastStartTime = time.GetTimestamp();
            RunAction();
            waitTime = interval - time.GetElapsedTime(lastStartTime);

            if (waitTime.Ticks > 0)
                _jobSleepEvent.WaitOne(waitTime);
            else if (waitTime.Ticks < 0)
                ExecutionIntervalOverflow(waitTime);
        }

        AfterCancel();
        _workerExitEvent.Set();
    }
}
