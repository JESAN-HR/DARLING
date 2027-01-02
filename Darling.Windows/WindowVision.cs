using System.IO;
using System.Text.RegularExpressions;
using Darling.Core;

namespace Darling.Windows;

public sealed partial class LiveWindow
{
    private static byte[] FitRgb(byte[] pixels,int width,int height,int side)
    {
        int w=Math.Max(1,width*side/Math.Max(width,height)),h=Math.Max(1,height*side/Math.Max(width,height));
        var rgb=new byte[side*side*3];
        Array.Fill(rgb,(byte)255);
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            int from=4*((y*height/h)*width+x*width/w);
            int to=3*((y+(side-h)/2)*side+x+(side-w)/2);
            rgb[to]=pixels[from+2];
            rgb[to+1]=pixels[from+1];
            rgb[to+2]=pixels[from];
        }
        return rgb;
    }

    public Task<Report> Describe(VisionStep step,WorkQueue.Ticket ticket)=>See(step,ticket,null);

    internal async Task<Report> See(VisionStep step,WorkQueue.Ticket ticket,string? fixtureRoot)
    {
        if(!Vision || step.Session!=Id || !DesktopRequest.ValidQuestion(step.Question) ||
           (fixtureRoot!=null && pid!=Environment.ProcessId))
            return new(Outcome.Failed,"Visual questions need a separate window grant.");
        if(Diagnostics.FreeMemory()<4100UL*1048576)
            return new(Outcome.Skipped,"Low memory. Close a heavy app first.");
        using var cancel=CancellationTokenSource.CreateLinkedTokenSource(release.Token,ticket.Token);
        cancel.CancelAfter(TimeSpan.FromSeconds(35));
        var ct=cancel.Token;
        byte[]? image=null;
        try
        {
            Guard(ct);
            var point=new XY();
            if(step.Pointer && !GetCursorPos(out point)) throw new InvalidDataException();
            var crop=Bounds(point,true,!step.Pointer);
            Scan(ct,crop.Area);
            Guard(ct);
            if(Bounds(point,true,!step.Pointer)!=crop) throw new InvalidDataException();
            int w=(int)crop.Area.Width,h=(int)crop.Area.Height;
            int side=Math.Min(512,Math.Max(w,h));
            image=ticket.Dispatch(()=>Capture(crop.X,crop.Y,w,h,side));
            Guard(ct);
            if(Bounds(point,true,!step.Pointer)!=crop) throw new InvalidDataException();
            var inference=LocalOcr.Recognize(image,side,side,ticket,ct,fixtureRoot,step.Question);
            while(!inference.IsCompleted)
            {
                await Task.WhenAny(inference,Task.Delay(100));
                if(!Focused || ct.IsCancellationRequested) { cancel.Cancel(); break; }
            }
            string raw=await inference;
            Guard(ct);
            if(Bounds(point,true,!step.Pointer)!=crop) throw new InvalidDataException();
            string line=Regex.Replace(raw,@"[\s\p{C}]+"," ").Trim();
            if(line.Length is <1 or >320 || Sensitive(line) || Regex.IsMatch(line,@"\d(?:[ -]?\d){5,}|@|://|[<>]") ||
                Router.Normalize(line)==Router.Normalize(step.Question))
                return new(Outcome.Skipped,"I couldn't make that out safely. Try a smaller area.");
            return new(Outcome.Verified,"Visual estimate · "+line);
        }
        catch(Exception) when(ct.IsCancellationRequested)
        { return new(Outcome.Cancelled,"Visual question cancelled. Check focus and sharing."); }
        catch(InvalidDataException)
        {
            return new(Outcome.Skipped,"Keep the app visible. Avoid fields and overlays, or try “Look near my pointer”.");
        }
        catch(Exception) { return new(Outcome.Failed,"Visual model unavailable. Check the Vision pack."); }
        finally { if(image!=null) Array.Clear(image); }
    }
}
