using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Darling.Core;
using Microsoft.Win32.SafeHandles;

namespace Darling.Windows;

// Workers live for a single request. Neither model receives tools, an account, or a network endpoint.
public sealed class LocalInference
{
    private readonly string root;
    private readonly Dictionary<string,(string Digest,long Length,DateTime Modified)> verified = new();
    private string Chat => Path.Combine(root,"Chat");
    private string Hearing => Path.Combine(root,"Hearing");
    public LocalInference() : this(AppContext.BaseDirectory) { }
    // A fixture can impose a lower ceiling, never bypass the host RAM check.
    private readonly ulong memoryCeilingMiB;
    internal LocalInference(string folder,ulong memoryCeilingMiB=ulong.MaxValue)
    {
        root=folder;
        this.memoryCeilingMiB=memoryCeilingMiB;
    }
    public LocalInference FastPack() => new(Path.Combine(root,"Quick"),memoryCeilingMiB);
    public LocalInference DeepPack() => new(Path.Combine(root,"Deep"));
    public bool HasChat => Present(Chat,"llama-completion.exe","qwen.gguf");
    public bool Light => HasChat && new FileInfo(Path.Combine(Chat,"qwen.gguf")).Length==1107409472;
    internal ulong ChatMemoryMiB => new FileInfo(Path.Combine(Chat,"qwen.gguf")).Length switch
    {
        396705472 or 1107409472 => 4500, // Quick 0.6B and standard 1.7B
        _ => 5700 // 4B and unknown packs
    };
    public bool HasHearing => Present(Hearing,"whisper-cli.exe","speech.bin");
    private static bool Present(string directory, string exe, string model) =>
        new[]{exe,model,"checksums.txt"}.All(name=>File.Exists(Path.Combine(directory,name)));

    [DllImport("kernel32.dll", SetLastError=true)]
    private static extern bool GetNamedPipeClientProcessId(SafePipeHandle handle, out uint id);

    private async Task Verify(string folder, string executable, string model, CancellationToken token)
    {
        DemoWorkspace.CheckLocal(folder);
        string inventory = Path.Combine(folder,"checksums.txt");
        DemoWorkspace.CheckLocal(inventory);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in File.ReadLines(inventory))
        {
            token.ThrowIfCancellationRequested();
            if (row.Length <= 65 || row[64]!=' ') throw new InvalidDataException();
            string name=row[65..];
            if(name!=Path.GetFileName(name) || name.Contains(':') || !names.Add(name)) throw new InvalidDataException();
            string path=Path.Combine(folder,name);
            DemoWorkspace.CheckLocal(path);
            var file=new FileInfo(path);
            var stamp=(row[..64],file.Length,file.LastWriteTimeUtc);
            if (name==model && verified.TryGetValue(path,out var old) && stamp==old) continue;
            using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,1024*1024,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            if(Convert.ToHexString(await SHA256.HashDataAsync(input,token))!=row[..64]) throw new InvalidDataException();
            if(name==model) verified[path]=stamp;
        }
        if(!names.Contains(executable) || !names.Contains(model) || !names.Contains("ggml.dll") ||
           !names.Contains(folder==Chat ? "llama.dll" : "whisper.dll") ||
           Directory.EnumerateFiles(folder,"*.dll").Any(p=>!names.Contains(Path.GetFileName(p))))
            throw new InvalidDataException();
    }

    public Task<Report> Answer(string prompt, WorkQueue.Ticket ticket, Action<string>? progress=null,bool brief=false) =>
        Run(prompt, null, "auto", ticket, progress,brief);

    public Task<Report> Transcribe(byte[] wave, string language, WorkQueue.Ticket ticket) =>
        Run(null, wave, language switch { "English"=>"en", "বাংলা"=>"bn", _=>"auto" }, ticket, null);

    private async Task<Report> Run(string? prompt, byte[]? wave, string language, WorkQueue.Ticket ticket, Action<string>? progress,bool brief=false)
    {
        bool chat=prompt!=null;
        string folder=chat?Chat:Hearing;
        string executable=chat?"llama-completion.exe":"whisper-cli.exe";
        string model=chat?"qwen.gguf":"speech.bin";
        if (!(chat?HasChat:HasHearing)) return new(Outcome.Skipped,chat ?
            "Offline chat pack missing. Try a command from Today or install the Chat pack." :
            "Offline speech input pack missing. Type a command or install the Hearing pack.");
        if (Math.Min(Diagnostics.FreeMemory()/1048576UL,memoryCeilingMiB) < (chat ? ChatMemoryMiB : 4100UL))
            return new(Outcome.Skipped,"Low available memory. Close a heavy app or use a typed command.");
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ticket.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(chat ? 120 : 45));
        var token=timeout.Token;
        using var worker=new Process();
        var info=worker.StartInfo=new ProcessStartInfo(Path.Combine(folder,executable))
        {
            WorkingDirectory=folder,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=new UTF8Encoding(false,true)
        };
        // Do not inherit API keys, backend overrides, logging or remote model settings.
        info.Environment.Clear();
        foreach (string key in new[]{"SystemRoot","TEMP","TMP","USERPROFILE","LOCALAPPDATA"})
            info.Environment[key]=Environment.GetEnvironmentVariable(key);
        info.Environment["PATH"]=Environment.SystemDirectory;
        info.Environment["OMP_NUM_THREADS"]="3";
        string name="darling-"+Guid.NewGuid().ToString("N");
        string[] args=chat ?
            ["-m",model,"--offline","-ngl","0","-t","3","-tb","3","-c","2048","-n",brief?"48":"144","--temp","0.25",
             "--top-p","0.8","--top-k","20","--no-warmup","--no-display-prompt","--no-escape","--no-conversation",
             "--simple-io","--color","off","-f",@"\\.\pipe\"+name] :
            ["-m",model,"-ng","-t","3","-bs","1","-bo","1","-nf","-ac",Math.Clamp(wave!.Length/640+100,256,800).ToString(),
             "-l",language,"-otxt","-of","-","-np","-nt","-f","-"];
        foreach(var arg in args) info.ArgumentList.Add(arg);
        bool started=false;
        void End()
        {
            try { if(started && !worker.HasExited) worker.Kill(); }
            catch(InvalidOperationException) { }
            catch(System.ComponentModel.Win32Exception) { }
        }
        try
        {
            await Verify(folder,executable,model,token);
            token.ThrowIfCancellationRequested();
            using var pipe=chat ? new NamedPipeServerStream(name,PipeDirection.Out,1,PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly) : null;
            started=ticket.Dispatch(worker.Start);
            if(!started) throw new IOException();
            using var cancel=token.Register(End);
            var errors=worker.StandardError.BaseStream.CopyToAsync(Stream.Null,token);
            var exit=worker.WaitForExitAsync(token);
            if (pipe!=null)
            {
                worker.StandardInput.Close();
                var connect=pipe.WaitForConnectionAsync(token);
                if(await Task.WhenAny(connect,exit)!=connect) throw new IOException();
                await connect;
                if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out uint pid) || pid!=worker.Id)
                    throw new InvalidDataException();
                byte[] bytes=Encoding.UTF8.GetBytes(prompt!);
                try { await pipe.WriteAsync(bytes,token); }
                finally { Array.Clear(bytes); }
                pipe.Close();
            }
            else
            {
                await worker.StandardInput.BaseStream.WriteAsync(wave!,token);
                worker.StandardInput.Close();
            }
            var buffer=new char[512];
            var output=new StringBuilder();
            var update=Stopwatch.StartNew();
            int n;
            while((n=await worker.StandardOutput.ReadAsync(buffer.AsMemory(),token))>0)
            {
                output.Append(buffer,0,n);
                if(output.Length>4096) throw new InvalidDataException();
                if(progress!=null && update.ElapsedMilliseconds>125)
                {
                    progress(output.ToString().Replace("[end of text]","").Trim());
                    update.Restart();
                }
            }
            await Task.WhenAll(exit,errors);
            token.ThrowIfCancellationRequested();
            ticket.Check();
            string reply=output.ToString().Replace("[end of text]","").Trim();
            if(worker.ExitCode!=0 || reply.Length==0 || reply.Contains("<|im_") || reply.Contains("<think>"))
                return new(Outcome.Failed,chat?"No complete reply. Try a shorter message.":"No clear speech. Try Talk again.");
            if(!chat)
            {
                reply=string.Join(' ',reply.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));
                if(reply.Length>512 || reply.Any(char.IsControl) || reply.StartsWith('[') || reply.StartsWith('('))
                    return new(Outcome.Skipped,"No clear short command. Try Talk again.");
            }
            return new(Outcome.Verified,reply);
        }
        catch(Exception) when (token.IsCancellationRequested)
        {
            return new(Outcome.Cancelled,ticket.Token.IsCancellationRequested?"Cancelled.":"Local model timed out. Try a shorter request.");
        }
        catch(Exception) { return new(Outcome.Failed,chat?"Check the local Chat pack and retry.":"Check the local Hearing pack and retry."); }
        finally { End(); }
    }
}
