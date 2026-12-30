using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using Darling.Core;

namespace Darling.Windows;

// A single read of a button label in one explicitly granted Calculator window.
public sealed class ButtonReader
{
    [StructLayout(LayoutKind.Sequential)]
    internal record struct Pixel(int X,int Y);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Pixel point);
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(Pixel point);
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint window,uint flags);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window,out int pid);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();

    private readonly nint target, panel;
    private readonly int pid;
    private readonly DateTime started;
    private volatile bool revoked;
    public DateTimeOffset Expires {get;}=DateTimeOffset.UtcNow.AddSeconds(45);
    public bool Active=>!revoked && DateTimeOffset.UtcNow<Expires;
    public string Identity=>$"{target}-{pid}-{started.Ticks}";
    public void Revoke()=>revoked=true;

    public static ButtonReader Calculator(nint panel)
    {
        var matches=Launcher.WindowsFor("calculator");
        if(matches.Count!=1) throw new InvalidDataException();
        return new(matches.Single(),panel);
    }

    internal ButtonReader(nint handle,nint panel)
    {
        this.panel=panel;
        target=handle;
        GetWindowThreadProcessId(target,out pid);
        using var process=Process.GetProcessById(pid);
        started=process.StartTime;
    }

    private void Check(Pixel point)
    {
        nint focus=GetForegroundWindow();
        if(!Active) throw new InvalidDataException("Grant expired.");
        if(focus!=target && focus!=panel) throw new InvalidDataException("Foreground changed.");
        if(GetAncestor(WindowFromPoint(point),2)!=target) throw new InvalidDataException("Point outside target.");
        GetWindowThreadProcessId(target,out var current);
        if(current!=pid) throw new InvalidDataException();
        using var process=Process.GetProcessById(pid);
        if(process.StartTime!=started) throw new InvalidDataException();
    }

    public string Read(WorkQueue.Ticket ticket)
    {
        if(!GetCursorPos(out Pixel point)) throw new InvalidDataException();
        return ReadAt(point,ticket);
    }

    internal string ReadAt(Pixel point,WorkQueue.Ticket ticket)
    {
        Check(point);
        var el=ticket.Dispatch(()=>AutomationElement.FromPoint(new(point.X,point.Y)));
        string label=Label(el,pid,()=>{ ticket.Check(); Check(point); });
        Check(point);
        return label;
    }

    internal static string Label(AutomationElement el,int expectedPid,Action verify)
    {
        if(el==null || el.Current.ProcessId!=expectedPid || el.Current.IsPassword ||
            el.Current.ControlType!=ControlType.Button || el.Current.IsOffscreen)
            throw new InvalidDataException();
        verify();
        string name=el.Current.Name;
        if(string.IsNullOrWhiteSpace(name) || name.Length>80 || name.Any(char.IsControl)) throw new InvalidDataException();
        return name;
    }
}
