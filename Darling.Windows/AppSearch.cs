using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Darling.Core;

namespace Darling.Windows;

// Search Windows' virtual Applications folder. Only an item Windows returned can be activated.
public static class AppSearch
{
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window,out int pid);

    // Observe only the foreground process identity. Never run the path as a
    // command or read titles, documents or browser tabs.
    private static bool ForegroundMatches(string executable)
    {
        try
        {
            var window=GetForegroundWindow();
            if(window==0 || GetWindowThreadProcessId(window,out int pid)==0) return false;
            using var process=Process.GetProcessById(pid);
            return string.Equals(process.MainModule?.FileName,executable,StringComparison.OrdinalIgnoreCase);
        }
        catch(Exception ex) when(ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {return false;}
    }

    public static Task<Report> FindAsync(string query,WorkQueue.Ticket ticket,bool searchOnly=false,Func<bool>? authorized=null,Action? dispatched=null)
    {
        var completion=new TaskCompletionSource<Report>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread=new Thread(()=>
        {
            try { completion.SetResult(Search(query,ticket,searchOnly,authorized,dispatched)); }
            catch(OperationCanceledException) { completion.SetCanceled(); }
            catch(Exception) { completion.SetResult(new(Outcome.Uncertain,"Windows app search or activation failed. Check Start before retrying.")); }
        }) { IsBackground=true,Name="DARLING app search" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    private static Report Search(string query,WorkQueue.Ticket ticket,bool searchOnly,Func<bool>? authorized,Action? dispatched)
    {
        bool listing=searchOnly && query=="";
        if(!listing && !Destination.AppAllowed(query)) throw new InvalidDataException();
        var watch=Stopwatch.StartNew();
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application",true)!)!;
        dynamic folder=shell.NameSpace("shell:AppsFolder");
        dynamic items=folder.Items();
        List<(string Name,object Item)> best=[];
        int score=0;
        try
        {
            int count=items.Count;
            for(int i=0;i<count;i++)
            {
                ticket.Check();
                if(watch.Elapsed.TotalSeconds>9) return new(Outcome.Skipped,"App search timed out.");
                dynamic item=items.Item(i);
                if(item==null) continue;
                string name=item.Name;
                int rank=listing ? (Destination.AppAllowed(name)?1:0) : Destination.Rank(query,name);
                if(rank>0 && rank>=score && !(bool)item.IsFolder)
                {
                    if(rank>score)
                    {
                        foreach(var previous in best) Marshal.ReleaseComObject(previous.Item);
                        best.Clear();
                    }
                    best.Add((name,item));
                    score=rank;
                }
                else Marshal.ReleaseComObject(item);
            }
            if(best.Count==0) return new(Outcome.Skipped,$"I couldn’t find “{query}” in Windows Start. Try the full app name.");
            if(listing) return new(Outcome.Verified,string.Join("\n",best.Select(b=>b.Name).Order(StringComparer.CurrentCultureIgnoreCase)));
            if(best.Count>1) return new(Outcome.Skipped,"Which app? Say its full name. "+string.Join(", ",best.Take(5).Select(b=>b.Name)));
            dynamic match=best[0].Item;
            string chosen=best[0].Name;
            if(searchOnly) return new(Outcome.Verified,chosen);
            string? target=null;
            try { target=match.ExtendedProperty("System.Link.TargetParsingPath") as string; }
            catch(COMException) { } // Packaged apps may have no executable shortcut.
            if((string)match.Name!=chosen || watch.Elapsed.TotalSeconds>=10) throw new InvalidDataException();
            ticket.Check();
            if(authorized!=null && !authorized()) return new(Outcome.Cancelled,"App permission ended.");
            ticket.Dispatch(()=>{match.InvokeVerb();return true;});
            dispatched?.Invoke();
            if(!string.IsNullOrEmpty(target) && Path.IsPathFullyQualified(target) &&
               target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
            {
                for(int i=0;i<24 && watch.Elapsed.TotalSeconds<10;i++)
                {
                    ticket.Check();
                    if(ForegroundMatches(target)) return new(Outcome.Verified,$"{chosen} is open.");
                    if(ticket.Token.WaitHandle.WaitOne(100)) ticket.Check();
                }
                return new(Outcome.Uncertain,$"Windows received the request for {chosen}, but I couldn’t confirm it came to the front.");
            }
            return new(Outcome.Uncertain,$"Asked Windows to open {chosen}.");
        }
        finally
        {
            foreach(var found in best) Marshal.ReleaseComObject(found.Item);
            Marshal.ReleaseComObject(items);
            Marshal.ReleaseComObject(folder);
            Marshal.ReleaseComObject(shell);
        }
    }

    public static Report Browse(WebsiteStep request,WorkQueue.Ticket ticket)
    {
        if(!Destination.HostAllowed(request.Host)) throw new InvalidDataException();
        var info=new ProcessStartInfo($"https://{request.Host}/"){UseShellExecute=true,Verb="open"};
        if(request.Chrome)
        {
            var chrome=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Google","Chrome","Application","chrome.exe");
            if(!File.Exists(chrome)) return new(Outcome.Skipped,"Chrome was not found in Program Files.");
            info=new ProcessStartInfo(chrome){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(chrome)!};
            info.ArgumentList.Add($"https://{request.Host}/");
        }
        using var handler=ticket.Dispatch(()=>Process.Start(info));
        return new(Outcome.Uncertain,request.Chrome ? $"Sent {request.Host} to Chrome." : $"Sent {request.Host} to your default browser.");
    }
}
