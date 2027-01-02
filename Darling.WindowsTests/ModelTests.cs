using System.Diagnostics;
using System.IO;
using Darling.Core;
using Darling.Windows;

namespace Darling.WindowsTests;
internal static partial class Program
{
    private static async Task ModelTests(string[] args)
    {
        var local=new LocalInference(Path.GetFullPath(args.Contains("--compare")?"artifacts/Compare":"artifacts/Darling"));
        var queue=new WorkQueue();
        if(args.Contains("--brain"))
        {
            foreach(var (name,engine) in new[]{("Quick",local.FastPack()),("Standard",local),("Deep",local.DeepPack())})
            {
                if(!engine.HasChat) continue;
                var brain=new Conversation();
                foreach(var question in new[]{"I have three apples and eat one. How many apples remain?",
                    "What fruit was I talking about?", "What is the opposite of cold?"})
                {
                    var timer=Stopwatch.StartNew();
                    var result=await queue.Submit(Guid.NewGuid(),"chat.reply",
                        t=>engine.Answer(brain.Prompt(question,new(),new(),true),t,brief:true));
                    var reply=Conversation.WithoutEcho(question,result.Message);
                    Console.WriteLine($"{name} · {timer.ElapsedMilliseconds} ms · {result.State} · {question} → {reply ?? "[echo]"}");
                    if(result.State==Outcome.Verified && reply!=null) brain.Remember(question,reply);
                }
            }
            return;
        }
        if(args.Contains("--timings"))
        {
            foreach(string phrase in new[]{"Can you hear me?", "Show me voice settings.", "What is the capital of France?", "Click seven.", "Type hello world."})
            {
                byte[] bytes=LocalSpeech.CommandFixture(phrase);
                foreach(var entry in new[]{(local,"Auto","Base"),(local,"English","Base")})
                {
                    var sw=Stopwatch.StartNew();
                    var answer=await queue.Submit(Guid.NewGuid(),"mic.once",t=>entry.Item1.Transcribe(bytes,entry.Item2,t));
                    Console.WriteLine($"{entry.Item3} {entry.Item2} {sw.ElapsedMilliseconds} ms · {answer.Message}");
                }
            }
            return;
        }
        var missing=new LocalInference(Path.GetFullPath("artifacts/NoModelFixture"));
        Check((await queue.Submit(Guid.NewGuid(),"chat.reply",t=>missing.Answer("fixture",t))).State==Outcome.Skipped,
            "missing chat pack does not execute");
        Check((await queue.Submit(Guid.NewGuid(),"mic.once",t=>missing.Transcribe([],"Auto",t))).State==Outcome.Skipped,
            "missing speech pack stays text only");
        Check(local.HasHearing,"speech pack available");
        var silence=new Microphone.Silence();
        for(int i=0;i<30;i++) silence.Read(new byte[1600]);
        Check(!silence.Heard,"reject silence");
        for(int i=0;i<5;i++) silence.Read(Enumerable.Repeat((byte)40,1600).ToArray());
        for(int i=0;i<22;i++) silence.Read(new byte[1600]);
        Check(silence.Done,"end after silence");
        var audio=LocalSpeech.CommandFixture("What time is it?");
        var watch=Stopwatch.StartNew();
        var heard=await queue.Submit(Guid.NewGuid(),"mic.once",t=>local.Transcribe(audio,"Auto",t));
        Console.WriteLine($"Speech {watch.ElapsedMilliseconds} ms · {heard.State} · {heard.Message}");
        Check(heard.State==Outcome.Verified && Router.Parse(heard.Message).Intent==Intent.Time,"synthetic voice recognized as a clock question");
        if(args.Contains("--greetings"))
        {
            foreach(string phrase in new[]{"Hey Darling!", "Can you hear me?"})
            {
                var sample=LocalSpeech.CommandFixture(phrase);
                var transcript=await queue.Submit(Guid.NewGuid(),"mic.once",t=>local.Transcribe(sample,"Auto",t));
                Console.WriteLine($"Synthetic greeting · {phrase} → {transcript.Message}");
                Check(transcript.State==Outcome.Verified &&
                    Conversation.DirectReply(transcript.Message,new(),new(),true,true)!=null,
                    "greeting transcript recognized");
            }
        }
        if(args.Contains("--recognition-only"))return;
        Check(local.HasChat,"Qwen pack available");
        var context=new Conversation();
        foreach(string question in new[]{"My favorite flower is a sunflower. What is two plus three? Answer with the digit.",
                                         "What is my favorite flower? Answer in one word."})
        {
            watch.Restart();
            long first=0;
            var prompt=context.Prompt(question,new(),new());
            var answer=await queue.Submit(Guid.NewGuid(),"chat.reply",t=>local.Answer(prompt,t,_=> {if(first==0)first=watch.ElapsedMilliseconds;}));
            Console.WriteLine($"Chat {watch.ElapsedMilliseconds} ms · first update {first} ms · {answer.State} · {answer.Message}");
            Check(answer.State==Outcome.Verified && answer.Message.Contains(question.StartsWith("My") ? "5":"sunflower",StringComparison.OrdinalIgnoreCase),
                "local response to a synthetic question");
            context.Remember(question,answer.Message);
        }
        var running=queue.Submit(Guid.NewGuid(),"chat.reply",t=>local.Answer(context.Prompt("Tell me a story.",new(),new()),t));
        await Task.Delay(400);
        queue.Cancel(true);
        Check((await running).State==Outcome.Cancelled,"Stop interrupts chat worker");
    }
}
