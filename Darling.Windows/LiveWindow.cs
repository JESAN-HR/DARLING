using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using Darling.Core;

namespace Darling.Windows;

// A single process instance and window. Pointer OCR is a separate opt-in.
public sealed partial class LiveWindow
{
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out int process);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref InputInfo input);
    [StructLayout(LayoutKind.Sequential)] private struct InputInfo { public uint Size,Time; }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern nint SendMessageTimeoutW(
        nint hwnd,uint msg,nint wParam,string text,uint flags,uint timeout,out nuint result);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern int GetClassNameW(
        nint hwnd,System.Text.StringBuilder name,int size);
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint hwnd,uint flag);

    private readonly nint window;
    private readonly Func<nint> foreground;
    private readonly int pid;
    private readonly DateTime started;
    private readonly long deadline=Environment.TickCount64+300000;
    private volatile bool revoked;
    public Guid Id {get;}=Guid.NewGuid();
    public bool Calculator {get;}
    public bool Keys {get;}
    public DateTimeOffset Expires {get;}=DateTimeOffset.UtcNow.AddMinutes(5);
    public bool Active => !revoked && Environment.TickCount64<deadline && DateTimeOffset.UtcNow<Expires;
    public bool Focused => Active && foreground()==window && IsWindowVisible(window) && !IsIconic(window);
    private readonly CancellationTokenSource release=new();
    public void Revoke() { revoked=true; release.Cancel(); }

    public static LiveWindow Grant(bool calculator,bool keys)
    {
        var matches=Launcher.WindowsFor(calculator ? "calculator" : "notepad");
        if(matches.Count!=1) throw new InvalidDataException();
        return new(matches.Single(),calculator,keys);
    }
    internal LiveWindow(nint hwnd,bool calculator,bool keys,Func<nint>? fixtureFocus=null,bool general=false,bool ocr=false,bool vision=false)
    {
        window=hwnd;
        Calculator=calculator;
        General=general;
        PointerOcr=general && ocr;
        Vision=general && vision;
        Keys=(calculator || general) && keys;
        GetWindowThreadProcessId(window,out pid);
        if(fixtureFocus!=null && pid!=Environment.ProcessId) throw new InvalidDataException();
        foreground=fixtureFocus ?? GetForegroundWindow;
        using var process=Process.GetProcessById(pid);
        started=process.StartTime;
        AppName=process.ProcessName;
    }
    private uint LastInput()
    {
        // An isolated, same-process fixture has no system input target.
        if(pid==Environment.ProcessId) return 0;
        var info=new InputInfo{Size=8};
        if(!GetLastInputInfo(ref info)) throw new InvalidDataException();
        return info.Time;
    }
    private void Guard(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        GetWindowThreadProcessId(window,out int current);
        if(!Focused || current!=pid) throw new InvalidDataException();
        using var p=Process.GetProcessById(pid);
        if(p.StartTime!=started) throw new InvalidDataException();
    }
    private AutomationElement Control()
    {
        var root=AutomationElement.FromHandle(window);
        if(root.Current.ProcessId!=pid || root.Current.IsPassword) throw new InvalidDataException();
        if(Calculator)
        {
            var result=root.FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty,"CalculatorResults"));
            if(result==null || result.Current.ProcessId!=pid || result.Current.IsPassword || result.Current.IsOffscreen ||
               result.Current.ControlType!=ControlType.Text) throw new InvalidDataException();
            return result;
        }
        // Require a focused editor within this exact top-level window, never a search or dialog field.
        var el=pid==Environment.ProcessId ? root.FindFirst(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty,"DocumentEditor")) : AutomationElement.FocusedElement;
        if(el==null || el.Current.ProcessId!=pid || el.Current.IsOffscreen || el.Current.IsPassword ||
            (pid!=Environment.ProcessId && !el.Current.HasKeyboardFocus) || !el.Current.IsEnabled ||
            (el.Current.ControlType!=ControlType.Document && el.Current.ControlType!=ControlType.Edit))
            throw new InvalidDataException();
        if(General)
        {
            if(!Inside(el) || Sensitive(el.Current.Name) || Sensitive(el.Current.AutomationId) ||
                !el.TryGetCurrentPattern(ValuePattern.Pattern,out var value) || ((ValuePattern)value).Current.IsReadOnly)
                throw new InvalidDataException();
            return el;
        }
        nint handle=el.Current.NativeWindowHandle;
        if(handle==0 && pid==Environment.ProcessId)
        {
            // WPF controls share their top-level HWND.
            if(el.Current.AutomationId!="DocumentEditor") throw new InvalidDataException();
        }
        else
        {
            var name=new System.Text.StringBuilder(80);
            if(handle==0 || GetAncestor(handle,2)!=window || GetClassNameW(handle,name,name.Capacity)==0 ||
               name.ToString() is not ("RichEditD2DPT" or "Edit" or "RICHEDIT50W") ||
               el.Current.ControlType==ControlType.Edit && el.Current.AutomationId!="15")
                throw new InvalidDataException();
        }
        return el;
    }

    private static string Excerpt(AutomationElement el,bool entire,int size)
    {
        if(!el.TryGetCurrentPattern(TextPattern.Pattern,out var raw)) throw new InvalidDataException();
        var pattern=(TextPattern)raw;
        var range=entire ? pattern.DocumentRange : pattern.GetVisibleRanges().FirstOrDefault();
        if(range==null) throw new InvalidDataException();
        return range.GetText(size).TrimEnd('\r','\n');
    }

    public string Read(CancellationToken token)
    {
        Guard(token);
        if(General) return Summary(token);
        var el=Control();
        var text=Calculator ? el.Current.Name : Excerpt(el,false,180);
        Guard(token);
        if(string.IsNullOrWhiteSpace(text)) return "Empty editor.";
        return string.Join(" ",text[..Math.Min(text.Length,180)].Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));
    }

    public async Task<Report> Click(ClickStep action,WorkQueue.Ticket ticket)
    {
        if(!Keys || action.Session!=Id || !DesktopRequest.IsKey(action.Button)) throw new InvalidDataException();
        var token=ticket.Token;
        var stamp=LastInput();
        var before=Read(token);
        var el=ButtonReader.ButtonById(window,action.Button,pid);
        ButtonReader.Label(el,pid,()=>Guard(token));
        if(!el.Current.IsEnabled || !el.TryGetCurrentPattern(InvokePattern.Pattern,out var pattern))
            throw new InvalidDataException();
        Guard(token);
        if(LastInput()!=stamp) throw new InvalidDataException();
        ticket.Dispatch(()=>{ ((InvokePattern)pattern).Invoke(); return true; });
        for(int i=0;i<8;i++)
        {
            await Task.Delay(80,token);
            if(!Focused || LastInput()!=stamp) break;
            var after=Read(token);
            if(after!=before) return new(Outcome.Verified,after);
        }
        return new(Outcome.Uncertain,"Button invoked. Check the display before repeating.");
    }

    public System.Windows.Rect Locate(string key,CancellationToken token)
    {
        Guard(token);
        if(!Calculator || !DesktopRequest.IsKey(key)) throw new InvalidDataException();
        var el=ButtonReader.ButtonById(window,key,pid);
        ButtonReader.Label(el,pid,()=>Guard(token));
        var rect=el.Current.BoundingRectangle;
        if(rect.IsEmpty || rect.Width is <12 or >800 || rect.Height is <10 or >400) throw new InvalidDataException();
        Guard(token);
        return rect;
    }

    // Bind the preview to a particular empty document before the user approves it.
    public int[] EmptyEditor(CancellationToken token)
    {
        Guard(token);
        if(Calculator) throw new InvalidDataException();
        if(General) Scan(token);
        var editor=Control();
        if(EditorText(editor,2).Length!=0) throw new InvalidDataException();
        Guard(token);
        return editor.GetRuntimeId();
    }

    public Report Insert(InsertStep action,int[] target,WorkQueue.Ticket ticket)
    {
        var token=ticket.Token;
        var stamp=LastInput();
        if(action.Session!=Id || !DesktopRequest.ValidText(action.Text) ||
           !EmptyEditor(token).SequenceEqual(target)) throw new InvalidDataException();
        var editor=Control();
        if(!editor.GetRuntimeId().SequenceEqual(target) || EditorText(editor,2).Length!=0) throw new InvalidDataException();
        nint handle=editor.Current.NativeWindowHandle;
        bool semantic=editor.TryGetCurrentPattern(ValuePattern.Pattern,out var raw) && !((ValuePattern)raw).Current.IsReadOnly;
        Guard(token);
        if(LastInput()!=stamp || (pid!=Environment.ProcessId && !editor.Current.HasKeyboardFocus)) throw new InvalidDataException();
        bool sent=ticket.Dispatch(()=>
        {
            if(semantic) { ((ValuePattern)raw).SetValue(action.Text); return true; }
            if(General) return false;
            // EM_REPLACESEL targets only the validated, focused native edit. No clipboard or global keys.
            return handle!=0 && SendMessageTimeoutW(handle,0xC2,1,action.Text,2,500,out _)!=0;
        });
        if(sent && Focused && editor.GetRuntimeId().SequenceEqual(target) &&
           EditorText(editor,action.Text.Length+2)==action.Text)
            return new(Outcome.Verified,"Draft inserted. Check the editor for autosave.");
        return new(Outcome.Uncertain,"Insertion unverified. Check the editor before retrying.");
    }
}
