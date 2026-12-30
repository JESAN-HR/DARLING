using System.Text.Json;
using System.Text.RegularExpressions;
using Darling.Core;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace Darling.Voice;

internal sealed class Neural : IDisposable
{
    private readonly InferenceSession session;
    private readonly Dictionary<string,long> vocab;
    private readonly byte[] heart=File.ReadAllBytes("heart.bin"), sarah=File.ReadAllBytes("sarah.bin");
    internal Neural(int threads)
    {
        using var doc=JsonDocument.Parse(File.ReadAllBytes("tokenizer.json"));
        vocab=doc.RootElement.GetProperty("model").GetProperty("vocab").Deserialize<Dictionary<string,long>>()!;
        using var options=new SessionOptions
        {
            IntraOpNumThreads=threads,InterOpNumThreads=1,ExecutionMode=ExecutionMode.ORT_SEQUENTIAL,
            GraphOptimizationLevel=GraphOptimizationLevel.ORT_ENABLE_ALL, LogSeverityLevel=OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR
        };
        OrtEnv.Instance().DisableTelemetryEvents();
        session=new InferenceSession("kokoro.onnx",options);
    }

    public float[] Synthesize(string text, VoiceProfile profile, double pitch)
    {
        var parts=Regex.Split(text,@"([,;:.!?…]+)");
        var tokens=new List<long>();
        foreach(var part in parts.Where(p=>!string.IsNullOrWhiteSpace(p)))
        {
            string value=char.IsPunctuation(part[0]) && !part.Any(char.IsLetterOrDigit) ? part : Formant.Phonemes(part);
            foreach(char c in value)
                if (vocab.TryGetValue(c.ToString(),out long code) && code>0) tokens.Add(code);
            if (part.EndsWith(' ')) tokens.Add(16);
        }
        if (tokens.Count is <1 or >508) throw new InvalidDataException("Unsupported token count.");
        int offset=(tokens.Count-1)*1024;
        float mix=profile.Engine==Engine.Velvet ? .29f : .72f;
        float[] style=new float[256];
        for(int i=0;i<style.Length;i++)
            style[i]=mix*BitConverter.ToSingle(heart,offset+4*i)+(1-mix)*BitConverter.ToSingle(sarah,offset+4*i);
        long[] sequence=[0,..tokens,0];
        var inputs=new[]
        {
            NamedOnnxValue.CreateFromTensor("input_ids",new DenseTensor<long>(sequence,[1,sequence.Length])),
            NamedOnnxValue.CreateFromTensor("style",new DenseTensor<float>(style,[1,256])),
            NamedOnnxValue.CreateFromTensor("speed",new DenseTensor<float>(new float[]{(float)(profile.Speed/100d/pitch)},[1]))
        };
        using var outputs=session.Run(inputs);
        return outputs.First().AsTensor<float>().ToArray();
    }

    public void Dispose()=>session.Dispose();
}
