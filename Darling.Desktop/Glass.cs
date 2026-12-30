using System.Windows.Input;
using System.Windows.Threading;
namespace Darling.Desktop;

public partial class Panel
{
    private DispatcherTimer? glassDelay;
    private void SetGlass()
    {
        if(orb==null || Tint==null) return;
        int amount=SystemParameters.HighContrast ? 100 : (int)Tint.Value;
        GlassLayer.Opacity=amount/100d;
        orb.Tint(amount);
    }
    private void TintChanged(object sender,RoutedPropertyChangedEventArgs<double> e)
    {
        SetGlass();
        if(!IsLoaded || privateSession || assistant.Queue.Stopped || store.Preferences.GlassOpacity==(int)e.NewValue) return;
        if(glassDelay==null)
        {
            glassDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
            glassDelay.Tick+=(_,_)=>{
                glassDelay.Stop();
                if(!privateSession && !assistant.Queue.Stopped && !exiting)
                    store.SaveSettings(store.Preferences with {GlassOpacity=(int)Tint.Value});
            };
        }
        glassDelay.Stop();
        glassDelay.Start();
    }
    private void MoveWindow(object sender, MouseButtonEventArgs e)
    {
        if(e.LeftButton==MouseButtonState.Pressed) DragMove();
    }
    private void AddReminder(object sender,RoutedEventArgs e)
    {
        Input.Text="Remind me in 10 minutes: ";
        Input.Focus();
        Input.Select(13,2);
        Reply.Text="Choose the number of minutes and enter a message after the colon.";
    }
    private void Minimize(object sender,RoutedEventArgs e)=>WindowState=WindowState.Minimized;
}
