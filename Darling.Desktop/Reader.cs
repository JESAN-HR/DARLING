using System.Windows.Interop;

namespace Darling.Desktop;

public partial class Panel
{
    private ButtonReader? reader;
    private void GrantButton(object sender,RoutedEventArgs e)
    {
        if (!CanChange(true)) return;
        RevokeReader();
        try
        {
            reader=ButtonReader.Calculator(new WindowInteropHelper(this).Handle);
            ButtonScope.Text=$"Calculator button · until {reader.Expires.ToLocalTime():T}";
            Input.Text="Eta ki?";
            Input.Focus();
            Input.CaretIndex=Input.Text.Length;
            Reply.Text="Point at a visible Calculator button without clicking, then press Enter.";
        }
        catch { Reply.Text="Open exactly one Calculator window and try again."; }
    }
    private void RevokeReader()
    {
        reader?.Revoke();
        reader=null;
        ButtonScope.Text="No window access";
        if(Reply.Text.StartsWith("UI Automation ·")) Reply.Text="Window access ended.";
    }
    private async Task InspectButton()
    {
        if (reader is not { Active:true } grant || !CanChange(true))
        {
            Reply.Text="Grant one Calculator button read in Access first.";
            return;
        }
        var plan=Plan.Create(Source.Typed,new InspectStep(grant.Identity));
        Reply.Text="Reading the selected Calculator button…";
        var result=await assistant.Queue.Submit(plan.Id,"control.read",ticket=>
        {
            Registry.Require(plan,new(Available,privateSession,Window:grant.Active ? grant.Identity : null));
            string label=grant.Read(ticket);
            return Task.FromResult(new Report(Outcome.Verified,$"UI Automation · Calculator button “{label}”"));
        });
        if(grant==reader && grant.Active && !assistant.Queue.Stopped)
        {
            grant.Revoke();
            ButtonScope.Text="Read complete · access ended";
            Reply.Text=result.State==Outcome.Verified ? result.Message : "No verified button. Check the window and focus, then grant again.";
        }
    }
}
