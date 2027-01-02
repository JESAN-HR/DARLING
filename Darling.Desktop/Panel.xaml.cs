using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Darling.WindowsTests")]
namespace Darling.Desktop;

public partial class Panel : Window, IDisposable
{
    private readonly DataPaths paths;
    private readonly string user;
    private readonly LocalStore store;
    private readonly Assistant assistant;
    private readonly Launcher launcher = new();
    private readonly TimeProvider clock = TimeProvider.System;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly Orb orb;
    private readonly Forms.NotifyIcon tray;
    private Hotkeys? keys;
    private Review? review;
    private bool exiting, privateSession, expanded = true, disposed;
    private double fullHeight = 696;
    private string current = "Today";
    internal Window FloatingOrb => orb;
    internal bool ShortcutsReady => Available && keys!.CommandAvailable;
    internal Hotkeys RegisteredKeys => keys!;
    internal bool IsStopped => assistant.Queue.Stopped;
    internal bool IsBusy => assistant.Queue.Busy;
    internal string LastReply => Reply.Text;
    private bool Available => keys is { EmergencyAvailable: true, LockWatch: true };

    public Panel(DataPaths paths, string user, LocalStore store)
        : this(paths,user,store,new LocalInference(),new VoiceWorker(),HandsFreeAudio.Default) { }

    internal Panel(DataPaths paths,string user,LocalStore store,LocalInference models,
        VoiceWorker voiceWorker,HandsFreeAudio audio)
    {
        this.models=models;
        quick=models.FastPack();
        deep=models.DeepPack();
        this.voiceWorker=voiceWorker;
        this.audio=audio;
        this.paths = paths;
        this.user = user;
        this.store = store;
        InitializeComponent();
        DeepChat.IsEnabled=deep.HasChat && !deep.Light && models.Light;
        if(!DeepChat.IsEnabled) DeepChat.Visibility=Visibility.Collapsed;
        PermitOcr.IsEnabled=LocalOcr.Installed;
        PermitVision.IsEnabled=VisionWorker.Installed;
        if(!PermitVision.IsEnabled) VisionHint.Text="Optional SmolVLM pack missing. See docs/VISION.md.";
        if(!PermitOcr.IsEnabled) OcrHint.Text="Optional offline English and Bangla OCR pack missing. See docs/VISION.md.";
        FastVoice.IsEnabled=quick.HasChat;
        FastVoice.IsChecked=FastVoice.IsEnabled;
        if(!FastVoice.IsEnabled) FastVoice.Content="Fast replies · install the optional Quick pack";
        CalculatorKey.ItemsSource=Guide.Buttons;
        CalculatorKey.SelectedIndex=0;
        Mark.Content = Orb.Symbol();
        HeroMark.Source = Orb.Logo;
        Icon = Orb.Logo;
        assistant = new(store, clock, user, () => Available, launcher.Launch);
        orb = new(store.Preferences, () => OpenFromOrb(true), () => OpenFromOrb(false), Stop, ToggleOrbMic, (x,y) =>
        {
            if (!privateSession && !assistant.Queue.Stopped)
                store.SaveSettings(store.Preferences with { OrbX = x, OrbY = y });
        });
        assistant.Queue.Changed += n => Post(() => OnTask(n));
        assistant.Prepared += r => Post(() =>
        {
            if (assistant.Queue.Stopped || privateSession || assistant.Demo?.Active != true) return;
            review = r;
            Details.Text = r.Summary;
            ReviewBox.Visibility = Visibility.Visible;
            SelectPage("Tasks");
            SetState();
        });
        assistant.Progress += n => Post(() => ActiveTask.Text = $"{n} verified · Cancel to stop remaining moves");
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open DARLING", null, (_,_) => ShowPanel());
        menu.Items.Add("Show orb", null, (_,_) => orb.Show());
        menu.Items.Add("End hands-free",null,(_,_)=>EndHandsFree());
        menu.Items.Add("Disconnect desktop",null,(_,_)=>DisconnectDesktop(this,new RoutedEventArgs()));
        menu.Items.Add("Stop", null, (_,_) => Stop());
        menu.Items.Add("Exit", null, (_,_) => ExitApp());
        tray = new Forms.NotifyIcon
        {
            Text = "DARLING · local only", Icon = Orb.TrayIcon(), ContextMenuStrip = menu
        };
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) ShowPanel(); };
        timer.Tick += (_,_) => Tick();
        watchWindow.Tick+=RefreshShared;
        Aliases.Text = string.Join("\n", Router.Aliases.Select(a => $"{a.English}     ·     {a.Bengali}     ·     {a.Banglish}"));
        LanguageChoice.ItemsSource = new[] { "Auto","English","বাংলা","Banglish" };
        StartHour.ItemsSource = EndHour.ItemsSource = Enumerable.Range(0,24).ToArray();
        PanelKey.ItemsSource = StopKey.ItemsSource = Settings.Keys;
        DataFolder.Text = paths.Root;
        Width = Math.Min(858,SystemParameters.WorkArea.Width-18);
        Height = fullHeight = Math.Min(764, SystemParameters.WorkArea.Height - 18);
        LoadSettings();
        Reply.Text = $"Hi, I’m {store.Preferences.Name}. What would you like to do?";
        void RefreshModel()
        {
            Models.Text = ChatInfo.Text = (models.HasChat ? (models.Light && DeepChat.IsChecked!=true ?
                "Qwen3 1.7B · local chat" : "Qwen3 4B · typed chat") : "Chat pack missing · commands only")
                + (models.HasHearing ? "   /   Talk · one mic request" : "   /   Voice input pack missing");
        }
        DeepChat.Checked+=(_,_)=>RefreshModel();
        DeepChat.Unchecked+=(_,_)=>RefreshModel();
        RefreshModel();
        Deactivated += (_,_) => CancelMicrophone();
        IsVisibleChanged += (_,_) => { if (!IsVisible) CancelMicrophone(); };
        SelectPage("Today");
        Closing += OnClosing;
    }

    public void Start()
    {
        keys = new(store.Preferences, () => Post(ShowPanel), Stop);
        tray.Visible = true;
        ShortcutStatus();
        orb.Show();
        SetState();
        ShowPanel();
        timer.Start();
        Tick();
    }

    private void Post(Action action)
    {
        if (!Dispatcher.HasShutdownStarted)
            Dispatcher.BeginInvoke(DispatcherPriority.Normal, () => { if (!disposed && !exiting) action(); });
    }

    private void ShortcutStatus()
    {
        var s = store.Preferences;
        ShortcutInfo.Text = $"Ctrl+Alt+{s.CommandKey}  {(keys?.CommandAvailable == true ? "Open" : "unavailable")}    ·    " +
            $"Ctrl+Alt+Shift+{s.StopKey}  {(keys?.EmergencyAvailable == true ? "Stop" : "unavailable")}" +
            (Available ? "" : "   ·   Actions disabled. Check shortcut or lock notifications.");
        ShortcutInfo.Foreground = (System.Windows.Media.Brush)FindResource(Available && keys!.CommandAvailable ? "Quiet" : "Coral");
    }

    private void OpenFromOrb(bool dashboard)
    {
        SetExpanded(dashboard);
        ShowPanel();
    }

    private void ToggleOrbMic()
    {
        if(hands!=null || listening!=null || mute!=null) { Mute(this,new RoutedEventArgs()); return; }
        OpenFromOrb(IsVisible && WindowState != WindowState.Minimized && expanded);
        if(!IsActive) return;
        Talk(this,new RoutedEventArgs());
    }
    private void ShowPanel()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Input.Focus();
        Keyboard.Focus(Input);
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!exiting) { e.Cancel = true; Hide(); }
    }
    private void HidePanel(object sender, RoutedEventArgs e) { Hide(); orb.Show(); }
    private void Expand(object sender, RoutedEventArgs e) => SetExpanded(!expanded);

    private void SetExpanded(bool value)
    {
        if (expanded == value) return;
        if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
        if (expanded) fullHeight = Height;
        expanded = value;
        Desk.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        ExpandButton.Content = value ? "\uE73F" : "\uE740";
        ExpandButton.ToolTip = value ? "Compact view" : "Expand dashboard";
        Height = value ? fullHeight : 252;
        if (Top >= 0 && Top < SystemParameters.WorkArea.Bottom && Left >= 0 && Left < SystemParameters.WorkArea.Right)
            Top = Math.Max(0, Math.Min(Top, SystemParameters.WorkArea.Bottom - Height));
    }

    private void Navigate(object sender, RoutedEventArgs e) => SelectPage((string)((Button)sender).Content);

    private void SelectPage(string name)
    {
        ClearGuide();
        current = name;
        SetExpanded(true);
        foreach (FrameworkElement page in Pages.Children)
            page.Visibility = page.Name == (name is "Language" or "Voice" or "Desktop" ? name+"Page" : name) ? Visibility.Visible : Visibility.Collapsed;
        foreach (Button nav in Nav.Children)
        {
            bool selected = (string)nav.Content == name;
            nav.Background=selected ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(68,233,52,92)) : System.Windows.Media.Brushes.Transparent;
            nav.Foreground=selected ? System.Windows.Media.Brushes.White : (System.Windows.Media.Brush)FindResource("Quiet");
            nav.BorderBrush=selected ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(124,255,121,144)) : System.Windows.Media.Brushes.Transparent;
        }
        Scroll.ScrollToHome();
        switch (name)
        {
            case "Today": RefreshToday(); break;
            case "Tasks": RefreshTasks(); break;
            case "Voice": LoadVoice(); break;
            case "Language": LanguageView(); break;
            case "Performance": PerformanceReport(); break;
            case "Memory" or "Routines": LoadSettings(); break;
        }
        Grants();
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; if (review != null) DropReview(); else Hide(); }
    }
    private void CommandKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { e.Handled = true; Run(sender,e); }
    }

    private async void Run(object sender, RoutedEventArgs e)
    {
        string text = Input.Text;
        if ((listening!=null || thinking) && Router.Parse(text).Intent!=Intent.Stop)
        { Reply.Text="Use Cancel or Stop to interrupt."; return; }
        Input.Clear();
        Input.Focus();
        await Execute(text);
    }
    private async void Example(object sender, RoutedEventArgs e) => await Execute((string)((Button)sender).Content);
    internal async Task Execute(string text)
    {
        var c = Router.Parse(text);
        if (c.Intent == Intent.Stop) { Stop(); return; }
        if (hands!=null) EndHandsFree();
        if (listening!=null || thinking) { Reply.Text="Use Cancel or Stop to interrupt."; return; }
        if (string.IsNullOrWhiteSpace(text)) { Reply.Text="Type a message or select Talk."; return; }
        bool fromMic = draft!=null && text==draft;
        draft=null;
        if (text.Contains("unfollow",StringComparison.OrdinalIgnoreCase) && text.Contains("follow back",StringComparison.OrdinalIgnoreCase))
        {
            Reply.Text="Do you mean matching final membership or resetting existing relationships? Lists compares only. No account changes.";
            SelectPage("Lists");
            return;
        }
        mute?.Cancel();
        if (review != null) DropReview();
        if(!assistant.Queue.Stopped && Guide.Find(text) is { } target)
        { Reply.Text=ShowGuide(target); return; }
        if(!assistant.Queue.Stopped && DesktopRequest.Parse(text) is { } request &&
            (request.Intent!=DesktopIntent.Explain || lastGuide!=null || lastKey!=null))
        { Reply.Text=await ControlDesktop(request,null);return; }
        if (c.Intent == Intent.Inspect) { await InspectButton(); return; }
        if (c.Intent == Intent.Reminder && c.Text == "" && !assistant.Queue.Stopped)
        {
            Input.Text = text.Split(':')[0].Trim() + ": ";
            Input.CaretIndex = Input.Text.Length;
            Input.Focus();
        }
        if (c.Intent == Intent.Unknown && !privateSession && !assistant.Queue.Stopped &&
            Correction.Suggest(store.Corrections,text) is { } suggestion)
        {
            Input.Text = suggestion;
            Input.SelectAll();
            Reply.Text = "Saved correction suggested. Check the draft and press Run to accept.";
            return;
        }
        if (c.Intent==Intent.Unknown && !assistant.Queue.Stopped)
        {
            if(Destination.Requests(text) is { Length:>0 } destinations)
            { Reply.Text=await OpenRequests(destinations,null,null,default);return; }
            await Converse(text,fromMic);
            return;
        }
        var report = await assistant.Submit(text);
        if (report.State==Outcome.Verified && c.Intent==Intent.Calculator)
            report=report with {Message=c.Say(store.Preferences,report.Message,"ক্যালকুলেটর খোলা আছে।","Calculator khola ache.")};
        string styled=store.Personality.Reply(c,report,store.Preferences);
        Finish(report with {Message=styled});
        lastScript=c.Script;
        if (report.State==Outcome.Verified && !privateSession && store.Voice.AutoRead &&
            store.Personality.Mode!=Personality.Silent && !assistant.Queue.Stopped &&
            c.Intent is Intent.Time or Intent.Reminder or Intent.Calculator or Intent.Notepad or Intent.Study or Intent.Short)
            await Speak(styled,store.Voice,store.Personality,c.Script);
        if (c.Intent == Intent.Reminder && report.State == Outcome.Verified) RefreshToday();
        if (c.Intent == Intent.Short) Short.IsChecked = store.Preferences.ShortReplies;
    }

    private void Finish(Report result)
    {
        if (disposed || exiting) return;
        Reply.Text = (assistant.Queue.Stopped ? "Stopped · " : "") + result.Message;
        SetState();
        if (current == "Tasks") RefreshTasks();
    }
    private void SetState()
    {
        if (disposed) return;
        string name = assistant.Queue.Stopped ? "Stopped" : hands!=null ? handsState : listening!=null ? (decoding ? "Reading" : "Listening") :
            thinking ? "Thinking" : assistant.Queue.Busy ? "Acting" : review != null ? "Review" : "Ready";
        StateDot.Fill=assistant.Queue.Stopped ? System.Windows.Media.Brushes.Salmon : review!=null ? System.Windows.Media.Brushes.Gold : (System.Windows.Media.Brush)FindResource("Coral");
        bool sharing=live!=null || tab!=null;
        State.Text = name + (privateSession ? " · Private" : sharing ? " · Sharing" : "");
        tray.Text="DARLING"+(hands!=null ? $" · hands-free · {name}" : "")+(sharing ? " · sharing" : "");
        RearmButton.Visibility = assistant.Queue.Stopped ? Visibility.Visible : Visibility.Collapsed;
        orb.SetState(sharing && name=="Ready" ? "Sharing" : name, Reduced.IsChecked != false || !SystemParameters.ClientAreaAnimation, hands!=null || listening!=null || mute!=null);
    }

    private void OnTask(Notice n)
    {
        ActiveTask.Text = $"{n.State}    ·    {n.ToolId}    ·    {n.Remaining} queued";
        if (!privateSession && n.State is not (Outcome.Running or Outcome.Pending)) store.Log(n, clock.GetUtcNow());
        SetState();
    }

    public void Stop()
    {
        RevokeHandsFree();
        live?.Revoke();
        tab?.Dispose();
        bool inFlight = assistant.Cancel(true);
        Post(() =>
        {
            ClearGuide();
            Disconnect();
            VoiceApps.IsChecked=false;
            EraseConversation();
            ReadChat.IsChecked=false;
            DropReview();
            Input.Clear();
            RevokeReader();
            ClearLists();
            ClearSearch();
            Reply.Text = inFlight ? "Stopped. A step may be in flight. Completed changes remain." : "Stopped. Rearm to accept commands.";
            SetState();
        });
    }

    private void StopClick(object sender, RoutedEventArgs e) => Stop();
    private void Rearm(object sender, RoutedEventArgs e)
    {
        if (assistant.Queue.Busy) { Reply.Text = "Wait for the current step to finish."; return; }
        assistant.Queue.Rearm();
        Reply.Text = "Ready.";
        SetState();
    }
    private void Cancel(object sender, RoutedEventArgs e)
    {
        Disconnect();
        EndHandsFree();
        generation++;
        if(draft!=null) { draft=null; Input.Clear(); }
        bool active = assistant.Cancel();
        DropReview();
        Reply.Text = active ? "Cancellation requested. A step may be in flight." : "Cancelled. No pending work.";
    }
    private void DropReview()
    {
        assistant.Demo?.Deny();
        review = null;
        Details.Text = "";
        ReviewBox.Visibility = Visibility.Collapsed;
        SetState();
    }
    private void Deny(object sender, RoutedEventArgs e) { DropReview(); Reply.Text = "Declined. No files moved."; }
    private async void Approve(object sender, RoutedEventArgs e)
    {
        if (review is not { } plan) return;
        review = null;
        ReviewBox.Visibility = Visibility.Collapsed;
        Details.Text = "";
        Finish(await assistant.Approve(plan));
    }

    private void RefreshTasks()
    {
        History.Text = privateSession ? "Hidden in private session" : string.Join("\n",store.History());
        var records = privateSession ? [] : store.Entries().ToArray();
        Recovery.Text = $"{records.Count(e=>e.Status=="verified")} undo records · {records.Count(e=>e.Status!="verified")} uncertain. " +
            "Re-grant the original sample for undo. Inspect uncertain moves manually.";
    }

    private void WelcomeDone(object sender,RoutedEventArgs e)
    {
        if (CanChange()) Apply(store.Preferences with {Welcomed=true});
    }
    private void ToggleFocus(object sender,RoutedEventArgs e)
    {
        if (FocusMode.IsChecked==true)
        {
            RevokeReader();
            EndHandsFree();
            Disconnect();
            CancelMicrophone();
            if (thinking) { generation++; assistant.Cancel(); }
            mute?.Cancel();
            ClearSearch();
        }
        RefreshToday();
        Reply.Text=FocusMode.IsChecked==true ? "Focus on. Stop and text commands remain available." : "Focus off.";
    }
    private DateTimeOffset nextBrief;
    private void Tick()
    {
        ExpireDesktop();
        if (review != null && review.Expires <= clock.GetUtcNow()) { DropReview(); Reply.Text = "Review expired."; }
        if(reader!=null && reader.Expires<=clock.GetUtcNow()) RevokeReader();
        if (search is { Active:false }) ClearSearch();
        if (current is "Access" or "Routines") Grants();
        if (assistant.Queue.Stopped || privateSession) return;
        if (clock.GetUtcNow()>=nextBrief)
        {
            RefreshBrief();
            nextBrief=clock.GetUtcNow().AddMinutes(1);
        }
        if (FocusMode.IsChecked==true || Briefing.Quiet(store.Preferences,clock.GetLocalNow().Hour)) return;
        var due = store.ClaimDue(clock.GetUtcNow());
        if (due.Count > 0)
        {
            tray.ShowBalloonTip(5000, "DARLING", "A reminder is due. Open Today to read it.", Forms.ToolTipIcon.Info);
            RefreshToday();
            if (review == null && hands==null) Reply.Text = "Reminder due · see Today.";
        }
    }
    private void RefreshBrief()
    {
        var now=clock.GetLocalNow();
        TodayTitle.Text=now.ToString("dddd, d MMMM").ToUpperInvariant();
        Greeting.Text=now.Hour switch { < 12 => "Good morning", < 17 => "Good afternoon", _ => "Good evening" };
        if(privateSession) { Brief.Text="Private session"; return; }
        var reminders=store.Reminders();
        Brief.Text=Briefing.Summary(clock.GetLocalNow(),reminders.Where(r=>!r.Delivered).Select(r=>r.Due),
            reminders.Count(r=>r.Delivered),store.Preferences,FocusMode.IsChecked==true);
    }
    private void RefreshToday()
    {
        RefreshBrief();
        Reminders.Children.Clear();
        if (!privateSession)
            foreach (var reminder in store.Reminders())
            {
                var row = new DockPanel();
                var remove = new Button { Content = reminder.Delivered ? "Dismiss" : "Cancel" };
                remove.Click += (_,_) => { if (CanChange()) { store.ForgetReminder(reminder.Id); RefreshToday(); } };
                DockPanel.SetDock(remove, Dock.Right);
                row.Children.Add(remove);
                row.Children.Add(new TextBlock { Text = $"{(reminder.Delivered ? "Due" : "Scheduled")}   {reminder.Due.ToLocalTime():g}    {reminder.Body}",
                    VerticalAlignment=VerticalAlignment.Center, TextWrapping=TextWrapping.Wrap });
                Reminders.Children.Add(row);
            }
        if (Reminders.Children.Count == 0)
            Reminders.Children.Add(new TextBlock { Text = privateSession ? "Hidden in private session" : "No reminders yet." });
    }

    private void RefreshPerformance(object sender, RoutedEventArgs e) => PerformanceReport();
    private void PerformanceReport()
    {
        using var me = Process.GetCurrentProcess();
        DiagnosticsText.Text = Diagnostics.Report(paths) +
            $"\nPrivate    {me.PrivateMemorySize64 / 1048576} MiB\nWorking set    {me.WorkingSet64 / 1048576} MiB";
    }

    private async void ExitApp()
    {
        if (exiting) return;
        exiting = true;
        RevokeHandsFree();
        assistant.Cancel(true);
        timer.Stop();
        while (assistant.Queue.Busy) await Task.Delay(50);
        Dispose();
        Application.Current.Shutdown();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = exiting = true;
        Disconnect();
        RevokeReader();
        RevokeHandsFree();
        assistant.Cancel(true);
        timer.Stop();
        keys?.Dispose();
        tray.Visible = false;
        tray.ContextMenuStrip?.Dispose();
        tray.Icon?.Dispose();
        tray.Dispose();
        glassDelay?.Stop();
        orb.Exiting = true;
        orb.Close();
        Close();
    }
}
