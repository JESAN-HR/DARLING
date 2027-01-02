using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using Darling.Core;

namespace Darling.Windows;

public sealed partial class LiveWindow
{
    public bool General {get;}
    public string AppName {get;}
    public bool PointerOcr {get;}
    public bool Vision {get;}
    public static LiveWindow Pick(bool controls,bool ocr=false,bool vision=false)
    {
        var hwnd=GetForegroundWindow();
        if(hwnd==0) throw new InvalidDataException();
        var grant=new LiveWindow(hwnd,false,controls,general:true,ocr:ocr,vision:vision);
        if(!grant.Focused || grant.pid==Environment.ProcessId ||
            Regex.IsMatch(grant.AppName,@"chrome|msedge|firefox|brave|opera|vivaldi|browser|webview|iexplore|waterfox|librewolf|torbrowser|arc$|zen$|explorer|terminal|powershell|pwsh|^cmd$|conhost|regedit|taskmgr|security|credential|password|bitwarden|keepass|authenticator|consent|logon|systemsettings|lockapp|mstsc|anydesk|remote|wallet|bank|vault",RegexOptions.IgnoreCase))
            throw new InvalidDataException();
        return grant;
    }

    private static bool Sensitive(string value)=>Regex.IsMatch(value,
        @"password|passcode|passphrase|otp\b|credit card|security code|verification code|one.time|sign.in|log.in|login|checkout|payment|banking|secret|token|authenticat|api.key|\bpin\b|two.factor|captcha|পাসওয়ার্ড",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);

    private bool Inside(AutomationElement element)
    {
        var node=element;
        for(int i=0;i<18 && node!=null;i++)
        {
            if(node.Current.ProcessId!=pid || node.Current.IsPassword) return false;
            if(node.Current.NativeWindowHandle==window) return true;
            node=TreeWalker.RawViewWalker.GetParent(node);
        }
        return false;
    }

    private string EditorText(AutomationElement editor,int length)
    {
        if(!General) return Excerpt(editor,true,length);
        var value=((ValuePattern)editor.GetCurrentPattern(ValuePattern.Pattern)).Current.Value;
        return value[..Math.Min(length,value.Length)];
    }

    private sealed record Node(AutomationElement Element,string Label,bool Interactive);
    // Names only. Never request edit contents, window titles for display, or document text.
    private List<Node> Scan(CancellationToken token,Rect? crop=null)
    {
        Guard(token);
        if(!General) throw new InvalidDataException();
        var root=AutomationElement.FromHandle(window);
        if(root.Current.ProcessId!=pid || root.Current.IsPassword || Sensitive(root.Current.Name))
            throw new InvalidDataException();
        var result=new List<Node>();
        var walker=TreeWalker.ControlViewWalker;
        var pending=new Queue<(AutomationElement,int)>();
        pending.Enqueue((root,0));
        var timer=Stopwatch.StartNew();
        int visited=0;
        while(pending.TryDequeue(out var parent) && visited<120)
        {
            Guard(token);
            for(var el=walker.GetFirstChild(parent.Item1);el!=null && visited<120;el=walker.GetNextSibling(el))
            {
                visited++;
                if(!Focused || timer.ElapsedMilliseconds>2200) throw new InvalidDataException();
                token.ThrowIfCancellationRequested();
                var info=el.Current;
                if(info.IsOffscreen) continue;
                if(info.ProcessId!=pid)
                {
                    if(crop!=null) throw new InvalidDataException();
                    continue;
                }
                if(info.IsPassword || info.FrameworkId=="Chrome") throw new InvalidDataException();
                var kind=info.ControlType;
                if(crop is {} region && region.IntersectsWith(info.BoundingRectangle) &&
                   (kind==ControlType.Edit || kind==ControlType.ComboBox || kind==ControlType.Document ||
                    Sensitive(info.Name) || Sensitive(info.AutomationId))) throw new InvalidDataException();
                if(kind==ControlType.Edit || kind==ControlType.Document || kind==ControlType.ComboBox ||
                   kind==ControlType.TitleBar || kind==ControlType.Window) continue;
                bool button=kind==ControlType.Button || kind==ControlType.MenuItem || kind==ControlType.TabItem ||
                    kind==ControlType.TreeItem || kind==ControlType.ListItem;
                if(button || kind==ControlType.Text)
                {
                    var name=info.Name.Trim();
                    if(Sensitive(name)) throw new InvalidDataException();
                    if(name.Length is >0 and <=96 && !name.Any(char.IsControl) && !info.BoundingRectangle.IsEmpty)
                        result.Add(new(el,name,button));
                }
                if(parent.Item2<7 && !button) pending.Enqueue((el,parent.Item2+1));
            }
        }
        Guard(token);
        if(crop!=null && visited>=120) throw new InvalidDataException();
        return result;
    }

    private string Summary(CancellationToken token)
    {
        var nodes=Scan(token);
        var labels=nodes.OrderByDescending(n=>n.Interactive).Select(n=>n.Label).Distinct().Take(14);
        var line=string.Join(", ",labels);
        if(line.Length==0) return "No accessible labels in this view.";
        return AppName+" · "+(line.Length>300 ? line[..300]+"…" : line);
    }

    public (int[] Id,Rect Bounds,string Label) Identify(string label,CancellationToken token)
    {
        var node=Find(label,token);
        var area=node.Element.Current.BoundingRectangle;
        Guard(token);
        if(area.IsEmpty || area.Width<4 || area.Height<4 || area.Width>1600 || area.Height>800) throw new InvalidDataException();
        return (node.Element.GetRuntimeId(),area,node.Label);
    }

    private Node Find(string label,CancellationToken token)
    {
        if(!DesktopRequest.SafeLabel(label)) throw new InvalidDataException();
        var found=Scan(token).Where(n=>n.Interactive && Router.Normalize(n.Label)==Router.Normalize(label)).ToArray();
        if(found.Length!=1 || !found[0].Element.Current.IsEnabled || !Inside(found[0].Element)) throw new InvalidDataException();
        return found[0];
    }

    public Report Navigate(NavigateStep step,int[] target,WorkQueue.Ticket ticket)
    {
        var token=ticket.Token;
        Guard(token);
        if(!General || !Keys || step.Session!=Id) throw new InvalidDataException();
        var stamp=LastInput();
        Action dispatch;
        if(step.Scroll)
        {
            if(step.Label is not ("up" or "down")) throw new InvalidDataException();
            Scan(token);
            var root=AutomationElement.FromHandle(window);
            var view=root.FindFirst(TreeScope.Subtree,new AndCondition(
                new PropertyCondition(AutomationElement.IsScrollPatternAvailableProperty,true),
                new PropertyCondition(AutomationElement.IsOffscreenProperty,false)));
            if(view==null || !Inside(view)) throw new InvalidDataException();
            var scroller=(ScrollPattern)view.GetCurrentPattern(ScrollPattern.Pattern);
            if(!scroller.Current.VerticallyScrollable) throw new InvalidDataException();
            dispatch=()=>scroller.Scroll(ScrollAmount.NoAmount,step.Label=="up"?ScrollAmount.LargeDecrement:ScrollAmount.LargeIncrement);
        }
        else
        {
            var node=Find(step.Label,token);
            var el=node.Element;
            if(!el.GetRuntimeId().SequenceEqual(target) || node.Label!=step.Label) throw new InvalidDataException();
            if(el.TryGetCurrentPattern(SelectionItemPattern.Pattern,out var select)) dispatch=((SelectionItemPattern)select).Select;
            else if(el.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out var expand)) dispatch=((ExpandCollapsePattern)expand).Expand;
            else if(el.TryGetCurrentPattern(InvokePattern.Pattern,out var invoke)) dispatch=((InvokePattern)invoke).Invoke;
            else throw new InvalidDataException();
        }
        Guard(token);
        if(LastInput()!=stamp) throw new InvalidDataException();
        ticket.Dispatch(()=>{dispatch();return true;});
        return new(Outcome.Uncertain,"Control requested. Check the shared app before repeating.");
    }
}
