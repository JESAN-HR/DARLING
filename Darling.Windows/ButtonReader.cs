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

    private void CheckWindow()
    {
        nint focus=GetForegroundWindow();
        if(!Active) throw new InvalidDataException("Grant expired.");
        if(focus!=target && focus!=panel) throw new InvalidDataException("Foreground changed.");
        GetWindowThreadProcessId(target,out var current);
        if(current!=pid) throw new InvalidDataException();
        using var process=Process.GetProcessById(pid);
        if(process.StartTime!=started) throw new InvalidDataException();
    }

    private void Check(Pixel point)
    {
        CheckWindow();
        if(GetAncestor(WindowFromPoint(point),2)!=target) throw new InvalidDataException("Point outside target.");
    }

    internal static AutomationElement ButtonById(nint window,string button,int process)
    {
        string id=button switch
        {
            "Square root"=>"squareRootButton","Percent"=>"percentButton","Equals"=>"equalButton",
            "Divide"=>"divideButton","Multiply"=>"multiplyButton","Plus"=>"plusButton",
            "Minus"=>"minusButton","Backspace"=>"backSpaceButton","Decimal"=>"decimalSeparatorButton",
            _ when button.Length==1 && char.IsAsciiDigit(button[0])=>"num"+button+"Button",
            _=>throw new InvalidDataException()
        };
        var root=AutomationElement.FromHandle(window);
        if(root.Current.ProcessId!=process) throw new InvalidDataException();
        var found=root.FindAll(TreeScope.Descendants,new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
            new PropertyCondition(AutomationElement.AutomationIdProperty,id),
            new PropertyCondition(AutomationElement.IsOffscreenProperty,false)));
        if(found.Count!=1) throw new InvalidDataException();
        return found[0];
    }

    public (string Label,System.Windows.Rect Bounds) Locate(string button,WorkQueue.Ticket ticket)
    {
        CheckWindow();
        var el=ticket.Dispatch(()=>ButtonById(target,button,pid));
        var bounds=el.Current.BoundingRectangle;
        if(bounds.IsEmpty || bounds.Width is <12 or >800 || bounds.Height is <10 or >400)
            throw new InvalidDataException();
        var center=new Pixel((int)(bounds.Left+bounds.Width/2),(int)(bounds.Top+bounds.Height/2));
        void Verify() { ticket.Check(); Check(center); }
        var label=Label(el,pid,Verify);
        Verify();
        if(el.Current.BoundingRectangle!=bounds) throw new InvalidDataException();
        return (label,bounds);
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
