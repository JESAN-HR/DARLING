using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Darling.Core;

namespace Darling.Windows;

public sealed class Hotkeys : IDisposable
{
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, int key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("wtsapi32.dll")] private static extern bool WTSRegisterSessionNotification(nint handle, int flags);
    [DllImport("wtsapi32.dll")] private static extern bool WTSUnRegisterSessionNotification(nint handle);
    private readonly Thread thread;
    private Dispatcher? dispatcher;
    private HwndSource? source;
    private readonly Action show;
    private readonly Action stop;
    public volatile bool CommandAvailable, EmergencyAvailable, LockWatch;

    public Hotkeys(Settings settings, Action show, Action stop)
    {
        this.show = show;
        this.stop = stop;
        using var ready = new ManualResetEventSlim();
        thread = new Thread(() =>
        {
            try
            {
                dispatcher = Dispatcher.CurrentDispatcher;
                source = new HwndSource(new HwndSourceParameters("DARLING shortcuts") { WindowStyle = 0, Width = 0, Height = 0 });
                source.AddHook(Hook);
                LockWatch = WTSRegisterSessionNotification(source.Handle, 0);
                Bind(settings);
                ready.Set();
                Dispatcher.Run();
            }
            catch { EmergencyAvailable = CommandAvailable = false; stop(); }
            finally
            {
                if (source != null)
                {
                    Unbind();
                    if (LockWatch) WTSUnRegisterSessionNotification(source.Handle);
                    source.Dispose();
                }
                EmergencyAvailable = CommandAvailable = false;
                if (dispatcher == null || !dispatcher.HasShutdownStarted)
                {
                    try { ready.Set(); } catch (ObjectDisposedException) { }
                }
            }
        }) { IsBackground = true, Name = "DARLING Stop" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait(TimeSpan.FromSeconds(4));
    }

    // Used by the opt-in Windows suite to exercise this thread without injecting global keystrokes.
    [DllImport("user32.dll")] private static extern bool PostMessageW(nint target, int msg, nint id, nint data);
    internal bool PostRegisteredMessage(int id) => dispatcher!.Invoke(() =>
        PostMessageW(source!.Handle,0x312,id,0));
    private nint Hook(nint hwnd, int msg, nint id, nint data, ref bool handled)
    {
        if (msg == 0x312)
        {
            handled = true;
            if (id == 2) stop();
            if (id == 1) show();
        }
        if (msg == 0x2b1 && id is 7 or 2 or 4) stop(); // lock, console or remote disconnect
        return 0;
    }

    private void Unbind()
    {
        if (EmergencyAvailable) UnregisterHotKey(source!.Handle, 2);
        if (CommandAvailable) UnregisterHotKey(source!.Handle, 1);
        EmergencyAvailable = CommandAvailable = false;
    }
    private void Bind(Settings settings)
    {
        settings.Validate();
        Unbind();
        EmergencyAvailable = RegisterHotKey(source!.Handle, 2, 0x4007, KeyInterop.VirtualKeyFromKey(Enum.Parse<Key>(settings.StopKey)));
        CommandAvailable = RegisterHotKey(source.Handle, 1, 0x4003, KeyInterop.VirtualKeyFromKey(Enum.Parse<Key>(settings.CommandKey)));
    }

    public void Rebind(Settings settings) => dispatcher?.Invoke(() => Bind(settings));
    public void Dispose()
    {
        dispatcher?.BeginInvokeShutdown(DispatcherPriority.Send);
        thread.Join(TimeSpan.FromSeconds(2));
    }
}
