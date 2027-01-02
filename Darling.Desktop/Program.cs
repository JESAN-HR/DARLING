using System.Security.Principal;
using Forms = System.Windows.Forms;

namespace Darling.Desktop;
public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if(args is ["--ocr"]) { Environment.ExitCode=LocalOcr.Worker(); return; }
        if(args is ["--vision"]) { Environment.ExitCode=VisionWorker.Run(); return; }
        if(args.Length>0 && args[0].StartsWith("chrome-extension://",StringComparison.Ordinal))
        {
            if(args[0]==TabBridge.Extension && (args.Length==1 || args.Length==2 && args[1].StartsWith("--parent-window=",StringComparison.Ordinal)))
                try { TabBridge.Host().GetAwaiter().GetResult(); } catch { Environment.ExitCode=1; }
            return;
        }
        Forms.Application.SetHighDpiMode(Forms.HighDpiMode.PerMonitorV2);
        if (!Diagnostics.Supported)
        {
            MessageBox.Show("DARLING needs Windows x64 build 19045 or newer.");
            return;
        }
        bool smoke=args is ["--smoke"] or ["--smoke","--play" or "--chat" or "--deep"];
        string user = WindowsIdentity.GetCurrent().User!.Value;
        using var single = new Mutex(true, @"Local\Darling.Desktop." + user, out bool first);
        if (!first) { MessageBox.Show("DARLING is already running. Use its tray icon."); return; }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        DirectoryInfo? temp=smoke ? Directory.CreateTempSubdirectory("DarlingSmoke-") : null;
        if(smoke) Environment.ExitCode=1;
        try
        {
            var paths = temp==null ? DataPaths.ForUser() : new DataPaths(temp.FullName);
            using var store = new LocalStore(paths);
            using var window = new Panel(paths, user, store);
            app.DispatcherUnhandledException += (_, e) =>
            {
                window.Stop();
                e.Handled = true;
                if(smoke) { Environment.ExitCode=1; app.Shutdown(); return; }
                MessageBox.Show("Stopped after an unexpected error. Inspect pending changes before rearming.", "DARLING");
            };
            window.Start();
            if(smoke)
            {
                app.Dispatcher.BeginInvoke(async () =>
                {
                    try { Environment.ExitCode=await window.Smoke(args.Contains("--play"),args.Contains("--chat") || args.Contains("--deep"),args.Contains("--deep")) ? 0 : 1; }
                    finally { app.Shutdown(); }
                });
            }
            app.Run();
        }
        catch (Exception)
        {
            if(smoke) { Environment.ExitCode=1; return; }
            MessageBox.Show("DARLING could not start. Check Windows, shortcuts and the local database. See docs/SECURITY.md for recovery.");
        }
        finally { temp?.Delete(true); }
    }
}
