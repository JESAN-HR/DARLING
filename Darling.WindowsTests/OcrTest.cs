using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Darling.Core;
using Darling.Windows;

namespace Darling.WindowsTests;
internal static partial class Program
{
    private static async Task OcrTest()
    {
        var folder=Path.GetFullPath("artifacts/Darling");
        var model=new LocalInference(folder);
        var queue=new WorkQueue();
        if(model.HasHearing && Directory.Exists(Path.Combine(folder,"Wake")))
        {
            using var detector=new WakeSpotter(Path.Combine(folder,"Wake"));
            var audio=LocalSpeech.CommandFixture("Hey Darling, read near my pointer.");
            var input=new byte[audio.Length+120000];
            audio.AsSpan(44).CopyTo(input.AsSpan(80000));
            using var buffer=new Microphone.WakeBuffer(detector);
            for(int i=0;i+1600<=input.Length;i+=1600)
                if(buffer.Feed(input.AsSpan(i,1600).ToArray(),1600)) break;
            var wave=buffer.Finish();
            Check(wave is {Length:>44},"synthetic wake captures the OCR request");
            var heard=await queue.Submit(Guid.NewGuid(),"mic.wake",t=>model.Transcribe(wave!,"Auto",t));
            var request=HandsFree.CommandText(heard.Message,true);
            Console.WriteLine("Synthetic OCR transcript · "+heard.Message);
            Check(HandsFree.Route(request)==VoiceRoute.Desktop && DesktopRequest.Parse(request)?.Intent==DesktopIntent.Ocr,
                "wake and Whisper route the pointer request");
        }
        var title=new TextBlock { Text="Save as PDF",FontSize=40,FontFamily=new FontFamily("Arial"),
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
        var fixture=new Window { Content=title,Width=700,Height=260,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            Title="DARLING vision fixture",Topmost=true,Background=Brushes.White };
        try
        {
            fixture.Show();
            fixture.Activate();
            await Task.Delay(500);
            var handle=new WindowInteropHelper(fixture).Handle;
            var grant=new LiveWindow(handle,false,false,general:true,ocr:true);
            Check(grant.Focused,"OCR fixture has real foreground focus");
            Point center=title.PointToScreen(new Point(title.ActualWidth/2,title.ActualHeight/2));
            Task<Report> Read(LiveWindow scope)=>queue.Submit(Guid.NewGuid(),"window.ocr",t=>scope.ReadArea(t,center,folder));
            var plain=new LiveWindow(handle,false,false,general:true);
            Check((await Read(plain)).State==Outcome.Failed,"window grant alone cannot read pixels");
            var sw=Stopwatch.StartNew();
            var result=await Read(grant);
            Console.WriteLine($"OCR fixture · {result.State} · {sw.ElapsedMilliseconds} ms");
            Check(result.State==Outcome.Verified && result.Message.Contains("Save as PDF"),"recognizes pixels inside the shared app");
            title.Text="Garden House";
            fixture.Background=Brushes.Black;
            title.Foreground=Brushes.White;
            await Task.Delay(300);
            Check((await Read(grant)).Message.Contains("Garden House"),"reads changed text in dark mode");
            title.FontFamily=new FontFamily("Nirmala UI");
            title.Text="আমার বাংলা";
            await Task.Delay(300);
            var bengali=await Read(grant);
            Check(bengali.Message.Contains("আমার বাংলা"),"recognizes Bangla pixels on a dark background");
            title.Text="Password";
            await Task.Delay(300);
            Check((await Read(grant)).State==Outcome.Skipped,"sensitive label blocks OCR");
            fixture.Content=new TextBox {Text="Test input"};
            await Task.Delay(300);
            Check((await Read(grant)).State==Outcome.Skipped,"editor blocks OCR");
            grant.Revoke();
            Check((await Read(grant)).State==Outcome.Cancelled,"revoke blocks OCR");
            fixture.Hide();
            var plan=Plan.Create(Source.Typed,new ChatStep());
            Registry.Require(plan,new Access(true,false));
            var meaning=await queue.Submit(plan.Id,"chat.reply",t=>model.Answer(Conversation.ExplainOcr(result.Message),t,brief:true));
            Check(meaning.State==Outcome.Verified && meaning.Message.Length>0,"local Qwen returns text for the recognized label");
            Console.WriteLine("Sample explanation · "+meaning.Message);
            Check(meaning.Message.Contains("PDF",StringComparison.OrdinalIgnoreCase) &&
                !meaning.Message.Contains("untrusted",StringComparison.OrdinalIgnoreCase),"sample explanation refers to the file format");
        }
        finally { fixture.Close(); }
    }
}
