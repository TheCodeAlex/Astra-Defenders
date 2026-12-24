param([Parameter(Mandatory)][string]$Package)
$ErrorActionPreference='Stop'
$Package=(Resolve-Path -LiteralPath $Package).Path
Set-Location "$PSScriptRoot\.."
$stage=New-Item -ItemType Directory -Force Logs/Monsters
tar -xf $Package -C $stage.FullName
if($LASTEXITCODE){throw 'Cannot read Monsters package'}
$rows=Get-ChildItem Logs/Monsters/*/pathname
foreach($row in $rows){
    $path=Get-Content $row -First 1
    if($path -notmatch '^Assets/Monsters Ultimate Pack 04 Cute Series/(Spore|Scorpling|Golem Earth|Gloom|Grim Reaper|Scorpion King) Cute Series/(Textures|Materials|Prefabs|FBX)/([\w @-]+\.(?:fbx|mat|psd|controller|prefab))$'){continue}
    $name=$Matches[3]
    $dest=New-Item -ItemType Directory -Force "Assets/ThirdParty/Monsters/$($Matches[1])/$($Matches[2])"
    $folder=$row.Directory.FullName
    Copy-Item "$folder/asset" "$dest/$name"
    Copy-Item "$folder/asset.meta" "$dest/$name.meta"
}
