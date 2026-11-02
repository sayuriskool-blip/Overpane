using System.Drawing;
using System.Windows.Forms;

namespace Overpane.Platform.Tests;

/// <summary>
/// A real top-level window owned by the test process, running its own message loop on a dedicated STA thread.
/// Use it as a stand-in "target" so tests never touch other applications' windows.
/// </summary>
internal sealed class TestWindow : IDisposable
{
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready = new();
    private Form? _form;

    public TestWindow(string title = "Overpane test window", Rectangle? bounds = null, bool show = true)
    {
        _thread = new Thread(() =>
        {
            _form = new Form
            {
                Text = title,
                StartPosition = FormStartPosition.Manual,
                Bounds = bounds ?? new Rectangle(200, 200, 640, 400),
                ShowInTaskbar = true,
            };
            // Shown, not Load: Load fires before the show sequence finishes, and tests that change the window
            // during it race WinForms' own window setup (flaky topmost/style assertions under parallel load).
            _form.Shown += (_, _) => _ready.Set();
            if (show)
            {
                Application.Run(_form);
            }
            else
            {
                _ = _form.Handle; // force HWND creation without showing
                _ready.Set();
                Application.Run();
            }
        })
        {
            IsBackground = true,
            Name = $"TestWindow '{title}'",
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();

        if (!_ready.Wait(TimeSpan.FromSeconds(10)))
        {
            throw new TimeoutException("Test window did not start.");
        }

        Handle = Invoke(f => f.Handle);
    }

    /// <summary>The window's HWND.</summary>
    public nint Handle { get; }

    /// <summary>Managed thread id of the window's UI thread.</summary>
    public int ThreadId => _thread.ManagedThreadId;

    /// <summary>Runs <paramref name="action"/> on the window's UI thread and returns its result.</summary>
    public T Invoke<T>(Func<Form, T> action) => (T)_form!.Invoke(() => action(_form))!;

    /// <summary>Runs <paramref name="action"/> on the window's UI thread.</summary>
    public void Invoke(Action<Form> action) => _form!.Invoke(() => action(_form));

    public void Dispose()
    {
        if (_form is { IsDisposed: false } form)
        {
            try
            {
                form.Invoke(() =>
                {
                    form.Close();
                    form.Dispose();
                    Application.ExitThread();
                });
            }
            catch (InvalidOperationException)
            {
                // Window already gone.
            }
        }

        _thread.Join(TimeSpan.FromSeconds(5));
        _ready.Dispose();
    }
}
