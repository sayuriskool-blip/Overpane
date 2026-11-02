namespace Overpane.App.Shell;

/// <summary>
/// Single-instance guard (SHELL-085). The first instance owns a named mutex and listens on a named event;
/// later launches set the event (asking it to show the ChatGPT Glass window) and exit. The names are specific to the
/// ChatGPT Glass build so it can run alongside a full Overpane build (CGG-015).
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\OverpaneChatGlass.SingleInstance";
    private const string ShowSettingsEventName = @"Local\OverpaneChatGlass.Show";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showSettingsEvent;
    private RegisteredWaitHandle? _registration;

    private SingleInstance(Mutex mutex, EventWaitHandle showSettingsEvent)
    {
        _mutex = mutex;
        _showSettingsEvent = showSettingsEvent;
    }

    /// <summary>Returns the guard if this is the first instance in the session, otherwise null.</summary>
    public static SingleInstance? TryAcquire()
    {
        var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            return null;
        }

        var showSettings = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsEventName);
        return new SingleInstance(mutex, showSettings);
    }

    /// <summary>Asks the running instance to show its ChatGPT Glass window.</summary>
    public static void SignalRunningInstance()
    {
        if (EventWaitHandle.TryOpenExisting(ShowSettingsEventName, out var handle))
        {
            using (handle)
            {
                handle.Set();
            }
        }
    }

    /// <summary>Invokes <paramref name="onSignal"/> (on a thread-pool thread) each time another launch signals.</summary>
    public void ListenForSignals(Action onSignal)
    {
        _registration = ThreadPool.RegisterWaitForSingleObject(
            _showSettingsEvent, (_, _) => onSignal(), state: null, Timeout.Infinite, executeOnlyOnce: false);
    }

    public void Dispose()
    {
        _registration?.Unregister(null);
        _showSettingsEvent.Dispose();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
