using System.Runtime.InteropServices;
using System.Text;
using Darling.Core;

namespace Darling.Voice;

internal static class Formant
{
    private const string Lib="espeak-ng.dll";
    private delegate int Output(nint samples, int count, nint events);
    [DllImport(Lib)] private static extern int espeak_Initialize(int output,int length,[MarshalAs(UnmanagedType.LPUTF8Str)]string path,int flags);
    [DllImport(Lib)] private static extern int espeak_SetVoiceByName(string name);
    [DllImport(Lib)] private static extern int espeak_SetParameter(int key,int value,int relative);
    [DllImport(Lib)] private static extern void espeak_SetSynthCallback(Output callback);
    [DllImport(Lib)] private static extern int espeak_Synth(byte[] text,nuint length,uint start,int unit,uint end,uint flags,nint id,nint data);
    [DllImport(Lib)] private static extern nint espeak_TextToPhonemes(ref nint input,int encoding,int mode);
    public static int Rate { get; private set; }
    public static void Init()
    {
        Rate=espeak_Initialize(2,0,AppContext.BaseDirectory.TrimEnd('\\'),0x8000);
        if (Rate<8000) throw new InvalidDataException("Voice data unavailable.");
    }
    public static string Phonemes(string text)
    {
        if (espeak_SetVoiceByName("en-us")!=0) throw new InvalidDataException();
        var data=Marshal.StringToCoTaskMemUTF8(text);
        try
        {
            var p=data;
            var output=new StringBuilder();
            for(int i=0; p!=0 && i<32; i++)
            {
                nint prev=p;
                string? phones=Marshal.PtrToStringUTF8(espeak_TextToPhonemes(ref p,1,2));
                if (!string.IsNullOrWhiteSpace(phones)) output.Append(phones.Trim()).Append(' ');
                if (prev==p) break;
            }
            return output.ToString().Trim().Replace("ɹ̩","ɚ").Replace("ɜː","ɜɹ")
                .Replace("tʃ","ʧ").Replace("dʒ","ʤ").Replace("aɪ","I").Replace("aʊ","W")
                .Replace("eɪ","A").Replace("ɔɪ","Y").Replace("oʊ","O").Replace("ɾ","T")
                .Replace("ɫ","l").Replace("ʔ","t").Replace("ɐ","ə");
        }
        finally { Marshal.FreeCoTaskMem(data); }
    }
    public static float[] Synthesize(SpeechPart part,VoiceProfile settings)
    {
        string name=(part.Bengali ? "bn" : "en-us") + (settings.Whisper ? "+whisperf" : "+f3");
        if(espeak_SetVoiceByName(name)!=0) throw new InvalidDataException("Missing voice.");
        espeak_SetParameter(1,155*settings.Speed/100,0);
        espeak_SetParameter(3,50+settings.Pitch*4,0);
        espeak_SetParameter(4,18+settings.Expression*7/10,0);
        var buffer=new List<float>();
        Output receive=(samples,n,_) =>
        {
            if (samples==0 || n<=0) return 0;
            if (n>Rate*5 || buffer.Count>Rate*60) return 1;
            short[] slice=new short[n];
            Marshal.Copy(samples,slice,0,n);
            foreach(short value in slice) buffer.Add(value/32768f);
            return 0;
        };
        espeak_SetSynthCallback(receive);
        byte[] bytes=Encoding.UTF8.GetBytes(part.Text+"\0");
        int result=espeak_Synth(bytes,(nuint)bytes.Length,0,1,0,1,0,0);
        GC.KeepAlive(receive);
        if(result!=0 || buffer.Count==0) throw new InvalidDataException("Synthesis failed.");
        return buffer.ToArray();
    }
}
