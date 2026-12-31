using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Darling.Core;

namespace Darling.Windows;

public sealed class Launcher
{
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, nint parameter);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(nint hwnd,int command);
    private delegate bool EnumProc(nint window, nint data);

    internal static HashSet<nint> WindowsFor(string id)
    {
        var found = new HashSet<nint>();
        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd)) return true;
            GetWindowThreadProcessId(hwnd, out int pid);
            try
            {
                using var process = Process.GetProcessById(pid);
                string? exe = process.MainModule?.FileName;
                if (exe == null) return true;
                string name = Path.GetFileNameWithoutExtension(exe).ToLowerInvariant();
                string packages = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps");
                bool system = string.Equals(exe, Path.Combine(Environment.SystemDirectory, id == "calculator" ? "calc.exe" : "notepad.exe"), StringComparison.OrdinalIgnoreCase);
                bool packaged = id == "calculator"
                    ? name is "calculatorapp" or "calculator" && exe.StartsWith(Path.Combine(packages,"Microsoft.WindowsCalculator_"), StringComparison.OrdinalIgnoreCase)
                    : name == "notepad" && exe.StartsWith(Path.Combine(packages,"Microsoft.WindowsNotepad_"), StringComparison.OrdinalIgnoreCase);
                if (system || packaged) found.Add(hwnd);
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
            return true;
        }, 0);
        return found;
    }

    private static bool FolderVisible(string folder)
    {
        // Compare only Explorer paths. No browser history, titles, document contents or screenshots.
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true)!)!;
        foreach (dynamic window in shell.Windows())
        {
            try
            {
                if (Path.GetFileName((string)window.FullName).Equals("explorer.exe", StringComparison.OrdinalIgnoreCase) &&
                    Uri.TryCreate((string)window.LocationURL, UriKind.Absolute, out Uri? uri) && uri.IsFile &&
                    string.Equals(Path.TrimEndingDirectorySeparator(uri.LocalPath), Path.TrimEndingDirectorySeparator(folder), StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch (COMException) { }
        }
        return false;
    }

    public async Task<Report> Launch(Step step, WorkQueue.Ticket ticket)
    {
        string? folder = (step as FolderStep)?.Path;
        string binary = step switch
        {
            AppStep { AppId: "calculator" } => Path.Combine(Environment.SystemDirectory, "calc.exe"),
            AppStep { AppId: "notepad" } => Path.Combine(Environment.SystemDirectory, "notepad.exe"),
            FolderStep => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
            _ => throw new InvalidDataException()
        };
        var start = new ProcessStartInfo(binary) { UseShellExecute = false, WorkingDirectory = Environment.SystemDirectory };
        if (folder != null)
        {
            DemoWorkspace.CheckLocal(folder);
            if (!Directory.Exists(folder) || folder.Contains('"') || folder.Contains(',')) throw new InvalidDataException();
            start.ArgumentList.Add(folder);
        }
        else if (WindowsFor(step.Target).FirstOrDefault() is var existing && existing!=0)
        {
            if(IsIconic(existing)) ticket.Dispatch(()=>ShowWindowAsync(existing,9));
            await Task.Delay(120,ticket.Token);
            if(WindowsFor(step.Target).Contains(existing) && !IsIconic(existing))
            {
                ticket.Dispatch(()=>SetForegroundWindow(existing));
                return new(Outcome.Verified,$"{step.Target} is open.");
            }
            return new(Outcome.Uncertain,"Couldn't restore the window. Check the taskbar.");
        }
        using var process = ticket.Dispatch(() => Process.Start(start));
        try
        {
            for (int i = 0; i < 32; i++)
            {
                await Task.Delay(180, ticket.Token);
                if (folder != null ? FolderVisible(folder) : WindowsFor(step.Target).Count > 0)
                    return new(Outcome.Verified, $"{(folder == null ? step.Target : "Folder")} window verified.");
            }
        }
        catch (OperationCanceledException) { }
        return new(Outcome.Uncertain, "Launch requested. Window not verified. Check before retrying.");
    }
}
