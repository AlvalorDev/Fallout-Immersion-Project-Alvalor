Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

if (-not ('FipApparelComposer' -as [type])) {
  Add-Type -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class FipApparelComposer
{
    private static byte Clamp(double value)
    {
        if (value < 0) return 0;
        if (value > 255) return 255;
        return (byte)Math.Round(value);
    }

    private static double Luma(Color c)
    {
        return (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;
    }

    private static Color Shade(Color target, double luminance, int alpha)
    {
        double scale = 0.34 + 0.96 * luminance;
        return Color.FromArgb(alpha, Clamp(target.R * scale), Clamp(target.G * scale), Clamp(target.B * scale));
    }

    public static Bitmap Load256(string path)
    {
        using (var sourceImage = Image.FromFile(path))
        {
            var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(output))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(sourceImage, new Rectangle(0, 0, 256, 256));
            }
            return output;
        }
    }

    public static Rectangle AlphaBounds(Bitmap source)
    {
        int minX = source.Width, minY = source.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < source.Height; y++)
        for (int x = 0; x < source.Width; x++)
        {
            if (source.GetPixel(x, y).A < 16) continue;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
        return maxX < minX ? Rectangle.Empty : Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    public static Bitmap TintAll(Bitmap source, Color tint)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        for (int y = 0; y < 256; y++)
        for (int x = 0; x < 256; x++)
        {
            Color s = source.GetPixel(x, y);
            if (s.A < 16) { output.SetPixel(x, y, Color.Transparent); continue; }
            output.SetPixel(x, y, Shade(tint, Luma(s), s.A));
        }
        return output;
    }

    public static Bitmap SweaterPattern(Bitmap source, Color main, Color cream, Color dark)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        Rectangle b = AlphaBounds(source);
        for (int y = 0; y < 256; y++)
        for (int x = 0; x < 256; x++)
        {
            Color s = source.GetPixel(x, y);
            if (s.A < 16 || b.IsEmpty) { output.SetPixel(x, y, Color.Transparent); continue; }
            double nx = (x - b.Left) / (double)Math.Max(1, b.Width - 1);
            double ny = (y - b.Top) / (double)Math.Max(1, b.Height - 1);
            Color target = main;

            bool narrowCreamBand = (ny > 0.24 && ny < 0.30) || (ny > 0.72 && ny < 0.78);
            bool narrowDarkBand = (ny > 0.31 && ny < 0.36) || (ny > 0.66 && ny < 0.71);
            if (narrowCreamBand) target = cream;
            if (narrowDarkBand) target = dark;

            if (ny > 0.40 && ny < 0.64)
            {
                double phaseX = Math.Abs(((nx * 5.0) % 1.0) - 0.5);
                double phaseY = Math.Abs((((ny - 0.40) / 0.24 * 2.0) % 1.0) - 0.5);
                target = phaseX + phaseY < 0.52 ? cream : main;
                if (phaseX + phaseY < 0.18) target = dark;
            }

            output.SetPixel(x, y, Shade(target, Luma(s), s.A));
        }
        return output;
    }

    public static Bitmap PlaidPattern(Bitmap source, Color main, Color dark, Color light)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        Rectangle b = AlphaBounds(source);
        for (int y = 0; y < 256; y++)
        for (int x = 0; x < 256; x++)
        {
            Color s = source.GetPixel(x, y);
            if (s.A < 16 || b.IsEmpty) { output.SetPixel(x, y, Color.Transparent); continue; }
            double nx = (x - b.Left) / (double)Math.Max(1, b.Width - 1);
            double ny = (y - b.Top) / (double)Math.Max(1, b.Height - 1);
            double vx = (nx * 5.0) % 1.0;
            double vy = (ny * 6.0) % 1.0;
            bool darkStripe = vx < 0.17 || vy < 0.17;
            bool lightStripe = (vx > 0.17 && vx < 0.23) || (vy > 0.17 && vy < 0.23);
            Color target = darkStripe ? dark : (lightStripe ? light : main);
            output.SetPixel(x, y, Shade(target, Luma(s), s.A));
        }
        return output;
    }

    public static Bitmap RecolorCoat(Bitmap source, Color main, Color cream)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        Rectangle b = AlphaBounds(source);
        for (int y = 0; y < 256; y++)
        for (int x = 0; x < 256; x++)
        {
            Color s = source.GetPixel(x, y);
            if (s.A < 16 || b.IsEmpty) { output.SetPixel(x, y, Color.Transparent); continue; }
            double nx = (x - b.Left) / (double)Math.Max(1, b.Width - 1);
            double ny = (y - b.Top) / (double)Math.Max(1, b.Height - 1);
            bool trim = ny < 0.24 || (Math.Abs(nx - 0.5) < 0.10 && ny > 0.28);
            output.SetPixel(x, y, Shade(trim ? cream : main, Luma(s), s.A));
        }
        return AddQuilting(output);
    }

    public static Bitmap AddQuilting(Bitmap source)
    {
        var output = new Bitmap(source);
        Rectangle b = AlphaBounds(output);
        if (b.IsEmpty) return output;
        int[] lines = new int[] {
            b.Top + (int)(b.Height * 0.36),
            b.Top + (int)(b.Height * 0.54),
            b.Top + (int)(b.Height * 0.72)
        };
        foreach (int line in lines)
        for (int y = Math.Max(0, line - 1); y <= Math.Min(255, line + 1); y++)
        for (int x = b.Left; x < b.Right; x++)
        {
            Color c = output.GetPixel(x, y);
            if (c.A < 32) continue;
            output.SetPixel(x, y, Color.FromArgb(c.A, Clamp(c.R * 0.70), Clamp(c.G * 0.70), Clamp(c.B * 0.70)));
        }
        return output;
    }

    public static Bitmap RecolorHat(Bitmap source, Color felt, Color leather)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        Rectangle b = AlphaBounds(source);
        for (int y = 0; y < 256; y++)
        for (int x = 0; x < 256; x++)
        {
            Color s = source.GetPixel(x, y);
            if (s.A < 16 || b.IsEmpty) { output.SetPixel(x, y, Color.Transparent); continue; }
            double ny = (y - b.Top) / (double)Math.Max(1, b.Height - 1);
            bool isBand = ny > 0.48 && ny < 0.70 && Luma(s) < 0.36;
            output.SetPixel(x, y, Shade(isBand ? leather : felt, Luma(s), s.A));
        }
        return output;
    }

    public static Bitmap BuildHelmet(Bitmap source)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        Rectangle b = AlphaBounds(source);
        Color shell = Color.FromArgb(222, 218, 199);
        Color pads = Color.FromArgb(45, 48, 52);
        Color stripe = Color.FromArgb(50, 105, 158);
        for (int y = 0; y < 256; y++)
        for (int x = 0; x < 256; x++)
        {
            Color s = source.GetPixel(x, y);
            if (s.A < 16 || b.IsEmpty) { output.SetPixel(x, y, Color.Transparent); continue; }
            double nx = (x - b.Left) / (double)Math.Max(1, b.Width - 1);
            double ny = (y - b.Top) / (double)Math.Max(1, b.Height - 1);
            bool earPad = ny > 0.48 && (nx < 0.30 || nx > 0.70);
            bool racingStripe = ny < 0.83 && ((nx > 0.43 && nx < 0.47) || (nx > 0.53 && nx < 0.57));
            Color target = earPad ? pads : (racingStripe ? stripe : shell);
            output.SetPixel(x, y, Shade(target, Luma(s), s.A));
        }
        return output;
    }

    public static Bitmap CompositeShift(Bitmap lower, Bitmap upper, int shiftX, int shiftY)
    {
        var output = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(output))
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceOver;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImageUnscaled(lower, 0, 0);
            g.DrawImageUnscaled(upper, shiftX, shiftY);
        }
        return output;
    }
}
'@
}

$stageRoot = 'C:\Users\Matthias\.codex\visualizations\2026\10\22\01a16454-a865-7ca0-92e3-52ec6507e493\staged-remaining-textures'
$abnfRoot = 'D:\Steam\steamapps\workshop\content\294100\2987595541\Common\Textures\Things\Pawn\Humanlike'
$temperateRoot = Join-Path $abnfRoot 'Clothes\FieldUniformTemperate\FieldUniformTemperate'
$gogglesRoot = Join-Path $abnfRoot 'Headgear\Goggles\Goggles'
$vestRoot = 'D:\Steam\steamapps\workshop\content\294100\2052918119\Textures\Things\Apparel\Vest\Vest'
$coatRoot = 'D:\Steam\steamapps\common\RimWorld\Mods\FCP-Wastelanders\Common\Textures\Things\Apparel\Wasteland_Apparel\LeatherCoat\FCP_Leather_Coat'
$pantsPath = 'D:\Steam\steamapps\workshop\content\294100\3219596926\Textures\Things\Pawn\Humanlike\Apparel\Legwear\Trousers.png'
$hatRoot = 'D:\Steam\steamapps\common\RimWorld\Mods\FCP-NCR\Common\Textures\Apparel\NCR_Rangers\NCR_Patrol_Rangers\NCR_Ranger_Patrol_Hat\FCP_NCR_Ranger_Patrol_Hat'
$beanieRoot = 'D:\Steam\steamapps\workshop\content\294100\2903359152\Textures\Apparel\Tuque\Tuque'
$helmetRoot = 'D:\Steam\steamapps\common\RimWorld\Mods\FCP-Wastelanders\Common\Textures\Things\Apparel\Wasteland_Apparel\ReinforcedCombatArmor\FCP_Reinforced_Combat_Armor_Helmet'

$bodyTypes = @('Male', 'Female', 'Thin', 'Fat', 'Hulk')
$bodyDirections = @('south', 'north', 'east')
$headDirections = @('south', 'north', 'east')

if (Test-Path -LiteralPath $stageRoot) { Remove-Item -LiteralPath $stageRoot -Recurse -Force }
New-Item -ItemType Directory -Path $stageRoot | Out-Null

function Save-Bitmap {
  param([Drawing.Bitmap]$Bitmap, [string]$SetName, [string]$Suffix)
  $dir = Join-Path $stageRoot $SetName
  if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }
  $path = Join-Path $dir ($SetName + $Suffix + '.png')
  try { $Bitmap.Save($path, [Drawing.Imaging.ImageFormat]::Png) }
  finally { $Bitmap.Dispose() }
}

$sweaters = @(
  @{ Name='FIP_MR_NorthwestSweater_Navy'; Main=[Drawing.Color]::FromArgb(75,111,151); Cream=[Drawing.Color]::FromArgb(218,207,180); Dark=[Drawing.Color]::FromArgb(61,66,67) },
  @{ Name='FIP_MR_NorthwestSweater_Forest'; Main=[Drawing.Color]::FromArgb(63,86,57); Cream=[Drawing.Color]::FromArgb(210,194,160); Dark=[Drawing.Color]::FromArgb(87,61,43) },
  @{ Name='FIP_MR_NorthwestSweater_Maroon'; Main=[Drawing.Color]::FromArgb(126,55,58); Cream=[Drawing.Color]::FromArgb(214,199,174); Dark=[Drawing.Color]::FromArgb(73,57,58) }
)

$lumberjacks = @(
  @{ Name='FIP_MR_NorthwestLumberjackShirt_Red'; Main=[Drawing.Color]::FromArgb(142,48,44); Dark=[Drawing.Color]::FromArgb(45,37,36); Light=[Drawing.Color]::FromArgb(205,157,125) },
  @{ Name='FIP_MR_NorthwestLumberjackShirt_Blue'; Main=[Drawing.Color]::FromArgb(67,105,149); Dark=[Drawing.Color]::FromArgb(39,49,59); Light=[Drawing.Color]::FromArgb(206,194,166) },
  @{ Name='FIP_MR_NorthwestLumberjackShirt_Green'; Main=[Drawing.Color]::FromArgb(62,91,55); Dark=[Drawing.Color]::FromArgb(41,49,37); Light=[Drawing.Color]::FromArgb(196,181,143) }
)

$skiCoats = @(
  @{ Name='FIP_MR_NorthwestSkiJacket_Blue'; Main=[Drawing.Color]::FromArgb(72,112,154) },
  @{ Name='FIP_MR_NorthwestSkiJacket_Red'; Main=[Drawing.Color]::FromArgb(141,58,53) },
  @{ Name='FIP_MR_NorthwestSkiJacket_Green'; Main=[Drawing.Color]::FromArgb(66,92,58) }
)

$allBodySuffixes = @('')
foreach ($body in $bodyTypes) { foreach ($direction in $bodyDirections) { $allBodySuffixes += "_${body}_${direction}" } }

foreach ($suffix in $allBodySuffixes) {
  $shirt = [FipApparelComposer]::Load256($temperateRoot + $suffix + '.png')
  try {
    foreach ($set in $sweaters) {
      Save-Bitmap ([FipApparelComposer]::SweaterPattern($shirt, $set.Main, $set.Cream, $set.Dark)) $set.Name $suffix
    }
    foreach ($set in $lumberjacks) {
      Save-Bitmap ([FipApparelComposer]::PlaidPattern($shirt, $set.Main, $set.Dark, $set.Light)) $set.Name $suffix
    }
  }
  finally { $shirt.Dispose() }

  $vestSource = [FipApparelComposer]::Load256($vestRoot + $suffix + '.png')
  try {
    $vestTint = [FipApparelComposer]::TintAll($vestSource, [Drawing.Color]::FromArgb(38, 41, 44))
    try { Save-Bitmap ([FipApparelComposer]::AddQuilting($vestTint)) 'FIP_MR_NorthwestVest' $suffix }
    finally { $vestTint.Dispose() }
  }
  finally { $vestSource.Dispose() }

  $coat = [FipApparelComposer]::Load256($coatRoot + $suffix + '.png')
  try {
    foreach ($set in $skiCoats) {
      Save-Bitmap ([FipApparelComposer]::RecolorCoat($coat, $set.Main, [Drawing.Color]::FromArgb(214, 207, 187))) $set.Name $suffix
    }
  }
  finally { $coat.Dispose() }
}

# Pants deliberately receive only an inventory/ground icon; RimWorld does not draw standard adult pants as a pawn overlay.
$pantsSource = [FipApparelComposer]::Load256($pantsPath)
try { Save-Bitmap ([FipApparelComposer]::TintAll($pantsSource, [Drawing.Color]::FromArgb(43, 47, 52))) 'FIP_MR_NorthwestSkiPants' '' }
finally { $pantsSource.Dispose() }

$hatSuffixes = @('') + ($headDirections | ForEach-Object { '_' + $_ })
foreach ($suffix in $hatSuffixes) {
  $hat = [FipApparelComposer]::Load256($hatRoot + $suffix + '.png')
  try { Save-Bitmap ([FipApparelComposer]::RecolorHat($hat, [Drawing.Color]::FromArgb(54, 78, 47), [Drawing.Color]::FromArgb(105, 65, 39))) 'FIP_MR_SkiPatrolRangerHat' $suffix }
  finally { $hat.Dispose() }

  $beanie = [FipApparelComposer]::Load256($beanieRoot + $suffix + '.png')
  try {
    Save-Bitmap ([FipApparelComposer]::TintAll($beanie, [Drawing.Color]::FromArgb(36, 38, 43))) 'FIP_MR_NorthwestBeanie_Black' $suffix
    Save-Bitmap ([FipApparelComposer]::TintAll($beanie, [Drawing.Color]::FromArgb(126, 48, 48))) 'FIP_MR_NorthwestBeanie_Red' $suffix
    Save-Bitmap ([FipApparelComposer]::TintAll($beanie, [Drawing.Color]::FromArgb(64, 101, 145))) 'FIP_MR_NorthwestBeanie_Navy' $suffix
  }
  finally { $beanie.Dispose() }

  $helmetSource = [FipApparelComposer]::Load256($helmetRoot + $suffix + '.png')
  $helmet = [FipApparelComposer]::BuildHelmet($helmetSource)
  try {
    Save-Bitmap ([Drawing.Bitmap]::new($helmet)) 'FIP_MR_SkiOMaticHelmet' $suffix
    $goggles = [FipApparelComposer]::Load256($gogglesRoot + $suffix + '.png')
    try {
      Save-Bitmap ([FipApparelComposer]::CompositeShift($helmet, $goggles, 0, 0)) 'FIP_MR_SkiOMaticGogglesDown' $suffix
      Save-Bitmap ([FipApparelComposer]::CompositeShift($helmet, $goggles, 0, -27)) 'FIP_MR_SkiOMaticGogglesUp' $suffix
    }
    finally { $goggles.Dispose() }
  }
  finally { $helmet.Dispose(); $helmetSource.Dispose() }
}

# Compact review sheet of the exact generated south/icon assets.
$reviewEntries = @(
  @('FIP_MR_NorthwestSweater_Navy','_Male_south','Sweater blue'),
  @('FIP_MR_NorthwestSweater_Forest','_Male_south','Sweater green'),
  @('FIP_MR_NorthwestSweater_Maroon','_Male_south','Sweater red'),
  @('FIP_MR_NorthwestVest','_Male_south','Black vest'),
  @('FIP_MR_NorthwestLumberjackShirt_Red','_Male_south','Flannel red'),
  @('FIP_MR_NorthwestLumberjackShirt_Blue','_Male_south','Flannel blue'),
  @('FIP_MR_NorthwestLumberjackShirt_Green','_Male_south','Flannel green'),
  @('FIP_MR_NorthwestSkiJacket_Blue','_Male_south','Ski coat blue'),
  @('FIP_MR_NorthwestSkiJacket_Red','_Male_south','Ski coat red'),
  @('FIP_MR_NorthwestSkiJacket_Green','_Male_south','Ski coat green'),
  @('FIP_MR_NorthwestSkiPants','','Ski pants icon'),
  @('FIP_MR_SkiPatrolRangerHat','_south','Ranger hat'),
  @('FIP_MR_NorthwestBeanie_Black','_south','Beanie black'),
  @('FIP_MR_NorthwestBeanie_Red','_south','Beanie red'),
  @('FIP_MR_NorthwestBeanie_Navy','_south','Beanie blue'),
  @('FIP_MR_SkiOMaticHelmet','_south','Ski helmet'),
  @('FIP_MR_SkiOMaticGogglesDown','_south','Goggles down'),
  @('FIP_MR_SkiOMaticGogglesUp','_south','Goggles up')
)
$columns = 6
$rows = 3
$review = New-Object Drawing.Bitmap ($columns * 256), ($rows * 286), ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [Drawing.Graphics]::FromImage($review)
try {
  $graphics.Clear([Drawing.Color]::FromArgb(32, 35, 39))
  $font = New-Object Drawing.Font 'Segoe UI', 11, ([Drawing.FontStyle]::Bold)
  for ($i=0; $i -lt $reviewEntries.Count; $i++) {
    $entry = $reviewEntries[$i]
    $x = ($i % $columns) * 256
    $y = [Math]::Floor($i / $columns) * 286
    $path = Join-Path (Join-Path $stageRoot $entry[0]) ($entry[0] + $entry[1] + '.png')
    $sprite = [FipApparelComposer]::Load256($path)
    try { $graphics.DrawImageUnscaled($sprite, $x, $y) }
    finally { $sprite.Dispose() }
    $graphics.DrawString($entry[2], $font, [Drawing.Brushes]::White, [single]($x + 8), [single]($y + 258))
  }
  $font.Dispose()
}
finally { $graphics.Dispose() }
$review.Save((Join-Path $stageRoot 'Remaining_Apparel_Review.png'), [Drawing.Imaging.ImageFormat]::Png)
$review.Dispose()

Get-ChildItem -LiteralPath $stageRoot -Directory | ForEach-Object {
  [pscustomobject]@{ Set=$_.Name; Count=@(Get-ChildItem -LiteralPath $_.FullName -File -Filter *.png).Count }
} | Format-Table -AutoSize
