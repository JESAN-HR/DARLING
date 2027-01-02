using System.Text.RegularExpressions;

namespace Darling.Core;

public sealed record AppListStep():Step("app.list","local");
public sealed record RegisteredAppStep(string Name):Step("app.registered",Name);
public sealed record WebsiteStep(string Host,bool Chrome=false):Step("browser.home",Host);
public sealed record Destination(string Name,bool Web)
{
    private static readonly Dictionary<string,string> Sites=new()
    {
        ["youtube"]="youtube.com",["you tube"]="youtube.com",["github"]="github.com",
        ["git hub"]="github.com",["google"]="google.com",["gmail"]="mail.google.com",
        ["chatgpt"]="chatgpt.com",["chat gpt"]="chatgpt.com",["wikipedia"]="wikipedia.org",
        ["facebook"]="facebook.com",["instagram"]="instagram.com",["reddit"]="reddit.com",
        ["linkedin"]="linkedin.com",["stack overflow"]="stackoverflow.com",["bing"]="bing.com"
    };
    public static bool HostAllowed(string host)
    {
        if(host.Length>253 || host!=host.ToLowerInvariant() ||
           !Regex.IsMatch(host,@"\A(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}\z")) return false;
        return !host.Split('.').Any(p=>p.StartsWith("xn--",StringComparison.Ordinal)) &&
            host.Split('.')[^1] is not ("localhost" or "local" or "internal" or "lan" or "home" or "onion");
    }

    public static bool AppAllowed(string name) => name.Length is >0 and <=100 &&
        name.Any(char.IsLetterOrDigit) && name.All(c=>char.IsLetterOrDigit(c) || char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.SpacingCombiningMark || c is '\'' or '’' or ' ' or '+' or '-' or '.' or '(' or ')' or '&' or '_' or '#') &&
        !name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) &&
        !Regex.IsMatch(name,@"\b(uninstall|uninstaller|remove|administrator|install|setup|shutdown|restart|regedit|delete|don't|never|cancel)\b",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);

    public static string[] ChromeHosts(string text)
    {
        var hosts=text.ToLowerInvariant().Split([' ', ',', '\n','\r','\t'],StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
        if(hosts.Length is <1 or >12 || hosts.Any(host=>!HostAllowed(host))) throw new InvalidDataException();
        return hosts;
    }

    private static string Clean(string text)
    {
        var key=Router.Normalize(HandsFree.CommandText(text));
        return Regex.Replace(key,@"^(?:(?:can|could|would|will) you |i (?:want|need|would like) you to |i['’]d like you to |please,? |darling,? |(?:okay|ok|hey|um|uh),? ){1,4}","");
    }

    public static bool LaunchAttempt(string text) =>
        Regex.IsMatch(Clean(text),@"^(?:open|launch|start|ওপেন)(?:\b|$)|(?: kholo| খোলো| খুলে দাও| khule dao)[.!?]*$");

    public static Destination[] Requests(string input)
    {
        if(input.Length>270) return [];
        var text=Clean(input);
        var chrome=Regex.Match(text,@"^(?:open|launch|start) (?:the )?(?:google )?c[h]?rome(?: browser)?[,.:]?\s+(?:(?:and |then |and then )?(?:go to|visit|navigate to|open) )(.+)$");
        if(chrome.Success)
        {
            var site=Parse("go to "+chrome.Groups[1].Value);
            if(site is {Web:true}) return [new("chrome",false),site];
            if(!text.Contains("open ",StringComparison.Ordinal) || !text.Contains(" open ")) return [];
        }
        var pair=Regex.Split(text,@"(?:[,.:]?\s+(?:and\s+)?(?:then|than)\s+|,?\s+and\s+(?=open |launch |start ))",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        if(pair.Length==1) return Parse(text) is { } one ? [one] : [];
        if(pair.Length!=2 || Parse(pair[0]) is not {Web:false} a || string.IsNullOrWhiteSpace(pair[1])) return [];
        var b=Parse(pair[1]) ?? Parse("open "+pair[1]);
        if(b is not {Web:false} || Canonical(a.Name)==Canonical(b.Name)) return [];
        return [a,b];
    }

    public static Destination? Parse(string input)
    {
        string key=Clean(input);
        if(key.Length>270 || key.Length==0) return null;
        bool web=false;
        key=Regex.Replace(key,@"(?:,? (?:please|for me|for me please|on my (?:pc|computer)|right now|darling)){1,3}$","");
        if(Regex.IsMatch(key,@"\b(?:no|not|never|cancel|don.t|instead|except)\b")) return null;
        if(key.StartsWith("navigate to ")) { key=key[12..]; web=true; }
        else if(key.StartsWith("go to ")) { key=key[6..]; web=true; }
        else if(key.StartsWith("visit ")) { key=key[6..]; web=true; }
        else if(key.StartsWith("open ")) key=Regex.Replace(key,@"^open (?:up |the app called |the application called |the app |the application )?","");
        else if(key.StartsWith("launch ")) key=key[7..];
        else if(key.StartsWith("start ")) key=key[6..];
        else if(key.StartsWith("ওপেন ")) key=key["ওপেন ".Length..];
        else if(Regex.IsMatch(key,@" (?:kholo|খোলো|খুলে দাও|khule dao|open kore dao|ওপেন করো)$"))
            key=Regex.Replace(key,@" (?:kholo|খোলো|খুলে দাও|khule dao|open kore dao|ওপেন করো)$","");
        else return null;
        // Only collapse an exact echoed object, never a second verb or a correction.
        var echo=Regex.Split(key,@"[,!.?]\s+");
        if(echo.Length==2 && echo[0]==echo[1] && !Regex.IsMatch(echo[0],@"\b(open|start|launch|then|visit)\b")) key=echo[0];
        if(Regex.IsMatch(key,@"\b(?:open|launch|then|visit|instead|but|don't|না)\b") || key.Contains(". ")) return null;
        key=Regex.Replace(key,@"^([\p{L}\p{M}\d +#_-]+) \1$","$1");
        if(key.StartsWith("the ")) key=key[4..];
        bool forceApp=key.StartsWith("app ") || key.EndsWith(" app") || key.EndsWith(" application");
        if(forceApp && !web)
        {
            key=Regex.Replace(key,@"^app | (?:app|application)$","");
            return AppAllowed(key) && key is not ("darling" or "darling desktop") ? new(key,false) : null;
        }
        if(key.EndsWith(" website")) {web=true;key=key[..^8];}
        if(key.EndsWith(" please")) key=key[..^7];
        if(key.StartsWith("the ")) key=key[4..];
        if(key.EndsWith(" browser")) key=key[..^8];
        if(key.EndsWith(" ব্রাউজার")) key=key[..^" ব্রাউজার".Length];
        if(key.StartsWith("https://")) { web=true; key=key[8..]; }
        if(key.EndsWith('/')) key=key[..^1];
        key=key.Replace(" dot ",".").Replace(". ",".");
        if(Sites.TryGetValue(key,out var host)) return new(host,true);
        if(HostAllowed(key) && !key.EndsWith(".exe")) return new(key,true);
        if(web || !AppAllowed(key) || key.EndsWith(" na") || key.EndsWith(" না")) return null;
        if(key is "darling" or "darling desktop") return null;
        return new(key,false);
    }

    public static string Canonical(string name)
    {
        var key=Router.Normalize(name);
        return key switch
        {
            "chrome" or "crome" or "google crome" or "google chrome" or "ক্রোম" or "গুগল ক্রোম"=>"google chrome",
            "ব্রেভ"=>"brave",
            "ms edge" or "edge"=>"microsoft edge",
            "vs code" or "vscode" or "visual studio code"=>"visual studio code",
            "word" or "microsoft word"=>"word",
            "excel" or "microsoft excel"=>"excel",
            "power point" or "microsoft powerpoint"=>"powerpoint",
            "file explorer" or "windows explorer"=>"file explorer",
            "calculator" or "ক্যালকুলেটর"=>"calculator",
            "নোটপ্যাড"=>"notepad",
            _=>key
        };
    }

    public static int Rank(string request,string candidate)
    {
        if(!AppAllowed(request) || !AppAllowed(candidate)) return 0;
        string key=Canonical(request),name=Canonical(candidate);
        if(Router.Normalize(request)==Router.Normalize(candidate)) return 4;
        if(key==name) return 3;
        if(key.StartsWith("my ") && Canonical(key[3..])==name) return 2;
        if(key.Length>=3 && (name==key+" browser" || name==key+" app")) return 2;
        if(key.Length<3 || key.Split(' ').Any(x=>x is "not" or "don't" or "never" or "and" or "না" or "na")) return 0;
        static string Compact(string text)=>new(text.Where(char.IsLetterOrDigit).ToArray());
        if(Compact(key)==Compact(name) && key.All(c=>char.IsLetterOrDigit(c)||c==' ') &&
            name.All(c=>char.IsLetterOrDigit(c)||c==' ')) return 2;
        return (" "+name+" ").Contains(" "+key+" ",StringComparison.Ordinal) ? 1 : 0;
    }
}
