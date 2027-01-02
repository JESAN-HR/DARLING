using Darling.Core;
using Darling.Windows;
using System.IO;
using System.Diagnostics;

namespace Darling.WindowsTests;

internal static partial class Program
{
    // Explicit one-time test only. No actions, no printed transcript and no recording on disk.
    private static async Task<int> MicCheck(bool compare)
    {
        string root=Path.GetFullPath("artifacts/Darling");
        var models=new LocalInference(root);
        var queue=new WorkQueue();
        using var detector=new WakeSpotter(Path.Combine(root,"Wake"));
        using var time=new CancellationTokenSource(TimeSpan.FromSeconds(35));
        byte[]? audio=null;
        try
        {
            var grant=Guid.NewGuid();
            var plan=Plan.Create(Source.Typed,new WakeStep(grant));
            Registry.Require(plan,new(true,false,HandsFree:grant));
            Console.WriteLine("Listening for Hey Darling, open Chrome. Local test only.");
            var meter=new Microphone.InputMeter();
            if(compare)
            {
                var captured=await queue.Submit(plan.Id,"mic.wake",ticket=>
                {
                    audio=Microphone.Capture(ticket,time.Token,true);
                    return Task.FromResult(new Report(Outcome.Verified,"Input closed."));
                });
                if(captured.State!=Outcome.Verified || audio==null) {Console.WriteLine("No clear audio captured.");return 8;}
                using var stream=new Microphone.WakeBuffer(detector);
                byte[] frame=new byte[1600];
                for(int i=44;i<audio.Length+32000;i+=1600)
                {
                    Array.Clear(frame);
                    if(i<audio.Length) Array.Copy(audio,i,frame,0,Math.Min(1600,audio.Length-i));
                    if(stream.Feed(frame,1600)) break;
                }
                Array.Clear(frame);
                var wake=stream.Finish();
                Console.WriteLine($"Mic closed. Keyword hit {wake!=null}, continuation {wake?.Length>44}.");
                if(wake!=null) Array.Clear(wake);
            }
            else
            {
                try {audio=Microphone.WaitForWake(detector,time.Token,meter);}
                finally {Console.WriteLine($"Mic closed · {meter.Frames} frames · peak RMS {meter.Peak}");}
            }
            if(audio is not {Length:>44}) {Console.WriteLine("Wake detected without a following request.");return 2;}
            if(!compare) Console.WriteLine("Detected keyword and following speech.");
            var start=Stopwatch.StartNew();
            var heard=await queue.Submit(plan.Id,"mic.wake",ticket=>models.Transcribe(audio,"English",ticket));
            if(heard.State!=Outcome.Verified) {Console.WriteLine("Transcription failed.");return 3;}
            var phrase=HandsFree.VoiceText(heard.Message,true);
            Console.WriteLine($"Wake prefix parsed: {phrase.Length>0}. Route: {HandsFree.Route(phrase,true)}. " +
                $"Open verb: {System.Text.RegularExpressions.Regex.IsMatch(heard.Message,@"\bopen\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase)}. " +
                $"Chrome name: {System.Text.RegularExpressions.Regex.IsMatch(heard.Message,@"\bc[h]?rome\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase)}.");
            var items=Destination.Requests(phrase);
            if(HandsFree.Route(phrase,true)!=VoiceRoute.Destination || items is not [{Web:false} app] ||
                Destination.Canonical(app.Name)!="google chrome")
            {Console.WriteLine("No match for combined Chrome request. Transcript discarded.");return 4;}
            var match=await queue.Submit(Guid.NewGuid(),"app.registered",ticket=>AppSearch.FindAsync(app.Name,ticket,true));
            if(match.State!=Outcome.Verified || match.Message!="Google Chrome") return 5;
            Console.WriteLine($"PASS actual microphone, speech decoding and Chrome lookup in {start.ElapsedMilliseconds} ms after capture.");
            return 0;
        }
        catch(OperationCanceledException) {Console.WriteLine("Timed out without a complete wake request.");return 6;}
        catch(IOException){Console.WriteLine("Default microphone unavailable.");return 7;}
        finally {if(audio!=null) Array.Clear(audio);}
    }
}
