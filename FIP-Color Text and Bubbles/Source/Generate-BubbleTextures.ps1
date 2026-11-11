param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..\Textures\Bubbles')
)

Add-Type -AssemblyName System.Drawing

$resolvedOutput = [System.IO.Path]::GetFullPath($OutputDirectory)
[System.IO.Directory]::CreateDirectory($resolvedOutput) | Out-Null

function New-TransparentBitmap {
    $bitmap = [System.Drawing.Bitmap]::new(32, 32, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bitmap.SetResolution(96, 96)
    return $bitmap
}

$inner = New-TransparentBitmap
$graphics = [System.Drawing.Graphics]::FromImage($inner)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
$graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
$graphics.Clear([System.Drawing.Color]::Transparent)
$graphics.FillRectangle([System.Drawing.Brushes]::White, 0, 0, 32, 32)
$graphics.Dispose()
$inner.Save((Join-Path $resolvedOutput 'Inner.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$inner.Dispose()

$outer = New-TransparentBitmap
$graphics = [System.Drawing.Graphics]::FromImage($outer)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
$graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
$graphics.Clear([System.Drawing.Color]::Transparent)
$graphics.FillRectangle([System.Drawing.Brushes]::White, 0, 0, 32, 2)
$graphics.FillRectangle([System.Drawing.Brushes]::White, 0, 30, 32, 2)
# Very short corner caps: inverted U at the top, U at the bottom.
# The central side slices remain transparent, so long vertical borders never appear.
$graphics.FillRectangle([System.Drawing.Brushes]::White, 0, 0, 2, 6)
$graphics.FillRectangle([System.Drawing.Brushes]::White, 30, 0, 2, 6)
$graphics.FillRectangle([System.Drawing.Brushes]::White, 0, 26, 2, 6)
$graphics.FillRectangle([System.Drawing.Brushes]::White, 30, 26, 2, 6)
$graphics.Dispose()
$outer.Save((Join-Path $resolvedOutput 'Outer.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$outer.Dispose()

$previewDirectory = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Preview'))
[System.IO.Directory]::CreateDirectory($previewDirectory) | Out-Null

function New-BubblePreview {
    param(
        [string]$FileName,
        [System.Drawing.Color]$Color
    )

    $preview = [System.Drawing.Bitmap]::new(640, 130, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($preview)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $graphics.Clear([System.Drawing.Color]::FromArgb(255, 82, 77, 65))
    $terrainBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 97, 91, 75))
    $graphics.FillRectangle($terrainBrush, 0, 0, 320, 65)
    $graphics.FillRectangle($terrainBrush, 320, 65, 320, 65)
    $terrainBrush.Dispose()

    $backgroundBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(232, 0, 0, 0))
    $framePen = [System.Drawing.Pen]::new($Color, 2)
    $graphics.FillRectangle($backgroundBrush, 58, 30, 524, 70)
    $graphics.DrawLine($framePen, 58, 30, 582, 30)
    $graphics.DrawLine($framePen, 58, 100, 582, 100)
    $graphics.DrawLine($framePen, 58, 30, 58, 40)
    $graphics.DrawLine($framePen, 582, 30, 582, 40)
    $graphics.DrawLine($framePen, 58, 90, 58, 100)
    $graphics.DrawLine($framePen, 582, 90, 582, 100)

    $font = [System.Drawing.Font]::new('Consolas', 18, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $textBrush = [System.Drawing.SolidBrush]::new($Color)
    $format = [System.Drawing.StringFormat]::new()
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $graphics.DrawString('[Wissenschaft] Veronica sprach mit Arcade über alte Vorkriegstechnologie.', $font, $textBrush, [System.Drawing.RectangleF]::new(61, 32, 518, 66), $format)

    $format.Dispose()
    $textBrush.Dispose()
    $font.Dispose()
    $framePen.Dispose()
    $backgroundBrush.Dispose()
    $graphics.Dispose()
    $preview.Save((Join-Path $previewDirectory $FileName), [System.Drawing.Imaging.ImageFormat]::Png)
    $preview.Dispose()
}

New-BubblePreview -FileName 'EastCoastBubblePreview.png' -Color ([System.Drawing.Color]::FromArgb(255, 102, 255, 153))
New-BubblePreview -FileName 'MojaveBubblePreview.png' -Color ([System.Drawing.Color]::FromArgb(255, 231, 184, 102))
# Retained for existing links and notes.
New-BubblePreview -FileName 'FalloutBubblePreview.png' -Color ([System.Drawing.Color]::FromArgb(255, 102, 255, 153))

Write-Output "Generated Fallout bubble masks in $resolvedOutput"
