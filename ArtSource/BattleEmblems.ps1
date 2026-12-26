# Regenerate the original 4 x 4 HUD atlas on Windows with WPF. Coordinates are in 64-unit tiles.
Add-Type -AssemblyName PresentationCore, WindowsBase
$surface = [System.Windows.Media.DrawingVisual]::new()
$draw = $surface.RenderOpen()
$draw.PushTransform([Windows.Media.ScaleTransform]::new(2,2))
function Get-HudBrush([string]$color) {
    return [Windows.Media.BrushConverter]::new().ConvertFromString("#$color")
}
function Add-HudShape($color,$path) {
    $draw.DrawGeometry((Get-HudBrush $color),$null,[Windows.Media.Geometry]::Parse($path))
}
function Add-HudCircle($color,$x,$y,$r) {
    $draw.DrawEllipse((Get-HudBrush $color),$null,[Windows.Point]::new($x,$y),$r,$r)
}
function Start-HudTile($id) {
    $draw.PushTransform([Windows.Media.TranslateTransform]::new(64*($id%4),64*[math]::Floor($id/4)))
}
function Start-Medallion($id,$rim,$shade) {
    Start-HudTile $id
    Add-HudCircle 'BC071021' 32 33 30.5
    Add-HudCircle '06111E' 32 32 31
    Add-HudCircle $rim 32 32 29.5
    Add-HudCircle '081728' 32 32 28
    $light = [Windows.Media.RadialGradientBrush]::new()
    $light.GradientOrigin = [Windows.Point]::new(.55,.65)
    $light.GradientStops.Add([Windows.Media.GradientStop]::new((Get-HudBrush $shade).Color,0))
    $light.GradientStops.Add([Windows.Media.GradientStop]::new((Get-HudBrush '09152B').Color,1))
    $draw.DrawEllipse($light,$null,[Windows.Point]::new(32,32),27,27)
    Add-HudShape 'BFFFFFFF' 'M10 15 Q31 -10 54 15 Q32 -6 10 15Z'
    Add-HudShape $rim 'M1 32 L5 29 8 32 5 35Z M63 32 L59 29 56 32 59 35Z'
}
$paper='FFF8D6'
# Dash. A forward-leaning runner with a trailing scarf.
Start-Medallion 0 '56F5E9' '126680'
Add-HudShape '35D2DE' 'M9 22 L36 22 32 26Z M8 32 L26 30 23 34Z M10 40 L32 36 27 41Z'
Add-HudShape '80FFE5' 'M37 24 Q22 9 15 18 L23 17 Q26 22 37 25Z M32 34 L23 46 12 45 14 42 21 41 25 32Z'
Add-HudCircle 'E7FFFE' 42 17.5 4.7
Add-HudShape 'E7FFFE' 'M18 29 L28 21 39 23 43 29 51 24 53 27 43 34 37 31 33 36 41 40 35 53 31 53 35 43 24 38 32 26 28 25 20 32Z'
Add-HudShape '62F4ED' 'M24 38 L35 35 41 40 35 43Z'
$draw.Pop()
# Dawn shield
Start-Medallion 1 'FFD66C' 'AE571B'
Add-HudShape 'FFB438' 'M32 9 Q40 17 51 16 Q51 42 32 54 Q13 42 13 16 Q24 17 32 9Z'
Add-HudShape $paper 'M32 9 L32 54 Q13 42 13 16 Q24 17 32 9Z'
Add-HudShape '87391F' 'M32 15 Q40 21 46 20 Q46 39 32 48 Q18 39 18 20 Q25 20 32 15Z'
Add-HudShape 'E78620' 'M32 15 L32 48 Q18 39 18 20 Q25 20 32 15Z'
Add-HudShape $paper 'M32 17 L35 28 44 31 35 33 32 45 29 33 20 31 29 28Z'
$draw.Pop()
# Starfall
Start-Medallion 2 'CC9DFF' '703AB9'
Add-HudShape '9B60FF' 'M10 11 L47 34 38 50Z M27 6 L51 25 48 30Z M8 29 L32 50 22 49Z'
Add-HudShape 'FFC8FF' 'M13 13 L45 34 34 43Z M11 31 L29 45 23 44Z'
Add-HudShape 'FFFFFF' 'M39 19 L42 32 53 38 43 41 39 53 35 43 23 39 35 34Z M21 18 L24 24 29 25 24 27 22 32 20 27 15 26 20 23Z'
$draw.Pop()
# Whirlwind
Start-Medallion 3 'FF864A' 'AA2927'
Add-HudShape 'FF6435' 'M11 35 C9 3 48 5 54 25 C43 11 19 18 19 31 L25 29 16 41 8 31Z M53 29 C55 61 16 59 10 39 C21 53 45 46 45 33 L39 35 48 23 56 33Z'
Add-HudShape $paper 'M12 30 Q18 3 45 15 Q21 10 12 30Z M52 34 Q46 61 19 49 Q43 54 52 34Z M19 43 L38 20 42 24 23 46Z'
Add-HudShape 'FFCB57' 'M24 21 Q33 27 41 23 Q38 31 45 39 Q35 40 31 32 Q23 30 24 21Z'
Add-HudShape 'FFFFFF' 'M24 21 Q29 31 35 28 Q34 35 45 39 Q24 40 24 21Z'
$draw.Pop()
# Arrow fan
Start-Medallion 4 '99F881' '14886F'
foreach($a in -38,0,38) {
    $draw.PushTransform([Windows.Media.RotateTransform]::new($a,32,49))
    Add-HudShape '92FFA5' 'M32 9 L39 25 34 23 33 48 31 48 30 23 25 25Z'
    Add-HudShape 'FFFFDF' 'M32 9 L32 22 25 25Z M32 24 L34 23 33 48 32 48Z'
    $draw.Pop()
}
$draw.Pop()
# Coin, soul and lock
Start-HudTile 5
Add-HudCircle 'A65011' 32 34 28
Add-HudCircle 'FFDE67' 32 30 28
Add-HudCircle 'CE7112' 32 30 21
Add-HudCircle 'FFAF17' 32 32 19
Add-HudShape 'FFF6AE' 'M32 11 L37 24 48 30 37 35 32 50 27 35 16 30 27 24Z M9 20 Q19 -1 44 8 Q20 6 9 20Z'
$draw.Pop()
Start-HudTile 6
Add-HudShape '9945F8' 'M45 2 Q11 9 12 36 L6 30 Q5 62 32 62 Q61 60 56 20 L47 32 Q36 15 45 2Z'
Add-HudShape 'D6A3FF' 'M45 2 Q8 21 19 46 Q23 56 31 60 Q58 55 51 29 L44 37 Q28 20 45 2Z'
Add-HudShape 'FFF4FE' 'M32 22 Q13 44 32 55 Q49 45 32 22Z'
$draw.Pop()
Start-HudTile 7
Add-HudShape 'DDE7EE' 'M13 29 L13 21 C13 -4 51 -4 51 21 L51 29 43 29 43 21 C43 7 21 7 21 21 L21 29Z M8 30 L56 30 56 60 8 60Z'
Add-HudCircle '132641' 32 42 6
Add-HudShape '132641' 'M32 40 L37 54 27 54Z'
$draw.Pop()
# Compact modifier emblems ordered like Talent.Volley through Talent.Meteor.
Start-HudTile 8
Add-HudShape 'FFCE63' 'M3 9 L19 9 37 32 19 55 3 55 21 32Z M27 9 L43 9 61 32 43 55 27 55 45 32Z'
$draw.Pop()
Start-HudTile 9
Add-HudShape 'FF9450' 'M32 1 L39 19 57 8 46 27 63 33 45 39 55 58 38 46 32 63 26 46 6 55 18 38 0 32 18 26 7 9 25 19Z'
Add-HudCircle $paper 32 32 10
$draw.Pop()
Start-HudTile 10
Add-HudCircle 'BB95FF' 32 32 11
Add-HudShape 'EFC7FF' 'M2 32 Q5 1 43 7 Q15 10 12 32Z M62 32 Q60 63 21 57 Q49 54 52 32Z'
Add-HudCircle 'BB95FF' 54 17 8
Add-HudCircle 'BB95FF' 10 47 8
$draw.Pop()
Start-HudTile 11
Add-HudShape 'FF601D' 'M22 1 Q50 17 40 33 L53 16 Q68 55 32 62 Q0 58 10 23 L20 34 Q32 19 22 1Z'
Add-HudShape 'FFEB74' 'M32 26 Q66 52 32 61 Q13 52 23 38 L29 45Z'
$draw.Pop()
Start-HudTile 12
Add-HudShape '45DAFF' 'M32 0 L54 22 32 64 10 22Z'
Add-HudShape 'E1FFFF' 'M32 0 L26 22 32 64 10 22Z M26 22 L54 22 32 29Z'
$draw.Pop()
Start-HudTile 13
Add-HudShape 'FFF670' 'M32 2 L58 2 37 25 56 24 11 63 25 35 6 37Z'
$draw.Pop()
Start-HudTile 14
Add-HudShape 'FF9E33' 'M2 36 L41 2 30 26 62 7 30 58 Q1 69 2 36Z'
Add-HudCircle $paper 19 44 12
$draw.Pop()
$draw.Pop()
$draw.Close()
$bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(512,512,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bitmap.Render($surface)
$png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$stream=[IO.File]::Create((Join-Path $PSScriptRoot '../Assets/_Game/Resources/BattleEmblems.png'))
try { $png.Save($stream) } finally { $stream.Dispose() }
