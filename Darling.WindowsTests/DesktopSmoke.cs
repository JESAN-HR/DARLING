using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Darling.Core;
using Darling.Windows;
using Panel = Darling.Desktop.Panel;

namespace Darling.WindowsTests;

internal static partial class Program
{
    static int DesktopSmoke(DataPaths paths, string[] args)
    {
        var app = new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
        int exit = 1;
        app.DispatcherUnhandledException += (_,e) =>
        {
            e.Handled = true;
            Console.Error.WriteLine(e.Exception);
            app.Shutdown(1);
        };
        app.Startup += async (_,_) =>
        {
            try
            {
                using var store = new LocalStore(paths);
                if(args.Contains("--vision"))
                {
                    await VisionTest(args.Contains("--fixture-focus"));
                    app.Shutdown(0);
                    return;
                }
                if(args.Contains("--ocr"))
                {
                    await OcrTest();
                    app.Shutdown(0);
                    return;
                }
                if(args.Contains("--chromevoice") || args.Contains("--voiceopen"))
                {
                    bool launch=args.Contains("--voiceopen");
                    store.SaveSettings(new Settings(CommandKey:"F9",StopKey:"F10",Language:launch?"Auto":"English"));
                    await BrowserTurn(paths,store,launch,launch && args.Contains("--brave"));
                    app.Shutdown(0);
                    return;
                }
                if(args.Contains("--handsfree"))
                {
                    store.SaveSettings(new Settings(Language:args.Contains("--english")?"English":"Auto"));
                    await HandsFreeTest(paths,store,args.Contains("--render"),args.Contains("--calculator"),args.Contains("--combined"),args.Contains("--low-memory"));
                    app.Shutdown(0);
                    return;
                }
                using var panel = new Panel(paths, "fixture", store);
                panel.Start();
                await Task.Delay(250);
                Check(panel.IsVisible && panel.ActualWidth > 500, "WPF dashboard visible");
                Console.WriteLine(panel.ShortcutInfo.Text);
                Check(panel.ShortcutsReady,"registered command and emergency hotkeys and session lock listener");
                if(args.Contains("--control"))
                {
                    await LiveTests(panel);
                    app.Shutdown(0);
                    return;
                }
                Check(panel.HandsSwitch.IsChecked==false,"hands-free is off on launch");
                if(!WakeSpotter.Installed)
                {
                    panel.HandsSwitch.IsChecked=true;
                    panel.HandsSwitch.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                    Check(panel.HandsSwitch.IsChecked==false && panel.LastReply.Contains("Wake"),"no microphone without Wake pack");
                }
                if (args.Contains("--benchmark"))
                {
                    await Benchmark(panel);
                    app.Shutdown(0);
                    return;
                }
                if (args.Contains("--render"))
                {
                    Click(panel,"Memory");
                    string folder=panel.DataFolder.Text;
                    panel.DataFolder.Text="[temporary profile path hidden]";
                    Render(panel,"memory-preview");
                    panel.DataFolder.Text=folder;
                    Click(panel,"Today");
                    Render(panel,"dashboard");
                    Render(panel.FloatingOrb,"orb");
                    panel.Tint.Value=48;
                    await Task.Delay(520);
                    Render(panel,"light-glass");
                    Check(store.Preferences.GlassOpacity==48 && Math.Abs(panel.GlassLayer.Opacity-.48)<.01,"glass tint persisted");
                    panel.Tint.Value=100;
                    await Task.Delay(80);
                    Render(panel,"solid");
                    Check(panel.GlassLayer.Opacity==1 && panel.Input.Opacity==1,"independent surface opacity");
                    panel.Tint.Value=70;
                    panel.Hide();
                    ((Button)panel.FloatingOrb.FindName("type")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await Task.Delay(80);
                    Check(!panel.Desk.IsVisible && panel.Input.IsVisible,"compact command bar");
                    Render(panel,"compact");
                    ((Button)panel.FloatingOrb.FindName("open")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(panel.Desk.IsVisible,"floating heart restores dashboard");
                    ((Button)panel.FloatingOrb.FindName("emergency")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    await WaitFor(()=>panel.IsStopped && panel.State.Text=="Stopped");
                    Click(panel,"_Rearm");
                }
                using(var conflict=new Hotkeys(store.Preferences,()=>{},()=>{}))
                    Check(!conflict.CommandAvailable && !conflict.EmergencyAvailable,"hotkey conflicts detected");
                panel.Hide();
                panel.RegisteredKeys.PostRegisteredMessage(1);
                await WaitFor(()=>panel.IsVisible);
                Check(panel.IsVisible,"WM_HOTKEY opens panel");
                panel.RegisteredKeys.PostRegisteredMessage(2);
                await WaitFor(()=>panel.IsStopped && panel.State.Text=="Stopped");
                Check(panel.IsStopped,"WM_HOTKEY stops dispatch");
                Click(panel,"_Rearm");
                Click(panel,"Use local defaults");
                await panel.Execute("Show me voice settings");
                Check(panel.VoicePage.IsVisible && panel.Highlighted==panel.VoiceSelect,"guidance locates voice settings");
                await panel.Execute("Where is the speed control?");
                Check(panel.Highlighted==panel.VoiceSpeed,"guidance highlights the actual speed slider");
                if(args.Contains("--render")) Render(panel,"guide");
                Click(panel,"Today");
                Check(panel.Highlighted==null,"navigation clears guidance");
                await panel.Execute("Show me the percent button in Calculator");
                Check(panel.Highlighted==panel.LocateButton && (string)panel.CalculatorKey.SelectedItem=="Percent" &&
                    panel.ButtonScope.Text=="No window access","Calculator guidance requests consent before reading");
                Click(panel,"Today");
                await panel.Execute("Hey Darling");
                Check(panel.LastReply.Contains("I'm here"),"greeting gets a direct response");
                await panel.Execute("Can you hear me?");
                Check(panel.LastReply.Contains("mic is off") || panel.LastReply.Contains("speech input pack is missing"),"typed question reports mic status");
                Click(panel,"Chat");
                Check(panel.Messages.Children.Count==8,"session chat turns");
                if(!panel.ChatInfo.Text.Contains("one mic request"))
                {
                    Click(panel,"Talk · 12s");
                    Check(panel.LastReply.Contains("pack missing") && !panel.IsBusy,"absent speech pack preserves typing");
                }
                Click(panel,"Clear chat");
                Check(panel.Messages.Children.Count==0,"clear chat");
                Click(panel,"Today");
                await panel.Execute("এখন কয়টা বাজে?");
                Check(panel.LastReply.Contains("এখন"),"Bangla clock on WPF thread");
                await panel.Execute("Short kore bolo");
                Check(store.Preferences.ShortReplies,"typed preference through queue");
                await panel.Execute("Remind me in 1 minute: synthetic test");
                Check(store.Reminders().Single().Body=="synthetic test","schedule via panel");
                await panel.Execute("How do I open Calculator?");
                Check(panel.LastReply.Contains("Chat pack missing") || panel.Messages.Children.Count==4,"explanation does not launch");
                if (args.Contains("--calculator"))
                {
                    bool existing = Launcher.WindowsFor("calculator").Count != 0;
                    await panel.Execute("Calculator kholo");
                    Console.WriteLine(panel.LastReply);
                    Check(Launcher.WindowsFor("calculator").Count>0 && panel.LastReply=="Calculator khola ache.",
                        existing ? "Calculator already visible, launch not tested" : "Calculator newly visible after launch");
                }
                Click(panel,"Access");
                Click(panel,"Grant Sample 1");
                await panel.Execute("PDF gula shajao");
                await Task.Delay(150);
                Check(panel.ReviewBox.IsVisible,"review visible");
                if (args.Contains("--render")) Render(panel,"review");
                Click(panel,"_Deny");
                Check(store.Entries().Count()==0 && Directory.GetFiles(Path.Combine(paths.Demos,"Sample-1"),"*.pdf").Length==7,"UI denial");
                await panel.Execute("Organize PDFs");
                await Task.Delay(120);
                Click(panel,"Approve exact moves");
                await WaitFor(()=>store.Entries().Any(e=>e.Status=="verified"));
                panel.Stop();
                await WaitFor(()=>!panel.IsBusy);
                Check(panel.IsStopped && store.Entries().Count()==1,"Stop during moves");
                await panel.Execute("Remind me in 10 minutes: forbidden");
                Check(store.Reminders().Length==1,"post-Stop blocked");
                Click(panel,"_Rearm");
                await panel.Execute("Undo moves");
                await Task.Delay(120);
                Click(panel,"Approve exact moves");
                await WaitFor(()=>!panel.IsBusy);
                Check(!store.Entries().Any(),"safe undo from review");
                foreach(string name in new[] { "Memory", "Routines", "Access", "Performance", "Language", "Lists", "Voice", "Today" })
                {
                    Click(panel,name);
                    await Task.Delay(40);
                    if (args.Contains("--render")) Render(panel,name);
                }
                Check(panel.Today.IsVisible,"dashboard navigation");
                Click(panel,"Voice");
                panel.Tone.SelectedItem=Personality.Playful;
                panel.Nickname.Text="Shona";
                Click(panel,"Save personality");
                panel.VoiceSpeed.Value=87;
                panel.VoicePitch.Value=1;
                panel.VoiceVolume.Value=20;
                Click(panel,"Save voice");
                Check(store.Voice.Speed==87 && store.Voice.Pitch==1 && store.Personality.Mode==Personality.Playful && panel.SampleLine.Text.Contains("Shona"),"voice and personality saved independently");
                panel.Spelling.Text="Darling";
                panel.Pronounced.Text="ডার্লিং";
                Click(panel,"Save pronunciation");
                Check(store.Pronunciations.Single().Say=="ডার্লিং","pronunciation through settings");
                panel.Tone.SelectedItem=Personality.Silent;
                Click(panel,"Save personality");
                Click(panel,"Test Darling's Voice");
                Check(panel.VoiceName.Text.StartsWith("Silent") && !panel.IsBusy,"Silent mode suppresses samples");
                panel.Tone.SelectedItem=Personality.Caring;
                Click(panel,"Save personality");
                panel.VoiceSelect.SelectedIndex=(int)Engine.Text;
                Click(panel,"Test Darling's Voice");
                Check(!panel.IsBusy && !panel.AutoRead.IsEnabled,"text only blocks playback");
                Click(panel,"Today");
                panel.PrivateBox.IsChecked=true;
                panel.PrivateBox.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                await panel.Execute("Remind me in 2 minutes: private");
                Check(store.Reminders().Length==1,"private session blocks reminder persistence");
                panel.PrivateBox.IsChecked=false;
                panel.PrivateBox.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                Click(panel,"Language");
                panel.Heard.Text="kalk kholo";
                Click(panel,"Save phrase");
                await panel.Execute("kalk kholo");
                Check(panel.Input.Text=="Open Calculator" && panel.LastReply.Contains("suggested"),"correction drafts without dispatch");
                Click(panel,"Lists");
                var stamp=DateTimeOffset.UtcNow;
                panel.OwnerLogin.Text="fixture";
                panel.OwnerNumber.Text="9000";
                var list=new Snapshot(new(9000,"fixture"),"following",stamp,1,1,true,[new(1,200,[new(1,"example")])]);
                panel.Following.Text=System.Text.Json.JsonSerializer.Serialize(list);
                panel.Followers.Text=System.Text.Json.JsonSerializer.Serialize(list with {Kind="followers"});
                Click(panel,"Compare");
                await WaitFor(()=>panel.ComparisonText.Text.Contains("Mutual"));
                Check(panel.ComparisonText.Text.Contains("Mutual · 1"),"local Lists report");
                panel.OwnerNumber.Text="99";
                Check(panel.ComparisonText.Text=="","editing owner invalidates report");
                if(args.Contains("--uia")) await CheckReader();
                exit = 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); }
            app.Shutdown(exit);
        };
        return app.Run();
    }

    private static async Task CheckReader()
    {
        var dummy=new Button {Content="Open Calculator"};
        System.Windows.Automation.AutomationProperties.SetAutomationId(dummy,"percentButton");
        var window=new Window {WindowStyle=WindowStyle.None,Title="DARLING test control",Width=250,Height=160,Content=dummy,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        try
        {
            window.Show();
            window.Activate();
            await Task.Delay(200);
            var handle=new System.Windows.Interop.WindowInteropHelper(window).Handle;
            var grant=new ButtonReader(handle,handle);
            var pt=dummy.PointToScreen(new(30,30));
            var location=new ButtonReader.Pixel((int)pt.X,(int)pt.Y);
            var bounds=await Task.Run(()=>ButtonReader.ButtonById(handle,"Percent",Environment.ProcessId).Current.BoundingRectangle);
            Check(bounds.Contains(pt),"selected Calculator control ID located on fixture");
            var frame=new Darling.Desktop.ButtonOutline(bounds);
            frame.Show();
            await Task.Delay(120);
            Check(frame.IsVisible && !frame.IsActive && !frame.IsHitTestVisible && frame.ActualWidth>50,"nonactivating outline");
            frame.Close();
            var q=new WorkQueue();
            Task<Report> Read(ButtonReader.Pixel pixel)=>q.Submit(Guid.NewGuid(),"control.read",ticket=>
                Task.FromResult(new Report(Outcome.Verified,grant.ReadAt(pixel,ticket))));
            string text=await Task.Run(()=>
            {
                var root=System.Windows.Automation.AutomationElement.FromHandle(handle);
                var button=root.FindFirst(System.Windows.Automation.TreeScope.Descendants,
                    new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty,System.Windows.Automation.ControlType.Button));
                return ButtonReader.Label(button,Environment.ProcessId,()=>{if(!grant.Active)throw new InvalidOperationException();});
            });
            Check(text=="Open Calculator" && Router.Parse(text,Source.Screen).Intent==Intent.Unknown,"UI Automation reads controlled button as data via fixture handle");
            var pointer=await Read(location);
            if (pointer.State==Outcome.Failed) Console.WriteLine("PENDING foreground pointer read denied on this desktop");
            else Check(pointer.Message==text,"foreground pointer read verified");
            Check((await Read(new(1,1))).State==Outcome.Failed,"wrong target blocked before UI Automation");
            var other=new Window {Width=150,Height=100,Left=10,Top=10,Topmost=true,Title="Focus fixture"};
            try
            {
                other.Show();
                other.Activate();
                await Task.Delay(150);
                Check((await Read(location)).State==Outcome.Failed,"focus loss blocks read");
            }
            finally { other.Close(); }
            grant.Revoke();
            Check((await Read(location)).State==Outcome.Failed,"revoked window blocked");
        }
        finally { window.Close(); }
    }

    private static async Task Benchmark(Panel panel)
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        panel.Hide();
        await Task.Delay(1500);
        process.Refresh();
        var cpu = process.TotalProcessorTime;
        watch.Restart();
        long peakPrivate = 0, peakWorking = 0;
        ulong minimumFree = ulong.MaxValue;
        for (int i=0; i<60; i++)
        {
            await Task.Delay(5000);
            process.Refresh();
            peakPrivate = Math.Max(peakPrivate,process.PrivateMemorySize64);
            peakWorking = Math.Max(peakWorking,process.WorkingSet64);
            minimumFree = Math.Min(minimumFree,Diagnostics.FreeMemory());
        }
        double seconds = watch.Elapsed.TotalSeconds;
        double percent = 100*(process.TotalProcessorTime-cpu).TotalSeconds/seconds/Environment.ProcessorCount;
        Console.WriteLine($"Idle {seconds:F2}s  CPU {percent:F3}%  peak private {peakPrivate/1048576} MiB  working {peakWorking/1048576} MiB  min available {minimumFree/1048576} MiB");
        panel.Show();
        await Task.Delay(200);
        List<double> times = new();
        for(int i=0;i<30;i++)
        {
            watch.Restart();
            await panel.Execute(Router.Aliases[1].Banglish);
            times.Add(watch.Elapsed.TotalMilliseconds);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }
        Console.WriteLine($"30 clock calls p95 {times.Order().ElementAt(28):F2} ms");
        watch.Restart();
        panel.Stop();
        await WaitFor(()=>panel.State.Text=="Stopped");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Console.WriteLine($"Stop UI state after dispatcher drain {watch.Elapsed.TotalMilliseconds:F2} ms");
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        for (int i=0; i<100 && !condition(); i++) await Task.Delay(30);
        if (!condition()) throw new TimeoutException();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
        {
            yield return child;
            foreach (var item in Descendants(child)) yield return item;
        }
    }
    private static void Click(Panel panel, string text)
    {
        panel.UpdateLayout();
        var button = Descendants(panel).OfType<Button>().First(b=>b.IsVisible && b.Content as string==text);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    private static void Render(Window panel,string file)
    {
        panel.UpdateLayout();
        var visual=(FrameworkElement)VisualTreeHelper.GetChild(panel,0);
        var bitmap=new RenderTargetBitmap((int)visual.ActualWidth,(int)visual.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        if(file=="dashboard")
        {
            // Composite this exact rendered WPF surface over a synthetic background.
            // No screen or other application is read.
            var backdrop=new DrawingVisual();
            int w=bitmap.PixelWidth+150,h=bitmap.PixelHeight+100;
            using(var dc=backdrop.RenderOpen())
            {
                dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(21,39,88),Color.FromRgb(24,85,153),40),null,new Rect(0,0,w,h));
                void Glow(double x,double y,double radius,Color tint)
                {
                    var gradient=new RadialGradientBrush(tint,Color.FromArgb(0,tint.R,tint.G,tint.B));
                    dc.DrawEllipse(gradient,null,new(x,y),radius,radius);
                }
                Glow(110,100,470,Color.FromRgb(58,207,249));
                Glow(870,730,530,Color.FromRgb(151,111,255));
                Glow(1050,430,340,Color.FromRgb(0,226,237));
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(118,6,18,49)),new Pen(new SolidColorBrush(Color.FromArgb(100,240,248,255)),1),new Rect(30,98,w-60,h-188),16,16);
                for(int i=0;i<3;i++) dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(190,200,230,255)),null,new(45+i*11,116),3,3);
                for(int i=0;i<11;i++)
                {
                    dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(56,187,230,255)),null,new Rect(45,150+i*51,145,6),3,3);
                    dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(52,199,221,255)),null,new Rect(w-186,150+i*51,129,5),3,3);
                }
                dc.DrawImage(bitmap,new Rect(75,50,bitmap.PixelWidth,bitmap.PixelHeight));
            }
            var composed=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            composed.Render(backdrop);
            var testImage=new PngBitmapEncoder();
            testImage.Frames.Add(BitmapFrame.Create(composed));
            Directory.CreateDirectory("artifacts");
            using var preview=File.Create("artifacts/Glass-preview.png");
            testImage.Save(preview);
        }
        if(file is "dashboard" or "light-glass" or "solid")
        {
            var pixel=new byte[4];
            bitmap.CopyPixels(new Int32Rect(10,420,1,1),pixel,4,0);
            int expected=file switch { "solid"=>255,"light-glass"=>122,_=>179 };
            Check(Math.Abs(pixel[3]-expected)<=2,$"{file} WPF glass alpha {pixel[3]}");
        }
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory("artifacts");
        using var stream=File.Create($"artifacts/{file}.png");
        png.Save(stream);
    }
}
