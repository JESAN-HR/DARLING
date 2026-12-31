using System.Windows.Documents;
using System.Windows.Media;

namespace Darling.Desktop;

public partial class Panel
{
    private sealed class Pointer(UIElement target) : Adorner(target)
    {
        protected override void OnRender(DrawingContext dc)
        {
            var bounds=new Rect(AdornedElement.RenderSize);
            bounds.Inflate(3,3);
            dc.DrawRoundedRectangle(null,new Pen(new SolidColorBrush(Color.FromArgb(85,255,46,119)),7),bounds,10,10);
            dc.DrawRoundedRectangle(null,new Pen(Brushes.LightPink,2),bounds,10,10);
            var anchor=new Point(bounds.Right-10,bounds.Bottom-3);
            dc.PushTransform(new TranslateTransform(anchor.X,anchor.Y));
            dc.DrawGeometry(Brushes.DeepPink,new Pen(Brushes.White,1.5),
                Geometry.Parse("M0,0 L3,22 L8,16 L14,26 L19,23 L13,13 L21,12 Z"));
            dc.Pop();
        }
    }
    private Pointer? pointer;
    internal UIElement? Highlighted => pointer?.AdornedElement;
    private void ClearGuide()
    {
        if(pointer==null) return;
        AdornerLayer.GetAdornerLayer(pointer.AdornedElement)?.Remove(pointer);
        pointer=null;
    }

    private string ShowGuide(Guide guide)
    {
        if(assistant.Queue.Stopped || exiting || privateSession || review!=null) return "Guidance paused.";
        ShowPanel();
        lastKey=null;
        lastGuide=guide.Hint;
        ClearGuide();
        if(current!=guide.Page) SelectPage(guide.Page);
        else SetExpanded(true);
        if(guide.CalculatorButton!=null) CalculatorKey.SelectedItem=guide.CalculatorButton;
        if(guide.Control.Length==0) return guide.Hint;
        if(FindName(guide.Control) is not FrameworkElement control) return "Control unavailable.";
        UpdateLayout();
        control.BringIntoView();
        UpdateLayout();
        if(!control.IsVisible || AdornerLayer.GetAdornerLayer(control) is not { } layer)
            return "Check the window size to see this control.";
        pointer=new Pointer(control){IsHitTestVisible=false};
        layer.Add(pointer);
        _=DismissGuide(pointer);
        return guide.Hint;
    }

    private async Task DismissGuide(Pointer mark)
    {
        await Task.Delay(TimeSpan.FromSeconds(9));
        if(pointer==mark) ClearGuide();
    }
}
