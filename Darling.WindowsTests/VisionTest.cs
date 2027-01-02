using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Darling.Core;
using Darling.Windows;
using Path=System.IO.Path;

namespace Darling.WindowsTests;
internal static partial class Program
{
    private static async Task VisionTest(bool fixtureFocus)
    {
        string root=Path.GetFullPath("artifacts/Darling");
        var queue=new WorkQueue();
        var model=new LocalInference(root);
        var voice=new VoiceWorker(Path.Combine(root,"Voice"));
        var circle=new Ellipse {Width=240,Height=240,Fill=Brushes.Red};
        var fixture=new Window {Title="DARLING image test",Content=circle,Width=360,Height=390,
            Left=64,Top=72,Topmost=true,Background=Brushes.White};
        try
        {
            fixture.Show();
            fixture.Activate();
            await Task.Delay(400);
            var speech=LocalSpeech.CommandFixture("Hey Darling, look at my screen, what color is the circle?");
            var heard=await queue.Submit(Guid.NewGuid(),"mic.once",t=>model.Transcribe(speech,"Auto",t));
            string command=HandsFree.VoiceText(heard.Message,true);
            Console.WriteLine("Synthetic request · "+heard.Message);
            Check(HandsFree.Route(command)==VoiceRoute.Desktop &&
                  DesktopRequest.Parse(command) is {Intent:DesktopIntent.Vision,Pointer:false},"Whisper routes a visual question");
            var request=DesktopRequest.Parse(command)!;
            var hwnd=new WindowInteropHelper(fixture).Handle;
            var grant=new LiveWindow(hwnd,false,false,fixtureFocus?()=>hwnd:null,general:true,vision:true);
            var noVision=new LiveWindow(hwnd,false,false,general:true,ocr:true);
            if(!fixtureFocus)
            {
                int stable=0;
                for(int i=0;i<180 && stable<24;i++)
                {
                    fixture.Title=stable==0?"Click here to test DARLING":"DARLING image test · keep in front";
                    await Task.Delay(250);
                    stable=grant.Focused ? stable+1 : 0;
                }
            }
            Check(grant.Focused,fixtureFocus?"using simulated focus on this process only":"fixture has foreground focus");
            await Task.Delay(300);
            Task<Report> Ask(LiveWindow window)
            {
                var frame=new VisionStep(window.Id,request.Value,false);
                var plan=Plan.Create(Source.Voice,frame);
                if(window.Vision) Registry.Require(plan,new(true,false,Live:window.Id,Vision:true,HandsFree:Guid.NewGuid()));
                return queue.Submit(plan.Id,frame.ToolId,t=>window.See(frame,t,root));
            }
            Check((await Ask(noVision)).State==Outcome.Failed,"OCR cannot grant vision");
            foreach(string expected in new[]{"red","blue"})
            {
                circle.Fill=expected=="red"?Brushes.Red:Brushes.Blue;
                await Task.Delay(350);
                var timer=Stopwatch.StartNew();
                var answer=await Ask(grant);
                Console.WriteLine($"Frame {timer.ElapsedMilliseconds} ms · {answer.State} · {answer.Message}");
                Check(answer.State==Outcome.Verified && answer.Message.Contains(expected,StringComparison.OrdinalIgnoreCase),
                    "visual output matches "+expected+" pixels");
                if(expected=="red")
                {
                    bool samples=false;
                    var spoken=HandsFree.SpokenSummary(answer.Message);
                    var result=await queue.Submit(Guid.NewGuid(),"speech.read",t=>voice.Run(
                        new(SpeechRequest.DefaultCues.Profile,spoken),t,CancellationToken.None,_=>{},
                        (pcm,_)=>{samples|=pcm.Any(b=>b!=0);return Task.CompletedTask;}));
                    Check(result.State==Outcome.Verified && samples,"visual answer synthesized into non-silent audio in memory");
                }
            }
            fixture.Content=new TextBox {Text="Synthetic field"};
            await Task.Delay(300);
            Check((await Ask(grant)).State==Outcome.Skipped,"editor blocks image capture");
            fixture.Content=circle;
            await Task.Delay(300);
            var pending=Ask(grant);
            await Task.Delay(900);
            grant.Revoke();
            Check((await pending).State==Outcome.Cancelled,"revocation discards the pending answer");
            var cover=new Window {Owner=fixture,ShowActivated=false,Width=130,Height=130,
                Left=fixture.Left+50,Top=fixture.Top+50,Topmost=true,Background=Brushes.Green};
            cover.Show();
            await Task.Delay(300);
            // Isolate occlusion from the foreground check in this same-process test.
            var behind=new LiveWindow(hwnd,false,false,()=>hwnd,general:true,vision:true);
            Check((await Ask(behind)).State==Outcome.Skipped,"overlapping window blocks vision");
            cover.Close();
        }
        finally { fixture.Close(); voice.Release(); }
    }
}
