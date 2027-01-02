using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Darling.Core;
using Darling.Desktop;
using Darling.Windows;
using Panel = Darling.Desktop.Panel;

namespace Darling.WindowsTests;
internal static partial class Program
{
    // Opt-in browser integration test. The only website grant is the public example domain.
    private static async Task BrowserTurn(DataPaths paths,LocalStore store,bool launch,bool brave)
    {
        string root=Path.GetFullPath("artifacts/Darling");
        string expected=brave?"Brave":"Google Chrome";
        string fixture=brave?"Hey Darling, I want you to open Brave browser, Brave browser.":
            launch?"Hey Darling, open Chrome browser.":"Hey Darling, open Chrome and go to example dot com.";
        int wakes=0,spoken=0;
        var audio=new HandsFreeAudio(()=>true,()=>new WakeSpotter(Path.Combine(root,"Wake")),
            (detector,token)=>
            {
                if(++wakes>1) return null;
                var wave=LocalSpeech.CommandFixture(fixture);
                var input=new byte[wave.Length+48000];
                wave.AsSpan(44).CopyTo(input.AsSpan(8000));
                using var buffer=new Microphone.WakeBuffer(detector);
                for(int i=0;i+1600<=input.Length;i+=1600)
                    if(buffer.Feed(input.AsSpan(i,1600).ToArray(),1600)) break;
                return buffer.Finish();
            },(_,_)=>null,(pcm,token)=>{spoken++;return Task.CompletedTask;});
        using var panel=new Panel(paths,"fixture",store,new LocalInference(root),new VoiceWorker(Path.Combine(root,"Voice")),audio);
        panel.Start();
        await Task.Delay(350);
        for(int i=0;i<5 && !panel.IsActive;i++)
        {
            panel.Activate();
            await Task.Delay(250);
        }
        Console.WriteLine($"Start conditions · foreground={panel.IsActive}, shortcuts={panel.ShortcutsReady}");
        panel.ChromeSites.Text="example.com";
        (launch?panel.StartApps:panel.StartChrome).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(panel.HandsSwitch.IsChecked!=true) Console.WriteLine(panel.LastReply);
        Check(panel.HandsSwitch.IsChecked==true && panel.VoiceApps.IsChecked==true,"voice session grants app launch");
        for(int i=0;i<500 && panel.HandsSwitch.IsChecked==true;i++) await Task.Delay(100);
        Console.WriteLine(panel.LastReply);
        if(launch)
        {
            Check(panel.LastReply==expected+" is open." && spoken==1 && panel.HandsSwitch.IsChecked==false &&
                store.History().Any(e=>e.Contains("app.registered") && e.EndsWith("Verified")),
                "single synthetic wake command brought the registered "+expected+" executable to foreground");
            return;
        }
        Check(panel.LastReply=="Sent example.com to Chrome." && spoken==1 && panel.SiteReview.Visibility!=Visibility.Visible &&
            panel.HandsSwitch.IsChecked==false,"one-breath request to Chrome without a site confirmation click");
    }

    // Replace only the physical devices. Run the real UI, detector, transcription, router and voice.
    private static async Task HandsFreeTest(DataPaths paths,LocalStore store,bool render,bool calculator,bool combined,bool lowMemory)
    {
        var root=Path.GetFullPath("artifacts/Darling");
        var wake=Path.Combine(root,"Wake");
        var voice=new VoiceWorker(Path.Combine(root,"Voice"));
        var models=new LocalInference(root,lowMemory ? 4300UL : ulong.MaxValue);
        if(models.FastPack().HasChat)
            Check(models.FastPack().ChatMemoryMiB==4500,"Quick chat uses the smaller model RAM check");
        var keyword=LocalSpeech.CommandFixture("Hey Darling!");
        var fixture=new byte[keyword.Length+32000];
        keyword.AsSpan(44).CopyTo(fixture.AsSpan(8000));
        string[] turns=["Can you hear me?", "What is the capital of France?", "Go to sleep.", "Show me voice settings.", "Stop listening."];
        if(lowMemory) turns=[turns[0],turns[1],turns[3],turns[4]];
        if(calculator) turns=[..turns[..^1],"Open calculator.","Stop listening."];
        var samples=turns.Select(LocalSpeech.CommandFixture).ToArray();
        int wakes=0,requests=0,packets=0;
        byte[]? single=null;
        var timer=new Stopwatch();
        var start=new Stopwatch();
        var audio=new HandsFreeAudio(()=>Directory.Exists(wake),()=>new WakeSpotter(wake),
            (detector,token)=>
            {
                if(Interlocked.Increment(ref wakes)>2) { token.WaitHandle.WaitOne(); token.ThrowIfCancellationRequested(); }
                if(wakes==1) Console.WriteLine($"Ready for wake after {start.ElapsedMilliseconds} ms");
                detector.Reset();
                if(combined && wakes==1)
                {
                    var phrase=LocalSpeech.CommandFixture("Hey Darling, open Paint.");
                    var input=new byte[phrase.Length+48000];
                    phrase.AsSpan(44).CopyTo(input.AsSpan(8000));
                    using var buffer=new Microphone.WakeBuffer(detector);
                    for(int j=0;j+1600<=input.Length;j+=1600)
                        if(buffer.Feed(input.AsSpan(j,1600).ToArray(),1600)) break;
                    var wave=buffer.Finish();
                    Check(wave is { Length:>44 },"one-breath wake includes Paint command");
                    timer.Restart();
                    return wave;
                }
                for(int i=0;i+1600<=fixture.Length;i+=1600)
                {
                    token.ThrowIfCancellationRequested();
                    if(!detector.Accept(MemoryMarshal.Cast<byte,short>(fixture.AsSpan(i,1600)))) continue;
                    timer.Restart();
                    return [];
                }
                return null;
            },
            (ticket,token)=>
            {
                ticket.Check();
                token.ThrowIfCancellationRequested();
                if(single!=null) {timer.Restart();return single;}
                Console.WriteLine($"Synthetic input {turns[requests]}");
                timer.Restart();
                return samples[requests++];
            },
            (pcm,token)=>
            {
                token.ThrowIfCancellationRequested();
                if(!pcm.Any(b=>b!=0)) throw new InvalidDataException();
                Console.WriteLine($"Audio packet {++packets} at {timer.ElapsedMilliseconds} ms, {pcm.Length/48} ms of PCM");
                return Task.CompletedTask;
            });
        using var panel=new Panel(paths,"fixture",store,models,voice,audio);
        panel.Start();
        Check(panel.SpokenVoice.Engine==Engine.Darling,"Quick chat preserves default neural voice");
        await Task.Delay(250);
        Check(panel.ShortcutsReady && panel.HandsSwitch.IsChecked==false,"hands-free off with packs installed");
        if(render) Render(panel,"dashboard");
        bool primary=combined && panel.IsActive;
        panel.VoiceApps.IsChecked=!primary && (calculator || combined);
        void Begin()
        {
            panel.HandsSwitch.IsChecked=true;
            panel.HandsSwitch.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        }
        start.Start();
        if(primary)
        {
            panel.StartApps.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(panel.HandsSwitch.IsChecked==true && panel.VoiceApps.IsChecked==true,"single opt-in starts hands-free with app launches");
        }
        else Begin();
        panel.Hide();
        var watch=Stopwatch.StartNew();
        while(panel.HandsSwitch.IsChecked==true && watch.Elapsed.TotalSeconds<150 && wakes<=2) await Task.Delay(80);
        Console.WriteLine(panel.LastReply);
        string log=string.Join(" | ",panel.Messages.Children.OfType<TextBlock>().Select(b=>b.Text));
        Console.WriteLine(log);
        Check(wakes==2 && requests==turns.Length && packets>=turns.Length && panel.LastReply=="Microphone off." &&
            panel.HandsSwitch.IsChecked==false && panel.Input.Text.Length==0 &&
            log.Contains("Yes, I heard you.") && (lowMemory ?
                store.History().Any(e=>e.Contains("chat.reply") && e.EndsWith("Skipped")) :
                log.Contains("Paris",StringComparison.OrdinalIgnoreCase)),
            lowMemory ? "skipped chat returns to wake detection and follow-up commands still run" :
                "tray wake, greeting, follow-up, spoken Qwen answer, sleep, re-wake, end without Run");
        Check(samples.All(s=>s.All(b=>b==0)),"request audio cleared");
        Check(panel.IsVisible && panel.VoicePage.IsVisible,"synthetic voice guidance navigates to Voice");
        if(combined)
        {
            Check(store.History().Any(e=>e.Contains("app.registered") && e.EndsWith("Uncertain")) &&
                Process.GetProcessesByName("mspaint").Any(p=>p.MainWindowHandle!=0),"one-breath wake through voice router to visible Paint window");
        }
        if(calculator)
        {
            // The owner may close Calculator during the next turn. Check the launcher's window
            // verification at dispatch time.
            string[] events=store.History().Where(e=>e.Contains("app.open")).ToArray();
            Console.WriteLine($"Launch results {string.Join(", ",events)} · grant still selected {panel.VoiceApps.IsChecked}");
            Check(events.Length==1 && events[0].EndsWith("Verified") && panel.VoiceApps.IsChecked==false,
                "voice launch verified a Calculator window and released the permission");
        }
        panel.Show();
        if(render)
        {
            Click(panel,"Chat");
            await Task.Delay(120);
            Render(panel,"chat");
            await panel.Execute("Where is the speed control?");
            await Task.Delay(120);
            Render(panel,"voice");
            Click(panel,"Desktop");
            await Task.Delay(120);
            Render(panel,"desktop-controls");
            Click(panel,"Today");
        }
        Begin();
        for(int i=0;i<300 && wakes==2;i++) await Task.Delay(100);
        Check(wakes==3 && panel.State.Text=="Mic on","returns to keyword standby");
        var floatingMic=(Button)panel.FloatingOrb.FindName("mic");
        Check(System.Windows.Automation.AutomationProperties.GetName(floatingMic).StartsWith("Mute"),"floating mic shows active state");
        floatingMic.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitFor(()=>panel.HandsSwitch.IsChecked==false);
        Check(System.Windows.Automation.AutomationProperties.GetName(floatingMic).StartsWith("Talk"),"floating mic returns to Talk");
        Check(!panel.IsBusy && requests==turns.Length,"mute releases standby without capturing");
        int prior=packets;
        if(panel.IsActive)
        {
            single=LocalSpeech.CommandFixture("Can you hear me?");
            floatingMic.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for(int i=0;i<200 && (packets==prior || panel.IsBusy);i++) await Task.Delay(80);
            Check(single.All(b=>b==0),"Talk consumed and cleared synthetic audio");
            if(File.Exists(Path.Combine(root,"Voice","default-cues.pcm")))
                Check(panel.VoiceName.Text.Contains("cached voice"),"single Talk uses verified default voice cue");
        }
        else
        {
            Console.WriteLine("PENDING Windows focus unavailable. Checking the Talk transcript handler directly.");
            await panel.SendTurn("Can you hear me?",Guid.NewGuid(),null,new(Engine.Lightweight));
        }
        Check(panel.Input.Text=="" && panel.LastReply=="Yes, I heard you." && packets>prior,
            "Talk transcript receives spoken answer without Run");
        await panel.SendTurn("Go to example.com",Guid.NewGuid(),null,new(Engine.Lightweight));
        Check(panel.SiteReview.IsVisible && panel.SiteAddress.Text.Contains("https://example.com/"),"voice requests separate website approval");
        Click(panel,"Decline");
    }
}
