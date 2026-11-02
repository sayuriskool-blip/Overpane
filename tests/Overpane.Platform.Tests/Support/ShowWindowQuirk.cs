using System.Drawing;
using System.Windows.Forms;

namespace Overpane.Platform.Tests.Support;

/// <summary>
/// The first <c>ShowWindow</c> call in a process uses the launcher's <c>STARTUPINFO.wShowWindow</c> instead of the
/// requested command. When the test host is started hidden, the first test window would silently stay hidden.
/// Showing and hiding an off-screen throwaway window once per process consumes that first call.
/// </summary>
internal static class ShowWindowQuirk
{
    private static readonly Lazy<bool> Consumed = new(ConsumeOnce, LazyThreadSafetyMode.ExecutionAndPublication);

    public static void EnsureConsumed() => _ = Consumed.Value;

    private static bool ConsumeOnce()
    {
        var thread = new Thread(() =>
        {
            using var form = new Form
            {
                StartPosition = FormStartPosition.Manual,
                Bounds = new Rectangle(-32000, -32000, 1, 1),
                ShowInTaskbar = false,
                FormBorderStyle = FormBorderStyle.None,
            };
            form.Show();
            form.Hide();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return true;
    }
}
