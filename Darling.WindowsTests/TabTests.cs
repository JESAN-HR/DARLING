using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Darling.Core;
using Darling.Windows;

namespace Darling.WindowsTests;
internal static partial class Program
{
    private static async Task TabTests()
    {
        using var bridge=new TabBridge();
        var session=Guid.NewGuid();
        var document=Guid.NewGuid();
        byte[] Packet(int seq=1,int tab=24,string origin="https://example.com")=>
            JsonSerializer.SerializeToUtf8Bytes(new{session,tab,document,origin,seq,active=true,labels=new[]{"Topics","News"}});
        var response=bridge.Exchange(Packet(),true,out string status);
        Check(status.Contains("Topics") && JsonDocument.Parse(response).RootElement.GetProperty("command").GetString()=="Idle","bound Chrome snapshot");
        foreach(var bytes in new[]{Packet(),Packet(2,25),Packet(2,24,"https://elsewhere.com"),Packet(2,24,"file:///C:/")})
        {
            try { bridge.Exchange(bytes,true,out _);throw new Exception("Accepted invalid tab"); }
            catch(InvalidDataException) { }
        }
        Check(true,"replay, changed tab, origin and local URL rejected");
        bridge.Exchange(Packet(2),false,out string paused);
        Check(!paused.Contains("Topics") && paused.Contains("paused"),"background tab hides labels");
        using var listener=new TabBridge();
        var server=listener.Listen(_=>{});
        using var peer=Process.Start(new ProcessStartInfo(Environment.ProcessPath!,"--native-fixture"){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true})!;
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try
        {
            var bytes=Packet();
            var output=peer.StandardInput.BaseStream;
            await output.WriteAsync(BitConverter.GetBytes(bytes.Length),timeout.Token);
            await output.WriteAsync(bytes,timeout.Token);
            await output.FlushAsync(timeout.Token);
            var input=peer.StandardOutput.BaseStream;
            var header=new byte[4];
            await input.ReadExactlyAsync(header,timeout.Token);
            var size=BitConverter.ToInt32(header);
            if(size is <=0 or >16384) throw new InvalidDataException();
            var reply=new byte[size];
            await input.ReadExactlyAsync(reply,timeout.Token);
            Check(JsonDocument.Parse(reply).RootElement.GetProperty("session").GetGuid()==session,
                "actual native messaging frames through a same-user Windows pipe");
        }
        finally
        {
            peer.StandardInput.Close();
            listener.Dispose();
            try {await server;} catch(Exception e) when(e is IOException or OperationCanceledException){}
            await peer.WaitForExitAsync(timeout.Token);
        }
    }
}
