using System.Text.RegularExpressions;

namespace Darling.Core;

public enum Personality { Professional, Caring, Playful, Romantic, Silent }
public enum Engine { Darling, Velvet, Lightweight, Zira, Text }
public sealed record Persona(Personality Mode = Personality.Caring, string Nickname = "")
{
    public Persona Validate()
    {
        if (!Enum.IsDefined(Mode) || Nickname is null || Nickname.Length>28 ||
            Nickname.Any(c=>!char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c) &&
                c is not ('-' or '\'') && c is not (>= 'ঀ' and <= '৿')) || Nickname.Any(char.IsControl))
            throw new InvalidDataException();
        return this;
    }

    private string Address => Nickname.Trim().Length==0 || Mode is Personality.Professional or Personality.Silent
        ? "" : ", " + Nickname.Trim();

    public string Sample(Script language)
    {
        string line = (language,Mode) switch
        {
            (Script.Bengali,Personality.Professional) => "আমি প্রস্তুত। আজ কোন কাজটি আগে করব?",
            (Script.Bengali,Personality.Playful) => $"এই যে{Address}! আজ কাজ আগে, নাকি একটু গল্প?",
            (Script.Bengali,Personality.Romantic) => $"কাছে এসো{Address}। আজ একটু সময় শুধু আমাদের হোক।",
            (Script.Bengali,_) => $"আমি আছি{Address}। ধীরে ধীরে শুরু করি।",
            (Script.Banglish,Personality.Professional) => "Ami ready. Kon kaj age korbo?",
            (Script.Banglish,Personality.Playful) => $"Hey{Address}! Kaj age, naki ektu golpo?",
            (Script.Banglish,Personality.Romantic) => $"Ektu kache esho{Address}. Let's take our time.",
            (Script.Banglish,_) => $"Ami achi{Address}. Take a breath. Shuru kori?",
            (_,Personality.Professional) => "I'm ready. Which task would you like to start with?",
            (_,Personality.Playful) => $"Well, hello{Address}. Work first, or shall I tempt you with a coffee break?",
            (_,Personality.Romantic) => $"Come a little closer{Address}. I like having a moment just for us.",
            _ => $"I'm here{Address}. Take a breath. We can start whenever you're ready."
        };
        return line;
    }

    public string Reply(Command command, Report result, Settings settings)
    {
        if (result.State!=Outcome.Verified || settings.ShortReplies ||
            Mode is Personality.Silent or Personality.Professional ||
            command.Intent is not (Intent.Time or Intent.Reminder or Intent.Study or Intent.Calculator))
            return result.Message;
        string phrase = Mode switch
        {
            Personality.Playful => command.Say(settings,"Look at us go","বাহ, দারুণ","Darun"),
            Personality.Romantic => command.Say(settings,"Just for you","শুধু তোমার জন্য","Shudhu tomar jonno"),
            _ => command.Say(settings,"Here you go","এই নাও","Ei nao")
        };
        return $"{phrase}{Address}. {result.Message}";
    }
}

public sealed record VoiceProfile(Engine Engine = Engine.Darling, int Pitch = 0, int Speed = 96, int Volume = 72,
    int Expression = 48, bool Whisper = false, bool AutoRead = false)
{
    public VoiceProfile Validate()
    {
        if (!Enum.IsDefined(Engine) || Pitch is < -4 or > 4 || Speed is < 75 or > 130 ||
            Volume is < 0 or > 100 || Expression is < 0 or > 100)
            throw new InvalidDataException();
        return this;
    }
}
public sealed record Pronunciation(string Word,string Say)
{
    public Pronunciation Validate()
    {
        if (string.IsNullOrWhiteSpace(Word) || string.IsNullOrWhiteSpace(Say) || Word.Contains(' ') || Word.Length>32 || Say.Length>50 ||
            (Word+Say).Any(c=>!(char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' or >= 'ঀ' and <= '৿')))
            throw new InvalidDataException();
        return this;
    }
}

public sealed record SpeechRequest(VoiceProfile Profile,string Text)
{
    // Fixed public phrases only. Never package microphone input or user text.
    public static readonly SpeechRequest DefaultCues=new(new(),"I'm here. Yes, I heard you. On it.");
}
public sealed record SpeechPart(bool Bengali,string Text);
public static partial class SpeechText
{
    private static readonly Dictionary<string,string> Banglish = new(StringComparer.OrdinalIgnoreCase)
    {
        ["khola"]="খোলা",["ache"]="আছে",["ami"]="আমি",["achi"]="আছি",["ekhon"]="এখন",["shuru"]="শুরু",["kori"]="করি",
        ["kon"]="কোন",["kaj"]="কাজ",["age"]="আগে",["korbo"]="করব",["naki"]="নাকি",
        ["ektu"]="একটু",["golpo"]="গল্প",["kache"]="কাছে",["esho"]="এসো",["bolo"]="বলো",
        ["mone"]="মনে",["koriye"]="করিয়ে",["debo"]="দেব",["darun"]="দারুণ",["ei"]="এই",
        ["nao"]="নাও",["tomar"]="তোমার",["jonno"]="জন্য",["shudhu"]="শুধু",["baje"]="বাজে",
        ["shona"]="সোনা",["bhalo"]="ভালো",["acho"]="আছো",["tumi"]="তুমি",["kemon"]="কেমন"
    };
    [GeneratedRegex(@"[\p{L}\p{M}\p{N}']+|[^\p{L}\p{M}\p{N}']+")]
    private static partial Regex Words();
    public static string Prepare(string input,Script script,IEnumerable<Pronunciation> rules)
    {
        var map = rules.Select(x=>x.Validate()).ToDictionary(r=>r.Word,r=>r.Say,StringComparer.OrdinalIgnoreCase);
        bool mixed = script==Script.Banglish || Words().Matches(input).Count(x=>Banglish.ContainsKey(x.Value))>=2;
        string text = Words().Replace(input,m=> map.TryGetValue(m.Value,out var value) ? value :
            mixed && Banglish.TryGetValue(m.Value,out var bn) ? bn : m.Value);
        return text.Replace("·",", ").Trim();
    }
    public static IEnumerable<string> Phrases(string text)
    {
        if(string.IsNullOrWhiteSpace(text) || text.Length>480) throw new InvalidDataException();
        int emitted=0;
        foreach(var sentence in Regex.Split(text,@"(?<=[.!?।])\s+"))
        {
            string remaining=sentence.Trim();
            while(remaining.Length>0)
            {
                int cut=remaining.Length;
                if(cut>90)
                {
                    cut=remaining.LastIndexOf(' ',89);
                    if(cut<=0) cut=90;
                }
                string phrase=remaining[..cut].Trim();
                remaining=remaining[cut..].Trim();
                if(!phrase.Any(char.IsLetterOrDigit)) continue;
                if(++emitted>12) throw new InvalidDataException();
                yield return phrase;
            }
        }
    }
    public static List<SpeechPart> Split(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length>480 || text.Contains('\0')) throw new InvalidDataException();
        List<SpeechPart> parts=[];
        foreach (Match m in Words().Matches(text))
        {
            bool bn = m.Value.Any(c=> c is >= 'ঀ' and <= '৿');
            if (!bn && !m.Value.Any(char.IsLetter) && parts.Count>0) bn=parts[^1].Bengali;
            if (parts.Count>0 && parts[^1].Bengali==bn && parts[^1].Text.Length+m.Length<175)
                parts[^1]=parts[^1] with {Text=parts[^1].Text+m.Value};
            else parts.Add(new(bn,m.Value));
        }
        if (parts.Count>24 || parts.Any(p=>p.Text.Length>200)) throw new InvalidDataException();
        return parts;
    }
}
