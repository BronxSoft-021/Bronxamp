param([string]$Compiler, [switch]$Probna, [string]$PublishDir, [switch]$NoRestore)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'Bronxamp.csproj'
$metadata = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup
$version = $metadata.Izdanje
$versionInfo = $metadata.Version
$dist = Join-Path $PSScriptRoot 'dist'
$oznaka = if ($Probna) { "$version-Proba" } else { $version }
$publish = if ($PublishDir) { $PublishDir } else { Join-Path $dist ("publish-$oznaka-" + [Guid]::NewGuid().ToString('N')) }

if (!$Compiler) {
    $Compiler = (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
    if (!$Compiler) {
        $Compiler = @(
            "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
            "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
        ) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    }
}
if (!$Compiler -or !(Test-Path -LiteralPath $Compiler -PathType Leaf)) {
    throw 'Inno Setup 6 compiler not found. Pass the path to ISCC.exe with -Compiler.'
}

$dotnetOpcije = @()
$innoOpcije = @()
if ($NoRestore) { $dotnetOpcije += '--no-restore' }
if ($Probna) {
    $dotnetOpcije += '-p:BronxampProba=true'
    $innoOpcije += '/DProbna'
}
dotnet publish $project -c Release -r win-x64 --self-contained -nologo -o $publish @dotnetOpcije
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)." }

$script = Join-Path $PSScriptRoot 'instalacija\Bronxamp.iss'
& $Compiler "/DAppVersion=$version" "/DAppVersionInfo=$versionInfo" "/DPublishDir=$publish" "/O$dist" @innoOpcije $script
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed ($LASTEXITCODE)." }

Write-Host "Setup: $dist\Bronxamp-$oznaka-Setup-win-x64.exe"
Write-Host "Published files: $publish"
