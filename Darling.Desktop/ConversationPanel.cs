using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Darling.Desktop;

public partial class Panel
{
    private readonly LocalInference models = new();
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
        Messages.Children.Clear();
        draft=null;
    }

    private void ForgetChat(object sender,RoutedEventArgs e)
    {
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
            Text=by, Foreground=by=="You" ? Brushes.LightSkyBlue : Brushes.LightPink,
            FontSize=13, FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,8,0,2)
        });
        Messages.Children.Add(new TextBlock
        {
            Text=text, TextWrapping=TextWrapping.Wrap, FontSize=16, Margin=new Thickness(0,0,0,10)
        });
        while(Messages.Children.Count>24) Messages.Children.RemoveAt(0);
        if(current=="Chat") Post(()=>{ if(current=="Chat") Scroll.ScrollToBottom(); });
    }

    private async Task Converse(string text, bool fromMic)
    {
        if (text.Length>512 || text.Contains('\0')) { Reply.Text="Try a shorter message."; return; }
        var prefs=store.Preferences;
        var persona=store.Personality;
        var answer=Conversation.DirectReply(text,prefs,persona,models.HasHearing,fromMic);
        bool direct=answer!=null;
        int version=++generation;
        if(!direct)
        {
            if(!models.HasChat) { Reply.Text="Chat pack missing. See Today for commands or install the local Chat pack."; return; }
            if(!Available || FocusMode.IsChecked==true || assistant.Queue.Busy)
            { Reply.Text="Chat paused. Check Focus, shortcut status and active tasks."; return; }
            string prompt=conversation.Prompt(text,prefs,persona);
            var plan=Plan.Create(Source.Typed,new ChatStep());
            thinking=true;
            SetState();
            Reply.Text="Thinking locally with Qwen3…";
            try
            {
                var report=await assistant.Queue.Submit(plan.Id,"chat.reply",ticket=>
                {
                    Registry.Require(plan,new(Available,privateSession));
                    return models.Answer(prompt,ticket,partial=>Post(()=>
                    {
                        if (generation==version && thinking && !assistant.Queue.Stopped && partial.Length>0)
                            Reply.Text=partial;
                    }));
                });
                if(generation!=version || assistant.Queue.Stopped || exiting) return;
                if(report.State!=Outcome.Verified) {Reply.Text=report.Message; return;}
                answer=report.Message;
                if(!privateSession) conversation.Remember(text,answer);
            }
            finally { thinking=false; if(!exiting) SetState(); }
        }
        if (string.IsNullOrWhiteSpace(answer)) { Reply.Text="No answer received. Try again."; return; }
        Reply.Text=answer;
        lastScript=answer.Any(c=>c is >= 'ঀ' and <= '৿') ? Script.Bengali :
            prefs.Language=="Banglish" ? Script.Banglish : Script.English;
        if(!privateSession)
        {
            AddLine("You",text);
            AddLine(direct ? "Darling" : "Darling · Qwen3",answer);
            if(!direct && expanded && current!="Chat") { SelectPage("Chat"); Scroll.ScrollToBottom(); }
            if((ReadChat.IsChecked==true || direct && store.Voice.AutoRead) &&
                persona.Mode!=Personality.Silent && !assistant.Queue.Stopped && !exiting)
                await Speak(answer,store.Voice,persona,lastScript);
        }
    }

    private async void Talk(object sender,RoutedEventArgs e)
    {
        if(listening!=null) {listening.Cancel();return;}
        if(!models.HasHearing) {Reply.Text="Speech input pack missing. Type a message or install the Hearing pack.";return;}
        if(!IsActive || !Available || privateSession || assistant.Queue.Stopped || assistant.Queue.Busy ||
            mute!=null || thinking || FocusMode.IsChecked==true || review!=null)
        { Reply.Text="Mic off. Check Focus, private session, Stop, shortcuts and pending tasks.";return; }
        if(!string.IsNullOrWhiteSpace(Input.Text)) {Reply.Text="Send or clear your draft before using Talk.";return;}
        var grant=Guid.NewGuid();
        var plan=Plan.Create(Source.Typed,new ListenStep(grant));
        var language=store.Preferences.Language;
        int version=++generation;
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
                try { audio=Microphone.Capture(ticket,finish.Token); }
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
            // A transcript has no authority. Only a subsequent deliberate submission can run it.
            draft=result.Message;
            Input.Text=draft;
            Input.CaretIndex=draft.Length;
            Input.Focus();
            Reply.Text="Mic off · review the transcript. Edit it or press Run to send.";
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
                TalkButton.IsEnabled=true;
                MuteButton.Visibility=Visibility.Collapsed;
                SetState();
            }
        }
    }
}
