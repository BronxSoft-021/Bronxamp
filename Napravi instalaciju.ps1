param([string]$Compiler)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'Bronxamp.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
$dist = Join-Path $PSScriptRoot 'dist'
$publish = Join-Path $dist ("publish-$version-" + [Guid]::NewGuid().ToString('N'))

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

dotnet publish $project -c Release -r win-x64 --self-contained -nologo -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)." }

$script = Join-Path $PSScriptRoot 'instalacija\Bronxamp.iss'
& $Compiler "/DAppVersion=$version" "/DPublishDir=$publish" "/O$dist" $script
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed ($LASTEXITCODE)." }

Write-Host "Setup: $dist\Bronxamp-$version-Setup-win-x64.exe"
Write-Host "Published files: $publish"
