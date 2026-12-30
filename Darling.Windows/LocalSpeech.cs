using System.Runtime.InteropServices;
using Darling.Core;

namespace Darling.Windows;

// Only allow the built-in Zira preset for replies. Escape all content before adding the fixed pitch tag.
public sealed class LocalSpeech
{
    private const int Async = 1, Purge = 2, NotXml = 16;
    private static dynamic Create(string id) => Activator.CreateInstance(Type.GetTypeFromProgID(id,true)!)!;
    private static dynamic Voice(bool ziraOnly=false)
    {
        dynamic voice = Create("SAPI.SpVoice");
        dynamic tokens = voice.GetVoices();
        for (int i=0; i<tokens.Count; i++)
        {
            dynamic candidate = tokens.Item(i);
            string id = candidate.Id;
            if(ziraOnly && !id.EndsWith("ZIRA_11.0",StringComparison.OrdinalIgnoreCase)) continue;
            if (id.ToUpperInvariant() is
                @"HKEY_LOCAL_MACHINE\SOFTWARE\MICROSOFT\SPEECH\VOICES\TOKENS\TTS_MS_EN-US_ZIRA_11.0" or
                @"HKEY_LOCAL_MACHINE\SOFTWARE\MICROSOFT\SPEECH\VOICES\TOKENS\TTS_MS_EN-US_DAVID_11.0")
            {
                voice.Voice = candidate;
                return voice;
            }
        }
        throw new NotSupportedException("No supported offline desktop voice.");
    }

    internal static byte[] CommandFixture(string text)
    {
        dynamic voice = Voice();
        dynamic memory = Create("SAPI.SpMemoryStream");
        memory.Format.Type = 18; // SAFT16kHz16BitMono
        voice.AllowAudioOutputFormatChangesOnNextSet = false;
        voice.AudioOutputStream = memory;
        voice.Speak(text, NotXml);
        return Microphone.Wave((byte[])memory.GetData());
    }

    internal static (string Name,int Size) SynthesizeFixture()
    {
        dynamic voice = Voice();
        dynamic memory = Create("SAPI.SpMemoryStream");
        voice.AudioOutputStream = memory;
        voice.Speak("Darling. Local test.", NotXml);
        byte[] data = memory.GetData();
        return (voice.Voice.GetDescription(), data.Length);
    }

    public static string Description()
    {
        try { return (string)Voice().Voice.GetDescription(); }
        catch { return "Text only · supported desktop voice unavailable"; }
    }

    public Report Read(string reply, VoiceProfile profile, WorkQueue.Ticket ticket, CancellationToken mute)
    {
        if (reply.Any(c => c is >= 'ঀ' and <= '৿'))
            return new(Outcome.Skipped,"No verified Bengali voice. Text is still available.");
        try
        {
            dynamic voice = Voice(true);
            voice.Volume=profile.Volume;
            voice.Rate=(profile.Speed-100)/6;
            string safe=$"<pitch absmiddle=\"{profile.Pitch}\">{System.Security.SecurityElement.Escape(reply)}</pitch>";
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ticket.Token, mute);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            ticket.Dispatch(() =>
            {
                timeout.Token.ThrowIfCancellationRequested();
                voice.Speak(safe, Async | Purge | 8);
                return true;
            });
            while (!voice.WaitUntilDone(35))
            {
                if (!timeout.IsCancellationRequested) continue;
                voice.Speak("", Async | Purge | NotXml);
                return new(Outcome.Cancelled,"Speech interrupted.");
            }
            return new(Outcome.Verified,"Speech engine finished.");
        }
        catch (OperationCanceledException) { return new(Outcome.Cancelled,"Speech cancelled."); }
        catch (Exception) { return new(Outcome.Skipped,"Audio unavailable. Use the text reply."); }
    }
}
