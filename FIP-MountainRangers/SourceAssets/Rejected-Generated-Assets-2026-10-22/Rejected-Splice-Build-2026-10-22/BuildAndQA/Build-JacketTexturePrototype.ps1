Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

if (-not ('FipTextureComposer' -as [type])) {
  Add-Type -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class FipTextureComposer
{
    public static Bitmap Load(string path)
    {
        using (var source = Image.FromFile(path))
            return new Bitmap(source);
    }

    private static byte Clamp(double value)
    {
        if (value < 0) return 0;
        if (value > 255) return 255;
        return (byte)Math.Round(value);
    }

    public static Bitmap TintMasked(Bitmap source, Bitmap mask, Color tint)
    {
        var output = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < source.Height; y++)
        for (int x = 0; x < source.Width; x++)
        {
            Color s = source.GetPixel(x, y);
            if (s.A == 0) { output.SetPixel(x, y, Color.Transparent); continue; }
            Color m = mask.GetPixel(x, y);
            bool tintRegion = m.R > 150 && m.R > m.G * 1.5 && m.R > m.B * 1.5;
            if (!tintRegion) { output.SetPixel(x, y, s); continue; }

            double luminance = (0.2126 * s.R + 0.7152 * s.G + 0.0722 * s.B) / 255.0;
            double scale = 0.38 + 0.92 * luminance;
            byte r = Clamp(tint.R * scale);
            byte g = Clamp(tint.G * scale);
            byte b = Clamp(tint.B * scale);
            output.SetPixel(x, y, Color.FromArgb(s.A, r, g, b));
        }
        return output;
    }

    public static Bitmap TintAll(Bitmap source, Color tint)
    {
        var output = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < source.Height; y++)
        for (int x = 0; x < source.Width; x++)
        {
            Color s = source.GetPixel(x, y);
            if (s.A == 0) { output.SetPixel(x, y, Color.Transparent); continue; }
            double luminance = (0.2126 * s.R + 0.7152 * s.G + 0.0722 * s.B) / 255.0;
            double scale = 0.42 + 0.90 * luminance;
            byte r = Clamp(tint.R * scale);
            byte g = Clamp(tint.G * scale);
            byte b = Clamp(tint.B * scale);
            output.SetPixel(x, y, Color.FromArgb(s.A, r, g, b));
        }
        return output;
    }

    public static Bitmap Composite(params Bitmap[] layers)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(output))
        {
            g.CompositingMode = CompositingMode.SourceOver;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            foreach (Bitmap layer in layers)
                g.DrawImageUnscaled(layer, 0, 0);
        }
        return output;
    }

    public static Bitmap ScaleCentered(Bitmap source, float scaleX, float scaleY, int offsetX, int offsetY)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        int width = (int)Math.Round(source.Width * scaleX);
        int height = (int)Math.Round(source.Height * scaleY);
        int x = (256 - width) / 2 + offsetX;
        int y = (256 - height) / 2 + offsetY;
        using (Graphics g = Graphics.FromImage(output))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImage(source, new Rectangle(x, y, width, height));
        }
        return output;
    }

    public static Rectangle AlphaBounds(Bitmap source)
    {
        int minX = source.Width, minY = source.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < source.Height; y++)
        for (int x = 0; x < source.Width; x++)
        {
            if (source.GetPixel(x, y).A < 8) continue;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
        return maxX < minX ? Rectangle.Empty : Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    public static Rectangle BrightBounds(Bitmap source)
    {
        int minX = source.Width, minY = source.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < source.Height; y++)
        for (int x = 0; x < source.Width; x++)
        {
            Color c = source.GetPixel(x, y);
            if (c.A < 64 || c.R < 170 || c.G < 170 || c.B < 170) continue;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
        return maxX < minX ? Rectangle.Empty : Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    public static Bitmap AddDecalToRightPouch(Bitmap baseImage, Bitmap pouchLayer, Bitmap decal)
    {
        var output = new Bitmap(baseImage);
        Rectangle pouch = BrightBounds(pouchLayer);
        Rectangle decalBounds = AlphaBounds(decal);
        if (pouch.IsEmpty || decalBounds.IsEmpty) return output;
        int size = Math.Max(8, Math.Min(11, pouch.Height / 3));
        int x = pouch.Right - size - 2;
        int y = pouch.Top + 3;
        using (Graphics g = Graphics.FromImage(output))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImage(decal, new Rectangle(x, y, size, size), decalBounds, GraphicsUnit.Pixel);
        }
        return output;
    }

    public static Bitmap AddQuilting(Bitmap source)
    {
        var output = new Bitmap(source);
        Rectangle b = AlphaBounds(output);
        if (b.IsEmpty) return output;
        int[] lines = new int[] {
            b.Top + (int)(b.Height * 0.38),
            b.Top + (int)(b.Height * 0.57),
            b.Top + (int)(b.Height * 0.76)
        };
        foreach (int line in lines)
        for (int y = Math.Max(0, line - 1); y <= Math.Min(output.Height - 1, line + 1); y++)
        for (int x = b.Left; x < b.Right; x++)
        {
            Color c = output.GetPixel(x, y);
            if (c.A < 32) continue;
            output.SetPixel(x, y, Color.FromArgb(c.A, Clamp(c.R * 0.72), Clamp(c.G * 0.72), Clamp(c.B * 0.72)));
        }
        return output;
    }

    public static Bitmap Mirror(Bitmap source)
    {
        var output = new Bitmap(source);
        output.RotateFlip(RotateFlipType.RotateNoneFlipX);
        return output;
    }
}
'@
}

$stageRoot = 'C:\Users\Matthias\.codex\visualizations\2026\10\22\01a16454-a865-7ca0-92e3-52ec6507e493\staged-jacket-textures'
$abnfRoot = 'D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike'
$fcpNcrRoot = 'D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR\Common\Textures\Apparel'
$fcpWastelandRoot = 'D:\Steam\steamapps\common\RimWorld\Mods\FCP-Wastelanders\Common\Textures\Things\Apparel\Wasteland_Apparel'

$fieldRoot = Join-Path $abnfRoot 'Clothes\FieldUniformWinter\FieldUniformWinter'
$medicPouchRoot = Join-Path $abnfRoot 'Accessories\MedicPouches\MedicPouches'
$patrolRoot = Join-Path $fcpNcrRoot 'NCR_Rangers\NCR_Patrol_Rangers\NCR_Ranger_Patrol_Armor\FCP_NCR_Ranger_Patrol_Armor'
$medicVestRoot = Join-Path $fcpNcrRoot 'NCR_Rangers\NCR_Veteran_Rangers\NCR_Veteran_Ranger_Armor\FCP_NCR_Ranger_Combat_Vest'
$coatRoot = Join-Path $fcpWastelandRoot 'LeatherCoat\FCP_Leather_Coat'
$starPath = Join-Path $abnfRoot '..\..\Decals\Medical\StarofLife.png'

$bodyTypes = @('Male', 'Female', 'Thin', 'Fat', 'Hulk')
$directions = @('south', 'north', 'east')

$sets = @(
  @{ Name = 'FIP_MR_SkiPatrolRangerSet_Green'; Tint = [Drawing.Color]::FromArgb(70, 91, 60); Kind = 'Patrol' },
  @{ Name = 'FIP_MR_SkiPatrolRangerSet_Blue'; Tint = [Drawing.Color]::FromArgb(73, 112, 151); Kind = 'Patrol' },
  @{ Name = 'FIP_MR_SkiPatrolMedicSet'; Tint = [Drawing.Color]::FromArgb(151, 58, 52); Kind = 'Medic' },
  @{ Name = 'FIP_MR_OversizedNorthwestJacket'; Tint = [Drawing.Color]::FromArgb(69, 92, 111); Kind = 'Oversized' }
)

if (Test-Path -LiteralPath $stageRoot) {
  Remove-Item -LiteralPath $stageRoot -Recurse -Force
}
New-Item -ItemType Directory -Path $stageRoot | Out-Null

function Save-Texture {
  param(
    [Parameter(Mandatory)] [hashtable] $Set,
    [Parameter(Mandatory)] [AllowEmptyString()] [string] $Suffix
  )

  $targetDir = Join-Path $stageRoot $Set.Name
  if (-not (Test-Path -LiteralPath $targetDir)) { New-Item -ItemType Directory -Path $targetDir | Out-Null }
  $targetPath = Join-Path $targetDir ($Set.Name + $Suffix + '.png')

  $sourceSuffix = $Suffix
  $field = [FipTextureComposer]::Load($fieldRoot + $sourceSuffix + '.png')
  $maskSuffix = if ($sourceSuffix -eq '') { '_m' } else { $sourceSuffix + 'm' }
  $mask = [FipTextureComposer]::Load($fieldRoot + $maskSuffix + '.png')
  try {
    if ($Set.Kind -eq 'Patrol') {
      $jacketBase = [FipTextureComposer]::TintMasked($field, $mask, $Set.Tint)
      $jacketScaleX = if ($sourceSuffix -match 'Hulk') { 1.15 } elseif ($sourceSuffix -match 'Fat') { 1.24 } elseif ($sourceSuffix -eq '') { 1.20 } else { 1.42 }
      $jacketScaleY = if ($sourceSuffix -match 'Hulk') { 0.96 } elseif ($sourceSuffix -match 'Fat') { 1.00 } elseif ($sourceSuffix -eq '') { 1.02 } else { 1.06 }
      $jacket = [FipTextureComposer]::ScaleCentered($jacketBase, $jacketScaleX, $jacketScaleY, 0, 0)
      $armorOriginal = [FipTextureComposer]::Load($patrolRoot + $sourceSuffix + '.png')
      if ($armorOriginal.Width -ne 256 -or $armorOriginal.Height -ne 256) {
        $armor = [FipTextureComposer]::ScaleCentered($armorOriginal, (256.0 / $armorOriginal.Width), (256.0 / $armorOriginal.Height), 0, 0)
      }
      else {
        $armor = [Drawing.Bitmap]::new($armorOriginal)
      }
      try { $final = [FipTextureComposer]::Composite($jacket, $armor) }
      finally { $jacketBase.Dispose(); $jacket.Dispose(); $armorOriginal.Dispose(); $armor.Dispose() }
    }
    elseif ($Set.Kind -eq 'Medic') {
      $jacket = [FipTextureComposer]::TintMasked($field, $mask, $Set.Tint)
      $vestOriginal = [FipTextureComposer]::Load($medicVestRoot + $sourceSuffix + '.png')
      $vest = [FipTextureComposer]::TintAll($vestOriginal, [Drawing.Color]::FromArgb(84, 101, 68))
      $pouches = [FipTextureComposer]::Load($medicPouchRoot + $sourceSuffix + '.png')
      $starOriginal = [FipTextureComposer]::Load($starPath)
      $star = [FipTextureComposer]::TintAll($starOriginal, [Drawing.Color]::FromArgb(36, 104, 175))
      try {
        $combined = [FipTextureComposer]::Composite($jacket, $vest, $pouches)
        try { $final = [FipTextureComposer]::AddDecalToRightPouch($combined, $pouches, $star) }
        finally { $combined.Dispose() }
      }
      finally { $jacket.Dispose(); $vestOriginal.Dispose(); $vest.Dispose(); $pouches.Dispose(); $starOriginal.Dispose(); $star.Dispose() }
    }
    else {
      $coat = [FipTextureComposer]::Load($coatRoot + $sourceSuffix + '.png')
      try {
        $tinted = [FipTextureComposer]::TintAll($coat, $Set.Tint)
        try {
          $coatScaleX = if ($sourceSuffix -match 'Hulk') { 1.00 } elseif ($sourceSuffix -match 'Fat') { 1.05 } elseif ($sourceSuffix -eq '') { 1.08 } else { 1.14 }
          $coatScaleY = if ($sourceSuffix -match 'Hulk') { 0.92 } elseif ($sourceSuffix -match 'Fat') { 0.98 } elseif ($sourceSuffix -eq '') { 0.98 } else { 1.04 }
          $scaled = [FipTextureComposer]::ScaleCentered($tinted, $coatScaleX, $coatScaleY, 0, 0)
          try { $final = [FipTextureComposer]::AddQuilting($scaled) }
          finally { $scaled.Dispose() }
        }
        finally { $tinted.Dispose() }
      }
      finally { $coat.Dispose() }
    }

    try { $final.Save($targetPath, [Drawing.Imaging.ImageFormat]::Png) }
    finally { $final.Dispose() }
  }
  finally { $field.Dispose(); $mask.Dispose() }
}

foreach ($set in $sets) {
  Save-Texture -Set $set -Suffix ''
  foreach ($body in $bodyTypes) {
    foreach ($direction in $directions) {
      $suffix = "_${body}_${direction}"
      Save-Texture -Set $set -Suffix $suffix
      if ($set.Kind -eq 'Medic' -and $direction -eq 'east') {
        $eastPath = Join-Path (Join-Path $stageRoot $set.Name) ($set.Name + $suffix + '.png')
        $east = [FipTextureComposer]::Load($eastPath)
        try {
          $west = [FipTextureComposer]::Mirror($east)
          try { $west.Save((Join-Path (Join-Path $stageRoot $set.Name) ($set.Name + "_${body}_west.png")), [Drawing.Imaging.ImageFormat]::Png) }
          finally { $west.Dispose() }
        }
        finally { $east.Dispose() }
      }
    }
  }
}

# Build a readable review sheet from the exact game-ready Male_south files.
$reviewPath = Join-Path $stageRoot 'Jacket_Splice_Review_Male_south.png'
$review = New-Object Drawing.Bitmap 1024, 320, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [Drawing.Graphics]::FromImage($review)
try {
  $graphics.Clear([Drawing.Color]::FromArgb(32, 35, 39))
  $font = New-Object Drawing.Font 'Segoe UI', 15, ([Drawing.FontStyle]::Bold)
  $brush = [Drawing.Brushes]::White
  for ($i = 0; $i -lt $sets.Count; $i++) {
    $set = $sets[$i]
    $path = Join-Path (Join-Path $stageRoot $set.Name) ($set.Name + '_Male_south.png')
    $sprite = [FipTextureComposer]::Load($path)
    try {
      $graphics.DrawImageUnscaled($sprite, $i * 256, 24)
      $label = switch ($set.Kind) { 'Patrol' { if ($i -eq 0) {'Patrol green'} else {'Patrol blue'} } 'Medic' {'Medic'} default {'Oversized'} }
      $graphics.DrawString($label, $font, $brush, [single]($i * 256 + 12), [single]286)
    }
    finally { $sprite.Dispose() }
  }
  $font.Dispose()
}
finally { $graphics.Dispose() }
$review.Save($reviewPath, [Drawing.Imaging.ImageFormat]::Png)
$review.Dispose()

# Full body-type/direction QA sheets. These remain in SourceAssets and are never loaded by RimWorld.
foreach ($set in $sets) {
  $qaDirections = if ($set.Kind -eq 'Medic') { @('south', 'north', 'east', 'west') } else { @('south', 'north', 'east') }
  $qaWidth = 256 * $qaDirections.Count
  $qaHeight = 280 * $bodyTypes.Count
  $qa = New-Object Drawing.Bitmap $qaWidth, $qaHeight, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $qaGraphics = [Drawing.Graphics]::FromImage($qa)
  try {
    $qaGraphics.Clear([Drawing.Color]::FromArgb(32, 35, 39))
    $qaFont = New-Object Drawing.Font 'Segoe UI', 11, ([Drawing.FontStyle]::Bold)
    for ($row = 0; $row -lt $bodyTypes.Count; $row++) {
      for ($column = 0; $column -lt $qaDirections.Count; $column++) {
        $body = $bodyTypes[$row]
        $direction = $qaDirections[$column]
        $qaFile = Join-Path (Join-Path $stageRoot $set.Name) ($set.Name + "_${body}_${direction}.png")
        $qaSprite = [FipTextureComposer]::Load($qaFile)
        try { $qaGraphics.DrawImageUnscaled($qaSprite, $column * 256, $row * 280) }
        finally { $qaSprite.Dispose() }
        $qaGraphics.DrawString("$body / $direction", $qaFont, [Drawing.Brushes]::White, [single]($column * 256 + 8), [single]($row * 280 + 255))
      }
    }
    $qaFont.Dispose()
  }
  finally { $qaGraphics.Dispose() }
  $qa.Save((Join-Path $stageRoot ('QA_' + $set.Name + '_AllBodies.png')), [Drawing.Imaging.ImageFormat]::Png)
  $qa.Dispose()
}

Get-ChildItem -LiteralPath $stageRoot -Recurse -File -Filter *.png |
  Group-Object DirectoryName |
  Select-Object Name, Count
