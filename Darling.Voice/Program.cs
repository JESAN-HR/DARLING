using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Darling.Core;
using Darling.Voice;

Directory.SetCurrentDirectory(AppContext.BaseDirectory);
Console.InputEncoding=new UTF8Encoding(false);
bool bench=args.Contains("--benchmark");
int threads=args.Contains("--4") ? 4 : args.Contains("--3") ? 3 : 2;
Neural? neural=null;
try
{
    var sw=Stopwatch.StartNew();
    Formant.Init();
    if(bench)
    {
        using var process=Process.GetCurrentProcess();
        foreach(var trial in new SpeechRequest[]{
            new(new(Engine.Lightweight),"আমি আছি।"),
            new(new(),"I'm here. Take a breath. We can start whenever you're ready."),
            new(new(),"I'm here. Take a breath. We can start whenever you're ready."),
            new(new(Engine.Velvet,2,105),"Are you ready? Let's begin."),
            new(new(Engine.Lightweight),"ধীরে ধীরে শুরু করি।"),
            new(new(Engine.Lightweight,Whisper:true),"Take a moment. I'm here."),
            new(new(Engine.Lightweight,Whisper:true),"আমি আছি।"),
            new(new(),"আমি আছি. Take a breath. শুরু করি?")})
        {
            process.Refresh();
            var before=process.TotalProcessorTime;
            List<short> buffer=[];
            double first=0;
            foreach(string phrase in SpeechText.Phrases(trial.Text))
            {
                buffer.AddRange(Render(trial with {Text=phrase}));
                if(first==0) first=sw.Elapsed.TotalMilliseconds;
            }
            var audio=buffer.ToArray();
            process.Refresh();
            double rms=Math.Sqrt(audio.Average(x=>(double)x*x));
            if(audio.Length<2400 || rms<8 || audio.Length>24000*60) throw new InvalidDataException("Invalid audio.");
            Console.WriteLine($"{trial.Profile.Engine} whisper={trial.Profile.Whisper} parts={SpeechText.Split(trial.Text).Count} {threads}t first={first:F0}ms {sw.Elapsed.TotalMilliseconds:F0}ms CPU {(process.TotalProcessorTime-before).TotalMilliseconds:F0}ms {audio.Length/24000d:F2}s RMS {rms:F0} private {process.PrivateMemorySize64/1048576} MiB peakWS {process.PeakWorkingSet64/1048576} MiB");
            sw.Restart();
        }
        return 0;
    }
    if(args is ["--cues"])
    {
        using var file=new BinaryWriter(File.Create("default-cues.pcm"));
        var cues=SpeechRequest.DefaultCues;
        foreach(string phrase in SpeechText.Phrases(cues.Text))
        {
            short[] samples=Render(cues with {Text=phrase});
            file.Write(samples.Length*2);
            file.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(samples.AsSpan()));
        }
        return 0;
    }
    using var output=new BinaryWriter(Console.OpenStandardOutput());
    bool session=args.Contains("--session");
    do
    {
        string? request=Console.ReadLine();
        if (request==null) return session ? 0 : 2;
        if (request.Length>8192) return 2;
        var input=JsonSerializer.Deserialize<SpeechRequest>(request) ?? throw new InvalidDataException();
        foreach(string phrase in SpeechText.Phrases(input.Text))
        {
            short[] pcm=Render(input with {Text=phrase});
            output.Write(pcm.Length*2);
            output.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(pcm.AsSpan()));
            output.Flush();
        }
        output.Write(0);
        output.Flush();
    } while(session);
    return 0;
}
catch(Exception e)
{
    if(bench) Console.Error.WriteLine(e);
    return 1;
}
finally { neural?.Dispose(); }

short[] Render(SpeechRequest request)
{
    var p=request.Profile.Validate();
    var audio=new List<short>();
    int previous=0;
    foreach(var part in SpeechText.Split(request.Text))
    {
        if(!part.Text.Any(char.IsLetterOrDigit)) continue;
        bool useModel=!part.Bengali && !p.Whisper && p.Engine is Engine.Darling or Engine.Velvet;
        double ratio=useModel ? Math.Pow(2,(p.Pitch+(part.Text.TrimEnd().EndsWith('?') ? p.Expression*.009 : 0))/12d) : Formant.Rate/24000d;
        float[] samples=useModel ? (neural??=new(threads)).Synthesize(part.Text,p,ratio) :
            Formant.Synthesize(part,p);
        if (audio.Count>0) audio.AddRange(new short[24*(45+p.Expression)]);
        int start=audio.Count;
        for(double i=0;i<samples.Length-1;i+=ratio)
        {
            int index=(int)i;
            double x=samples[index]+(samples[index+1]-samples[index])*(i-index);
            double slope=Math.Min(1,Math.Min(i,samples.Length-1-i)/100);
            double emphasis=1+p.Expression*.001*Math.Sin(2*Math.PI*i/samples.Length);
            double gain=p.Volume/100d*(p.Whisper?.65:1)*slope*emphasis;
            audio.Add((short)Math.Clamp(x*gain*32767,short.MinValue,short.MaxValue));
            if(audio.Count>24000*60) throw new InvalidDataException();
        }
        previous=audio.Count-start;
        if(previous<24) throw new InvalidDataException();
    }
    if(audio.Count==0) throw new InvalidDataException();
    return audio.ToArray();
}
