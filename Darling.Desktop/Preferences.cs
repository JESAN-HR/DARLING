using System.Text.Json;
using Microsoft.Win32;

namespace Darling.Desktop;

public partial class Panel
{
    private bool CanChange(bool requireKey = false)
    {
        if (privateSession || assistant.Queue.Stopped || assistant.Queue.Busy || (requireKey && !Available))
        {
            Reply.Text = "Unavailable. Check private mode, running tasks and Stop status.";
            return false;
        }
        return true;
    }

    private void LoadSettings()
    {
        var settings = store.Preferences;
        AssistantName.Text = settings.Name;
        Phrase.Text = settings.Phrase;
        Short.IsChecked = settings.ShortReplies;
        Reduced.IsChecked = settings.ReducedMotion;
        QuietHours.IsChecked = settings.QuietHours;
        StartHour.SelectedItem = settings.QuietStart;
        EndHour.SelectedItem = settings.QuietEnd;
        Welcome.Visibility = settings.Welcomed ? Visibility.Collapsed : Visibility.Visible;
        WelcomeText.Text = "Mic off by default. Hands-free is local and optional.";
        Tint.Value=settings.GlassOpacity;
        SetGlass();
        PanelKey.SelectedItem = settings.CommandKey;
        StopKey.SelectedItem = settings.StopKey;
        LanguageChoice.SelectedItem = settings.Language;
        StudyCalc.IsChecked = store.Study.Calculator;
        StudyNotes.IsChecked = store.Study.Notepad;
    }

    private void Apply(Settings value)
    {
        EndHandsFree();
        store.SaveSettings(value);
        keys?.Rebind(value);
        ShortcutStatus();
        LoadSettings();
        Reply.Text = "Preferences saved locally.";
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        if (!CanChange()) return;
        try
        {
            Apply(store.Preferences with
            {
                QuietHours=QuietHours.IsChecked==true, QuietStart=(int)StartHour.SelectedItem, QuietEnd=(int)EndHour.SelectedItem,
                Welcomed=true,
                Name = AssistantName.Text.Trim(), Phrase = Phrase.Text.Trim(),
                CommandKey = (string)PanelKey.SelectedItem, StopKey = (string)StopKey.SelectedItem,
                Language = (string)LanguageChoice.SelectedItem, ShortReplies = Short.IsChecked == true,
                ReducedMotion = Reduced.IsChecked == true
            });
        }
        catch (InvalidDataException) { Reply.Text = "Check name, phrase, distinct quiet hours and shortcuts."; }
    }
    private void Reset(object sender, RoutedEventArgs e) { if (CanChange()) Apply(new()); }
    private void Export(object sender, RoutedEventArgs e)
    {
        if (!CanChange(true)) return;
        var dialog = new SaveFileDialog { Title = "Export readable preferences without reminders or undo data",
            FileName="Darling-preferences.json", Filter="JSON|*.json", OverwritePrompt=true };
        if (dialog.ShowDialog(this) != true || !CanChange(true)) return;
        try
        {
            DemoWorkspace.CheckLocal(Path.GetDirectoryName(dialog.FileName)!);
            if (MessageBox.Show(this, "Save readable settings, nickname, corrections, pronunciations and study apps here?\n" + dialog.FileName,
                "Confirm export",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No) != MessageBoxResult.Yes || !CanChange(true)) return;
            using var stream = new FileStream(dialog.FileName,FileMode.CreateNew,FileAccess.Write);
            JsonSerializer.Serialize(stream, new { store.Preferences, store.Study, store.Voice, store.Personality, store.Pronunciations, store.Corrections }, new JsonSerializerOptions { WriteIndented=true });
            Reply.Text = "Preferences exported.";
        }
        catch (Exception) { Reply.Text = "Export not verified. Choose a new file on a local drive."; }
    }
    private void Clear(object sender, RoutedEventArgs e)
    {
        if (!CanChange(true) || MessageBox.Show(this,
            "Clear preferences, study apps, reminders, event history and undo records? This cannot be undone. Demo files, exports and migration backups will remain.",
            "Clear DARLING records", MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No) != MessageBoxResult.Yes || !CanChange(true)) return;
        EndHandsFree();
        VoiceApps.IsChecked=false;
        RevokeReader();
        ClearLists();
        ClearSearch();
        assistant.Revoke();
        DropReview();
        store.ClearRecords();
        Disconnect();
        EraseConversation();
        ReadChat.IsChecked=false;
        Input.Clear();
        LanguageView();
        LoadVoice();
        LoadSettings();
        keys?.Rebind(store.Preferences);
        ShortcutStatus();
        RefreshToday();
        RefreshTasks();
        Reply.Text = "Local records cleared. Demo files and backups remain.";
    }

    private void SaveRoutine(object sender, RoutedEventArgs e)
    {
        if (!CanChange(true)) return;
        store.SaveStudy(new(StudyCalc.IsChecked == true, StudyNotes.IsChecked == true));
        Reply.Text = "Study apps saved. Use “Study mode chalu koro”.";
    }
    private void ChooseFolder(object sender, RoutedEventArgs e)
    {
        if (!CanChange(true)) return;
        var dialog = new OpenFolderDialog { Title="Allow opening a local study folder for 15 minutes" };
        if (dialog.ShowDialog(this) != true || !CanChange(true)) return;
        try { assistant.GrantStudyFolder(dialog.FolderName); Grants(); Reply.Text = "Study folder granted for 15 minutes."; }
        catch (Exception) { Reply.Text = "Choose an existing local folder without links."; }
    }
    private void Grant(object sender, RoutedEventArgs e)
    {
        if (!CanChange(true)) return;
        var slot = int.Parse((string)((System.Windows.Controls.Button)sender).CommandParameter);
        DropReview();
        assistant.Demo?.Revoke();
        try
        {
            assistant.Demo = DemoWorkspace.Grant(paths, slot, user, store, clock);
            Reply.Text = "Demo ready. Choose Organize PDFs to preview changes.";
        }
        catch (Exception) { Reply.Text = "Demo unavailable. Check for missing or linked folders."; }
        Grants();
    }
    private void Revoke(object sender, RoutedEventArgs e)
    {
        Disconnect();
        EndHandsFree();
        VoiceApps.IsChecked=false;
        RevokeReader();
        ClearLists();
        ClearSearch();
        assistant.Revoke();
        DropReview();
        Grants();
        Reply.Text = "Temporary grants revoked.";
    }
    private void Grants()
    {
        FolderLabel.Text = assistant.StudyFolder != null && assistant.FolderExpiry > clock.GetUtcNow()
            ? $"{assistant.StudyFolder} · until {assistant.FolderExpiry.ToLocalTime():T}" : "No study folder access";
        Granted.Text = (assistant.Demo is { Active: true } d ? $"{d.Root} · until {d.Expires.ToLocalTime():T}" :
            "No demo access") + "\n" + FolderLabel.Text;
    }
    private void Privacy(object sender, RoutedEventArgs e)
    {
        Disconnect();
        EndHandsFree();
        VoiceApps.IsChecked=false;
        if (assistant.Queue.Busy)
        {
            PrivateBox.IsChecked = privateSession;
            Reply.Text = "Cancel or finish the active task before switching sessions.";
            return;
        }
        Snippet.Clear();
        Heard.Clear();
        Explanation.Text = "";
        privateSession = assistant.Private = PrivateBox.IsChecked == true;
        EraseConversation();
        ReadChat.IsChecked=false;
        RevokeReader();
        ClearLists();
        ClearSearch();
        assistant.Revoke();
        DropReview();
        Input.Clear();
        ActiveTask.Text = "No pending tasks";
        RefreshToday();
        RefreshTasks();
        Grants();
        LanguageView();
        LoadVoice();
        Reply.Text = privateSession ? "Private session. Saving and reminders paused." : "Local session resumed.";
    }
}
