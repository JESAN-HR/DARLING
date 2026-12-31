using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Interop;
using Darling.Core;
using Darling.Windows;
using Panel=Darling.Desktop.Panel;

namespace Darling.WindowsTests;
internal static partial class Program
{
    private static async Task LiveTests(Panel panel)
    {
        await panel.Execute("go to example.com");
        Check(panel.SiteReview.IsVisible && panel.SiteAddress.Text.Contains("https://example.com/"),"website preview before browser handoff");
        Click(panel,"Decline");
        Check(!panel.SiteReview.IsVisible && panel.SiteScope.Text=="Web access off","website decline");
        var display=new TextBlock{Text="0",Height=32};
        AutomationProperties.SetAutomationId(display,"CalculatorResults");
        var key=new Button{Content="Seven",Height=46};
        AutomationProperties.SetAutomationId(key,"num7Button");
        key.Click+=(_,_)=>display.Text="7";
        var editor=new TextBox{Height=40};
        AutomationProperties.SetAutomationId(editor,"DocumentEditor");
        var stack=new StackPanel();
        stack.Children.Add(display);
        stack.Children.Add(key);
        stack.Children.Add(editor);
        var fixture=new Window{Width=330,Height=210,Content=stack,Title="DARLING disposable control fixture",Topmost=true};
        var queue=new WorkQueue();
        try
        {
            fixture.Show();
            var hwnd=new WindowInteropHelper(fixture).Handle;
            var calc=new LiveWindow(hwnd,true,true);
            for(int attempt=0;attempt<6 && !calc.Focused;attempt++)
            {
                fixture.Activate();
                await Task.Delay(220);
            }
            await Task.Delay(120);
            Func<nint>? focus=null;
            if(!calc.Focused)
            {
                Console.WriteLine("PENDING Windows foreground unavailable. Simulating focus only for this process's test window.");
                focus=()=>hwnd;
                calc=new LiveWindow(hwnd,true,true,focus);
            }
            Check(calc.Focused,"fixture focus guard");
            Check(await Task.Run(()=>calc.Read(default))=="0","live Calculator display read");
            var bounds=await Task.Run(()=>calc.Locate("7",default));
            Check(bounds.Contains(key.PointToScreen(new(10,10))),"pointer anchored to calculator button");
            var click=new ClickStep(calc.Id,"7");
            var clicked=await queue.Submit(Guid.NewGuid(),click.ToolId,t=>calc.Click(click,t));
            Console.WriteLine($"Click: {clicked.State} {clicked.Message} · fixture shows {display.Text}");
            Check(clicked.State==Outcome.Verified && display.Text=="7","semantic button click and live display change");
            calc.Revoke();
            Check((await queue.Submit(Guid.NewGuid(),click.ToolId,t=>calc.Click(click,t))).State==Outcome.Failed,"revoked action blocked");
            var note=new LiveWindow(hwnd,false,false,focus);
            editor.Focus();
            await Task.Delay(150);
            var target=await Task.Run(()=>note.EmptyEditor(default));
            var insert=new InsertStep(note.Id,"Hello from DARLING");
            var report=await queue.Submit(Guid.NewGuid(),insert.ToolId,t=>Task.FromResult(note.Insert(insert,target,t)));
            Console.WriteLine($"Insert: {report.State} {report.Message}");
            Check(report.State==Outcome.Verified && editor.Text==insert.Text,"approved empty editor insertion and verification");
            Check(await Task.Run(()=>note.Read(default))==insert.Text,"live editor excerpt");
            Check((await queue.Submit(Guid.NewGuid(),insert.ToolId,t=>Task.FromResult(note.Insert(insert,target,t)))).State==Outcome.Failed,
                "nonempty editor blocks overwrite");
            var general=new LiveWindow(hwnd,false,true,focus,true);
            key.Content="Library";
            display.Text="Home";
            editor.Text="";
            await Task.Delay(200);
            var summary=await Task.Run(()=>general.Read(default));
            Console.WriteLine("Shared fixture · "+summary);
            Check(summary.Contains("Library") && summary.Contains("Home"),"arbitrary shared app labels");
            var match=await Task.Run(()=>general.Identify("library",default));
            var go=new NavigateStep(general.Id,match.Label);
            var moved=await queue.Submit(Guid.NewGuid(),go.ToolId,t=>Task.FromResult(general.Navigate(go,match.Id,t)));
            await Task.Delay(150);
            Check(moved.State==Outcome.Uncertain && display.Text=="7","named control invocation in general app");
            key.Content="Changed";
            await Task.Delay(150);
            Check((await queue.Submit(Guid.NewGuid(),go.ToolId,t=>Task.FromResult(general.Navigate(go,match.Id,t)))).State==Outcome.Failed,
                "stale label blocks invocation");
            var field=await Task.Run(()=>general.EmptyEditor(default));
            var draft=new InsertStep(general.Id,"Local test");
            var filled=await queue.Submit(Guid.NewGuid(),draft.ToolId,t=>Task.FromResult(general.Insert(draft,field,t)));
            Check(filled.State==Outcome.Verified && editor.Text=="Local test","general empty edit field");
            general.Revoke();
            fixture.Hide();
            Check(!note.Focused,"switching away pauses access");
            note.Revoke();
        }
        finally {fixture.Close();}
    }
}
