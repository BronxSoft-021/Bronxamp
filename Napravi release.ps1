# Pravi zip iz publish foldera i kači ga na GitHub Releases (prerelease, jer je beta).
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $MyInvocation.MyCommand.Path)

$verzija = (Select-String -Path '.\Bronxamp.csproj' -Pattern '<Version>([^<]+)</Version>').Matches[0].Groups[1].Value
if (-not $verzija) { throw 'Nema <Version> u Bronxamp.csproj.' }
Write-Host "Verzija: $verzija"

if (-not (Test-Path '.\publish\Bronxamp.exe')) {
    Write-Host 'Prvo pravim publish...'
    & '.\Napravi publish.bat'
    if (-not (Test-Path '.\publish\Bronxamp.exe')) { throw 'publish\Bronxamp.exe nije napravljen.' }
}

New-Item -ItemType Directory -Force '.\dist' | Out-Null
$zip = ".\dist\Bronxamp-$verzija-win-x64.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Write-Host "Pakujem: $zip"
# Compress-Archive (Windows PowerShell 5.1) stopped on Accessibility.dll with "PermissionDenied" (2. 12. 2026),
# while .NET's ZipFile reads the same folder without trouble.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory((Resolve-Path '.\publish').Path, (Join-Path (Resolve-Path '.\dist').Path "Bronxamp-$verzija-win-x64.zip"), 'Optimal', $false)
$mb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "Gotovo: $zip ($mb MB)"

$oznaka = "v$verzija"
$staro = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
gh release view $oznaka 2>&1 | Out-Null
$postoji = $LASTEXITCODE -eq 0
if ($postoji) {
    Write-Host "Release $oznaka postoji, dodajem fajl..."
    gh release upload $oznaka $zip --clobber
} else {
    Write-Host "Pravim release $oznaka..."
    $beleske = ".\dist\beleske-$verzija.md"
$opis = if (Test-Path $beleske) { @('--notes-file', $beleske) } else { @('--generate-notes') }
gh release create $oznaka $zip --title "Bronxamp $verzija" @opis --latest
}
$uspeh = $LASTEXITCODE -eq 0
$ErrorActionPreference = $staro
if (-not $uspeh) { throw 'Kačenje na GitHub nije uspelo.' }
Write-Host "Objavljeno: https://github.com/BronxSoft-021/Bronxamp/releases/tag/$oznaka"
