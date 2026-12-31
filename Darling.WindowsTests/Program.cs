using System.IO;
using Darling.Core;
using Darling.Windows;

namespace Darling.WindowsTests;
internal static partial class Program
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        Console.WriteLine("PASS " + message);
    }
    [STAThread]
    static int Main(string[] args)
    {
        if(args is ["--mic-check"] or ["--mic-compare"]) return MicCheck(args[0]=="--mic-compare").GetAwaiter().GetResult();
        if(args is ["--native-fixture"])
        {
            try { TabBridge.Host().GetAwaiter().GetResult(); } catch(EndOfStreamException) {}
            return 0;
        }
        if(args.Contains("--tab")) TabTests().GetAwaiter().GetResult();
        var root = Directory.CreateTempSubdirectory("DarlingTests-");
        var paths = new DataPaths(root.FullName);
        try
        {
            Console.WriteLine(Diagnostics.Report(paths));
            Check(Diagnostics.Supported && Diagnostics.FreeMemory() > 0, "Windows x64 diagnostics");
            using (var store = new LocalStore(paths))
            {
                Console.WriteLine("SQLite " + store.Query("SELECT sqlite_version()")[0][0]);
                Check(store.Preferences == new Settings(), "fresh defaults");
                store.SaveSettings(new Settings(Name: "পরীক্ষা", ShortReplies: true));
                Check(!store.Query("SELECT value FROM prefs")[0][0].Contains("পরীক্ষা"), "protected settings");
                store.Query("DROP TABLE events");
                store.Query("DROP TABLE journal");
                store.Query("DROP TABLE reminder");
                store.Query("PRAGMA user_version=1");
            }
            using (var store = new LocalStore(paths))
            {
                Check(store.Preferences.Name == "পরীক্ষা" && store.Preferences.ShortReplies, "v1 migration and restart");
                Check(root.GetFiles("*.bak").Length == 1, "migration backup");
            }
            using (var store = new LocalStore(paths))
            {
                store.Schedule(DateTimeOffset.UtcNow.AddMinutes(-1),"Open Calculator");
                store.Schedule(DateTimeOffset.UtcNow.AddDays(1),"not due");
                store.SaveStudy(new(true,false));
                Check(!store.Query("SELECT body FROM reminder").Any(r=>r[0]=="Open Calculator"),"reminder body protected");
                store.Log(new(Guid.NewGuid(),"private text",Outcome.Running,0),DateTimeOffset.UtcNow);
                Check(store.History().Length == 0, "redacted events only");
                for(int i=0;i<62;i++) store.Log(new(Guid.NewGuid(),"app.open",Outcome.Verified,0),DateTimeOffset.UtcNow);
                Check(store.History().Length == 60,"retention bound");
                var demo = DemoWorkspace.Grant(paths,1,"test",store,TimeProvider.System);
                var review = demo.Preview(false);
                var queue = new WorkQueue();
                var result = queue.Submit(review.Plan.Id,"demo.move",ticket =>
                    demo.Approve(review,"test",ticket,()=>new(true,false,Demo:demo.Root),i=>queue.Cancel())).Result;
                Check(result.State==Outcome.Partial, "one move journaled before cancellation");
                store.Record(new("uncertain",demo.Root,(MoveStep)review.Plan.Steps[1],"intent"));
            }
            using (var store = new LocalStore(paths))
            {
                Check(store.ClaimDue(DateTimeOffset.UtcNow).Single().Body == "Open Calculator","overdue reminder recovered");
                Check(store.Study.Calculator, "saved study selection");
                var demo = DemoWorkspace.Grant(paths,1,"test",store,TimeProvider.System);
                Check(demo.Preview(true).Plan.Steps.Length==1 && demo.Preview(false).Plan.Steps.Length==2,"restart excludes unresolved journal entry and retains safe undo");
            }
            using (var store = new LocalStore(paths))
            {
                Check(store.ClaimDue(DateTimeOffset.UtcNow).Count==0 && store.Reminders().Length==2,"no duplicate reminder after restart");
                store.ClearRecords();
                Check(store.Reminders().Length==0 && store.Preferences==new Settings() && store.History().Length==0,"clear records");
            }
            if(args.Contains("--worker")) RunWorker(paths).GetAwaiter().GetResult();
            if(args.Contains("--wake")) TestKeyword();
            if(args.Contains("--appsearch"))
            {
                var q=new WorkQueue();
                var models=new LocalInference(Path.GetFullPath("artifacts/Darling"));
                var sample=LocalSpeech.CommandFixture("Open Chrome browser.");
                var heard=q.Submit(Guid.NewGuid(),"mic.once",t=>models.Transcribe(sample,"Auto",t)).Result;
                Console.WriteLine("Speech search · "+heard.Message);
                var item=Destination.Parse(heard.Message);
                Check(item is { Web:false } && HandsFree.Route(heard.Message,true)==VoiceRoute.Destination,"spoken request reaches app search");
                var answer=q.Submit(Guid.NewGuid(),"app.registered",t=>AppSearch.FindAsync(item!.Name,t,true)).Result;
                Console.WriteLine("Search · "+answer.Message);
                Check(answer.State==Outcome.Verified && answer.Message=="Google Chrome","Chrome resolved without opening a user profile");
                var listed=q.Submit(Guid.NewGuid(),"app.list",t=>AppSearch.FindAsync("",t,true)).Result;
                Console.WriteLine($"Windows registered names · {listed.Message.Split('\n').Length}");
                Check(listed.State==Outcome.Verified && listed.Message.Split('\n').Contains("Google Chrome"),"fresh Windows app list");
                if(args.Contains("--brave"))
                {
                    var brave=Destination.Requests("I want you to open Brave browser, Brave browser.").Single();
                    var found=q.Submit(Guid.NewGuid(),"app.registered",t=>AppSearch.FindAsync(brave.Name,t,true)).Result;
                    Console.WriteLine($"Screenshot route · {found.Message}");
                    Check(found.State==Outcome.Verified && found.Message.Contains("Brave"),"actual Windows Brave match");
                }
                var paint=q.Submit(Guid.NewGuid(),"app.registered",t=>AppSearch.FindAsync("Paint",t,true)).Result;
                Console.WriteLine("Other app · "+paint.Message);
                Check(paint.State==Outcome.Verified && paint.Message=="Paint","non-aliased Paint lookup");
                if(args.Contains("--calculator"))
                {
                    var calc=q.Submit(Guid.NewGuid(),"app.registered",t=>AppSearch.FindAsync("calculator",t)).Result;
                    Console.WriteLine(calc.Message);
                    for(int i=0;i<30 && Launcher.WindowsFor("calculator").Count==0;i++) Thread.Sleep(200);
                    Check(calc.Message.Contains("Calculator") && Launcher.WindowsFor("calculator").Count>0,"registered app handoff to Windows Calculator");
                }
            }
            if(args.Contains("--models")) ModelTests(args).GetAwaiter().GetResult();
            if (args.Contains("--speech"))
            {
                var voice = LocalSpeech.SynthesizeFixture();
                Console.WriteLine(voice.Name);
                Check(voice.Size>1024, "offline SAPI synthesis to memory");
            }
            if (args.Contains("--ui")) return DesktopSmoke(new DataPaths(Path.Combine(root.FullName,"UiTest")), args);
            return 0;
        }
        finally { root.Delete(true); }
    }
}
