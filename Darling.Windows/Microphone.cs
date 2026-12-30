using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Darling.Core;

namespace Darling.Windows;

// One explicit foreground request. 16 kHz mono, signed little endian, 50 ms blocks.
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

    internal sealed class Silence
    {
        private int voiced, pause;
        public bool Heard => voiced >= 3;
        public bool Done => Heard && pause>=22;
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

    public static byte[]? Capture(WorkQueue.Ticket ticket, CancellationToken finish)
    {
        var format=new Format {Type=1,Channels=1,Rate=16000,BytesPerSecond=32000,Alignment=2,Bits=16};
        var pcm=new byte[12*32000];
        var headers=new List<nint>();
        var silence=new Silence();
        var clock=Stopwatch.StartNew();
        ticket.Check();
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
            ticket.Check();
            if(waveInStart(mic)!=0) throw new IOException();
            int count=0,index=0;
            while(count+Block<=pcm.Length && clock.ElapsedMilliseconds<12000 && !finish.IsCancellationRequested)
            {
                ticket.Check();
                if(!silence.Heard && clock.ElapsedMilliseconds>=5000) break;
                nint p=headers[index];
                var h=Marshal.PtrToStructure<Header>(p);
                if((h.Flags & 1)==0) {ticket.Token.WaitHandle.WaitOne(10); continue;}
                if(h.Recorded>Block || h.Recorded==0 || h.Recorded%2!=0) throw new IOException();
                Marshal.Copy(h.Data,pcm,count,(int)h.Recorded);
                silence.Read(pcm.AsSpan(count,(int)h.Recorded));
                count+=(int)h.Recorded;
                if(silence.Done) break;
                if(waveInAddBuffer(mic,p,Size)!=0) throw new IOException();
                index=(index+1)%headers.Count;
            }
            ticket.Check();
            return silence.Heard ? Wave(pcm.AsSpan(0,count)) : null;
        }
        finally
        {
            waveInReset(mic);
            Array.Clear(pcm);
            foreach(var p in headers)
            {
                // Never release a buffer still owned by the device.
                if(waveInUnprepareHeader(mic,p,Size)!=0) continue;
                Marshal.Copy(pcm,0,p+(int)Size,Block);
                Marshal.FreeHGlobal(p);
            }
            waveInClose(mic);
        }
    }
}
