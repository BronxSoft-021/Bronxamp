param([string]$Compiler)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$verzija = ([xml](Get-Content -LiteralPath 'Bronxamp.csproj' -Raw)).Project.PropertyGroup.Version
if (-not $verzija) { throw 'Nema <Version> u Bronxamp.csproj.' }
$commit = git rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Git commit nije dostupan.' }

$dist = (New-Item -Path 'dist' -ItemType Directory -Force).FullName
$publish = Join-Path $dist ("publish-$verzija-" + [Guid]::NewGuid().ToString('N'))
& '.\Napravi instalaciju.ps1' -Compiler $Compiler -PublishDir $publish

$zip = Join-Path $dist "Bronxamp-$verzija-win-x64.zip"
$setup = Join-Path $dist "Bronxamp-$verzija-Setup-win-x64.exe"
$privremeniZip = Join-Path $dist ("Bronxamp-$verzija-" + [Guid]::NewGuid().ToString('N') + '.zip')
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($publish, $privremeniZip, 'Optimal', $false)
Move-Item -LiteralPath $privremeniZip -Destination $zip -Force

$oznaka = "v$verzija"
gh release view $oznaka 2>$null | Out-Null
if ($LASTEXITCODE -eq 0) {
    gh release upload $oznaka $setup $zip --clobber
} else {
    $beleske = Join-Path $dist "beleske-$verzija.md"
    $opis = if (Test-Path -LiteralPath $beleske) { @('--notes-file', $beleske) } else { @('--generate-notes') }
    gh release create $oznaka $setup $zip --target $commit --title "Bronxamp $verzija" @opis --latest
}
if ($LASTEXITCODE -ne 0) { throw 'Objavljivanje na GitHub-u nije uspelo.' }
