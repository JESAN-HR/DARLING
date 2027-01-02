using System.Collections.Generic;

namespace Darling.Desktop;

internal sealed record HandsFreeAudio(Func<bool> Installed,Func<WakeSpotter> Open,
    Func<WakeSpotter,CancellationToken,byte[]?> WaitForWake,
    Func<WorkQueue.Ticket,CancellationToken,byte[]?> Capture,
    Func<byte[],CancellationToken,Task> Play)
{
    public static HandsFreeAudio Default { get; }=new(()=>WakeSpotter.Installed,()=>new WakeSpotter(),
        Microphone.WaitForWake,(ticket,token)=>Microphone.Capture(ticket,token,true),VoiceWorker.Play);
}

public partial class Panel
{
    private readonly HandsFreeAudio audio;
    private volatile CancellationTokenSource? hands;
    private volatile bool handsBusy;
    private string handsState="Starting";
    private const string OffHint="Say “Hey Darling” after starting. Mute ends the 30-minute session.";

    // Called from the independent Win32 emergency thread as well as the dispatcher.
    private void RevokeHandsFree()
    {
        try { hands?.Cancel(); }
        catch(ObjectDisposedException) { }
    }

    private void EndHandsFree()
    {
        if(hands==null) return;
        generation++;
        RevokeHandsFree();
        mute?.Cancel();
    }

    private void Phase(string state,string description)
    {
        handsState=state;
        HandsInfo.Text=description;
        SetState();
    }

    private volatile string[] chromeHosts=[];
    private void StartWithChrome(object sender,RoutedEventArgs e)
    {
        if(hands!=null || listening!=null || !IsActive) return;
        try { chromeHosts=Destination.ChromeHosts(ChromeSites.Text); }
        catch(InvalidDataException) {Reply.Text="Enter up to 12 exact hostnames, such as youtube.com. No paths or wildcards.";return;}
        StartWithApps(sender,e);
        if(hands==null) chromeHosts=[];
    }

    private void StartWithApps(object sender,RoutedEventArgs e)
    {
        if(hands!=null || listening!=null || !IsActive) return;
        VoiceApps.IsChecked=true;
        HandsSwitch.IsChecked=true;
        ToggleHandsFree(sender,e);
        if(hands==null) VoiceApps.IsChecked=false;
    }

    private async void ToggleHandsFree(object sender,RoutedEventArgs e)
    {
        if(hands!=null) {EndHandsFree(); return;}
        if(HandsSwitch.IsChecked!=true) return;
        var voice=SpokenVoice;
        string? problem= !audio.Installed() || !models.HasHearing || !models.HasChat ?
            "Install the Wake, Hearing and Chat packs first." :
            voice.Engine==Engine.Text || voice.Volume==0 || store.Personality.Mode==Personality.Silent ?
            "Choose an audible voice and a non-silent personality in Voice." :
            voice.Engine!=Engine.Zira && !voiceWorker.Installed ? "Install the Voice pack or select Windows Zira." :
            !Available || privateSession || assistant.Queue.Stopped || assistant.Queue.Busy || mute!=null ||
            listening!=null || thinking || FocusMode.IsChecked==true || review!=null || !string.IsNullOrWhiteSpace(Input.Text) ?
            "Check Stop, Focus, private session, shortcuts and pending drafts or actions." : null;
        if(problem!=null)
        {
            HandsSwitch.IsChecked=false;
            Reply.Text=problem;
            return;
        }
        var duration=TimeSpan.FromSeconds(Registry.Tools["mic.wake"].Seconds);
        using var session=new CancellationTokenSource(duration);
        var token=session.Token;
        var grant=Guid.NewGuid();
        StartApps.IsEnabled=StartChrome.IsEnabled=ChromeSites.IsEnabled=false;
        FastVoice.IsEnabled=false;
        byte[]? first=null;
        var cue=new List<byte[]>();
        hands=session;
        MuteButton.Visibility=Visibility.Visible;
        TalkButton.IsEnabled=false;
        HandsSwitch.Content="End hands-free";
        var until=DateTime.Now.Add(duration).ToShortTimeString();
        using var revoke=token.Register(()=> { if(handsBusy) assistant.Cancel(); });
        try
        {
            Phase("Starting","Preparing your greeting locally. Mic off.");
            using var detector=await Task.Run(audio.Open,token);
            token.ThrowIfCancellationRequested();
            var language=store.Preferences.Language;
            var hello=language=="বাংলা" && voice.Engine!=Engine.Zira ? "আমি আছি।" : "I'm here.";
            if(voice.Engine!=Engine.Zira)
            {
                var lines=hello+" "+(language=="বাংলা" ? "হ্যাঁ, শুনতে পেয়েছি।" : "Yes, I heard you.")+" On it.";
                var prep=Plan.Create(Source.Voice,new SpeakStep(lines));
                handsBusy=true;
                var prepared=await assistant.Queue.Submit(prep.Id,"speech.read",ticket=>
                {
                    token.ThrowIfCancellationRequested();
                    Registry.Require(prep,new(Available,privateSession,HandsFree:grant));
                    return voiceWorker.PrepareCue(new(voice,lines),ticket,token,cue);
                });
                handsBusy=false;
                token.ThrowIfCancellationRequested();
                if(prepared.State!=Outcome.Verified || cue.Count!=3)
                {Reply.Text="Greeting unavailable. Check Voice or choose Lightweight.";return;}
            }
            while(!token.IsCancellationRequested && !assistant.Queue.Stopped)
            {
                if(!Available || privateSession || FocusMode.IsChecked==true || exiting || review!=null) break;
                var wait=Plan.Create(Source.Typed,new WakeStep(grant));
                Registry.Require(wait,new(Available,privateSession,HandsFree:grant));
                Phase("Mic on",VoiceApps.IsChecked==true
                    ? $"App launches on until {until} · Say “Hey Darling, open Chrome”."
                    : $"Listening until {until} · To open apps, turn on “Allow app launches” below.");
                first=await Task.Run(()=>audio.WaitForWake(detector,token),token);
                token.ThrowIfCancellationRequested();
                if(first==null || assistant.Queue.Stopped || privateSession || !Available) break;
                if(assistant.Queue.Busy || review!=null || Input.Text.Length!=0)
                {Reply.Text="Hands-free paused for a draft or pending action.";break;}
                handsBusy=true;
                HeardText.Text="";
                if(first.Length==0)
                {
                    first=null;
                    Phase("Speaking","Mic off · I’ll listen after the greeting.");
                    Reply.Text=hello;
                    if(!await SayLine(hello,Script.English,0))
                    { if(!token.IsCancellationRequested) Reply.Text="Check the sound device and selected voice."; return; }
                }
                // Half duplex. Never capture during speech or feed recognized text into Execute.
                while(!token.IsCancellationRequested && !assistant.Queue.Stopped)
                {
                    if(first==null) await Task.Delay(100,token);
                    if(!Available || privateSession || FocusMode.IsChecked==true || exiting || review!=null ||
                        Input.Text.Length!=0 || assistant.Queue.Busy) return;
                    bool combined=first!=null;
                    if(!combined) Phase("Listening","Mic on · speak now. Pause to send or say “go to sleep”.");
                    else Phase("Reading","Mic off · checking your request.");
                    var heard=await HearTurn(grant,language,token,first);
                    if(first!=null) Array.Clear(first);
                    first=null;
                    token.ThrowIfCancellationRequested();
                    if(heard.State==Outcome.Skipped) { if(heard.Message.Length>0) Reply.Text=heard.Message;break; }
                    if(heard.State!=Outcome.Verified) { Reply.Text=heard.Message;break; }
                    if(assistant.Queue.Stopped || privateSession || exiting || review!=null || Input.Text.Length!=0) return;
                    var question=HandsFree.VoiceText(heard.Message,combined);
                    if(question.Length==0)
                    {
                        HeardText.Text="Heard · "+heard.Message;
                        Reply.Text="I missed the command. Say just the request again, without “Hey Darling”.";
                        continue;
                    }
                    Guid? appGrant=VoiceApps.IsChecked==true ? grant : null;
                    var route=HandsFree.Route(question,appGrant==grant);
                    if(route==VoiceRoute.Standby) { Reply.Text="Waiting for “Hey Darling”.";break; }
                    var answer=await RespondToVoice(question,route,grant,appGrant,token);
                    token.ThrowIfCancellationRequested();
                    // A skipped model turn must not silently end the user's active
                    // session. Return to the keyword gate, never replay the request.
                    if(route==VoiceRoute.Reply && answer==null)
                    {
                        if(!assistant.Queue.Stopped && !exiting && !privateSession)
                            Reply.Text+=" Say “Hey Darling” again for commands.";
                        break;
                    }
                    if(string.IsNullOrWhiteSpace(answer) || assistant.Queue.Stopped || exiting) return;
                    Phase("Speaking","Mic off · I’ll listen again after my reply.");
                    string spoken=route is VoiceRoute.Reply or VoiceRoute.Desktop ? HandsFree.SpokenSummary(answer) : answer;
                    bool dispatched=route==VoiceRoute.Destination && answer.EndsWith(" to Chrome.") ||
                        route is VoiceRoute.Launch or VoiceRoute.Destination && answer.EndsWith(" is open.");
                    if(!await SayLine(dispatched?"On it.":spoken,lastScript,dispatched?2:1))
                    {if(!token.IsCancellationRequested) Reply.Text="Voice unavailable. "+answer;return;}
                }
                handsBusy=false;
            }

            Task<bool> SayLine(string line,Script script,int index)
            {
                var cached=index==0 ? hello : index==2 ? "On it." : language=="বাংলা" ? "হ্যাঁ, শুনতে পেয়েছি।" : "Yes, I heard you.";
                if(voice.Engine==Engine.Zira || line!=cached || SpeechText.Prepare(line,script,store.Pronunciations)!=line)
                    return Speak(line,voice,store.Personality,script,grant);
                return PlayCue(cue[index],line,grant,token);
            }
        }
        catch(OperationCanceledException) { }
        catch(IOException) { Reply.Text="Check the default microphone, Windows mic access and Wake pack."; }
        catch(Exception) { Reply.Text="Hands-free unavailable. Check the Wake pack and Voice settings."; }
        finally
        {
            handsBusy=false;
            if(first!=null) Array.Clear(first);
            hands=null;
            voiceWorker.Release();
            foreach(var data in cue) Array.Clear(data);
            if(!exiting)
            {
                HandsInfo.Text=OffHint;
                HandsSwitch.Content="Hands-free";
                HandsSwitch.IsChecked=false;
                chromeHosts=[];
                StartApps.IsEnabled=StartChrome.IsEnabled=ChromeSites.IsEnabled=true;
                HeardText.Text="";
                FastVoice.IsEnabled=quick.HasChat;
                VoiceApps.IsChecked=false;
                TalkButton.IsEnabled=true;
                if(mute==null) MuteButton.Visibility=Visibility.Collapsed;
                SetState();
            }
        }
    }

    private async Task<string?> RespondToVoice(string question,VoiceRoute route,Guid grant,Guid? appGrant,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        HeardText.Text="Heard · "+question;
        if(appGrant==null && (route==VoiceRoute.Launch || route==VoiceRoute.Review && Router.Parse(question).Intent is Intent.Calculator or Intent.Notepad ||
            route==VoiceRoute.Destination && Destination.Requests(question).FirstOrDefault() is {Web:false}))
        {
            ShowPanel();
            SelectPage("Today");
            VoiceApps.BringIntoView();
            Reply.Text="Turn on “Allow app launches” in Today, then repeat the app name with “open”.";
            return "Please allow app launches in Today, then ask again.";
        }
        string? answer;
        switch(route)
        {
            case VoiceRoute.ClarifyApp:
                Reply.Text="I couldn’t identify a single app. Say “open” followed by its Windows Start name.";
                return "Which app? Say open, then its name.";
            case VoiceRoute.End: Reply.Text="Microphone off.";return null;
            case VoiceRoute.Stop: Stop();return null;
            case VoiceRoute.Destination:
                if(Correction.Suggest(store.Corrections,question) is { } suggestion)
                {
                    ShowPanel();
                    Input.Text=draft=suggestion;
                    Reply.Text="Saved correction suggested. Check the draft and press Run to accept.";
                    return null;
                }
                answer=await OpenRequests(Destination.Requests(question),grant,appGrant,token);
                lastScript=Script.English;
                Reply.Text=answer;
                break;
            case VoiceRoute.Desktop:
                var request=DesktopRequest.Parse(question)!;
                if(request.Intent==DesktopIntent.Explain && lastGuide==null && lastKey==null)
                    return await Converse(question,true,grant);
                answer=await ControlDesktop(request,grant);
                lastScript=Script.English;
                Reply.Text=answer;
                break;
            case VoiceRoute.Guide:
                answer=ShowGuide(Guide.Find(question)!);
                lastScript=Script.English;
                Reply.Text=answer;
                break;
            case VoiceRoute.Launch:
                var app=Router.Parse(question).Intent switch
                {
                    Intent.Calculator=>"calculator",
                    Intent.Notepad=>"notepad",
                    _=>throw new InvalidDataException()
                };
                if(hands!=null) Phase("Opening",$"Mic off · checking {app}.");
                var step=new AppStep(app);
                var launch=Plan.Create(Source.Voice,step);
                var opened=await assistant.Queue.Submit(launch.Id,step.ToolId,ticket=>
                {
                    token.ThrowIfCancellationRequested();
                    Registry.Require(launch,new(Available,privateSession,HandsFree:grant,VoiceApps:appGrant));
                    if(token.CanBeCanceled && !allowLiveLaunch) throw new OperationCanceledException();
                    return launcher.Launch(step,ticket);
                });
                token.ThrowIfCancellationRequested();
                answer=opened.State==Outcome.Verified ? $"{app} is open." : $"I couldn't verify {app}.";
                lastScript=Script.English;
                Reply.Text=answer;
                break;
            case VoiceRoute.Review:
                ShowPanel();
                Input.Text=draft=question;
                Input.CaretIndex=Input.Text.Length;
                Reply.Text="Mic off. Review this action and press Run to submit it.";
                if(hands!=null) Phase("Speaking","Mic off · this action needs review.");
                if(hands!=null) await Speak("Please review the command on screen.",SpokenVoice,store.Personality,Script.English,grant);
                return null;
            case VoiceRoute.Clock:
                Registry.Require(Plan.Create(Source.Voice,new ClockStep()),new(Available,privateSession,HandsFree:grant));
                string time=clock.GetLocalNow().ToString("t");
                var command=Router.Parse(question);
                answer=command.Say(store.Preferences,$"It's {time}.",$"এখন {time}।",$"Ekhon {time}.");
                lastScript=command.Script;
                Reply.Text=answer;
                AddLine("You",question); AddLine("Darling",answer);
                break;
            default:
                if(hands!=null) Phase("Thinking","Mic off · preparing a local answer.");
                answer=await Converse(question,true,grant);
                break;
        }
        return answer;
    }

    private async Task<bool> PlayCue(byte[] frame,string hello,Guid grant,CancellationToken token)
    {
        var plan=Plan.Create(Source.Voice,new SpeakStep(hello));
        var result=await assistant.Queue.Submit(plan.Id,"speech.read",async ticket=>
        {
            token.ThrowIfCancellationRequested();
            Registry.Require(plan,new(Available,privateSession,HandsFree:grant));
            using var cancel=CancellationTokenSource.CreateLinkedTokenSource(token,ticket.Token);
            await ticket.Dispatch(()=>audio.Play(frame,cancel.Token));
            return new Report(Outcome.Verified,"Greeting played.");
        });
        return result.State==Outcome.Verified;
    }

    private Task<Report> HearTurn(Guid grant,string language,CancellationToken token,byte[]? first)
    {
        var plan=Plan.Create(Source.Typed,new WakeStep(grant));
        return assistant.Queue.Submit(plan.Id,"mic.wake",async ticket=>
        {
            token.ThrowIfCancellationRequested();
            Registry.Require(plan,new(Available,privateSession,HandsFree:grant));
            byte[]? wave;
            try { wave=first ?? audio.Capture(ticket,token); }
            catch(IOException){return new(Outcome.Failed,"Mic unavailable. Check Windows microphone access.");}
            if(wave==null) return new(Outcome.Skipped,"");
            try
            {
                token.ThrowIfCancellationRequested();
                Post(()=>{ if(!token.IsCancellationRequested) Phase("Reading","Mic off · transcribing on your PC."); });
                return await models.Transcribe(wave,language,ticket);
            }
            finally { Array.Clear(wave); }
        });
    }
}
