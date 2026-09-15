param(
    [string]$RacineProjet = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

if (-not ("VibBus.OutilsImage" -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Drawing;

namespace VibBus
{
    public static class OutilsImage
    {
        public static Rectangle BornesAlpha(Bitmap image)
        {
            var minX = image.Width;
            var minY = image.Height;
            var maxX = -1;
            var maxY = -1;

            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    if (image.GetPixel(x, y).A == 0) continue;
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }

            return maxX < minX
                ? new Rectangle(0, 0, image.Width, image.Height)
                : Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
        }
    }
}
'@ -ReferencedAssemblies System.Drawing
}

function Exporter-PngCadre {
    param(
        [Parameter(Mandatory = $true)][string]$Source,
        [Parameter(Mandatory = $true)][string]$Destination,
        [bool]$Carre,
        [double]$Marge = 0.03
    )

    $imageSource = [System.Drawing.Bitmap]::FromFile($Source)
    try {
        $bornes = [VibBus.OutilsImage]::BornesAlpha($imageSource)
        $reference = if ($Carre) { [Math]::Max($bornes.Width, $bornes.Height) } else { $bornes.Height }
        $margePixels = [Math]::Max(2, [Math]::Ceiling($reference * $Marge))
        $largeur = if ($Carre) { $reference + (2 * $margePixels) } else { $bornes.Width + (2 * $margePixels) }
        $hauteur = if ($Carre) { $largeur } else { $bornes.Height + (2 * $margePixels) }
        $x = [Math]::Floor(($largeur - $bornes.Width) / 2)
        $y = [Math]::Floor(($hauteur - $bornes.Height) / 2)

        $sortie = New-Object System.Drawing.Bitmap($largeur, $hauteur, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $dessin = [System.Drawing.Graphics]::FromImage($sortie)
            try {
                $dessin.Clear([System.Drawing.Color]::Transparent)
                $dessin.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
                $dessin.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
                $dessin.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
                $destinationRectangle = New-Object System.Drawing.Rectangle($x, $y, $bornes.Width, $bornes.Height)
                $dessin.DrawImage($imageSource, $destinationRectangle, $bornes, [System.Drawing.GraphicsUnit]::Pixel)
            }
            finally {
                $dessin.Dispose()
            }

            $sortie.Save($Destination, [System.Drawing.Imaging.ImageFormat]::Png)
        }
        finally {
            $sortie.Dispose()
        }
    }
    finally {
        $imageSource.Dispose()
    }
}

function Creer-IconeWindows {
    param(
        [Parameter(Mandatory = $true)][string]$Source,
        [Parameter(Mandatory = $true)][string]$Destination
    )

    $tailles = @(16, 24, 32, 48, 64, 128, 256)
    $sourceBitmap = [System.Drawing.Bitmap]::FromFile($Source)
    $imagesPng = New-Object System.Collections.Generic.List[byte[]]
    try {
        foreach ($taille in $tailles) {
            $bitmap = New-Object System.Drawing.Bitmap($taille, $taille, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try {
                $dessin = [System.Drawing.Graphics]::FromImage($bitmap)
                try {
                    $dessin.Clear([System.Drawing.Color]::Transparent)
                    $dessin.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
                    $dessin.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
                    $dessin.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $dessin.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                    $dessin.DrawImage($sourceBitmap, 0, 0, $taille, $taille)
                }
                finally {
                    $dessin.Dispose()
                }

                $flux = New-Object System.IO.MemoryStream
                try {
                    $bitmap.Save($flux, [System.Drawing.Imaging.ImageFormat]::Png)
                    $imagesPng.Add($flux.ToArray())
                }
                finally {
                    $flux.Dispose()
                }
            }
            finally {
                $bitmap.Dispose()
            }
        }
    }
    finally {
        $sourceBitmap.Dispose()
    }

    $fluxIcone = [System.IO.File]::Create($Destination)
    $ecriture = New-Object System.IO.BinaryWriter($fluxIcone)
    try {
        $ecriture.Write([UInt16]0)
        $ecriture.Write([UInt16]1)
        $ecriture.Write([UInt16]$tailles.Count)
        $decalage = 6 + (16 * $tailles.Count)

        for ($index = 0; $index -lt $tailles.Count; $index++) {
            $taille = $tailles[$index]
            $octetTaille = if ($taille -eq 256) { [byte]0 } else { [byte]$taille }
            $ecriture.Write($octetTaille)
            $ecriture.Write($octetTaille)
            $ecriture.Write([byte]0)
            $ecriture.Write([byte]0)
            $ecriture.Write([UInt16]1)
            $ecriture.Write([UInt16]32)
            $ecriture.Write([UInt32]$imagesPng[$index].Length)
            $ecriture.Write([UInt32]$decalage)
            $decalage += $imagesPng[$index].Length
        }

        foreach ($imagePng in $imagesPng) {
            $ecriture.Write($imagePng)
        }
    }
    finally {
        $ecriture.Dispose()
        $fluxIcone.Dispose()
    }
}

$ressources = Join-Path $RacineProjet "src\VibBus.App\Resources"
$logoSource = Join-Path $ressources "LogoVibBus.png"
$iconeSource = Join-Path $ressources "IconeVibBusSource.png"
$logoEntete = Join-Path $ressources "LogoVibBusEntete.png"
$iconePng = Join-Path $ressources "IconeVibBus.png"
$iconeWindows = Join-Path $ressources "IconeVibBus.ico"

Exporter-PngCadre -Source $logoSource -Destination $logoEntete -Carre $false -Marge 0.015
Exporter-PngCadre -Source $iconeSource -Destination $iconePng -Carre $true -Marge 0.04
Creer-IconeWindows -Source $iconePng -Destination $iconeWindows

Write-Output "Logo d'en-tête : $logoEntete"
Write-Output "Icône PNG      : $iconePng"
Write-Output "Icône Windows  : $iconeWindows"
