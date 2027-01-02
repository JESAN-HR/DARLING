using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Darling.Desktop;

public partial class Panel
{
    private readonly LocalInference models;
    private readonly LocalInference quick;
    private readonly LocalInference deep;
    private bool Fast => FastVoice.IsChecked==true;
    internal VoiceProfile SpokenVoice => store.Voice;
    private readonly Conversation conversation = new();
    private CancellationTokenSource? listening;
    private bool decoding, thinking;
    private string? draft;
    private int generation;

    private void CancelMicrophone()
    {
        if (listening==null) return;
        generation++;
        assistant.Cancel();
    }

    private void EraseConversation()
    {
        generation++;
        conversation.Clear();
        lastGuide=lastKey=null;
        Messages.Children.Clear();
        HeardText.Text="";
        draft=null;
    }

    private void ForgetChat(object sender,RoutedEventArgs e)
    {
        EndHandsFree();
        if(thinking || listening!=null) assistant.Cancel();
        mute?.Cancel();
        EraseConversation();
        Input.Clear();
        Reply.Text="Chat cleared.";
    }

    private void AddLine(string by, string text)
    {
        Messages.Children.Add(new TextBlock
        {
            Text=by, Foreground=by=="You" ? Brushes.Bisque : Brushes.LightPink,
            FontSize=13, FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,8,0,2)
        });
        Messages.Children.Add(new TextBlock
        {
            Text=text, TextWrapping=TextWrapping.Wrap, FontSize=16, Margin=new Thickness(0,0,0,10)
        });
        while(Messages.Children.Count>24) Messages.Children.RemoveAt(0);
        if(current=="Chat") Post(()=>{ if(current=="Chat") Scroll.ScrollToBottom(); });
    }

    private async Task<string?> Converse(string text, bool fromMic, Guid? session=null)
    {
        if (text.Length>512 || text.Contains('\0')) { Reply.Text="Try a shorter message."; return null; }
        var prefs=store.Preferences;
        var persona=store.Personality;
        bool spoken=session!=null;
        var answer=(spoken ? HandsFree.CheckIn(text,prefs) : null) ??
            Conversation.DirectReply(text,prefs,persona,models.HasHearing,fromMic);
        bool direct=answer!=null;
        string responder="";
        int version=++generation;
        if(!direct)
        {
            lastGuide=lastKey=null;
            if(!models.HasChat) { Reply.Text="Chat pack missing. See Today for commands or install the local Chat pack."; return null; }
            if(!Available || FocusMode.IsChecked==true || assistant.Queue.Busy)
            { Reply.Text="Chat paused. Check Focus, shortcut status and active tasks."; return null; }
            bool fast=spoken && Fast && Conversation.QuickTurn(text,prefs);
            var engine=fast ? quick : !spoken && DeepChat.IsChecked==true ? deep : models;
            string prompt=conversation.Prompt(text,prefs,persona,spoken);
            var plan=Plan.Create(spoken ? Source.Voice : Source.Typed,new ChatStep());
            thinking=true;
            SetState();
            string modelName=fast?"Qwen3 0.6B":engine==models && models.Light?"Qwen3 1.7B":"Qwen3 4B";
            Reply.Text="Thinking locally with "+modelName+"…";
            try
            {
                var report=await assistant.Queue.Submit(plan.Id,"chat.reply",ticket=>
                {
                    Registry.Require(plan,new(Available,privateSession,HandsFree:session));
                    return engine.Answer(prompt,ticket,partial=>Post(()=>
                    {
                        if (generation==version && thinking && !assistant.Queue.Stopped && partial.Length>0)
                            Reply.Text=partial;
                    }),brief:spoken);
                });
                if(generation!=version || assistant.Queue.Stopped || exiting) return null;
                if(report.State!=Outcome.Verified) {Reply.Text=report.Message; return null;}
                answer=Conversation.WithoutEcho(text,report.Message);
                if(answer==null)
                {
                    answer=new Command(Intent.Unknown,text.Any(c=>c is >= 'ঀ' and <= '৿')?Script.Bengali:Script.English)
                        .Say(prefs,"I missed your meaning. Could you rephrase that?",
                            "আমি ঠিক বুঝিনি। আরেকভাবে বলবে?", "Thik bujhini. Arekbhabe bolbe?");
                }
                else if(!privateSession) conversation.Remember(text,answer);
                responder=modelName;
            }
            finally { thinking=false; if(!exiting) SetState(); }
        }
        if (string.IsNullOrWhiteSpace(answer)) { Reply.Text="No answer received. Try again."; return null; }
        Reply.Text=answer;
        lastScript=answer.Any(c=>c is >= 'ঀ' and <= '৿') ? Script.Bengali :
            prefs.Language=="Banglish" ? Script.Banglish : Script.English;
        if(!privateSession)
        {
            AddLine("You",text);
            AddLine(direct ? "Darling" : "Darling · "+responder,answer);
            if(!spoken && !direct && expanded && current!="Chat") { SelectPage("Chat"); Scroll.ScrollToBottom(); }
            if(!spoken && (ReadChat.IsChecked==true || direct && store.Voice.AutoRead) &&
                persona.Mode!=Personality.Silent && !assistant.Queue.Stopped && !exiting)
                await Speak(answer,store.Voice,persona,lastScript);
        }
        return answer;
    }

    private async void Talk(object sender,RoutedEventArgs e)
    {
        if(hands!=null) { EndHandsFree(); return; }
        if(listening!=null) {listening.Cancel();return;}
        if(!models.HasHearing) {Reply.Text="Speech input pack missing. Type a message or install the Hearing pack.";return;}
        if(!IsActive || !Available || privateSession || assistant.Queue.Stopped || assistant.Queue.Busy ||
            mute!=null || thinking || FocusMode.IsChecked==true || review!=null)
        { Reply.Text="Mic off. Check Focus, private session, Stop, shortcuts and pending tasks.";return; }
        if(!string.IsNullOrWhiteSpace(Input.Text)) {Reply.Text="Send or clear your draft before using Talk.";return;}
        var grant=Guid.NewGuid();
        var plan=Plan.Create(Source.Typed,new ListenStep(grant));
        var language=store.Preferences.Language;
        var voice=SpokenVoice;
        Guid? appGrant=VoiceApps.IsChecked==true ? grant : null;
        VoiceApps.IsEnabled=FastVoice.IsEnabled=false;
        int version=++generation;
        string? question=null;
        using var finish=new CancellationTokenSource();
        listening=finish;
        Input.IsReadOnly=true;
        TalkButton.Content="Done";
        AutomationProperties.SetName(TalkButton,"Finish recording");
        MuteButton.Visibility=Visibility.Visible;
        Reply.Text="Listening once · up to 12 seconds. Done to finish, Cancel to discard.";
        SetState();
        try
        {
            var result=await assistant.Queue.Submit(plan.Id,"mic.once",async ticket=>
            {
                Registry.Require(plan,new(Available,privateSession,Microphone:grant));
                byte[]? audio;
                try { audio=this.audio.Capture(ticket,finish.Token); }
                catch(IOException) {return new(Outcome.Failed,"Mic unavailable. Check the default input and Windows microphone privacy settings.");}
                if(audio==null) return new(Outcome.Skipped,"No speech detected. Mic off. Try Talk again.");
                try
                {
                    ticket.Check();
                    Post(()=>
                    {
                        if(generation!=version || listening!=finish || assistant.Queue.Stopped) return;
                        decoding=true;
                        Reply.Text="Mic off · transcribing locally…";
                        TalkButton.IsEnabled=false;
                        SetState();
                    });
                    return await models.Transcribe(audio,language,ticket);
                }
                finally {Array.Clear(audio);}
            });
            if(exiting || assistant.Queue.Stopped) return;
            if(generation!=version || !IsActive) {Reply.Text="Mic off. Request discarded.";return;}
            if(result.State!=Outcome.Verified) {Reply.Text=result.Message;return;}
            question=result.Message;
        }
        finally
        {
            listening=null;
            decoding=false;
            if(!exiting)
            {
                Input.IsReadOnly=false;
                TalkButton.Content="Talk · 12s";
                AutomationProperties.SetName(TalkButton,"Talk once using the default microphone for up to 12 seconds");
                VoiceApps.IsEnabled=true;
                FastVoice.IsEnabled=quick.HasChat;
                if(appGrant!=null) VoiceApps.IsChecked=false;
                TalkButton.IsEnabled=true;
                MuteButton.Visibility=Visibility.Collapsed;
                SetState();
            }
        }
        if(question==null || exiting || assistant.Queue.Stopped || privateSession || generation!=version) return;
        await SendTurn(question,grant,appGrant,voice);
    }

    internal async Task SendTurn(string question,Guid grant,Guid? appGrant,VoiceProfile voice)
    {
        if(exiting || assistant.Queue.Stopped || privateSession || !Available || FocusMode.IsChecked==true) return;
        question=HandsFree.VoiceText(question);
        var route=HandsFree.Route(question,appGrant==grant);
        if(route==VoiceRoute.Standby) {Reply.Text="Microphone off.";return;}
        try
        {
            var answer=await RespondToVoice(question,route,grant,appGrant,CancellationToken.None);
            if(string.IsNullOrWhiteSpace(answer) || exiting || privateSession || assistant.Queue.Stopped) return;
            await Speak(HandsFree.SpokenSummary(answer),voice,store.Personality,lastScript,grant);
        }
        catch(OperationCanceledException) { }
    }
}
