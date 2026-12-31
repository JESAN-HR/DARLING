using System.Diagnostics;
using System.Text.RegularExpressions;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Darling.Core;
using Microsoft.Win32.SafeHandles;

namespace Darling.Windows;

// A single current-user pipe is created only by the Connect Chrome button.
public sealed class TabBridge : IDisposable
{
    public const string Extension="chrome-extension://dmpoajpndcabmeaoanjmdkogmhpnjkod/";
    private const string Pipe="Darling.Tab.v1";
    private readonly CancellationTokenSource stop=new(TimeSpan.FromMinutes(5));
    private readonly object gate=new();
    private Snapshot? latest;
    private DesktopRequest? pending;
    private long received;
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web)
        {UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,PropertyNameCaseInsensitive=false,NumberHandling=JsonNumberHandling.Strict,AllowDuplicateProperties=false,MaxDepth=4};
    private sealed record Snapshot(string Session,int Tab,string Document,string Origin,int Seq,bool Active,string[] Labels);
    [DllImport("kernel32.dll")] private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe,out int pid);
    [DllImport("kernel32.dll")] private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out int pid);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd,out int pid);
    private static bool ChromeForeground()
    {
        GetWindowThreadProcessId(GetForegroundWindow(),out int pid);
        using var p=Process.GetProcessById(pid);
        return p.ProcessName.Equals("chrome",StringComparison.OrdinalIgnoreCase);
    }
    private static void Peer(int pid)
    {
        using var process=Process.GetProcessById(pid);
        if(!string.Equals(process.MainModule?.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException();
    }
    private static async Task<byte[]> Read(Stream input,CancellationToken token)
    {
        var length=new byte[4];
        await input.ReadExactlyAsync(length,token);
        int count=BitConverter.ToInt32(length);
        if(count is <2 or >16384) throw new InvalidDataException();
        var data=new byte[count];
        await input.ReadExactlyAsync(data,token);
        return data;
    }
    private static async Task Write(Stream output,byte[] data,CancellationToken token)
    {
        await output.WriteAsync(BitConverter.GetBytes(data.Length),token);
        await output.WriteAsync(data,token);
        await output.FlushAsync(token);
    }

    public static async Task Host()
    {
        using var ttl=new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var token=ttl.Token;
        using var client=new NamedPipeClientStream(".",Pipe,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
        await client.ConnectAsync(2000,token);
        if(!GetNamedPipeServerProcessId(client.SafePipeHandle,out int pid)) return;
        Peer(pid);
        using var input=Console.OpenStandardInput();
        using var output=Console.OpenStandardOutput();
        while(!token.IsCancellationRequested)
        {
            await Write(client,await Read(input,token),token);
            await Write(output,await Read(client,token),token);
        }
    }

    public async Task Listen(Action<string> changed)
    {
        var token=stop.Token;
        using var server=new NamedPipeServerStream(Pipe,PipeDirection.InOut,1,PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly|PipeOptions.FirstPipeInstance);
        await server.WaitForConnectionAsync(token);
        if(!GetNamedPipeClientProcessId(server.SafePipeHandle,out int pid)) throw new InvalidDataException();
        Peer(pid);
        while(!token.IsCancellationRequested)
        {
            var data=await Read(server,token);
            var reply=Exchange(data,ChromeForeground(),out string status);
            token.ThrowIfCancellationRequested();
            await Write(server,reply,token);
            changed(status);
        }
    }

    internal byte[] Exchange(byte[] data,bool foreground,out string status)
    {
        using var json=JsonDocument.Parse(data,new JsonDocumentOptions{MaxDepth=4,AllowDuplicateProperties=false});
        if(json.RootElement.ValueKind!=JsonValueKind.Object || json.RootElement.EnumerateObject().Count()!=7)
            throw new InvalidDataException();
        var s=JsonSerializer.Deserialize<Snapshot>(data,Json) ?? throw new InvalidDataException();
        if(!Guid.TryParseExact(s.Session,"D",out _) || !Guid.TryParseExact(s.Document,"D",out _) || s.Tab<=0 ||
            s.Origin is not {Length:>8 and <264} || !s.Origin.StartsWith("https://",StringComparison.Ordinal) ||
            !Destination.HostAllowed(s.Origin[8..]) || Regex.IsMatch(s.Origin,@"(?:^|\.)(?:bank|wallet|login|accounts)\.",RegexOptions.IgnoreCase) || s.Labels is not {Length:<=16} ||
            s.Labels.Any(l=>l is not {Length:>0 and <=96} || !DesktopRequest.ValidText(l)) ||
            (!s.Active && s.Labels.Length>0)) throw new InvalidDataException();
        lock(gate)
        {
            if(stop.IsCancellationRequested || s.Seq!=(latest?.Seq??0)+1 ||
                latest is {} old && (old.Session!=s.Session || old.Document!=s.Document ||
                  old.Tab!=s.Tab || old.Origin!=s.Origin)) throw new InvalidDataException();
            if(!foreground) s=s with {Active=false,Labels=[]};
            var action=s.Active && Environment.TickCount64-received<2500 ? pending : null;
            pending=null;
            latest=s;
            received=Environment.TickCount64;
            status=s.Origin+(s.Active?" · "+string.Join(" · ",s.Labels.Take(6)):" · paused");
            return JsonSerializer.SerializeToUtf8Bytes(new{s.Session,s.Tab,s.Document,s.Origin,s.Seq,
                command=action?.Intent.ToString()??"Idle",value=action?.Value??""},Json);
        }
    }

    public Guid Id {get;}=Guid.NewGuid();
    public Report Request(TabStep step,WorkQueue.Ticket ticket)
    {
        lock(gate)
        {
            if(step.Session!=Id || !step.Valid || stop.IsCancellationRequested || latest is not {Active:true} tab ||
                Environment.TickCount64-received>2500 || !ChromeForeground()) return new(Outcome.Skipped,"Return to the shared Chrome tab.");
            if(step.Request.Intent==DesktopIntent.Read)
                return new(Outcome.Verified,tab.Labels.Length==0?"No visible headings or links.":string.Join(", ",tab.Labels.Take(6)));
            if(pending!=null) return new(Outcome.Skipped,"Wait for the last request.");
            ticket.Dispatch(()=>pending=step.Request);
            return new(Outcome.Uncertain,step.Request.Intent is DesktopIntent.Click or DesktopIntent.Type ?
                "Check the extension popup for a matching link or search draft and approve there." :
                "Requested. Check the shared tab.");
        }
    }

    public void Dispose()
    {
        stop.Cancel();
        lock(gate){latest=null;pending=null;}
    }
}
