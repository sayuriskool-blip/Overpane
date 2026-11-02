using System.Windows.Forms;

namespace Overpane.Platform.Tests.Support;

/// <summary>
/// A dedicated STA thread running a Win32 message loop, for components that must live on a pumping thread
/// (WinEvent hooks, thread timers). Work is marshalled onto it with <see cref="Invoke{T}"/>.
/// </summary>
internal sealed class MessageLoopThread : IDisposable
{
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready = new();
    private Control? _marshaller;

    public MessageLoopThread(string name = "Test message loop")
    {
        _thread = new Thread(() =>
        {
            _marshaller = new Control();
            _ = _marshaller.Handle; // create the HWND used for Invoke
            _ready.Set();
            Application.Run();
        })
        {
            IsBackground = true,
            Name = name,
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();

        if (!_ready.Wait(TimeSpan.FromSeconds(10)))
        {
            throw new TimeoutException("Message loop thread did not start.");
        }
    }

    /// <summary>Managed thread id of the loop thread.</summary>
    public int ThreadId => _thread.ManagedThreadId;

    public T Invoke<T>(Func<T> func) => _marshaller!.Invoke(func);

    public void Invoke(Action action) => _marshaller!.Invoke(action);

    public void Dispose()
    {
        if (_marshaller is { IsDisposed: false } marshaller)
        {
            marshaller.Invoke(() =>
            {
                marshaller.Dispose();
                Application.ExitThread();
            });
        }

        _thread.Join(TimeSpan.FromSeconds(5));
        _ready.Dispose();
    }
}
