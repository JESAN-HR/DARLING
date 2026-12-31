using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Darling.Core;

namespace Darling.Windows;

// Pinned sherpa-onnx v1.13.8 C API. Only the fixed English keyword is decoded.
public sealed class WakeSpotter : IDisposable
{
    private const string Api="darling-keyword";
    private const string Suffix="epoch-12-avg-2-chunk-16-left-64";
    private const string Encoder="encoder-"+Suffix+".int8.onnx";
    private const string Decoder="decoder-"+Suffix+".onnx";
    private const string Joiner="joiner-"+Suffix+".int8.onnx";
    private const string Library="sherpa-onnx-c-api.dll";
    private static readonly Dictionary<string,string> Inventory=new()
    {
        [Library]="86C7807D12982AA31C5CAE57C686F30DF9E5D5DB4309B314D1EFD5C873A8333C",
        ["onnxruntime.dll"]="7F66F939A881BAF4F46A2216496798EDF4A1429878B646D12674AA62F27D8A25",
        ["onnxruntime_providers_shared.dll"]="551D0E1FE4C227D8542314BA718D52F4379E0C7BFE729A37C59833A884E27B4D",
        [Encoder]="1E721676515BCD42A186979733981213C66C80DB680E1CC582DFEDF3BE76E678",
        [Decoder]="F61EBD3EED3773A44D088D53DFAE92DBB6AEC4839F4DCAEE2D402414741663A3",
        [Joiner]="EAE9DA0C7E1E6C6A3F4CC42D167899C388F6C6701B94CB96320E4F55DF79624C",
        ["tokens.txt"]="FD2DED4050A55D2B1578870BA8697D02371980217806B7558BD0A5CC60F3BA53"
    };
    private static readonly string DefaultFolder=Path.Combine(AppContext.BaseDirectory,"Wake");
    public static bool Installed => Inventory.Keys.All(f=>File.Exists(Path.Combine(DefaultFolder,f)));

    [StructLayout(LayoutKind.Sequential)]
    private struct Config
    {
        public int Rate,Features;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Encoder,Decoder,Joiner;
        public nint ParaEncoder,ParaDecoder,Ctc;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Tokens;
        public int Threads;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Provider;
        public int Debug;
        public nint Type,Unit,Vocab,TokenBuffer;
        public int TokenCount;
        public nint Nemo,Tone;
        public int Paths,Blanks;
        public float Boost,Threshold;
        public nint KeywordsFile;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Keywords;
        public int KeywordBytes;
    }
    [DllImport(Api)] private static extern nint SherpaOnnxCreateKeywordSpotter(ref Config config);
    [DllImport(Api)] private static extern void SherpaOnnxDestroyKeywordSpotter(nint spotter);
    [DllImport(Api)] private static extern nint SherpaOnnxCreateKeywordStream(nint spotter);
    [DllImport(Api)] private static extern void SherpaOnnxDestroyOnlineStream(nint stream);
    [DllImport(Api)] private static extern void SherpaOnnxOnlineStreamAcceptWaveform(nint stream,int rate,float[] data,int n);
    [DllImport(Api)] private static extern int SherpaOnnxIsKeywordStreamReady(nint spotter,nint stream);
    [DllImport(Api)] private static extern void SherpaOnnxDecodeKeywordStream(nint spotter,nint stream);
    [DllImport(Api)] private static extern nint SherpaOnnxGetKeywordResult(nint spotter,nint stream);
    [DllImport(Api)] private static extern void SherpaOnnxDestroyKeywordResult(nint result);

    private static nint library;
    private nint spotter,stream;
    private readonly float[] frame=new float[800];
    static WakeSpotter() => NativeLibrary.SetDllImportResolver(typeof(WakeSpotter).Assembly,
        (name,_,_)=>name==Api ? library : 0);

    public WakeSpotter() : this(DefaultFolder) { }
    internal WakeSpotter(string folder)
    {
        foreach(var (file,digest) in Inventory)
        {
            string path=Path.Combine(folder,file);
            DemoWorkspace.CheckLocal(path);
            using var input=File.OpenRead(path);
            if(Convert.ToHexString(SHA256.HashData(input))!=digest) throw new InvalidDataException();
        }
        lock(Inventory)
        {
            if(library==0) library=NativeLibrary.Load(Path.Combine(folder,Library),typeof(WakeSpotter).Assembly,
                DllImportSearchPath.UseDllDirectoryForDependencies | DllImportSearchPath.System32);
        }
        const string phrase="▁HE Y ▁DA R L ING @DARLING\n▁HE Y ▁ D AR L ING @DARLING\n";
        var config=new Config {
            Rate=16000,Features=80,Encoder=Path.Combine(folder,Encoder),Decoder=Path.Combine(folder,Decoder),
            Joiner=Path.Combine(folder,Joiner),Tokens=Path.Combine(folder,"tokens.txt"),Threads=1,Provider="cpu",
            Paths=4,Blanks=2,Boost=1.5f,Threshold=.25f,Keywords=phrase,KeywordBytes=Encoding.UTF8.GetByteCount(phrase)
        };
        spotter=SherpaOnnxCreateKeywordSpotter(ref config);
        if(spotter==0) throw new InvalidDataException("Wake model unavailable.");
        try { Reset(); } catch { Dispose(); throw; }
    }
    public void Reset()
    {
        ObjectDisposedException.ThrowIf(spotter==0,this);
        if(stream!=0) SherpaOnnxDestroyOnlineStream(stream);
        stream=SherpaOnnxCreateKeywordStream(spotter);
        if(stream==0) throw new InvalidDataException();
    }
    public bool Accept(ReadOnlySpan<short> pcm)
    {
        ObjectDisposedException.ThrowIf(stream==0,this);
        if(pcm.Length>frame.Length) throw new ArgumentOutOfRangeException(nameof(pcm));
        for(int i=0;i<pcm.Length;i++) frame[i]=pcm[i]/32768f;
        SherpaOnnxOnlineStreamAcceptWaveform(stream,16000,frame,pcm.Length);
        Array.Clear(frame);
        while(SherpaOnnxIsKeywordStreamReady(spotter,stream)!=0)
        {
            SherpaOnnxDecodeKeywordStream(spotter,stream);
            var result=SherpaOnnxGetKeywordResult(spotter,stream);
            if(result==0) throw new InvalidDataException();
            try
            {
                if(Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(result))=="DARLING") return true;
            }
            finally { SherpaOnnxDestroyKeywordResult(result); }
        }
        return false;
    }
    public void Dispose()
    {
        if(stream!=0) SherpaOnnxDestroyOnlineStream(stream);
        if(spotter!=0) SherpaOnnxDestroyKeywordSpotter(spotter);
        stream=spotter=0;
        Array.Clear(frame);
    }
}
