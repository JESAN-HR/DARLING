using System.Diagnostics;
using System.IO;
using System.Media;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using Darling.Core;

namespace Darling.Windows;

public sealed class VoiceWorker
{
    private readonly string root;
    private string Executable=>Path.Combine(root,"Darling.Voice.exe");
    private string Checksums=>Path.Combine(root,"checksums.txt");
    public bool Installed=>File.Exists(Executable) && File.Exists(Checksums);
    public VoiceWorker() : this(Path.Combine(AppContext.BaseDirectory,"Voice")) { }
    internal VoiceWorker(string folder)=>root=folder;

    private void Verify(CancellationToken token)
    {
        DemoWorkspace.CheckLocal(root);
        var required=new HashSet<string>(["Darling.Voice.exe","Darling.Voice.dll","Darling.Core.dll","Microsoft.ML.OnnxRuntime.dll",
            "onnxruntime.dll","espeak-ng.dll","heart.bin","sarah.bin","kokoro.onnx","tokenizer.json"],StringComparer.OrdinalIgnoreCase);
        DemoWorkspace.CheckLocal(Checksums);
        foreach (string row in File.ReadLines(Checksums))
        {
            token.ThrowIfCancellationRequested();
            if (row.Length<=65 || row[64]!=' ') throw new InvalidDataException();
            string relative=row[65..];
            string file=Path.GetFullPath(Path.Combine(root,relative));
            if (!file.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
            DemoWorkspace.CheckLocal(file);
            using var stream=File.OpenRead(file);
            if(Convert.ToHexString(SHA256.HashData(stream))!=row[..64]) throw new InvalidDataException();
            required.Remove(relative);
        }
        if(required.Count!=0) throw new InvalidDataException();
    }

    public async Task<Report> Speak(SpeechRequest request,WorkQueue.Ticket ticket,CancellationToken mute,
        Action<string> status) => await Run(request,ticket,mute,status,Play);

    // Only a drained worker can be reused. Never use a shared listener or a network endpoint.
    private sealed record Idle(Process Process);
    private Idle? idle;
    private static void Close(Process process)
    {
        try
        {
            if(!process.HasExited)
            {
                try { process.StandardInput.Close(); } catch(IOException) {}
                process.StandardOutput.Close();
                if(!process.WaitForExit(150)) process.Kill();
            }
        }
        catch(InvalidOperationException) {}
        catch(System.ComponentModel.Win32Exception) {}
        finally {process.Dispose();}
    }
    public void Release()
    {
        if(Interlocked.Exchange(ref idle,null) is {} old) Close(old.Process);
    }
    private async Task Expire(Idle entry)
    {
        await Task.Delay(TimeSpan.FromSeconds(45));
        if(ReferenceEquals(Interlocked.CompareExchange(ref idle,null,entry),entry)) Close(entry.Process);
    }

    private static readonly string[] CueLines=SpeechText.Phrases(SpeechRequest.DefaultCues.Text).ToArray();

    public async Task<Report> Run(SpeechRequest request,WorkQueue.Ticket ticket,CancellationToken mute,
        Action<string> status, Func<byte[],CancellationToken,Task> sink,bool reuse=false)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ticket.Token,mute);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        var ct=timeout.Token;
        var sw=Stopwatch.StartNew();
        if (!Installed) return new(Outcome.Skipped,"Voice pack missing. Choose Zira or text.");
        reuse=reuse && request.Profile.Engine is Engine.Darling or Engine.Velvet && !request.Profile.Whisper;
        var prior=reuse ? Interlocked.Exchange(ref idle,null)?.Process : null;
        if(prior?.HasExited==true) {prior.Dispose();prior=null;}
        var worker=prior ?? new Process();
        if(prior==null) worker.StartInfo=new(Executable)
        {
            CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=root,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardInputEncoding=new UTF8Encoding(false)
        };
        bool started=prior!=null,parked=false;
        try
        {
            request.Profile.Validate();
            // A one-shot Talk turn can use the same verified phrases as hands-free.
            // Match the final pronunciation-adjusted text and all audible settings.
            int cue=Array.IndexOf(CueLines,request.Text);
            if(!reuse && cue>=0 && request.Profile with {AutoRead=false} == SpeechRequest.DefaultCues.Profile &&
                File.Exists(Path.Combine(root,"default-cues.pcm")))
            {
                var frames=new List<byte[]>();
                LoadCues(ticket,ct,frames);
                ct.ThrowIfCancellationRequested();
                long ready=sw.ElapsedMilliseconds;
                status($"Speaking · first audio {ready} ms");
                await ticket.Dispatch(()=>sink(frames[cue],ct));
                return new(Outcome.Verified,$"Speech complete · cached voice · first audio {ready} ms");
            }
            var parts=SpeechText.Split(request.Text);
            if(request.Profile.Engine is Engine.Darling or Engine.Velvet && !request.Profile.Whisper &&
                parts.Any(p=>!p.Bengali) && Diagnostics.FreeMemory()<3800UL*1048576)
                return new(Outcome.Skipped,"Low available RAM. Choose Lightweight or text.");
            if(!started)
            {
                worker.StartInfo.ArgumentList.Add("--3");
                if(reuse) worker.StartInfo.ArgumentList.Add("--session");
                Verify(ct);
                ct.ThrowIfCancellationRequested();
                started=ticket.Dispatch(worker.Start);
                if(!started) throw new IOException();
                _=worker.StandardError.BaseStream.CopyToAsync(Stream.Null);
            }
            ticket.Check();
            await worker.StandardInput.WriteLineAsync(JsonSerializer.Serialize(request).AsMemory(),ct);
            if(!reuse) worker.StandardInput.Close();
            var stream=worker.StandardOutput.BaseStream;
            int total=0;
            long first=0;
            int packets=0;
            var length=new byte[4];
            while(true)
            {
                await stream.ReadExactlyAsync(length,ct);
                int count=BitConverter.ToInt32(length);
                if(count==0) break;
                if(count<0 || count%2!=0 || count>2880000-total || ++packets>12) throw new InvalidDataException();
                var data=new byte[count];
                await stream.ReadExactlyAsync(data,ct);
                total+=count;
                if(packets==1)
                {
                    first=sw.ElapsedMilliseconds;
                    status($"Speaking · first audio {first} ms");
                }
                ct.ThrowIfCancellationRequested();
                await ticket.Dispatch(()=>sink(data,ct));
                if(request.Profile.Expression>0) await Task.Delay(50+request.Profile.Expression,ct);
            }
            if(total==0) throw new InvalidDataException();
            if(!reuse)
            {
                await worker.WaitForExitAsync(ct);
                if(worker.ExitCode!=0) throw new InvalidDataException();
            }
            else if(!worker.HasExited && Diagnostics.FreeMemory()>=4200UL*1048576)
            {
                ct.ThrowIfCancellationRequested();
                var entry=new Idle(worker);
                if(Interlocked.CompareExchange(ref idle,entry,null)==null)
                {
                    parked=true;
                    _=Expire(entry);
                }
            }
            return new(Outcome.Verified,$"Speech complete · first audio {first} ms · {total/48000d:F1} s generated");
        }
        catch(OperationCanceledException) { return new(Outcome.Cancelled,"Voice stopped or timed out."); }
        catch(Exception) { return new(Outcome.Failed,"Voice unavailable or incomplete. Check the pack and audio device. Text is still available."); }
        finally
        {
            if(!started) worker.Dispose();
            else if(!parked) Close(worker);
        }
    }

    public Task<Report> PrepareCue(SpeechRequest request,WorkQueue.Ticket ticket,CancellationToken token,List<byte[]> frames)
    {
        var file=Path.Combine(root,"default-cues.pcm");
        if(request with {Profile=request.Profile with {AutoRead=false}}==SpeechRequest.DefaultCues && File.Exists(file))
        {
            LoadCues(ticket,token,frames);
            return Task.FromResult(new Report(Outcome.Verified,"Default voice cues ready."));
        }
        return Run(request,ticket,token,_=>{},(data,_)=> { frames.Add(data); return Task.CompletedTask; },reuse:true);
    }

    private void LoadCues(WorkQueue.Ticket ticket,CancellationToken token,List<byte[]> frames)
    {
        var file=Path.Combine(root,"default-cues.pcm");
        ticket.Check();
        token.ThrowIfCancellationRequested();
        DemoWorkspace.CheckLocal(file);
        DemoWorkspace.CheckLocal(Checksums);
        using var input=File.OpenRead(file);
        if(input.Length is <100 or >1440000 || !File.ReadLines(Checksums).Contains(
            Convert.ToHexString(SHA256.HashData(input))+" default-cues.pcm")) throw new InvalidDataException();
        input.Position=0;
        using var reader=new BinaryReader(input);
        for(int i=0;i<CueLines.Length;i++)
        {
            int length=reader.ReadInt32();
            if(length is <100 or >480000 || length%2!=0 || length>input.Length-input.Position) throw new InvalidDataException();
            frames.Add(reader.ReadBytes(length));
        }
        if(input.Position!=input.Length) throw new InvalidDataException();
    }

    public static async Task Play(byte[] pcm,CancellationToken ct)
    {
        using var stream=new MemoryStream();
        using(var writer=new BinaryWriter(stream,Encoding.ASCII,true))
        {
            writer.Write("RIFF"u8); writer.Write(36+pcm.Length); writer.Write("WAVEfmt "u8);
            writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(24000); writer.Write(48000); writer.Write((short)2); writer.Write((short)16);
            writer.Write("data"u8); writer.Write(pcm.Length); writer.Write(pcm);
        }
        stream.Position=0;
        using var sound=new SoundPlayer(stream);
        sound.Load();
        ct.ThrowIfCancellationRequested();
        sound.Play();
        using var interrupt=ct.Register(sound.Stop);
        try { await Task.Delay((int)Math.Ceiling(pcm.Length/48d)+60,ct); }
        finally { sound.Stop(); }
    }
}
