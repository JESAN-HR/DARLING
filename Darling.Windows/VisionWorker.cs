using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Darling.Core;

namespace Darling.Windows;

// One frame, one CPU inference, one process. No image files, URLs, tools or chat history.
// The ABI below is specific to Windows x64 llama.cpp b13833. Pin the complete
// installation inventory, including the CPU plugins, before calling native code.
public static class VisionWorker
{
    private static readonly string Folder=Path.Combine(AppContext.BaseDirectory,"Vision");
    public static bool Installed=>new[]{"checksums.txt","smol.gguf","mmproj.gguf","mtmd.dll","llama.dll"}
        .All(file=>File.Exists(Path.Combine(Folder,file)));

    private static void LoadPack()
    {
        DemoWorkspace.CheckLocal(Folder);
        var index=Path.Combine(Folder,"checksums.txt");
        DemoWorkspace.CheckLocal(index);
        var bytes=File.ReadAllBytes(index);
        if(Convert.ToHexString(SHA256.HashData(bytes))!="B15BE2B77F9F900AC4ABB5F0894E77C1A9FAB739A362584D05B0564CC91A1A26")
            throw new InvalidDataException();
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(string row in Encoding.UTF8.GetString(bytes).Split("\r\n",StringSplitOptions.RemoveEmptyEntries))
        {
            string file=Path.Combine(Folder,row[65..]);
            DemoWorkspace.CheckLocal(file);
            using var stream=File.OpenRead(file);
            if(Convert.ToHexString(SHA256.HashData(stream))!=row[..64]) throw new InvalidDataException();
            names.Add(row[65..]);
        }
        if(Directory.EnumerateFiles(Folder,"*.dll").Any(p=>!names.Contains(Path.GetFileName(p))))
            throw new InvalidDataException();
        if(!SetDefaultDllDirectories(0xC00) || AddDllDirectory(Folder)==0) throw new IOException();
        NativeLibrary.SetDllImportResolver(typeof(VisionWorker).Assembly,(name,_,_)=>
            names.Contains(name)?NativeLibrary.Load(Path.Combine(Folder,name)):0);
        ggml_backend_load_all_from_path(Folder);
    }

    public static int Run()
    {
        try
        {
            using var input=new BinaryReader(Console.OpenStandardInput());
            int width=input.ReadInt32(), height=input.ReadInt32(),length=input.ReadInt32();
            if(width is <32 or >512 || height!=width || length is <1 or >512) return 2;
            var question=new UTF8Encoding(false,true).GetString(input.ReadBytes(length));
            if(!DesktopRequest.ValidQuestion(question)) return 2;
            var rgb=input.ReadBytes(width*height*3);
            if(rgb.Length!=width*height*3) return 2;
            try
            {
                LoadPack();
                Generate(width,height,rgb,question);
                return 0;
            }
            finally { Array.Clear(rgb); }
        }
        catch(Exception e) { Console.Error.WriteLine(e.GetType().Name); return 3; }
    }

    // Native allocations are scoped to the single-use worker. The OS also
    // releases them on Stop, timeout, revocation or worker failure.
    private static void Generate(int width,int height,byte[] rgb,string question)
    {
        static nint Required(nint v)=>v!=0?v:throw new InvalidDataException();
        llama_backend_init();
        var mp=llama_model_default_params();
        mp.GpuLayers=0;
        var model=Required(llama_model_load_from_file(Path.Combine(Folder,"smol.gguf"),mp));
        var vocab=Required(llama_model_get_vocab(model));
        var cp=llama_context_default_params();
        cp.ContextSize=1024;
        cp.Threads=cp.BatchThreads=3;
        var ctx=Required(llama_init_from_model(model,cp));
        var vp=mtmd_context_params_default();
        vp.Gpu=vp.Warmup=0;
        vp.Threads=3;
        var vision=Required(mtmd_init_from_file(Path.Combine(Folder,"mmproj.gguf"),model,vp));
        var bitmap=Required(mtmd_bitmap_init(width,height,rgb));
        var chunks=Required(mtmd_input_chunks_init());
        string marker=Marshal.PtrToStringUTF8(Required(mtmd_default_marker()))!;
        string prompt=$"<|im_start|>User: {marker}{question}<end_of_utterance>\nAssistant:";
        var text=new Input { Text=Marshal.StringToCoTaskMemUTF8(prompt),Length=Encoding.UTF8.GetByteCount(prompt),Parse=1 };
        try
        {
            if(mtmd_tokenize(vision,chunks,ref text,ref bitmap,1)!=0) throw new InvalidDataException();
            Evaluate(vision,ctx,chunks);
        }
        finally { Marshal.FreeCoTaskMem(text.Text); }
        var sampler=Required(llama_sampler_init_greedy());
        var piece=new byte[512];
        using var output=Console.OpenStandardOutput();
        nint slot=Marshal.AllocHGlobal(4);
        try
        {
            for(int i=0;i<48;i++)
            {
                int id=llama_sampler_sample(sampler,ctx,-1);
                if(llama_vocab_is_eog(vocab,id)!=0) break;
                int n=llama_token_to_piece(vocab,id,piece,piece.Length,0,0);
                if(n<0) throw new InvalidDataException();
                output.Write(piece,0,n);
                if(n==1 && piece[0] is 46 or 33 or 63) break;
                Marshal.WriteInt32(slot,id);
                if(llama_decode(ctx,llama_batch_get_one(slot,1))!=0) throw new InvalidDataException();
            }
        }
        finally { Marshal.FreeHGlobal(slot); }
    }

    // The pinned Idefics3 projector turns a single square tile into a local
    // image and an overview of that same tile. Decode both positions but
    // run the expensive image encoder only once. Never share across frames.
    private static void Evaluate(nint vision,nint ctx,nint chunks)
    {
        int past=0;
        nint embedding=0;
        nint count=mtmd_input_chunks_size(chunks);
        if(count!=5) throw new InvalidDataException();
        for(int i=0;i<count;i++)
        {
            var chunk=mtmd_input_chunks_get(chunks,i);
            if(chunk==0 || mtmd_input_chunk_get_type(chunk)!=i%2) throw new InvalidDataException();
            if(i%2==0)
            {
                if(mtmd_helper_eval_chunk_single(vision,ctx,chunk,past,0,512,(byte)(i==count-1?1:0),out past)!=0)
                    throw new InvalidDataException();
                continue;
            }
            if(mtmd_input_chunk_get_n_tokens(chunk)!=64) throw new InvalidDataException();
            if(embedding==0)
            {
                if(mtmd_encode_chunk(vision,chunk)!=0) throw new InvalidDataException();
                embedding=mtmd_get_output_embd(vision);
            }
            if(embedding==0 || mtmd_helper_decode_image_chunk(vision,ctx,chunk,embedding,past,0,512,out past,0,0)!=0)
                throw new InvalidDataException();
        }
    }

    // Preserve defaults for unused fields. Sizes and offsets from include/llama.h and tools/mtmd/mtmd.h.
    [StructLayout(LayoutKind.Explicit,Size=80)] private struct Model { [FieldOffset(16)] public int GpuLayers; }
    [StructLayout(LayoutKind.Explicit,Size=200)] private struct Context
    {
        [FieldOffset(0)] public int ContextSize;
        [FieldOffset(28)] public int Threads;
        [FieldOffset(32)] public int BatchThreads;
    }
    [StructLayout(LayoutKind.Explicit,Size=96)] private struct Projector
    {
        [FieldOffset(0)] public byte Gpu;
        [FieldOffset(20)] public int Threads;
        [FieldOffset(44)] public byte Warmup;
    }
    [StructLayout(LayoutKind.Sequential)] private struct Input { public nint Text,Length; public byte Special,Parse; }
    [StructLayout(LayoutKind.Sequential,Size=56)] private struct Batch { public int Count; }
    private const string L="llama.dll",V="mtmd.dll";
    [DllImport("kernel32.dll")] private static extern bool SetDefaultDllDirectories(uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] private static extern nint AddDllDirectory(string path);
    [DllImport("ggml.dll")] private static extern void ggml_backend_load_all_from_path([MarshalAs(UnmanagedType.LPUTF8Str)]string path);
    [DllImport(L)] private static extern void llama_backend_init();
    [DllImport(L)] private static extern Model llama_model_default_params();
    [DllImport(L)] private static extern Context llama_context_default_params();
    [DllImport(L)] private static extern nint llama_model_load_from_file([MarshalAs(UnmanagedType.LPUTF8Str)]string path,Model p);
    [DllImport(L)] private static extern nint llama_model_get_vocab(nint model);
    [DllImport(L)] private static extern nint llama_init_from_model(nint model,Context p);
    [DllImport(L)] private static extern nint llama_sampler_init_greedy();
    [DllImport(L)] private static extern int llama_sampler_sample(nint sampler,nint ctx,int index);
    [DllImport(L)] private static extern byte llama_vocab_is_eog(nint vocab,int id);
    [DllImport(L)] private static extern int llama_token_to_piece(nint vocab,int id,[Out]byte[] buffer,int length,int strip,byte special);
    [DllImport(L)] private static extern Batch llama_batch_get_one(nint slot,int count);
    [DllImport(L)] private static extern int llama_decode(nint ctx,Batch batch);
    [DllImport(V)] private static extern Projector mtmd_context_params_default();
    [DllImport(V)] private static extern nint mtmd_init_from_file([MarshalAs(UnmanagedType.LPUTF8Str)]string path,nint model,Projector p);
    [DllImport(V)] private static extern nint mtmd_bitmap_init(int width,int height,byte[] data);
    [DllImport(V)] private static extern nint mtmd_input_chunks_init();
    [DllImport(V)] private static extern nint mtmd_default_marker();
    [DllImport(V)] private static extern int mtmd_tokenize(nint ctx,nint chunks,ref Input text,ref nint bitmap,nint count);
    [DllImport(V)] private static extern nint mtmd_input_chunks_size(nint chunks);
    [DllImport(V)] private static extern nint mtmd_input_chunks_get(nint chunks,nint index);
    [DllImport(V)] private static extern int mtmd_input_chunk_get_type(nint chunk);
    [DllImport(V)] private static extern nint mtmd_input_chunk_get_n_tokens(nint chunk);
    [DllImport(V)] private static extern int mtmd_encode_chunk(nint ctx,nint chunk);
    [DllImport(V)] private static extern nint mtmd_get_output_embd(nint ctx);
    [DllImport(V)] private static extern int mtmd_helper_eval_chunk_single(nint ctx,nint language,nint chunk,int past,int seq,int batch,byte logits,out int next);
    [DllImport(V)] private static extern int mtmd_helper_decode_image_chunk(nint ctx,nint language,nint chunk,nint data,int past,int seq,int batch,out int next,nint callback,nint user);
}
