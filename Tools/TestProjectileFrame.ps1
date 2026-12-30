[CmdletBinding()]
param([Parameter(Mandatory)][string]$Path)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$bitmap=[System.Drawing.Bitmap]::new((Resolve-Path -LiteralPath $Path).Path)
try {
    # ProjectilePreview projects these three samples 5 m in front of the camera.
    # Test coverage over each moving shape instead of comparing individual pixels.
    if ($bitmap.Width -ne 1920 -or $bitmap.Height -ne 1080) { throw 'Expected a 1920x1080 capture' }
    foreach ($i in 0..2) {
        $cx=[int]($bitmap.Width*(.26+.25*$i))
        $cy=[int]($bitmap.Height*.47)
        $hits=0
        for ($x=$cx-85;$x -le $cx+85;$x+=6) {
            for ($y=$cy-65;$y -le $cy+65;$y+=6) {
                $p=$bitmap.GetPixel($x,$y)
                $ok=switch ($i) {
                    0 { $p.R -gt 215 -and $p.R-$p.B -gt 80 }
                    1 { $p.B -gt 160 -and $p.B-$p.R -gt 60 -and $p.G -gt 105 }
                    2 { $p.B -gt 155 -and $p.B-$p.G -gt 28 -and $p.R -gt 85 }
                }
                if ($ok) { $hits++ }
            }
        }
        $school=@('Fire','Ice','Lightning')[$i]
        if ($hits -lt 100) { throw "$school projectile missing ($hits/638 samples) in $Path" }
        Write-Output "ASTRA_PROJECTILE_PIXELS school=$school hits=$hits samples=638"
    }
}
finally { $bitmap.Dispose() }
