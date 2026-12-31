using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Darling.Core;

namespace Darling.Windows;

// 16 kHz mono, signed little endian, 50 ms blocks. A bounded in-memory ring preserves the end of a wake phrase.
public static class Microphone
{
    [StructLayout(LayoutKind.Sequential, Pack=2)]
    private struct Format
    {
        public ushort Type, Channels;
        public uint Rate, BytesPerSecond;
        public ushort Alignment, Bits, Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Header
    {
        public nint Data;
        public uint Length, Recorded;
        public nuint User;
        public uint Flags, Loops;
        public nint Next, Reserved;
    }
    private static readonly uint Size=(uint)Marshal.SizeOf<Header>();
    private const int Block=1600;
    [DllImport("winmm.dll")] private static extern uint waveInOpen(out nint handle,uint device,ref Format format,nint callback,nint instance,uint flags);
    [DllImport("winmm.dll")] private static extern uint waveInPrepareHeader(nint handle,nint header,uint size);
    [DllImport("winmm.dll")] private static extern uint waveInAddBuffer(nint handle,nint header,uint size);
    [DllImport("winmm.dll")] private static extern uint waveInStart(nint handle);
    [DllImport("winmm.dll")] private static extern uint waveInReset(nint handle);
    [DllImport("winmm.dll")] private static extern uint waveInUnprepareHeader(nint handle,nint header,uint size);
    [DllImport("winmm.dll")] private static extern uint waveInClose(nint handle);

    internal sealed class Silence(int pauseFrames=22)
    {
        private int voiced, pause;
        public bool Heard => voiced >= 3;
        public bool Done => Heard && pause>=pauseFrames;
        public void Read(ReadOnlySpan<byte> frame)
        {
            long level=0;
            foreach(short sample in MemoryMarshal.Cast<byte,short>(frame)) level+=(long)sample*sample;
            if(frame.Length>0 && level>240L*240*(frame.Length/2)) { voiced++; pause=0; }
            else pause++;
        }
    }

    internal static byte[] Wave(ReadOnlySpan<byte> pcm)
    {
        if (pcm.Length==0 || pcm.Length>12*32000 || pcm.Length%2!=0) throw new InvalidDataException();
        var data=new byte[44+pcm.Length];
        using var output=new BinaryWriter(new MemoryStream(data),Encoding.ASCII);
        output.Write("RIFF"u8); output.Write(pcm.Length+36); output.Write("WAVEfmt "u8);
        output.Write(16); output.Write((short)1); output.Write((short)1); output.Write(16000);
        output.Write(32000); output.Write((short)2); output.Write((short)16);
        output.Write("data"u8); output.Write(pcm.Length); output.Write(pcm);
        return data;
    }

    // A keyword can be reported after the next word has already begun.
    // Keep only two seconds until detection, then finish this utterance on the same device.
    internal sealed class WakeBuffer(WakeSpotter detector):IDisposable
    {
        private readonly byte[] ring=new byte[2*32000],pcm=new byte[12*32000];
        private readonly Silence tail=new(12);
        private int position,used,total,frames;
        public bool Feed(byte[] frame,int length)
        {
            var bytes=frame.AsSpan(0,length);
            if(total==0)
            {
                int first=Math.Min(length,ring.Length-position);
                bytes[..first].CopyTo(ring.AsSpan(position));
                bytes[first..].CopyTo(ring);
                position=(position+length)%ring.Length;
                used=Math.Min(ring.Length,used+length);
                if(!detector.Accept(MemoryMarshal.Cast<byte,short>(bytes))) return false;
                ring.AsSpan(position,used-position).CopyTo(pcm);
                ring.AsSpan(0,position).CopyTo(pcm.AsSpan(used-position));
                total=used;
                return false;
            }
            bytes.CopyTo(pcm.AsSpan(total));
            total+=length;
            tail.Read(bytes);
            frames++;
            return tail.Done || (!tail.Heard && frames>=10) || total+Block>pcm.Length;
        }
        public byte[]? Finish()=>total==0 ? null : tail.Heard ? Wave(pcm.AsSpan(0,total)) : [];
        public void Dispose(){Array.Clear(ring);Array.Clear(pcm);}
    }

    public static byte[]? WaitForWake(WakeSpotter detector,CancellationToken token)=>WaitForWake(detector,token,null);
    internal sealed class InputMeter
    {
        public int Frames,Peak;
        public void Read(ReadOnlySpan<short> data)
        {
            Frames++;
            long sum=0;
            foreach(short sample in data) sum+=(long)sample*sample;
            Peak=Math.Max(Peak,(int)Math.Sqrt(sum/data.Length));
        }
    }
    internal static byte[]? WaitForWake(WakeSpotter detector, CancellationToken token,InputMeter? meter)
    {
        detector.Reset();
        using var buffer=new WakeBuffer(detector);
        Pump(token,()=>false,(frame,count)=>
        {
            meter?.Read(MemoryMarshal.Cast<byte,short>(frame.AsSpan(0,count)));
            return buffer.Feed(frame,count);
        });
        token.ThrowIfCancellationRequested();
        return buffer.Finish();
    }

    public static byte[]? Capture(WorkQueue.Ticket ticket, CancellationToken finish, bool dialogue=false)
    {
        var pcm=new byte[12*32000];
        int count=0;
        var silence=new Silence(dialogue ? 13 : 22);
        var clock=Stopwatch.StartNew();
        bool Done()=>finish.IsCancellationRequested || count+Block>pcm.Length ||
            clock.ElapsedMilliseconds>=12000 || (!silence.Heard && clock.ElapsedMilliseconds>=(dialogue ? 8000 : 5000));
        try
        {
            ticket.Check();
            Pump(ticket.Token,Done,(frame,length)=>
            {
                Array.Copy(frame,0,pcm,count,length);
                count+=length;
                silence.Read(frame.AsSpan(0,length));
                return silence.Done;
            });
            ticket.Check();
            return silence.Heard ? Wave(pcm.AsSpan(0,count)) : null;
        }
        finally { Array.Clear(pcm); }
    }

    private static void Pump(CancellationToken token,Func<bool> done,Func<byte[],int,bool> process)
    {
        var format=new Format {Type=1,Channels=1,Rate=16000,BytesPerSecond=32000,Alignment=2,Bits=16};
        var frame=new byte[Block];
        var headers=new List<nint>();
        token.ThrowIfCancellationRequested();
        if (waveInOpen(out var mic,uint.MaxValue,ref format,0,0,0)!=0)
            throw new IOException("Default input unavailable");
        try
        {
            for(int i=0;i<5;i++)
            {
                var p=Marshal.AllocHGlobal((int)Size+Block);
                Marshal.StructureToPtr(new Header { Data=p+(int)Size, Length=Block },p,false);
                if(waveInPrepareHeader(mic,p,Size)!=0) { Marshal.FreeHGlobal(p); throw new IOException(); }
                headers.Add(p);
                if(waveInAddBuffer(mic,p,Size)!=0) throw new IOException();
            }
            token.ThrowIfCancellationRequested();
            if(waveInStart(mic)!=0) throw new IOException();
            int index=0;
            while(!done())
            {
                token.ThrowIfCancellationRequested();
                nint p=headers[index];
                var h=Marshal.PtrToStructure<Header>(p);
                if((h.Flags & 1)==0) {token.WaitHandle.WaitOne(10); continue;}
                if(h.Recorded>Block || h.Recorded==0 || h.Recorded%2!=0) throw new IOException();
                Marshal.Copy(h.Data,frame,0,(int)h.Recorded);
                if(process(frame,(int)h.Recorded)) break;
                Array.Clear(frame);
                if(waveInAddBuffer(mic,p,Size)!=0) throw new IOException();
                index=(index+1)%headers.Count;
            }
        }
        finally
        {
            waveInReset(mic);
            Array.Clear(frame);
            foreach(var p in headers)
            {
                // Never release a buffer still owned by the device.
                if(waveInUnprepareHeader(mic,p,Size)!=0) continue;
                Marshal.Copy(frame,0,p+(int)Size,Block);
                Marshal.FreeHGlobal(p);
            }
            waveInClose(mic);
        }
    }
}
