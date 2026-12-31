# Render the same WPF vector for Explorer, the taskbar and the notification area.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$art=[Windows.Markup.XamlReader]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'DarlingMark.xaml')))
$sizes=@(16,20,24,32,40,48,64,96,128,256)
$frames=@{}
foreach($size in $sizes){
    $drawing=[Windows.Media.DrawingVisual]::new()
    $dc=$drawing.RenderOpen()
    $dc.DrawImage($art,[Windows.Rect]::new(0,0,$size,$size))
    $dc.Close()
    $surface=[Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $surface.Render($drawing)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($surface))
    $memory=[IO.MemoryStream]::new()
    $encoder.Save($memory)
    $frames[$size]=$memory.ToArray()
    $memory.Dispose()
}
$ico=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($ico)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
foreach($size in $sizes){
    $writer.Write([byte]($size%256))
    $writer.Write([byte]($size%256))
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([int]$frames[$size].Length)
    $writer.Write([int]$offset)
    $offset+=$frames[$size].Length
}
foreach($size in $sizes){$writer.Write([byte[]]$frames[$size])}
$writer.Flush()
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'Darling.ico'),$ico.ToArray())
$writer.Dispose()
$ico.Dispose()
