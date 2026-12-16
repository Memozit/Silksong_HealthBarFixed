param([string]$Destination)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$manifest = Get-Content -LiteralPath "$root/packaging/manifest.json" -Raw | ConvertFrom-Json
$version = $manifest.version_number
if (!$Destination) { $Destination = Join-Path $root "artifacts/$version" }
[void][IO.Directory]::CreateDirectory($Destination)
$dll = "$root/Silksong_HealthBar/bin/Release/netstandard2.1/Silksong_HealthBar.dll"
if ([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3) -ne $version) {
    throw 'Build Release first and check the version.'
}
# Package only the original published textures, never a player's overrides.
$assets = "$root/packaging/Texture"
$names = @('12.png','HpBar.png','HpBar2.png','HpBar_Boss.png','HpBar_Boss2.png','tiao (11).png','tiao (16).png')
foreach ($name in $names) {
    if (!(Test-Path -LiteralPath "$assets/$name" -PathType Leaf)) { throw "Missing original asset $name" }
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($kind in 'Thunderstore','Manual') {
    $zip = Join-Path $Destination "ShowDamage_HealthBar-$version-$kind.zip"
    if (Test-Path -LiteralPath $zip) { throw "Use a fresh output folder. Already exists: $zip" }
    $file = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $prefix = ''
        if ($kind -eq 'Thunderstore') {
            foreach ($name in 'README.md','icon.png','manifest.json') {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($file,"$root/packaging/$name",$name)
            }
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($file,"$root/CHANGELOG.md",'CHANGELOG.md')
        } else {
            $prefix = 'BepInEx/plugins/Silksong_HealthBar/'
        }
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($file,$dll,"$($prefix)Silksong_HealthBar.dll")
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($file,"$root/LICENSE","$($prefix)LICENSE")
        foreach ($name in $names) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($file,"$assets/$name","$($prefix)Texture/$name")
        }
    }
    finally { $file.Dispose() }
    Get-FileHash -LiteralPath $zip
}
