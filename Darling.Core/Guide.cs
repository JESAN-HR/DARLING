namespace Darling.Core;

// A finite set of destinations. Never resolve arbitrary names supplied by a model or window.
public sealed record Guide(string Page,string Control,string Hint,string? CalculatorButton=null)
{
    public static readonly IReadOnlyList<string> Buttons=Array.AsReadOnly(new[]
        {"Square root","Percent","Equals","Divide","Multiply","Plus","Minus","Backspace","Decimal"});

    public static Guide? Find(string request)
    {
        // Whisper can repeat an entire sentence. Only collapse identical guidance requests.
        // Do not apply this to app launches or other commands.
        var parts=request.Split(['.','!','?','।'],StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length>1 && parts.All(p=>p.Equals(parts[0],StringComparison.OrdinalIgnoreCase))) request=parts[0];
        string key=Router.Normalize(request.Replace(","," "));
        var original=key;
        foreach(var prefix in new[]{"show me where to change ","show me the ","show me ","where is the ","where is ","open ","go to "})
            if(key.StartsWith(prefix,StringComparison.Ordinal)) { key=key[prefix.Length..]; break; }
        if(original==key && key is not ("voice settings dekhao" or "ভয়েস সেটিংস দেখাও")) return null;
        foreach(string button in Buttons)
        {
            var label=button.ToLowerInvariant();
            if(key==$"{label} button in calculator" || key==$"{label} in calculator" || key==$"calculator {label} button")
                return new("Access","LocateButton","Keep Calculator visible beside me. Select Find once to allow one lookup.",button);
        }
        if(key.EndsWith(" control",StringComparison.Ordinal)) key=key[..^8];
        return key switch
        {
            "voice settings" or "voice settings dekhao" or "ভয়েস সেটিংস দেখাও" or "voice options"
                => new("Voice","VoiceSelect","Choose a voice here, then save it."),
            "voice speed" or "speed" or "speech speed" => new("Voice","VoiceSpeed","Use this slider and save the voice."),
            "volume" or "voice volume" => new("Voice","VoiceVolume","Adjust the voice volume here, then save it."),
            "pitch" or "voice pitch" => new("Voice","VoicePitch","Adjust the pitch here, then save it."),
            "personality" or "personality settings" => new("Voice","Tone","Choose a personality here, then save it."),
            "nickname" => new("Voice","Nickname","Set your nickname here and save the personality."),
            "hands-free" or "hands free" or "wake word" => new("Today","HandsSwitch","This switch controls hands-free listening."),
            "focus mode" => new("Today","FocusMode","Focus pauses speech and listening."),
            "language settings" or "reply language" => new("Memory","LanguageChoice","Choose a language, then save your preferences."),
            "emergency shortcut" or "stop shortcut" => new("Memory","StopKey","Choose the last key of the emergency shortcut here."),
            "opacity" or "glass opacity" => new("Today","Tint","Move this slider to change the glass opacity."),
            "performance" or "performance monitor" => new("Performance","","Here is the performance monitor."),
            "dashboard" or "today's dashboard" => new("Today","","Here is your dashboard."),
            "chat panel" => new("Chat","ReadChat","Here is the chat panel and the read-aloud switch."),
            "permissions" or "access settings" => new("Access","","Review or revoke temporary grants here."),
            "desktop control" or "desktop controls" or "screen sharing" => new("Desktop","PermitClicks","Choose the window to share. Only enable keys if you want me to press them."),
            "app access" or "voice launches" => new("Today","VoiceApps","Allow app launches before starting voice input."),
            _ => null
        };
    }
}
