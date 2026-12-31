using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Darling.Windows;
using Darling.Core;

namespace Darling.WindowsTests;
internal static partial class Program
{
    private static void TestKeyword()
    {
        using var process=Process.GetCurrentProcess();
        long initial=process.PrivateMemorySize64;
        using var detector=new WakeSpotter(Path.GetFullPath("artifacts/Darling/Wake"));
        int hits=0;
        int falseWakes=0;
        foreach(string phrase in new[]{"Hey Darling!","Hey, Darling.","Hey David","Hello world","What time is it?","Hey there","Darling","Can you hear me?","Open calculator",""})
        {
            detector.Reset();
            byte[] wave=phrase.Length==0 ? new byte[32044] : LocalSpeech.CommandFixture(phrase);
            byte[] input=new byte[wave.Length+48000];
            wave.AsSpan(44).CopyTo(input.AsSpan(8000));
            bool detected=false;
            var watch=Stopwatch.StartNew();
            int pos=0;
            for(;pos+1600<=input.Length;pos+=1600)
            {
                if(detector.Accept(MemoryMarshal.Cast<byte,short>(input.AsSpan(pos,1600))))
                {detected=true; break;}
            }
            Console.WriteLine($"Wake = {detected} · {phrase} · {(pos+1600)/32} ms audio, {watch.ElapsedMilliseconds} ms processing");
            if(phrase is "Hey Darling!" or "Hey, Darling.") hits+=detected ? 1 : 0;
            else if(detected) falseWakes++;
        }
        Check(hits==2 && falseWakes==0,"wake phrase and synthetic negatives");
        detector.Reset();
        var engine=new LocalInference(Path.GetFullPath("artifacts/Darling"));
        var queue=new WorkQueue();
        foreach(var request in new[]{"open Chrome browser","open calculator","open Paint"})
        {
            detector.Reset();
            var wave=LocalSpeech.CommandFixture("Hey Darling, "+request+".");
            var input=new byte[wave.Length+120000];
            wave.AsSpan(44).CopyTo(input.AsSpan(80000));
            using var buffer=new Microphone.WakeBuffer(detector);
            for(int i=0;i+1600<=input.Length;i+=1600)
                if(buffer.Feed(input.AsSpan(i,1600).ToArray(),1600)) break;
            var data=buffer.Finish();
            Console.WriteLine($"{request} · combined audio {data?.Length/32} ms");
            Check(data is { Length:>44 },"wake captures following words");
            var time=Stopwatch.StartNew();
            var result=queue.Submit(Guid.NewGuid(),"mic.wake",t=>engine.Transcribe(data!,"Auto",t)).Result;
            Console.WriteLine($"Decoded in {time.ElapsedMilliseconds} ms · {result.Message}");
            var parsed=Destination.Parse(HandsFree.CommandText(result.Message,true));
            Check(parsed!=null && parsed==Destination.Parse(request),"combined command matches requested app");
        }
        detector.Reset();
        var frame=new short[800];
        var cpu=process.TotalProcessorTime;
        var elapsed=Stopwatch.StartNew();
        for(int i=0;i<1200;i++)
            if(detector.Accept(frame)) throw new InvalidDataException("False wake on silence");
        process.Refresh();
        Console.WriteLine($"60s synthetic silence · {elapsed.ElapsedMilliseconds} ms processing, {(process.TotalProcessorTime-cpu).TotalMilliseconds:F0} ms CPU, {(process.PrivateMemorySize64-initial)/1048576} MiB harness private change including fixtures");
    }
}
