using System.Windows.Interop;

namespace Darling.Desktop;

public partial class Panel
{
    private ButtonReader? reader;
    private ButtonOutline? outline;

    private async void LocateCalculatorButton(object sender,RoutedEventArgs e)
    {
        if(!CanChange(true) || CalculatorKey.SelectedItem is not string button || FocusMode.IsChecked==true) return;
        EndHandsFree();
        RevokeReader();
        ButtonReader grant;
        try { reader=grant=ButtonReader.Calculator(new WindowInteropHelper(this).Handle); }
        catch { Reply.Text="Open one Standard Calculator beside DARLING first."; return; }
        ButtonScope.Text=$"Finding {button} once…";
        var plan=Plan.Create(Source.Typed,new InspectStep(grant.Identity));
        Rect bounds=Rect.Empty;
        var result=await assistant.Queue.Submit(plan.Id,"control.read",ticket=>
        {
            Registry.Require(plan,new(Available,privateSession,Window:grant.Active ? grant.Identity : null));
            var match=grant.Locate(button,ticket);
            bounds=match.Bounds;
            return Task.FromResult(new Report(Outcome.Verified,$"UI Automation · Calculator button “{match.Label}”"));
        });
        if(reader!=grant || assistant.Queue.Stopped || exiting) return;
        bool show=grant.Active && result.State==Outcome.Verified && IsVisible && current=="Access" &&
            button==CalculatorKey.SelectedItem as string;
        RevokeReader();
        if(!show) { Reply.Text="Couldn't verify the button. Keep Calculator visible and DARLING focused."; return; }
        Reply.Text=result.Message;
        ShowOutline(bounds);
    }
    private async void ShowOutline(Rect bounds)
    {
        outline?.Close();
        try
        {
            var mark=outline=new ButtonOutline(bounds);
            mark.Show();
            await Task.Delay(TimeSpan.FromSeconds(5));
            if(outline==mark) RevokeReader();
        }
        catch { RevokeReader(); Reply.Text="Couldn't show the outline."; }
    }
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
        outline?.Close();
        outline=null;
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
