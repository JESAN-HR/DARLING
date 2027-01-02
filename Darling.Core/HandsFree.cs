using System.Text.RegularExpressions;

namespace Darling.Core;

public enum VoiceRoute { Reply, Clock, Review, Standby, End, Stop, Launch, Guide, Desktop, Destination, ClarifyApp }

public static class HandsFree
{
    // The full answer is kept in Chat. Avoid reading a long response aloud.
    public static string SpokenSummary(string text)
    {
        int end=Math.Min(text.Length,160);
        for(int i=0;i<end;i++)
            if(text[i] is '.' or '?' or '!' or '।' && (i+1==text.Length || char.IsWhiteSpace(text[i+1])))
                return text[..(i+1)];
        if(text.Length<=end) return text;
        int space=text.LastIndexOf(' ',end-1);
        if(space>0) end=space;
        if(char.IsHighSurrogate(text[end-1])) end--;
        return text[..end]+"…";
    }

    // Strip only a leading salutation. Never execute text preceding a wake word.
    public static string CommandText(string transcript,bool requireWake=false)
    {
        var match=Regex.Match(transcript.Trim(),
            @"^(?:hey|hi|hello|okay|ok)[,!.?…:।\s\-–—]+darlin(?:g|['’])?(?:[,!.?…:।\s\-–—]+|$)",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        return match.Success ? transcript.Trim()[match.Length..].Trim() : requireWake ? "" : transcript.Trim();
    }

    // Only use this entry point for mic audio. A combined turn has already passed
    // the keyword detector. Never search through other speech for a nested command.
    public static string VoiceText(string transcript,bool combined=false)
    {
        var text=transcript.Trim();
        if(text.Length>512) return "";
        var question=CommandText(text,combined);
        if(combined && question.Length==0)
        {
            // Whisper may lose the first syllable of an already detected wake.
            var clipped=Regex.Match(text,@"^(?:(?:a|ay|hey)[,.\s]+)?darlin(?:g|['’])?[,!.?…:।\s\-–—]+(.+)$",
                RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            if(clipped.Success) question=clipped.Groups[1].Value;
        }
        if(question.Length==0) return "";
        question=CommandText(question);
        // An identical repeated request is one launch, never two. Reject mixed
        // clauses, negation and websites. Leave dictation and conversation alone.
        var halves=Regex.Match(question,@"^((?:open|launch|start) [\p{L}\p{M}\d +#_-]+?)[,!?.।\s]+(?:hey[, ]+darling[,!.?\s]+)?\1[.!?।]*$",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        if(halves.Success && Destination.Requests(halves.Groups[1].Value) is [{Web:false}])
            return halves.Groups[1].Value;
        return question;
    }

    // Intent recognition alone does not grant authority.
    public static VoiceRoute Route(string transcript,bool allowApps=false)
    {
        transcript=CommandText(transcript);
        string key=Router.Normalize(transcript.Replace(",", " "));
        if (key is "go to sleep" or "that's all" or "goodbye" or "bye darling" or "ঘুমিয়ে পড়ো" or "ghumiye poro")
            return VoiceRoute.Standby;
        if (key is "mute" or "stop listening" or "turn off the microphone" or "mic off" or "মাইক বন্ধ করো" or "mic bondho koro")
            return VoiceRoute.End;
        if(DesktopRequest.Parse(transcript)!=null) return VoiceRoute.Desktop;
        if(Guide.Find(transcript)!=null) return VoiceRoute.Guide;
        return Router.Parse(transcript).Intent switch
        {
            Intent.Stop=>VoiceRoute.Stop,
            Intent.Time=>VoiceRoute.Clock,
            Intent.Calculator or Intent.Notepad when allowApps=>VoiceRoute.Launch,
            Intent.Unknown when Destination.Requests(transcript).Length>0=>VoiceRoute.Destination,
            Intent.Unknown when Destination.LaunchAttempt(transcript)=>VoiceRoute.ClarifyApp,
            Intent.Unknown=>VoiceRoute.Reply,
            _=>VoiceRoute.Review
        };
    }

    public static string? CheckIn(string question,Settings prefs)
    {
        string key=Router.Normalize(question.Replace(",", " "));
        if (key is not ("can you hear me" or "are you listening" or "can you hear me darling" or
            "hey darling can you hear me" or "শুনতে পাচ্ছ" or "তুমি কি আমাকে শুনতে পাচ্ছ" or "shunte paccho")) return null;
        var command=new Command(Intent.Unknown,key.Any(c=>c is >= 'ঀ' and <= '৿')? Script.Bengali:
            key=="shunte paccho"?Script.Banglish:Script.English);
        return command.Say(prefs,"Yes, I heard you.","হ্যাঁ, শুনতে পেয়েছি।","Haan, shunte peyechi.");
    }
}
