using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using Darling.Core;

namespace Darling.Windows;

public sealed partial class LiveWindow
{
    [StructLayout(LayoutKind.Sequential)] private struct XY { public int X,Y; }
    [StructLayout(LayoutKind.Sequential)] private struct Box { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct Header
    {
        public int Size,Width,Height;
        public short Planes,Bits;
        public int Compression,Bytes,X,Y,Colors,Important;
    }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out XY pt);
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint window,out Box bounds);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window,out Box bounds);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint window,ref XY pt);
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(XY pt);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint window,uint cmd);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint hwnd,int attribute,out int value,int size);
    [DllImport("user32.dll")] private static extern bool GetLayeredWindowAttributes(nint hwnd,out uint key,out byte alpha,out uint flags);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] private static extern nint WindowStyle(nint window,int index);
    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window,nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint source);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint dc,ref Header header,int usage,out nint data,nint file,int offset);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc,nint bitmap);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")] private static extern bool BitBlt(nint dest,int x,int y,int w,int h,nint dc,int left,int top,int op);
    [DllImport("gdi32.dll")] private static extern bool GdiFlush();

    private (Rect Area,int X,int Y) Bounds(XY pointer,bool color=false,bool whole=false)
    {
        // Layered and transparent windows may show pixels from other apps.
        if((WindowStyle(window,-20)&0x80020)!=0) throw new InvalidDataException();
        var origin=new XY();
        if((!whole && GetAncestor(WindowFromPoint(pointer),2)!=window) || !GetClientRect(window,out var box) ||
            !ClientToScreen(window,ref origin)) throw new InvalidDataException();
        int x=pointer.X-origin.X,y=pointer.Y-origin.Y;
        if(!whole && (x<0 || y<0 || x>=box.Right || y>=box.Bottom)) throw new InvalidDataException();
        int dx=color?256:320, dy=color?256:80;
        int l=whole?0:Math.Max(x-dx,0), t=whole?0:Math.Max(y-dy,0);
        int w=whole?box.Right:Math.Min(x+dx,box.Right)-l,h=whole?box.Bottom:Math.Min(y+dy,box.Bottom)-t;
        if(w<48 || h<(color?32:24) || w>4096 || h>4096 || (long)w*h>9000000) throw new InvalidDataException();
        var region=new Rect(origin.X+l,origin.Y+t,w,h);
        int count=0;
        // Reject overlays, including DARLING itself. Never copy from the desktop DC.
        for(nint above=GetWindow(window,3);above!=0;above=GetWindow(above,3))
        {
            if(++count>512) throw new InvalidDataException();
            if(!IsWindowVisible(above) || IsIconic(above)) continue;
            // Windows may keep cloaked windows in the visible z-order on another virtual desktop.
            if(DwmGetWindowAttribute(above,14,out int cloaked,4)==0 && cloaked!=0) continue;
            if(!GetWindowRect(above,out var b)) throw new InvalidDataException();
            if(b.Right>b.Left && b.Bottom>b.Top && b.Left<region.Right && b.Right>region.Left &&
               b.Top<region.Bottom && b.Bottom>region.Top)
            {
                // SRCCOPY from the app DC (never CAPTUREBLT) excludes layered overlays.
                // Only tolerate non-activating, click-through color-key HUDs.
                const int hud=0x08000000|0x80000|0x20;
                if((WindowStyle(above,-20)&hud)==hud &&
                   GetLayeredWindowAttributes(above,out _,out _,out uint flags) && (flags&1)!=0) continue;
                throw new InvalidDataException();
            }
        }
        return (region,l,t);
    }

    private byte[] Capture(int x,int y,int w,int h,int side=0)
    {
        nint src=GetDC(window),dst=0,bmp=0,old=0;
        byte[] pixels=new byte[w*h*4];
        try
        {
            if(src==0 || (dst=CreateCompatibleDC(src))==0) throw new IOException();
            var header=new Header {Size=40,Width=w,Height=-h,Planes=1,Bits=32};
            bmp=CreateDIBSection(src,ref header,0,out nint bits,0,0);
            if(bmp==0 || bits==0 || (old=SelectObject(dst,bmp))==0 ||
                !BitBlt(dst,0,0,w,h,src,x,y,0x00CC0020) || !GdiFlush()) throw new IOException();
            Marshal.Copy(bits,pixels,0,pixels.Length);
            if(side!=0) return FitRgb(pixels,w,h,side);
            var gray=new byte[w*h];
            int total=0;
            for(int i=0,j=0;i<gray.Length;i++,j+=4)
                total+=gray[i]=(byte)((pixels[j]*29+pixels[j+1]*150+pixels[j+2]*77)>>8);
            if(total<128*gray.Length)
                for(int i=0;i<gray.Length;i++) gray[i]=(byte)(255-gray[i]);
            return gray;
        }
        finally
        {
            Array.Clear(pixels);
            if(old!=0) SelectObject(dst,old);
            if(bmp!=0) DeleteObject(bmp);
            if(dst!=0) DeleteDC(dst);
            if(src!=0) ReleaseDC(window,src);
        }
    }

    public Task<Report> ReadPointer(WorkQueue.Ticket ticket)=>ReadArea(ticket,null,null);
    internal async Task<Report> ReadArea(WorkQueue.Ticket ticket,Point? fixturePoint,string? fixtureRoot)
    {
        if(!PointerOcr || ((fixturePoint!=null || fixtureRoot!=null) && pid!=Environment.ProcessId))
            return new(Outcome.Failed,"Pointer reading is off.");
        using var cancel=CancellationTokenSource.CreateLinkedTokenSource(release.Token,ticket.Token);
        cancel.CancelAfter(TimeSpan.FromSeconds(10));
        var ct=cancel.Token;
        byte[]? image=null;
        try
        {
            Guard(ct);
            XY pt;
            if(fixturePoint is Point p) pt=new XY {X=(int)p.X,Y=(int)p.Y};
            else if(!GetCursorPos(out pt)) throw new InvalidDataException();
            var crop=Bounds(pt);
            Scan(ct,crop.Area);
            Guard(ct);
            if(Bounds(pt)!=crop) throw new InvalidDataException();
            int width=(int)crop.Area.Width,height=(int)crop.Area.Height;
            image=ticket.Dispatch(()=>Capture(crop.X,crop.Y,width,height));
            Guard(ct);
            if(Bounds(pt)!=crop) throw new InvalidDataException();
            string raw=await LocalOcr.Recognize(image,width,height,ticket,ct,fixtureRoot);
            Guard(ct);
            if(Bounds(pt)!=crop) throw new InvalidDataException();
            string line=Regex.Replace(raw,@"[\s\p{C}]+"," ").Trim();
            if(line.Length<2 || Sensitive(line) || Regex.IsMatch(line,@"\d(?:[ -]?\d){5,}|@|://"))
                return new(Outcome.Skipped,"I couldn't safely read that area. Try a clear, non-sensitive label.");
            return new(Outcome.Verified,"Pointer OCR · "+(line.Length>220 ? line[..220]+"…" : line));
        }
        catch(OperationCanceledException) { return new(Outcome.Cancelled,"Pointer reading cancelled."); }
        catch(InvalidDataException) { return new(Outcome.Skipped,"Keep the shared app in front. Avoid fields and overlapping windows."); }
        catch(Exception) { return new(Outcome.Failed,"Pointer reading unavailable. Check the OCR pack and the selected window."); }
        finally { if(image!=null) Array.Clear(image); }
    }
}
