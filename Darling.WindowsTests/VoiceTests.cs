using System.Diagnostics;
using System.IO;
using Darling.Core;
using Darling.Windows;

namespace Darling.WindowsTests;

internal static partial class Program
{
    private static async Task RunWorker(DataPaths paths)
    {
        using(var store=new LocalStore(paths))
        {
            store.SaveVoice(new(Engine.Velvet,1,101,75,47));
            store.SavePersona(new(Personality.Romantic,"Shona"));
            store.SavePronunciations([new("Study","স্টাডি")]);
        }
        using(var store=new LocalStore(paths))
        {
            Check(store.Voice.Engine==Engine.Velvet && store.Voice.Expression==47 &&
                store.Personality.Nickname=="Shona" && store.Pronunciations[0].Say=="স্টাডি","protected voice restart");
            store.ClearRecords();
        }
        var worker=new VoiceWorker(Path.GetFullPath("artifacts/Darling/Voice"));
        Check(worker.Installed,"pack located");
        var queue=new WorkQueue();
        async Task Verify(VoiceProfile profile,string text)
        {
            int frames=0;
            var watch=Stopwatch.StartNew();
            var report=await queue.Submit(Guid.NewGuid(),"speech.read",t=>
                worker.Run(new(profile,text),t,CancellationToken.None,Console.WriteLine,(data,ct)=>
                {
                    if(data.Length>100 && data.Any(b=>b!=0)) frames++;
                    return Task.CompletedTask;
                }));
            Console.WriteLine($"{report.Message} · wall {watch.ElapsedMilliseconds} ms");
            Check(report.State==Outcome.Verified && frames==SpeechText.Phrases(text).Count(),"private PCM pipe and non-silent phrases");
        }
        try
        {
            for(int i=0;i<2;i++)
            {
                var reply=await queue.Submit(Guid.NewGuid(),"speech.read",t=>
                    worker.Run(new(new(),"That sounds like a good idea."),t,CancellationToken.None,
                        _=>{},(data,ct)=>Task.CompletedTask,reuse:true));
                Console.WriteLine($"Neural pass {i+1} · {reply.Message}");
                Check(reply.State==Outcome.Verified,"warm conversation worker");
            }
        }
        finally {worker.Release();}
        await Verify(new(Engine.Lightweight),"আমি আছি।");
        await Verify(new(Whisper:true),"I'm here. আমি আছি।");
        await Verify(new(),"I'm here. Take a breath.");
        var cancelled=new CancellationTokenSource();
        var job=queue.Submit(Guid.NewGuid(),"speech.read", t=>worker.Run(new(new(),"Let us begin."),t,cancelled.Token,
            _=>{},(_,_)=>throw new Exception("Late audio")));
        await Task.Delay(350);
        cancelled.Cancel();
        Check((await job).State==Outcome.Cancelled,"interrupt owned neural worker during startup");
        var missing=new VoiceWorker(Path.Combine(paths.Root,"Missing"));
        var denied=await queue.Submit(Guid.NewGuid(),"speech.read",t=>missing.Run(new(new(),"Test"),t,default,_=>{},(_,_)=>throw new Exception()));
        Check(denied.State==Outcome.Skipped,"missing pack stays text only");
    }
}
