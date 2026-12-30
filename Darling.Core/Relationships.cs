using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Darling.Core;

public sealed record Account(long Id, string Login);
public sealed record ListPage(int Number, int Status, Account[] Users);
public sealed record Snapshot(Account Owner, string Kind, DateTimeOffset At, int Total,
    int PageCount, bool Complete, ListPage[] Pages);
public sealed record Comparison(Account[] Mutual,Account[] FollowingOnly,Account[] FollowersOnly,DateTimeOffset At)
{
    public string Display(string filter)
    {
        string Section(string label,Account[] users)
        {
            var hits=users.Where(x=>x.Login.Contains(filter,StringComparison.OrdinalIgnoreCase)).ToArray();
            return $"{label} · {users.Length}\n" + string.Join("\n",hits.Take(100)
                .Select(a=>$"{a.Login}    https://github.com/{a.Login}")) +
                (hits.Length>100 ? "\nFirst 100 shown. Narrow the filter." : "");
        }
        return $"Local comparison · {At:u} · identity and completeness declared by files only\n\n" +
            Section("Mutual",Mutual)+"\n\n"+Section("Following only",FollowingOnly)+"\n\n"+Section("Followers only",FollowersOnly);
    }
}

public static partial class Relationships
{
    [GeneratedRegex(@"^[A-Za-z0-9](?:[a-zA-Z0-9-]{0,37}[a-zA-Z0-9])?\z")]
    private static partial Regex Login();
    private static readonly JsonSerializerOptions Options = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true,
        AllowDuplicateProperties = false, MaxDepth=10
    };
    public static Snapshot Parse(string input)
    {
        if (input.Length>1_000_000) throw new InvalidDataException();
        try { return JsonSerializer.Deserialize<Snapshot>(input,Options) ?? throw new InvalidDataException(); }
        catch (JsonException) { throw new InvalidDataException("Malformed snapshot."); }
    }
    public static Comparison Compare(Account expected,Snapshot following,Snapshot followers,DateTimeOffset now)
    {
        static bool Valid(Account? user) => user is { Id: >0, Login:not null } && Login().IsMatch(user.Login);
        if (!Valid(expected) || following.At != followers.At || now < following.At ||
            now - following.At > TimeSpan.FromHours(24)) throw new InvalidDataException("Check identity and snapshot time.");

        var byId=new Dictionary<long,string>();
        var byName=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        Dictionary<long,Account> Read(Snapshot list, string kind)
        {
            if (list.Kind!=kind || list.Owner!=expected || !list.Complete || list.Pages==null ||
                list.PageCount is <1 or >100 || list.Pages.Length!=list.PageCount || list.Total is <0 or >10000)
                throw new InvalidDataException("Wrong account, kind or incomplete list.");
            var ids=new Dictionary<long,Account>();
            for(int i=0;i<list.PageCount;i++)
            {
                var page=list.Pages[i];
                if (page == null || page.Number!=i+1 || page.Status!=200 || page.Users==null ||
                    page.Users.Length>100 || (page.Users.Length==0 && (list.PageCount!=1 || list.Total!=0)))
                    throw new InvalidDataException("Missing or inaccessible page.");
                foreach(var user in page.Users)
                {
                    if (!Valid(user) || user.Id==expected.Id || user.Login.Equals(expected.Login,StringComparison.OrdinalIgnoreCase) ||
                        (byId.TryGetValue(user.Id,out var old) && old!=user.Login) ||
                        (byName.TryGetValue(user.Login,out var id) && id!=user.Id))
                        throw new InvalidDataException("Changed or invalid user.");
                    byId[user.Id]=user.Login;
                    byName[user.Login]=user.Id;
                    ids[user.Id]=user;
                }
            }
            if (list.Total!=ids.Count) throw new InvalidDataException("Missing accounts.");
            return ids;
        }
        var a=Read(following,"following");
        var b=Read(followers,"followers");
        Account[] Sorted(IEnumerable<Account> users)=>users.OrderBy(u=>u.Login,StringComparer.OrdinalIgnoreCase).ToArray();
        return new(Sorted(a.Values.Where(u=>b.ContainsKey(u.Id))),Sorted(a.Values.Where(u=>!b.ContainsKey(u.Id))),
            Sorted(b.Values.Where(u=>!a.ContainsKey(u.Id))),following.At);
    }
}
