using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Darling.Core;

namespace Darling.Windows;

// One short-lived worker. Only grayscale bytes from the requested area cross stdin.
public static class LocalOcr
{
    private const string Engine="tesseract50.dll", Lept="leptonica-1.82.0.dll";
    private static readonly string Pack=Path.Combine(AppContext.BaseDirectory,"Ocr");
    private static readonly Dictionary<string,string> Files=new()
    {
        [Lept]="DFCB3E6ED0B16BC55BFDBCF53543CFE42A354B87C3E35BD3A95EEBF005D73E76",
        [Engine]="DE4D04EC75095374D98F5DD7A60D14D7E2E0F76589DB693ECCF7AE658BE8CB2B",
        ["eng.traineddata"]="7D4322BD2A7749724879683FC3912CB542F19906C83BCC1A52132556427170B2",
        ["ben.traineddata"]="31163084C279AAEBD376216F0C3D5C17AD4B5FEE8DB49DAE79C20000B5DE5964"
    };
    public static bool Installed=>Files.Keys.All(name=>File.Exists(Path.Combine(Pack,name)));

    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl)] private static extern nint TessBaseAPICreate();
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl)] private static extern void TessBaseAPIDelete(nint api);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl)] private static extern int TessBaseAPIInit3(nint api,string path,string language);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl)] private static extern void TessBaseAPISetPageSegMode(nint api,int mode);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl)] private static extern void TessBaseAPISetImage(nint api,byte[] image,int w,int h,int bpp,int stride);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl)] private static extern nint TessBaseAPIGetUTF8Text(nint api);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl)] private static extern int TessBaseAPIMeanTextConf(nint api);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl)] private static extern void TessDeleteText(nint text);

    public static int Worker()
    {
        try
        {
            using var input=new BinaryReader(Console.OpenStandardInput());
            int w=input.ReadInt32(),h=input.ReadInt32();
            if(w is <48 or >640 || h is <24 or >160) return 2;
            var pixels=input.ReadBytes(w*h);
            if(pixels.Length!=w*h) return 2;
            foreach(var (name,digest) in Files)
            {
                var path=Path.Combine(Pack,name);
                DemoWorkspace.CheckLocal(path);
                using var file=File.OpenRead(path);
                if(Convert.ToHexString(SHA256.HashData(file))!=digest) return 3;
            }
            NativeLibrary.Load(Path.Combine(Pack,Lept));
            var lib=NativeLibrary.Load(Path.Combine(Pack,Engine));
            NativeLibrary.SetDllImportResolver(typeof(LocalOcr).Assembly,(name,_,_)=>name==Engine ? lib : 0);
            nint api=TessBaseAPICreate();
            if(api==0) return 4;
            try
            {
                if(TessBaseAPIInit3(api,".","eng+ben")!=0) return 5;
                TessBaseAPISetPageSegMode(api,6);
                TessBaseAPISetImage(api,pixels,w,h,1,w);
                nint ptr=TessBaseAPIGetUTF8Text(api);
                if(ptr==0) return 6;
                try
                {
                    if(TessBaseAPIMeanTextConf(api)<55) return 0;
                    string text=Marshal.PtrToStringUTF8(ptr)??"";
                    using var output=Console.OpenStandardOutput();
                    output.Write(Encoding.UTF8.GetBytes(text[..Math.Min(text.Length,2048)]));
                }
                finally { TessDeleteText(ptr); }
            }
            finally { Array.Clear(pixels); TessBaseAPIDelete(api); }
            return 0;
        }
        catch { return 7; }
    }

    internal static async Task<string> Recognize(byte[] gray,int width,int height,WorkQueue.Ticket ticket,
        CancellationToken token,string? fixtureRoot=null,string? visualQuestion=null)
    {
        var root=fixtureRoot??AppContext.BaseDirectory;
        using var worker=new Process();
        var info=worker.StartInfo=new(Path.Combine(root,"Darling.Desktop.exe"),visualQuestion==null?"--ocr":"--vision")
        {
            WorkingDirectory=Path.Combine(root,visualQuestion==null?"Ocr":"Vision"),UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=new UTF8Encoding(false,true)
        };
        info.Environment.Clear();
        info.Environment["SystemRoot"]=Environment.GetEnvironmentVariable("SystemRoot");
        info.Environment["PATH"]=Environment.SystemDirectory;
        info.Environment["OMP_THREAD_LIMIT"]=visualQuestion==null?"2":"3";
        token.ThrowIfCancellationRequested();
        if(!ticket.Dispatch(worker.Start)) throw new IOException();
        try
        {
            var errors=worker.StandardError.BaseStream.CopyToAsync(Stream.Null,token);
            var output=worker.StandardOutput.ReadToEndAsync(token);
            using(var pipe=worker.StandardInput.BaseStream)
            {
                await pipe.WriteAsync(BitConverter.GetBytes(width),token);
                await pipe.WriteAsync(BitConverter.GetBytes(height),token);
                if(visualQuestion!=null)
                {
                    var question=Encoding.UTF8.GetBytes(visualQuestion);
                    await pipe.WriteAsync(BitConverter.GetBytes(question.Length),token);
                    await pipe.WriteAsync(question,token);
                }
                await pipe.WriteAsync(gray,token);
            }
            await worker.WaitForExitAsync(token);
            await errors;
            if(worker.ExitCode!=0) throw new IOException($"Image worker failed ({worker.ExitCode}).");
            return await output;
        }
        finally
        {
            try { if(!worker.HasExited) worker.Kill(); } catch(InvalidOperationException) {}
        }
    }
}
