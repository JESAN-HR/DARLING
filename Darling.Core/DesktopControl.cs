namespace Darling.Core;

public enum DesktopIntent { Read, Click, Type, Release, Unsupported, Point, Explain, Scroll, Ocr, Vision }

public sealed record DesktopRequest(DesktopIntent Intent,string Value="",bool Pointer=false)
{
    private static readonly string[] Numbers=["zero","one","two","three","four","five","six","seven","eight","nine"];
    public static bool IsKey(string value) => Guide.Buttons.Contains(value) ||
        value.Length==1 && char.IsAsciiDigit(value[0]);

    public static bool ValidQuestion(string value)=>value.Length is >0 and <=160 &&
        value.Any(char.IsLetter) && value.All(c=>char.IsAsciiLetterOrDigit(c) || " ,.-'?!".Contains(c));
    public const string Describe="Describe this image in one short sentence.";

    public static DesktopRequest? Parse(string text)
    {
        var key=Router.Normalize(text).Replace('’','\'');
        if(key is "describe my screen" or "describe this window" or "what do you see on my screen" or
            "what can you see on my screen" or "স্ক্রিনে কী দেখছ" or "screen e ki dekhcho")
            return new(DesktopIntent.Vision,Describe);
        if(key is "describe near my pointer" or "what is under my cursor" or "describe this image")
            return new(DesktopIntent.Vision,Describe,true);
        foreach(var prefix in new[]{"look at my screen","look near my pointer"})
        {
            if(key==prefix) return new(DesktopIntent.Vision,Describe,prefix.Contains("pointer"));
            if(!key.StartsWith(prefix+" ",StringComparison.Ordinal) && !key.StartsWith(prefix+",",StringComparison.Ordinal) &&
               !key.StartsWith(prefix+":",StringComparison.Ordinal)) continue;
            string question=key[prefix.Length..].TrimStart(' ',',',':','-').TrimEnd()+"?";
            return ValidQuestion(question) ? new(DesktopIntent.Vision,question,prefix.Contains("pointer"))
                : new(DesktopIntent.Unsupported);
        }
        if(key is "read near my pointer" or "read near the pointer" or "read under my mouse" or
            "read under my cursor" or "read this area" or "কার্সরের কাছে পড়ো" or "cursor er kache poro")
            return new(DesktopIntent.Ocr);
        if(key is "what does that do" or "what does it do" or "explain that button" or "what is that for")
            return new(DesktopIntent.Explain);
        if(key is "what's on my screen" or "what is on my screen" or "read my screen" or
            "read the screen" or "read the display" or "read notepad" or "স্ক্রিনে কী আছে" or "screen e ki ache")
            return new(DesktopIntent.Read);
        if(key is "stop sharing" or "stop watching" or "release window") return new(DesktopIntent.Release);
        if(key.StartsWith("type ",StringComparison.Ordinal))
        {
            string phrase=text.TrimStart()[5..].Trim();
            return ValidText(phrase) ? new(DesktopIntent.Type,phrase) : new(DesktopIntent.Unsupported);
        }
        if(key is "scroll up" or "scroll down") return new(DesktopIntent.Scroll,key[7..]);
        bool point=key.StartsWith("show me ") || key.StartsWith("point to ");
        if(!point && !key.StartsWith("click ",StringComparison.Ordinal) && !key.StartsWith("press ",StringComparison.Ordinal))
            return null;
        string name=point ? key[(key.StartsWith("show me ")?8:9)..] : key[6..];
        if(name.StartsWith("the ",StringComparison.Ordinal)) name=name[4..];
        if(name.EndsWith(" button",StringComparison.Ordinal)) name=name[..^7];
        int i=Array.IndexOf(Numbers,name);
        if(i>=0) name=i.ToString();
        name=name switch { "+"=>"plus","-"=>"minus","="=>"equals","%" =>"percent","times"=>"multiply",_=>name };
        var button=Guide.Buttons.FirstOrDefault(b=>b.Equals(name,StringComparison.OrdinalIgnoreCase)) ?? name;
        if(!IsKey(button) && point && (Guide.Find(text)!=null || !SafeLabel(button))) return null;
        return IsKey(button) || SafeLabel(button) ? new(point?DesktopIntent.Point:DesktopIntent.Click,button) : new(DesktopIntent.Unsupported);
    }

    public static bool SafeLabel(string label) => label.Length is >0 and <=64 && label.Any(char.IsLetterOrDigit) &&
        label.All(c=>char.IsLetterOrDigit(c) || c is ' ' or '-' or '_') &&
        !System.Text.RegularExpressions.Regex.IsMatch(label,
            @"\b(delete|remove|erase|clear|reset|send|share|post|publish|buy|pay|order|subscribe|confirm|accept|agree|allow|grant|submit|transfer|password|account|pin|otp|sign|login|log|install|download|admin|run|execute|save|apply|close|quit|exit|cancel|security|unlock|approve|disable|enable|update|uninstall|ok|yes|no|not|never|then|and)\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    public static string ExplainKey(string key)=>key switch
    {
        "Plus"=>"Plus adds the next number.","Minus"=>"Minus subtracts the next number.",
        "Multiply"=>"Multiply takes the product of two numbers.","Divide"=>"Divide divides by the next number.",
        "Percent"=>"Percent applies a percentage to the current calculation.",
        "Equals"=>"Equals evaluates the calculation.","Backspace"=>"Backspace removes the last digit.",
        "Square root"=>"Square root finds the nonnegative number that squares to the current value.",
        "Decimal"=>"Decimal starts the fractional part of a number.",
        _=>"This key enters the digit "+key+"."
    };

    public static bool ValidText(string text) => !string.IsNullOrWhiteSpace(text) && text.Length<=320 &&
        !text.Any(c=>char.IsControl(c) || char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format);
}

public sealed record ViewStep(Guid Session):Step("window.live",Session.ToString());
public sealed record ClickStep(Guid Session,string Button):Step("window.click",Session.ToString());
public sealed record InsertStep(Guid Session,string Text):Step("window.write",Session.ToString());
public sealed record NavigateStep(Guid Session,string Label,bool Scroll=false):Step("window.navigate",Session.ToString());
public sealed record TabStep(Guid Session,DesktopRequest Request):Step("tab.request",Session.ToString())
{
    public bool Valid=>Request switch
    {
        {Intent:DesktopIntent.Read,Value:""}=>true,
        {Intent:DesktopIntent.Scroll,Value:"up" or "down"}=>true,
        {Intent:DesktopIntent.Point or DesktopIntent.Click}=>DesktopRequest.SafeLabel(Request.Value),
        {Intent:DesktopIntent.Type}=>DesktopRequest.ValidText(Request.Value),
        _=>false
    };
}
