param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$racineProjet = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$dossierArtefacts = [System.IO.Path]::GetFullPath((Join-Path $racineProjet "artifacts"))
$dossierPortable = [System.IO.Path]::GetFullPath((Join-Path $dossierArtefacts "VibBus-1.0.0-portable"))
$archive = [System.IO.Path]::GetFullPath((Join-Path $dossierArtefacts "VibBus-1.0.0-win-net48-portable.zip"))
$checksum = $archive + ".sha256"

if (-not $dossierPortable.StartsWith($dossierArtefacts + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Le dossier de publication résolu sort du dossier artifacts."
}

New-Item -ItemType Directory -Path $dossierArtefacts -Force | Out-Null
if (Test-Path -LiteralPath $dossierPortable) {
    Remove-Item -LiteralPath $dossierPortable -Recurse -Force
}

dotnet publish (Join-Path $racineProjet "src\VibBus.App\VibBus.App.csproj") `
    --configuration $Configuration `
    --no-restore `
    --output $dossierPortable

if ($LASTEXITCODE -ne 0) {
    throw "La publication VibBus a échoué."
}

if (Test-Path -LiteralPath $archive) {
    Remove-Item -LiteralPath $archive -Force
}
if (Test-Path -LiteralPath $checksum) {
    Remove-Item -LiteralPath $checksum -Force
}

Compress-Archive -Path (Join-Path $dossierPortable "*") -DestinationPath $archive -CompressionLevel Optimal
$empreinte = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath $checksum -Value ($empreinte + "  " + [System.IO.Path]::GetFileName($archive)) -Encoding ASCII

Write-Host "Dossier portable : $dossierPortable"
Write-Host "Archive          : $archive"
Write-Host "SHA-256          : $empreinte"
