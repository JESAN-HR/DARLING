using System.Windows.Threading;

namespace Darling.Desktop;

public partial class Panel
{
    private volatile LiveWindow? live;
    private volatile string? domain;
    private string? pendingSite;
    private long siteDeadline,requestDeadline;
    private sealed record InsertionRequest(Plan Plan,string Owner,int[] Editor,long Deadline);
    private InsertionRequest? insertion;
    private string? lastKey;
    private string? lastGuide;
    private readonly DispatcherTimer watchWindow=new(){ Interval=TimeSpan.FromMilliseconds(750) };
    private bool reading;
    private int privacyEpoch;

    private void ShowDesktop(FrameworkElement element)
    {
        ShowPanel();
        SelectPage("Desktop");
        UpdateLayout();
        element.BringIntoView();
    }

    private volatile bool allowLiveLaunch;
    private string? appAlias,aliasTarget;
    private void AppConsentChanged(object sender,RoutedEventArgs e)
    {
        allowLiveLaunch=VoiceApps.IsChecked==true;
        if(hands!=null && handsState=="Mic on")
            HandsInfo.Text=allowLiveLaunch ? "App launches on · Say “Hey Darling, open Chrome”." :
                "Listening only · Turn on “Allow app launches” to open apps.";
    }

    private async void ListApps(object sender,RoutedEventArgs e)
    {
        if(!Available || !IsActive || privateSession || assistant.Queue.Stopped) return;
        int epoch=privacyEpoch;
        var list=await assistant.Queue.Submit(Guid.NewGuid(),"app.list",ticket=>
        {
            Registry.Require(Plan.Create(Source.Typed,new AppListStep()),new(Available,privateSession));
            return AppSearch.FindAsync("",ticket,true);
        });
        if(epoch!=privacyEpoch || exiting || assistant.Queue.Stopped || privateSession) return;
        if(list.State!=Outcome.Verified){Reply.Text=list.Message;return;}
        InstalledNames.ItemsSource=list.Message.Split('\n');
        InstalledNames.IsDropDownOpen=true;
    }

    private void SetAppName(object sender,RoutedEventArgs e)
    {
        if(!Available || privateSession || !IsActive || assistant.Queue.Stopped) return;
        string nickname=Router.Normalize(ShortName.Text);
        if(InstalledNames.SelectedItem is not string name || !Destination.AppAllowed(name) ||
           !DesktopRequest.SafeLabel(nickname) || Destination.Parse("open "+nickname)!=new Destination(nickname,false) ||
           Router.Parse("open "+nickname).Intent!=Intent.Unknown || nickname.Length<3)
        {Reply.Text="Select an installed app and give it a short unique name such as blue bird.";return;}
        appAlias=nickname;
        aliasTarget=name;
        AppNote.Text=$"“Open {nickname}” → {name} · Disconnect all to forget";
    }

    private async Task<string> OpenRequests(Destination[] items,Guid? session,Guid? appGrant,CancellationToken token)
    {
        if(items is [{Name:"chrome",Web:false}, {Web:true} site])
        {
            if(session==null || session!=appGrant || !chromeHosts.Contains(site.Name))
                return $"Add {site.Name} to the Chrome sites on Today and start a Chrome voice session.";
            items=[site];
        }
        var replies=new System.Collections.Generic.List<string>();
        foreach(var item in items)
        {
            token.ThrowIfCancellationRequested();
            if(assistant.Queue.Stopped || privateSession || exiting || !Available) break;
            if(session!=null && hands!=null && !item.Web && VoiceApps.IsChecked!=true) break;
            if(hands!=null) Phase("Opening",$"Mic off · checking {item.Name}.");
            var resolved=!item.Web && item.Name==appAlias && aliasTarget!=null ? new Destination(aliasTarget,false) : item;
            bool handedOff=false;
            var result=await OpenDestination(resolved,session,appGrant,token,()=>handedOff=true);
            replies.Add(result);
            if(!handedOff) break;
        }
        return string.Join(" ",replies);
    }

    private async Task<string> OpenDestination(Destination item,Guid? session,Guid? appGrant,CancellationToken token=default,Action? handedOff=null)
    {
        if(!Available || privateSession || assistant.Queue.Stopped || exiting) return "Desktop actions are paused.";
        var origin=session.HasValue ? Source.Voice : Source.Typed;
        if(!item.Web)
        {
            if(session!=null && session!=appGrant)
                return "To open apps by voice, enable voice launches in Today.";
            var app=Plan.Create(origin,new RegisteredAppStep(item.Name));
            var launch=await assistant.Queue.Submit(app.Id,"app.registered",ticket=>
            {
                Registry.Require(app,new(Available,privateSession,HandsFree:session,VoiceApps:appGrant));
                return AppSearch.FindAsync(item.Name,ticket,dispatched:handedOff,authorized:()=>!token.IsCancellationRequested &&
                    (!token.CanBeCanceled || allowLiveLaunch));
            });
            return launch.Message;
        }
        var hosts=chromeHosts;
        if(session!=null && session==appGrant && hands!=null && hosts.Contains(item.Name) && allowLiveLaunch)
        {
            var chrome=new WebsiteStep(item.Name,true);
            var send=Plan.Create(Source.Voice,chrome);
            var sent=await assistant.Queue.Submit(send.Id,chrome.ToolId,ticket=>
            {
                token.ThrowIfCancellationRequested();
                if(chromeHosts!=hosts || !allowLiveLaunch) throw new OperationCanceledException();
                Registry.Require(send,new(Available,privateSession,HandsFree:session,VoiceApps:appGrant,
                    Domain:chrome.Host,ChromeSession:session));
                return Task.FromResult(AppSearch.Browse(chrome,ticket));
            });
            return sent.Message;
        }
        if(domain!=item.Name || Environment.TickCount64>=siteDeadline)
        {
            pendingSite=item.Name;
            requestDeadline=Environment.TickCount64+45000;
            SiteAddress.Text=$"Open https://{item.Name}/ in the default browser?";
            SiteReview.Visibility=Visibility.Visible;
            ShowDesktop(SiteReview);
            return $"May I open {item.Name}? Check the address on screen.";
        }
        var step=new WebsiteStep(item.Name);
        var plan=Plan.Create(origin,step);
        var result=await assistant.Queue.Submit(plan.Id,step.ToolId,ticket=>
        {
            Registry.Require(plan,new(Available,privateSession,HandsFree:session,
                Domain:Environment.TickCount64<siteDeadline ? domain : null));
            return Task.FromResult(AppSearch.Browse(step,ticket));
        });
        return result.Message;
    }

    private void DropSite()
    {
        pendingSite=null;
        SiteAddress.Text="";
        SiteReview.Visibility=Visibility.Collapsed;
    }
    private void DenySite(object sender,RoutedEventArgs e) => DropSite();
    private async void AllowSite(object sender,RoutedEventArgs e)
    {
        string? name=pendingSite;
        DropSite();
        if(name==null || Environment.TickCount64>=requestDeadline || !Available || privateSession ||
            assistant.Queue.Stopped || !IsActive || !Destination.HostAllowed(name)) return;
        siteDeadline=Environment.TickCount64+600000;
        domain=name;
        SiteScope.Text=$"https://{name}/ until {DateTime.Now.AddMinutes(10):t} · Disconnect all to revoke";
        Reply.Text=await OpenDestination(new(name,true),null,null);
    }

    private volatile TabBridge? tab;
    private async void ConnectTab(object sender,RoutedEventArgs e)
    {
        if(!IsActive || !Available || privateSession || assistant.Queue.Stopped || FocusMode.IsChecked==true || tab!=null) return;
        ReleaseWindow();
        using var bridge=new TabBridge();
        tab=bridge;
        SetState();
        TabStatus.Text="Open the DARLING extension on one public HTTPS page and select Share. Disconnect all to end.";
        try
        {
            await bridge.Listen(text=>Post(()=>{if(tab==bridge) TabStatus.Text=text;}));
        }
        catch(Exception) { }
        finally
        {
            if(tab==bridge) {tab=null;SetState();TabStatus.Text="Tab connection ended. See the browser setup guide.";}
        }
    }

    private LiveWindow? candidate;
    private async void ChooseWindow(object sender,RoutedEventArgs e)
    {
        if(!Available || privateSession || assistant.Queue.Stopped || FocusMode.IsChecked==true || !IsActive) return;
        bool keys=PermitClicks.IsChecked==true;
        bool ocr=PermitOcr.IsChecked==true && LocalOcr.Installed;
        bool vision=PermitVision.IsChecked==true && VisionWorker.Installed;
        ReleaseWindow();
        int epoch=privacyEpoch;
        LiveScope.Text="Switch to the app you want to share within 4 seconds.";
        await Task.Delay(4000);
        if(epoch!=privacyEpoch || exiting || !Available || privateSession || assistant.Queue.Stopped) return;
        try
        {
            candidate=LiveWindow.Pick(keys,ocr,vision);
            LiveScope.Text=$"Share {candidate.AppName} for up to 5 minutes? Visible labels can be spoken aloud. "+
                (ocr?"Allow 640 × 160 pixel reads near your pointer on request. ":"")+
                (vision?"Allow one image of this window or the pointer area per visual question. Answers may be spoken aloud. ":"")+
                (keys?"Scrolling enabled. Clicks and drafts need review.":"View and point only.");
            ConfirmWindow.Visibility=Visibility.Visible;
            ShowDesktop(ConfirmWindow);
        }
        catch {LiveScope.Text="Choose a regular desktop app. Browsers, system and sensitive windows are excluded.";}
    }
    private void ConfirmShare(object sender,RoutedEventArgs e)
    {
        if(candidate is not { Active:true } selected || !Available || !IsActive || privateSession ||
            assistant.Queue.Stopped || FocusMode.IsChecked==true) return;
        candidate=null;
        ConfirmWindow.Visibility=Visibility.Collapsed;
        live=selected;
        PermitClicks.IsChecked=selected.Keys;
        PermitOcr.IsChecked=selected.PointerOcr;
        PermitVision.IsChecked=selected.Vision;
        PermitVision.IsEnabled=false;
        if(selected.Vision) Reply.Text="Vision on request. Keep the chosen app in front and move the orb away.";
        PermitOcr.IsEnabled=false;
        PermitClicks.IsEnabled=false;
        LiveScope.Text=$"{selected.AppName} · {(selected.Keys?"reviewed controls":"view only")} until {selected.Expires.ToLocalTime():T}";
        if(selected.PointerOcr) LiveScope.Text+=" · Pointer OCR allowed";
        if(selected.Vision) LiveScope.Text+=" · Visual questions allowed";
        RunOcr.Visibility=selected.PointerOcr ? Visibility.Visible : Visibility.Collapsed;
        LiveText.Text="Switch back to the shared app and ask what’s on screen.";
        watchWindow.Start();
        SetState();
    }

    private void ShareCalculator(object sender,RoutedEventArgs e) => Share(true);
    private void ShareNotepad(object sender,RoutedEventArgs e) => Share(false);
    private void Share(bool calculator)
    {
        if(!Available || privateSession || assistant.Queue.Stopped || FocusMode.IsChecked==true || !IsActive)
        { Reply.Text="Check private mode, Focus, Stop and emergency shortcuts."; return; }
        bool keys=PermitClicks.IsChecked==true;
        ReleaseWindow();
        try
        {
            var grant=LiveWindow.Grant(calculator,keys);
            live=grant;
            PermitClicks.IsChecked=grant.Keys;
            PermitClicks.IsEnabled=false;
            LiveScope.Text=$"{(calculator?"Calculator":"Notepad")} · {(grant.Keys?"keys allowed":"read only")} until {grant.Expires.ToLocalTime():T}";
            LiveText.Text="Switch to the shared window to begin.";
            Reply.Text="Window shared. Use hands-free while that app is in front.";
            watchWindow.Start();
            SetState();
        }
        catch { Reply.Text="Open exactly one visible window of that app, then try again."; }
    }

    private void ReleaseWindow()
    {
        if(live!=null)
        {
            Reply.Text="Window access ended.";
            RevokeReader();
        }
        privacyEpoch++;
        tab?.Dispose();
        tab=null;
        TabStatus.Text="Tab disconnected.";
        candidate?.Revoke();
        candidate=null;
        ConfirmWindow.Visibility=Visibility.Collapsed;
        live?.Revoke();
        live=null;
        watchWindow.Stop();
        DropInsertion();
        LiveScope.Text="No window shared";
        LiveText.Text="";
        ClearPointer();
        lastKey=null;
        PermitClicks.IsChecked=false;
        PermitClicks.IsEnabled=true;
        PermitOcr.IsChecked=false;
        PermitVision.IsChecked=false;
        PermitVision.IsEnabled=VisionWorker.Installed;
        RunOcr.Visibility=Visibility.Collapsed;
        PermitOcr.IsEnabled=LocalOcr.Installed;
        if(!exiting) SetState();
    }
    private void Disconnect()
    {
        ReleaseWindow();
        HeardText.Text="";
        chromeHosts=[];
        appAlias=aliasTarget=null;
        InstalledNames.ItemsSource=null;
        AppNote.Text="";
        ShortName.Clear();
        DropSite();
        domain=null;
        SiteScope.Text="Web access off";
    }
    private void DisconnectDesktop(object sender,RoutedEventArgs e)
    {
        Disconnect();
        EndHandsFree();
        assistant.Cancel();
        mute?.Cancel();
        Reply.Text="Desktop access disconnected.";
    }

    private void ExpireDesktop()
    {
        long now=Environment.TickCount64;
        if(domain!=null && now>=siteDeadline){domain=null;SiteScope.Text="Web access off";}
        if(pendingSite!=null && now>=requestDeadline) DropSite();
        if(insertion!=null && now>=insertion.Deadline) DropInsertion();
        if(live is {Active:false} || candidate is {Active:false}) ReleaseWindow();
    }

    private async void RefreshShared(object? sender,EventArgs e)
    {
        var grant=live;
        if(grant==null || reading || exiting) return;
        if(!grant.Active || privateSession || assistant.Queue.Stopped || !Available)
        {ReleaseWindow();return;}
        if(!grant.Focused){ LiveText.Text="Paused · return to the shared window."; return; }
        reading=true;
        try
        {
            var plan=Plan.Create(Source.Typed,new ViewStep(grant.Id));
            Registry.Require(plan,new(Available,privateSession,Live:grant.Id));
            var text=await Task.Run(()=>grant.Read(CancellationToken.None));
            if(live==grant && grant.Focused && !assistant.Queue.Stopped)
                LiveText.Text="Live · "+text;
        }
        catch { if(live==grant) LiveText.Text="Paused · select a supported, visible control."; }
        finally {reading=false;}
    }

    private void ClearPointer()
    {
        OcrLabel.Text=OcrMeaning.Text="";
        OcrResult.Visibility=Visibility.Collapsed;
    }

    private async void ExplainPointer(object sender,RoutedEventArgs e)
    {
        if(!IsActive || !Available || privateSession || assistant.Queue.Stopped ||
           live is not {Active:true,PointerOcr:true} scope || OcrLabel.Text.Length==0) return;
        if(hands!=null || listening!=null || assistant.Queue.Busy || FocusMode.IsChecked==true)
        { OcrMeaning.Text="Mute listening and finish the current action or turn off Focus first."; return; }
        string source=OcrLabel.Text;
        var engine=DeepChat.IsChecked==true ? deep : models;
        var task=Plan.Create(Source.Typed,new ChatStep());
        ExplainLabel.IsEnabled=false;
        OcrMeaning.Text="Reading this label with local Qwen…";
        try
        {
            var result=await assistant.Queue.Submit(task.Id,"chat.reply",ticket=>
            {
                Registry.Require(task,new(Available,privateSession));
                if(!scope.Active || scope!=live || privateSession) throw new OperationCanceledException();
                return engine.Answer(Conversation.ExplainOcr(source),ticket,brief:true);
            });
            if(scope==live && scope.Active && !privateSession && !assistant.Queue.Stopped && OcrLabel.Text==source)
                OcrMeaning.Text=result.State==Outcome.Verified ? "Local explanation · "+result.Message : "Explanation unavailable.";
        }
        finally { ExplainLabel.IsEnabled=true; }
    }

    private async void ReadNearPointer(object sender,RoutedEventArgs e)
    {
        if(IsActive && hands==null) await Execute("Read near my pointer");
        else Reply.Text="While hands-free is on, say “Read near my pointer” in the shared app.";
    }

    private async Task<string> ControlDesktop(DesktopRequest request,Guid? session)
    {
        if(request.Intent==DesktopIntent.Release)
        {Disconnect();return "Window and website access ended.";}
        if(privateSession) return "Window sharing is off in private sessions.";
        if(request.Intent==DesktopIntent.Vision)
        {
            if(live is not {Active:true,Vision:true} shared)
                return "In Desktop, allow visual questions, then pick and confirm a non-sensitive app.";
            if(session==null && IsActive && !shared.Focused)
            {
                Reply.Text="Switch to the shared app within four seconds. Keep other windows out of the way.";
                await Task.Delay(4000);
            }
            if(shared!=live || !shared.Focused || privateSession || !Available || assistant.Queue.Stopped ||
               exiting || FocusMode.IsChecked==true || assistant.Queue.Busy)
                return "Visual questions paused. Check window focus, active tasks and sharing.";
            var frame=new VisionStep(shared.Id,request.Value,request.Pointer);
            var job=Plan.Create(session==null?Source.Typed:Source.Voice,frame);
            Reply.Text="Looking at the shared "+(request.Pointer?"pointer area":"window")+" with local SmolVLM…";
            if(session!=null && hands!=null) Phase("Looking","Mic off · keep the shared window in front.");
            var visual=await assistant.Queue.Submit(job.Id,frame.ToolId,ticket=>
            {
                Registry.Require(job,new(Available,privateSession,HandsFree:session,Live:live?.Id,Vision:shared.Vision));
                return shared.Describe(frame,ticket);
            });
            if(live!=shared || !shared.Focused || privateSession || !Available || assistant.Queue.Stopped || exiting)
                return "Visual question stopped. Check the shared window.";
            return visual.Message;
        }
        if(request.Intent==DesktopIntent.Ocr)
        {
            if(live is not {Active:true,PointerOcr:true} scope || !Available || assistant.Queue.Stopped)
                return "In Desktop, allow pointer text recognition, pick an app and return to it.";
            ClearPointer();
            if(session==null && IsActive && !scope.Focused)
            {
                Reply.Text="Switch to the shared app and point at the text within four seconds.";
                RunOcr.IsEnabled=false;
                try { await Task.Delay(4000); }
                finally { RunOcr.IsEnabled=true; }
            }
            if(scope!=live || !scope.Focused || !Available || privateSession || assistant.Queue.Stopped || exiting)
                return "Pointer reading paused. Check focus and sharing.";
            var ocr=new OcrStep(scope.Id);
            var scan=Plan.Create(session==null ? Source.Typed : Source.Voice,ocr);
            var read=await assistant.Queue.Submit(scan.Id,ocr.ToolId,async ticket=>
            {
                Registry.Require(scan,new(Available,privateSession,HandsFree:session,Live:live?.Id,PointerOcr:scope.PointerOcr));
                return await scope.ReadPointer(ticket);
            });
            if(live!=scope || !scope.Focused || privateSession || assistant.Queue.Stopped)
                return "Reading stopped. Check the shared window.";
            if(read.State==Outcome.Verified)
            {
                OcrLabel.Text=read.Message;
                OcrResult.Visibility=Visibility.Visible;
            }
            return read.Message;
        }
        if(request.Intent==DesktopIntent.Unsupported) return "I can’t perform that action. Try pointing to a visible button.";
        if(request.Intent==DesktopIntent.Explain)
            return lastKey!=null && live is {Active:true} ? DesktopRequest.ExplainKey(lastKey) :
                lastGuide ?? "Which control do you mean? Try show me the plus button.";
        if(tab is {} bridge && Available && !assistant.Queue.Stopped)
        {
            var command=new TabStep(bridge.Id,request);
            var message=Plan.Create(session==null?Source.Typed:Source.Voice,command);
            var report=await assistant.Queue.Submit(message.Id,command.ToolId,ticket=>
            {
                Registry.Require(message,new(Available,privateSession,HandsFree:session,Tab:tab?.Id));
                return Task.FromResult(bridge.Request(command,ticket));
            });
            return tab==bridge ? report.Message : "Tab disconnected.";
        }
        if(live is not {Active:true} grant || !Available || privateSession || assistant.Queue.Stopped)
        {
            ShowDesktop(LiveScope);
            return "Which window should I use? Choose a window in Desktop.";
        }
        if(!grant.Focused) return "Please bring the shared app to the front and ask again.";
        if(grant.General) return await ControlShared(grant,request,session);
        if(request.Intent==DesktopIntent.Scroll) return "Scrolling needs a window shared through Pick another app.";
        if(request.Intent is DesktopIntent.Click or DesktopIntent.Point && (!grant.Calculator || !DesktopRequest.IsKey(request.Value)))
            return "Use Pick another app for general controls or name a Calculator key.";
        if(request.Intent==DesktopIntent.Click && !grant.Keys) return "Share Calculator with key presses allowed first.";
        if(request.Intent==DesktopIntent.Type && grant.Calculator) return "Share an empty Notepad editor first.";
        var epoch=privacyEpoch;
        bool click=request.Intent==DesktopIntent.Click;
        var step=click ? (Step)new ClickStep(grant.Id,request.Value) : new ViewStep(grant.Id);
        var plan=Plan.Create(session==null?Source.Typed:Source.Voice,step);
        int[]? editor=null;
        Rect mark=Rect.Empty;
        var result=await assistant.Queue.Submit(plan.Id,step.ToolId,async ticket=>
        {
            Registry.Require(plan,new(Available,privateSession,HandsFree:session,
                Live:grant.Active ? grant.Id : null,Keys:grant.Keys));
            if(step is ClickStep key) return await grant.Click(key,ticket);
            if(request.Intent==DesktopIntent.Point)
            {
                mark=grant.Locate(request.Value,ticket.Token);
                return new(Outcome.Verified,DesktopRequest.ExplainKey(request.Value));
            }
            if(request.Intent==DesktopIntent.Type)
            {
                editor=grant.EmptyEditor(ticket.Token);
                return new(Outcome.Verified,"Approve this draft in Desktop, then switch back to the empty editor.");
            }
            return new(Outcome.Verified,grant.Read(ticket.Token));
        });
        if(epoch!=privacyEpoch || !grant.Active || assistant.Queue.Stopped || exiting) return "Window access ended.";
        if(result.State!=Outcome.Verified) return result.State==Outcome.Uncertain ? result.Message :
            "Check focus and the target control. For typing, use a blank Notepad document.";
        if(editor!=null)
        {
            var write=Plan.Create(Source.Typed,new InsertStep(grant.Id,request.Value));
            insertion=new(write,user,editor,Environment.TickCount64+45000);
            InsertHeading.Text="Insert once in the shared empty Notepad editor";
            ApprovalButton.Content="Approve insertion";
            InsertText.Text=request.Value;
            Insertion.Visibility=Visibility.Visible;
            ShowDesktop(Insertion);
        }
        else if(!mark.IsEmpty && grant.Focused)
        {
            lastKey=request.Value;
            ShowOutline(mark);
        }
        else if(click) lastKey=request.Value;
        return result.Message;
    }

    private async Task<string> ControlShared(LiveWindow grant,DesktopRequest request,Guid? session)
    {
        bool scroll=request.Intent==DesktopIntent.Scroll;
        if(!grant.Keys && request.Intent is DesktopIntent.Click or DesktopIntent.Type or DesktopIntent.Scroll)
            return "Share again with controls allowed first.";
        if(insertion!=null) return "Review or discard the previous action first.";
        var epoch=privacyEpoch;
        Step step=scroll ? new NavigateStep(grant.Id,request.Value,true) : new ViewStep(grant.Id);
        var plan=Plan.Create(session==null?Source.Typed:Source.Voice,step);
        int[]? target=null;
        string label=request.Value;
        Rect area=Rect.Empty;
        var result=await assistant.Queue.Submit(plan.Id,step.ToolId,ticket=>
        {
            Registry.Require(plan,new(Available,privateSession,HandsFree:session,Live:grant.Id,Keys:grant.Keys));
            Report Inspect()
            {
                if(step is NavigateStep move) return grant.Navigate(move,[],ticket);
                if(request.Intent==DesktopIntent.Read) return new(Outcome.Verified,grant.Read(ticket.Token));
                if(request.Intent==DesktopIntent.Type) target=grant.EmptyEditor(ticket.Token);
                else if(request.Intent is DesktopIntent.Click or DesktopIntent.Point)
                    (target,area,label)=grant.Identify(label,ticket.Token);
                else return new(Outcome.Skipped,"Try reading the window.");
                return new(Outcome.Verified,"Target found.");
            }
            return Task.FromResult(Inspect());
        });
        if(epoch!=privacyEpoch || !grant.Active || assistant.Queue.Stopped || exiting) return "Window access ended.";
        if(result.State==Outcome.Failed) return "I need a unique visible button or a focused empty text box in the shared app.";
        if(result.State!=Outcome.Verified || target==null) return result.Message;
        if(!grant.Focused) return "The shared window lost focus.";
        if(request.Intent==DesktopIntent.Point)
        {
            ShowOutline(area);
            return $"Here’s {label}.";
        }
        bool type=request.Intent==DesktopIntent.Type;
        Step action=type ? new InsertStep(grant.Id,label) : new NavigateStep(grant.Id,label);
        insertion=new(Plan.Create(Source.Typed,action),user,target,Environment.TickCount64+45000);
        InsertHeading.Text=(type?"Type once in the focused empty field of ":"Activate one control in ")+grant.AppName;
        ApprovalButton.Content=type?"Approve insertion":"Approve click";
        InsertText.Text=label;
        Insertion.Visibility=Visibility.Visible;
        ShowDesktop(Insertion);
        return "Please review the action in Desktop, then switch back to the same window.";
    }

    private void DropInsertion()
    {
        insertion=null;
        InsertText.Text="";
        Insertion.Visibility=Visibility.Collapsed;
    }
    private void DiscardInsert(object sender,RoutedEventArgs e) => DropInsertion();
    private async void ApproveInsert(object sender,RoutedEventArgs e)
    {
        var permit=insertion;
        DropInsertion();
        if(permit==null || permit.Owner!=user || !Available || !IsActive || privateSession ||
            live is not {Active:true} grant || Environment.TickCount64>=permit.Deadline || assistant.Queue.Stopped) return;
        EndHandsFree();
        var action=permit.Plan.Steps[0];
        Reply.Text="Approved once. Switch back to the same control now.";
        long deadline=Math.Min(permit.Deadline,Environment.TickCount64+10000);
        var report=await assistant.Queue.Submit(permit.Plan.Id,action.ToolId,async ticket=>
        {
            while(grant.Active && !grant.Focused && Environment.TickCount64<deadline)
                await Task.Delay(80,ticket.Token);
            await Task.Delay(250,ticket.Token);
            ticket.Check();
            Registry.Require(permit.Plan,new(Available,privateSession,Live:grant.Id,Keys:grant.Keys,ApprovedInsert:permit.Plan));
            if(!grant.Active || !grant.Focused || Environment.TickCount64>=deadline)
                return new Report(Outcome.Skipped,"Approval expired or focus changed.");
            return action is NavigateStep nav ? grant.Navigate(nav,permit.Editor,ticket) :
                grant.Insert((InsertStep)action,permit.Editor,ticket);
        });
        if(!exiting && !assistant.Queue.Stopped) Reply.Text=report.Message;
    }
}
