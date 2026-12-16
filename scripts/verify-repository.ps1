$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repositoryRoot
try {
    $trackedFiles = @(git -c core.quotepath=false ls-files --cached --others --exclude-standard)
    if ($LASTEXITCODE -ne 0) {
        throw 'git ls-files failed.'
    }

    $forbidden = @($trackedFiles | Where-Object { $_ -like '游戏源码参考/*' })
    if ($forbidden.Count -gt 0) {
        throw "Decompiled game sources are tracked:`n$($forbidden -join "`n")"
    }

    $localOnly = @($trackedFiles | Where-Object { $_ -match '\.(dll|exe|pdb|log|cfg|zip|user)$|(^|/)Directory\.Build\.props$' })
    if ($localOnly.Count) { throw "Remove local files from the repository: $($localOnly -join ', ')" }

    $sourceFiles = @($trackedFiles | Where-Object { $_ -match '\.(cs|csproj)$' })
    foreach ($path in $sourceFiles) {
        $matches = @(Select-String -LiteralPath $path -Pattern '[A-Za-z]:\\' -AllMatches)
        if ($matches.Count -gt 0) {
            throw "Hard-coded Windows path found in $path."
        }
    }

    [xml]$project = Get-Content -LiteralPath 'Silksong_HealthBar/Silksong_HealthBar.csproj' -Raw
    $projectVersion = [string]$project.Project.PropertyGroup.Version
    $pluginSource = Get-Content -LiteralPath 'Silksong_HealthBar/Plugin.cs' -Raw
    $match = [regex]::Match($pluginSource, 'PluginVersion\s*=\s*"([^"]+)"')
    if (!$match.Success -or $match.Groups[1].Value -ne $projectVersion) {
        throw "Plugin version and project version differ ($($match.Groups[1].Value) vs $projectVersion)."
    }

    $manifest = Get-Content -LiteralPath 'packaging/manifest.json' -Raw | ConvertFrom-Json
    if ($manifest.version_number -ne $projectVersion) { throw 'Manifest version differs from the project.' }
    $required = @('packaging/icon.png','packaging/README.md','LICENSE','CHANGELOG.md','tests/healthbar-name-cases.tsv')
    foreach ($name in '12.png','HpBar.png','HpBar2.png','HpBar_Boss.png','HpBar_Boss2.png','tiao (11).png','tiao (16).png') {
        $required += "packaging/Texture/$name"
    }
    foreach ($file in $required) {
        if (!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-Item -LiteralPath $file).Length -eq 0) {
            throw "Missing or empty release input: $file"
        }
    }
    $cases = Get-Content -LiteralPath 'tests/healthbar-name-cases.tsv'
    foreach ($case in $cases) {
        if ($case -notmatch '^[^\t]+\t[^\t]+\t[^\t]+\t[^\t]+$') { throw "Invalid name fixture: $case" }
    }

    Add-Type -Path 'tests/CoordinatorChecks.cs','Silksong_HealthBar/HealthBarCoordinator.cs'
    [CoordinatorChecks]::Run()
    Write-Host "Repository checks passed for $($trackedFiles.Count) source and supporting files."
}
finally {
    Pop-Location
}
