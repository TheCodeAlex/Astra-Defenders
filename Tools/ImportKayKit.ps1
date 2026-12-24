param([Parameter(Mandatory)][string]$Package)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$stage=New-Item -ItemType Directory -Path Logs/Kay -Force
tar -xf $Package -C $stage.FullName
if ($LASTEXITCODE) {throw 'Cannot read KayKit'}
$ids='0b3d','0efd','2183','3c4e','453c','4650','d771','268c','d269','a77a','ee4b','d035','d5f3','8670','0e19','2a91','2ecc','abb6','3558'
$idsExtra='1a430c','adc951','ecdcd6','72bded','8c18ee','b6ee51','c9dc99','8f1d4a','6ad12e','532698','445707'
$ids+=$idsExtra
$dest=New-Item -ItemType Directory -Force Assets/ThirdParty/KayKit
foreach($id in $ids) {
    $source=@(Get-ChildItem "Logs/Kay/$id*")
    if ($source.Count -ne 1) {throw "Unexpected archive entry $id"}
    $folder=$source[0].FullName
    $name=Split-Path ((Get-Content "$folder/pathname" -First 1).Trim()) -Leaf
    if($name -notmatch '^[\w-]+\.(fbx|mat|png|asset|prefab|anim)$'){throw $name}
    if($id -in '4650','d771'){$name="Standard_$name"}
    Copy-Item "$folder/asset" "$dest/$name"
    Copy-Item "$folder/asset.meta" "$dest/$name.meta"
}
