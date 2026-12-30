using Microsoft.Win32;

namespace Darling.Desktop;
public partial class Panel
{
    private DocumentSearch? search;
    private void SelectSearch(object sender, RoutedEventArgs e)
    {
        if (FocusMode.IsChecked==true) { Reply.Text="Search paused in Focus mode."; return; }
        if (!CanChange(true)) return;
        var dialog = new OpenFolderDialog { Title = "Allow reading non-sensitive .txt and .md files for 10 minutes" };
        if (dialog.ShowDialog(this)!=true || !CanChange(true)) return;
        ClearSearch();
        try
        {
            search = new(dialog.FolderName,clock);
            SearchScope.Text = $"{search.Folder} · until {search.Expires.ToLocalTime():T}";
        }
        catch { SearchScope.Text = "Select a local subfolder without links."; }
    }
    private void ClearSearch()
    {
        search?.Revoke();
        search = null;
        QueryText.Clear();
        SearchScope.Text = "No search access";
        Excerpts.Text = "";
    }
    private async void FindText(object sender,RoutedEventArgs e)
    {
        if (search is not { Active:true } grant || !CanChange(true)) { Excerpts.Text="Select a search folder first."; return; }
        var term=QueryText.Text.Trim();
        var plan=Plan.Create(Source.Typed,new SearchStep(grant.Folder,term));
        Excerpts.Text = "Reading selected folder…";
        var result=await assistant.Queue.Submit(plan.Id,"documents.find",ticket =>
        {
            Darling.Core.Registry.Require(plan,new(Available,privateSession,Search:grant.Active ? grant.Folder : null));
            return Task.FromResult(grant.Find(term,ticket));
        });
        if (search==grant && grant.Active && !assistant.Queue.Stopped) Excerpts.Text=result.Message;
    }
}
