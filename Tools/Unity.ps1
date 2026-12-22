# Direct path also works when the MSIX copy of Unity Hub has not updated PATH.
$cli=Join-Path $env:LOCALAPPDATA 'Packages\UnityTechnologies.UnityHub_2vrhnee42bhxm\LocalCache\Local\Unity\bin\unity.exe'
if(!(Test-Path $cli)){$cli=(Get-Command unity -ErrorAction Stop).Source}
Push-Location "$PSScriptRoot\.."
try { & $cli @args; exit $LASTEXITCODE } finally { Pop-Location }
