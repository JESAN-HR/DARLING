using System.Windows.Controls;

namespace Darling.Desktop;
public partial class Panel
{
    private readonly LocalSpeech speech = new();
    private CancellationTokenSource? mute;
    private void LanguageView()
    {

        Corrections.ItemsSource = privateSession ? Array.Empty<Correction>() : store.Corrections;
        if (Replacement.ItemsSource == null)
        {
            Replacement.ItemsSource = Router.Aliases.Select(a => a.English);
            Replacement.SelectedIndex = 0;
        }
    }
    private void Explain(object sender,RoutedEventArgs e)
    {
        Explanation.Text = LanguageHelp.Explain(Snippet.SelectedText.Length == 0 ? Snippet.Text : Snippet.SelectedText);
    }
    private void ClearSnippet(object sender,RoutedEventArgs e)
    {
        Snippet.Clear();
        Explanation.Text = "";
    }
    private void Teach(object sender,RoutedEventArgs e)
    {
        if (!CanChange(true)) return;
        try
        {
            var correction = new Correction(Heard.Text.Trim(),(string)Replacement.SelectedItem).Validate();
            store.SaveCorrections(store.Corrections.Where(c => Router.Normalize(c.Heard) != Router.Normalize(correction.Heard))
                .Append(correction).ToArray());
            Heard.Clear();
            LanguageView();
            Reply.Text = "Saved. Matching a correction only drafts a command.";
        }
        catch (InvalidDataException) { Reply.Text = "Use a new phrase of 1–80 characters. Maximum 50 corrections."; }
    }
    private void ForgetCorrection(object sender,RoutedEventArgs e)
    {
        if (!CanChange(true) || Corrections.SelectedItem is not Correction c) return;
        store.SaveCorrections(store.Corrections.Where(x=>x!=c).ToArray());
        LanguageView();
    }
    private async void ReadReply(object sender,RoutedEventArgs e)
    {
        await Speak(Reply.Text,DraftVoice(),store.Personality,lastScript);
    }
    private void Mute(object sender,RoutedEventArgs e)
    {
        EndHandsFree();
        CancelMicrophone();
        mute?.Cancel();
    }
}
