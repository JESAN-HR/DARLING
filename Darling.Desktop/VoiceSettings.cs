namespace Darling.Desktop;

public partial class Panel
{
    internal async Task<bool> Smoke(bool play,bool chat=false,bool larger=false)
    {
        await Task.Delay(200);
        if(!IsVisible || !ShortcutsReady) return false;
        await Execute("Ekhon koyta baje?");
        if(!LastReply.Contains("Ekhon")) return false;
        if(chat)
        {
            if(!models.HasHearing || !models.HasChat) return false;
            if(larger)
            {
                if(!DeepChat.IsEnabled) return false;
                DeepChat.IsChecked=true;
                if(!ChatInfo.Text.Contains("4B")) return false;
            }
            await Execute("Hey Darling");
            if(!LastReply.Contains("I'm here")) return false;
            await Execute("Can you hear me?");
            if(!LastReply.Contains("mic is off")) return false;
            await Execute("Which city is the capital of France? Answer in one word.");
            return Chat.IsVisible && LastReply.Contains("Paris",StringComparison.OrdinalIgnoreCase)
                && !LastReply.Contains("[end of text]") && Messages.Children.Count==12;
        }
        SelectPage("Voice");
        if(!VoicePage.IsVisible) return false;
        if(play)
        {
            if(!voiceWorker.Installed) return false;
            VoiceVolume.Value=18;
            VoiceSelect.SelectedIndex=(int)Engine.Lightweight;
            SampleLanguage.SelectedIndex=(int)Script.Bengali;
            TestVoice(this,new RoutedEventArgs());
            for(int i=0;i<150 && mute!=null;i++) await Task.Delay(100);
            if(!VoiceName.Text.Contains("first audio")) return false;
        }
        return true;
    }

    private readonly VoiceWorker voiceWorker;
    private Script lastScript;
    private bool loading;
    private void LoadVoice()
    {
        loading=true;
        var profile=store.Voice;
        var persona=store.Personality;
        VoiceSelect.ItemsSource=new[]{"Darling · warm neural blend","Velvet · soft neural blend","Lightweight · eSpeak NG","Zira · Windows English","Text only"};
        VoiceSelect.SelectedIndex=(int)profile.Engine;
        SampleLanguage.ItemsSource=new[]{"English","বাংলা","Banglish"};
        SampleLanguage.SelectedIndex=(int)lastScript;
        Tone.ItemsSource=Enum.GetValues<Personality>();
        Tone.SelectedItem=persona.Mode;
        Nickname.Text=persona.Nickname;
        VoicePitch.Value=profile.Pitch;
        VoiceSpeed.Value=profile.Speed;
        VoiceVolume.Value=profile.Volume;
        Expression.Value=profile.Expression;
        Whisper.IsChecked=profile.Whisper;
        AutoRead.IsChecked=profile.AutoRead;
        Spelling.Clear();
        Pronounced.Clear();
        LoadSounds();
        loading=false;
        UpdateVoice();
        VoiceName.Text=voiceWorker.Installed ? "Local CPU voice pack detected · checked before playback" :
            "Voice pack missing. Select Zira or Text only.";
    }

    private VoiceProfile DraftVoice()=>new VoiceProfile((Engine)VoiceSelect.SelectedIndex,(int)VoicePitch.Value,
        (int)VoiceSpeed.Value,(int)VoiceVolume.Value,(int)Expression.Value,
        Whisper.IsChecked==true,AutoRead.IsChecked==true).Validate();
    private Persona DraftPersona()=>new Persona((Personality)Tone.SelectedItem,Nickname.Text.Trim()).Validate();
    private void VoiceChanged(object sender,RoutedEventArgs e)
    {
        if(!loading && Tone?.SelectedItem!=null && VoiceSelect.SelectedIndex>=0) UpdateVoice();
    }
    private void UpdateVoice()
    {
        var v=DraftVoice();
        bool pack=v.Engine is not (Engine.Text or Engine.Zira);
        if(!pack) Whisper.IsChecked=false;
        Whisper.IsEnabled=pack && voiceWorker.Installed;
        VoicePitch.IsEnabled=VoiceSpeed.IsEnabled=VoiceVolume.IsEnabled=v.Engine!=Engine.Text;
        Expression.IsEnabled=pack;
        AutoRead.IsEnabled=v.Engine!=Engine.Text;
        if(v.Engine==Engine.Text) AutoRead.IsChecked=false;
        VoiceLimit.Text=v.Engine switch
        {
            Engine.Text=>"Audio off. Tone still applies to written replies.",
            Engine.Zira=>"Windows Zira · English only. Rate and pitch are approximate. No whisper or expressive style.",
            _ when v.Whisper=>"Synthetic whisper uses eSpeak NG for both languages. It can still be heard by others.",
            Engine.Lightweight=>"Fast synthetic English and Bengali. Expressiveness adjusts pauses and pitch variation.",
            _=>"English neural speech may take several seconds. Bengali uses a robotic fallback. Banglish matching is approximate. Expressiveness adjusts phrasing and emphasis, without emotion recognition."
        };
        try
        {
            var persona=DraftPersona();
            SampleLine.Text=persona.Mode==Personality.Silent ? "Silent mode keeps speech off." :
                persona.Sample((Script)SampleLanguage.SelectedIndex);
        }
        catch(InvalidDataException) { SampleLine.Text="Use a short nickname with letters, spaces or digits."; }
    }
    private void SaveVoice(object sender,RoutedEventArgs e)
    {
        EndHandsFree();
        if(!CanChange()) return;
        store.SaveVoice(DraftVoice());
        VoiceName.Text="Voice preferences saved.";
    }
    private void SavePersona(object sender,RoutedEventArgs e)
    {
        EndHandsFree();
        if(!CanChange()) return;
        try
        {
            store.SavePersona(DraftPersona());
            VoiceName.Text="Personality saved. Voice preferences unchanged.";
        }
        catch(InvalidDataException) { VoiceName.Text="Check the nickname."; }
    }

    private void LoadSounds() => SoundRules.ItemsSource=privateSession ? [] : store.Pronunciations;
    private void TeachSound(object sender,RoutedEventArgs e)
    {
        if(!CanChange(true)) return;
        try
        {
            var item=new Pronunciation(Spelling.Text.Trim(),Pronounced.Text.Trim()).Validate();
            store.SavePronunciations(store.Pronunciations.Where(p=>!p.Word.Equals(item.Word,StringComparison.OrdinalIgnoreCase)).Append(item).ToArray());
            Spelling.Clear(); Pronounced.Clear(); LoadSounds();
            SoundRules.SelectedItem=item;
            Reply.Text="Pronunciation saved. Command matching is unchanged.";
        }
        catch(InvalidDataException) { Reply.Text="Use one word and a short spoken form. Maximum 50 words."; }
    }
    private void ForgetSound(object sender,RoutedEventArgs e)
    {
        if(!CanChange(true) || SoundRules.SelectedItem is not Pronunciation entry) return;
        store.SavePronunciations(store.Pronunciations.Where(p=>p!=entry).ToArray());
        LoadSounds();
    }

    private async void TestVoice(object sender,RoutedEventArgs e)
    {
        try
        {
            var persona=DraftPersona();
            var script=(Script)SampleLanguage.SelectedIndex;
            await Speak(persona.Sample(script),DraftVoice(),persona,script);
        }
        catch(InvalidDataException) { VoiceName.Text="Check voice settings and nickname."; }
    }

    private async Task<bool> Speak(string raw,VoiceProfile profile,Persona persona,Script script,Guid? session=null)
    {
        if (session==null && hands!=null)
        { EndHandsFree(); VoiceName.Text="Hands-free stopped. Try playback again."; return false; }
        if (profile.Engine==Engine.Text || profile.Volume==0 || persona.Mode==Personality.Silent ||
            store.Personality.Mode==Personality.Silent)
        { VoiceName.Text="Silent or text only. Check volume and saved personality."; return false; }
        if (FocusMode.IsChecked==true || !Available || assistant.Queue.Stopped || assistant.Queue.Busy ||
            mute!=null)
        { VoiceName.Text="Voice paused. Check Focus, Stop and running tasks."; return false; }
        string text=SpeechText.Prepare(raw,script,privateSession ? [] : store.Pronunciations);
        if(string.IsNullOrWhiteSpace(text) || text.Length>480)
        { VoiceName.Text="Choose a shorter reply. Maximum 480 characters."; return false; }
        var plan=Plan.Create(session==null ? Source.Typed : Source.Voice,new SpeakStep(text));
        using var cancel=new CancellationTokenSource();
        mute=cancel;
        MuteButton.Visibility=Visibility.Visible;
        VoiceName.Text="Preparing local audio…";
        try
        {
            var result=await assistant.Queue.Submit(plan.Id,"speech.read",ticket=>
            {
                Registry.Require(plan,new(Available,privateSession,HandsFree:session));
                if (profile.Engine==Engine.Zira)
                    return Task.FromResult(speech.Read(text,profile,ticket,cancel.Token));
                return voiceWorker.Run(new(profile,text),ticket,cancel.Token,s=>Post(()=>
                {
                    if(mute==cancel) VoiceName.Text=s;
                }),audio.Play,reuse:session!=null && hands!=null);
            });
            VoiceName.Text=result.Message;
            return result.State==Outcome.Verified;
        }
        finally
        {
            mute=null;
            if(!exiting) SetState();
            if(hands==null) MuteButton.Visibility=Visibility.Collapsed;
        }
    }
}
