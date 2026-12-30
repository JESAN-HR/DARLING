using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

namespace Darling.Desktop;

internal sealed class Orb : Window
{
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint window, nint after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out RectNative rect);
    [StructLayout(LayoutKind.Sequential)]
    private struct RectNative { public int Left, Top, Right, Bottom; }
    private readonly TextBlock status = new() { Foreground = Brushes.White, FontSize = 12 };
    private readonly FrameworkElement glyph = Symbol();
    private Point start;
    private bool dragged;
    private readonly Action<int,int> save;
    internal static ImageSource Logo { get; } = new System.Windows.Media.Imaging.BitmapImage(
        new Uri("pack://application:,,,/Darling.Desktop;component/Assets/Snowflake.png"));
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
            var surface = new LinearGradientBrush(Color.FromRgb(42,94,142),Color.FromRgb(7,24,51),58) {Opacity=amount/100d};
            shell.Background=surface;
        }
    }

    public Orb(Settings settings, Action show, Action stop, Action<int,int> save)
    {
        this.save = save;
        Width = 178; Height = 88;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Title = "DARLING orb";
        var layout = new StackPanel { Orientation = Orientation.Horizontal };
        var tile = new Border { CornerRadius=new(20), BorderThickness=new(1), BorderBrush=new SolidColorBrush(Color.FromArgb(126,190,240,255)),
            Background=new LinearGradientBrush(Color.FromArgb(80,103,205,255),Color.FromArgb(35,17,112,255),62),
            Child=glyph, Width=62,Height=62 };
        var open = new Button { Content=tile, Background = Brushes.Transparent, BorderThickness = new(0),
            Cursor = Cursors.Hand, ToolTip = "Open DARLING · drag to move" };
        AutomationProperties.SetName(open, "Open DARLING command panel");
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
        layout.Children.Add(open);
        var column = new StackPanel { Margin = new(8,0,0,0), VerticalAlignment = VerticalAlignment.Center };
        column.Children.Add(new TextBlock { Text = "DARLING", Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 13 });
        column.Children.Add(status);
        var emergency = new Button { Content = "■  Stop", Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromRgb(184,39,60)),
            BorderThickness = new(0), Width = 72, Height = 24, Margin = new(0,4,0,0), Cursor=Cursors.Hand };
        emergency.Click += (_, _) => stop();
        emergency.Clip=new RectangleGeometry(new Rect(0,0,72,24),10,10);
        column.Children.Add(emergency);
        layout.Children.Add(column);
        Content = new Border { Background = new SolidColorBrush(Color.FromRgb(12,23,44)), CornerRadius = new(25),
            BorderThickness = new(1), BorderBrush = new SolidColorBrush(Color.FromArgb(176,150,221,255)), Padding = new(14,5,5,5), Child = layout };
        Tint(settings.GlassOpacity);
        Loaded += (_, _) => Place(settings);
        Closing += (_, e) => { if (!Exiting) { e.Cancel=true; Hide(); } };
    }
    public bool Exiting { get; set; }
    public void SetState(string value, bool reduced)
    {
        status.Text = value;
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
