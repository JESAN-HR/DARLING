using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Darling.Desktop;

// UI Automation supplies physical pixels. Draw a short-lived transparent frame without taking focus.
internal sealed class ButtonOutline : Window
{
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")] private static extern nint GetWindowLongPtrW(nint hwnd,int index);
    [DllImport("user32.dll")] private static extern nint SetWindowLongPtrW(nint hwnd,int index,nint style);

    internal ButtonOutline(Rect bounds)
    {
        WindowStyle=WindowStyle.None;
        AllowsTransparency=true;
        Background=Brushes.Transparent;
        ShowInTaskbar=false;
        ShowActivated=false;
        Focusable=false;
        IsHitTestVisible=false;
        ResizeMode=ResizeMode.NoResize;
        Width=Height=1;
        var marker=new Grid();
        marker.Children.Add(new Border { BorderBrush=Brushes.LightPink,BorderThickness=new(3),CornerRadius=new(8) });
        marker.Children.Add(new System.Windows.Shapes.Path
        {
            Data=Geometry.Parse("M1,1 L4,22 L9,16 L15,26 L20,23 L14,13 L22,12 Z"),
            Fill=Brushes.DeepPink,Stroke=Brushes.White,StrokeThickness=1.5,
            HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom
        });
        Content=marker;
        var hwnd=new WindowInteropHelper(this).EnsureHandle();
        const int extendedStyle=-20, transparent=0x20, noActivate=0x08000000;
        if(SetWindowLongPtrW(hwnd,extendedStyle,GetWindowLongPtrW(hwnd,extendedStyle)|transparent|noActivate)==0 ||
           !SetWindowPos(hwnd,-1,(int)bounds.X-2,(int)bounds.Y-2,(int)bounds.Width+4,(int)bounds.Height+4,0x10))
        { Close(); throw new InvalidOperationException(); }
    }
}
