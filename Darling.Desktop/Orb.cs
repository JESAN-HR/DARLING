using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

namespace Darling.Desktop;

internal sealed partial class Orb : Window
{
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint window, nint after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out RectNative rect);
    [StructLayout(LayoutKind.Sequential)]
    private struct RectNative { public int Left, Top, Right, Bottom; }
    private Point start;
    private bool dragged;
    private readonly Action<int,int> save;
    internal static ImageSource Logo { get; } = (DrawingImage)Application.LoadComponent(
        new Uri("/Darling.Desktop;component/Assets/DarlingMark.xaml",UriKind.Relative));
    internal static FrameworkElement Symbol()
    {
        var img=new Image { Source=Logo,Width=54,Height=54 };
        RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
        return img;
    }
    internal static System.Drawing.Icon TrayIcon()
    {
        using var stream=Application.GetResourceStream(new Uri("pack://application:,,,/Darling.Desktop;component/Assets/Darling.ico")).Stream;
        using var icon=new System.Drawing.Icon(stream,32,32);
        return (System.Drawing.Icon)icon.Clone();
    }
    public void Tint(int amount)
    {
        if(Content is Border shell)
        {
            var surface = new LinearGradientBrush(Color.FromRgb(97,28,45),Color.FromRgb(14,11,16),58) {Opacity=amount/100d};
            shell.Background=surface;
        }
    }

    public Orb(Settings settings, Action show, Action compact, Action stop, Action toggleMic, Action<int,int> save)
    {
        this.save=save;
        InitializeComponent();
        glyph.Source=Logo;
        type.Click+=(_,_)=>compact();
        mic.Click+=(_,_)=>toggleMic();
        emergency.Click+=(_,_)=>stop();
        open.PreviewMouseLeftButtonDown += (_, e) => { start = e.GetPosition(this); dragged = false; };
        open.PreviewMouseMove += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed || dragged || (e.GetPosition(this)-start).Length < 5) return;
            dragged = true;
            open.ReleaseMouseCapture();
            if (Mouse.LeftButton == MouseButtonState.Pressed) DragMove();
            Place(null);
        };
        open.Click += (_, _) => { if (!dragged) show(); dragged = false; };
        Tint(settings.GlassOpacity);
        Loaded += (_, _) => Place(settings);
        Closing += (_, e) => { if (!Exiting) { e.Cancel=true; Hide(); } };
    }
    public bool Exiting { get; set; }
    public void SetState(string value, bool reduced, bool audioActive=false)
    {
        status.Text=value;
        string hint=audioActive ? "Mute and end listening" : "Talk once · microphone for up to 12 seconds";
        mic.ToolTip=hint;
        AutomationProperties.SetName(mic,hint);
        mic.Content=audioActive ? "\uE74F" : "\uE720";
        mic.Background=new SolidColorBrush(audioActive ? Color.FromRgb(171,27,60) : Color.FromArgb(66,255,130,153));
        glyph.BeginAnimation(OpacityProperty, !reduced && value == "Acting" ?
            new DoubleAnimation(1,.62,TimeSpan.FromMilliseconds(600)) { AutoReverse=true, RepeatBehavior=RepeatBehavior.Forever } : null);
    }

    private void Place(Settings? initial)
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (!GetWindowRect(handle, out var rect)) return;
        int w = rect.Right-rect.Left, h = rect.Bottom-rect.Top;
        var area = Forms.Screen.PrimaryScreen!.WorkingArea;
        int x = initial == null ? rect.Left : initial.OrbX ?? area.Right-w-24;
        int y = initial == null ? rect.Top : initial.OrbY ?? area.Bottom-h-24;
        area = Forms.Screen.FromPoint(new(x,y)).WorkingArea;
        x = Math.Clamp(x, area.Left, Math.Max(area.Left,area.Right-w));
        y = Math.Clamp(y, area.Top, Math.Max(area.Top,area.Bottom-h));
        SetWindowPos(handle,0,x,y,0,0,0x15);
        if (initial == null) save(x,y);
    }
}
