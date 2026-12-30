using Darling.Core;

namespace Darling.Desktop;

public partial class Panel
{
    private Comparison? comparison;
    private int listVersion;
    private void ClearLists()
    {
        listVersion++;
        comparison=null;
        Following.Clear();
        Followers.Clear();
        OwnerLogin.Clear();
        OwnerNumber.Clear();
        Filter.Clear();
        ComparisonText.Text="";
    }
    private void CloseLists(object sender,RoutedEventArgs e) => ClearLists();

    private async void CompareLists(object sender,RoutedEventArgs e)
    {
        if (assistant.Queue.Stopped || assistant.Queue.Busy) return;
        int generation=++listVersion;
        comparison=null;
        ComparisonText.Text="";
        if (!long.TryParse(OwnerNumber.Text,out long id))
        { ComparisonText.Text="Enter the expected numeric owner ID."; return; }
        var owner=new Account(id,OwnerLogin.Text.Trim());
        string a=Following.Text,b=Followers.Text;
        Comparison? result=null;
        var plan=Plan.Create(Source.Typed,new CompareStep());
        var status=await assistant.Queue.Submit(plan.Id,"lists.compare",t=>
        {
            Registry.Require(plan,new(Available,privateSession));
            t.Check();
            result=Relationships.Compare(owner,Relationships.Parse(a),Relationships.Parse(b),clock.GetUtcNow());
            t.Check();
            return Task.FromResult(new Report(Outcome.Verified,""));
        });
        if (assistant.Queue.Stopped || generation!=listVersion) return;
        comparison=status.State==Outcome.Verified ? result : null;
        FilterLists(sender,e);
    }
    private void FilterLists(object sender,RoutedEventArgs e)
    {
        ComparisonText.Text=comparison?.Display(Filter.Text.Trim()) ??
            "No verified local pair. Check owner, dates, pages, counts and access. See docs/LISTS.md.";
    }
    private void ListChanged(object sender,System.Windows.Controls.TextChangedEventArgs e)
    {
        listVersion++;
        comparison=null;
        if (ComparisonText!=null) ComparisonText.Text="";
    }
}
