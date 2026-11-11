# Repack generated assets for RimWorld; does not generate or creatively modify artwork.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$modRoot=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$assets=Join-Path $modRoot 'SourceAssets'
$textures=Join-Path $modRoot 'Textures\FIP_PrewarRelics'
$specs=@(
 @('RubbleRockAtlas','Things\Building\Rubble\RubbleRockAtlas.png',320),
 @('RubbleSmoothAtlas','Things\Building\Rubble\RubbleSmoothAtlas.png',320),
 @('PileOfRubble','Things\Item\Rubble\PileOfRubble.png',128),
 @('RubbleRough','Terrain\RubbleRough.png',1024),
 @('RubbleHewn','Terrain\RubbleHewn.png',1024),
 @('RubbleSmooth','Terrain\RubbleSmooth.png',1024)
)
foreach($s in $specs){
 $source=Join-Path $assets ($s[0]+'-Generated.png')
 $target=Join-Path $textures $s[1]
 New-Item -ItemType Directory -Path (Split-Path $target) -Force | Out-Null
 $src=[Drawing.Image]::FromFile($source)
 $bmp=[Drawing.Bitmap]::new([int]$s[2],[int]$s[2],[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy
 $g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
 if($s[0] -eq 'SnowGlobeNewVegas'){
  # Preserve the original Goodsprings width/height ratio within RimWorld's square texture.
  $scale=[Math]::Min($bmp.Width/$src.Width,$bmp.Height/$src.Height)
  $scaledWidth=[int][Math]::Round($src.Width*$scale)
  $scaledHeight=[int][Math]::Round($src.Height*$scale)
  $left=[int][Math]::Floor(($bmp.Width-$scaledWidth)/2)
  $top=[int][Math]::Floor(($bmp.Height-$scaledHeight)/2)
  $g.DrawImage($src,$left,$top,$scaledWidth,$scaledHeight)
 }else{
  $g.DrawImage($src,0,0,$bmp.Width,$bmp.Height)
 }
 $g.Dispose();$src.Dispose()
 if($s[0] -in @('RubbleRockAtlas','RubbleSmoothAtlas')){
  $rough=$s[0] -eq 'RubbleRockAtlas'
  $refName=if($rough){'RockAtlas.png'}else{'RockSmoothAtlas.png'}
  $reference=[Drawing.Bitmap]::new((Join-Path $assets ('VanillaReferences\'+$refName)))
  # Linked cells must retain the exact original geometry, independent of imagegen matting.
  for($y=0;$y -lt 320;$y++){for($x=0;$x -lt 320;$x++){
   $o=$reference.GetPixel($x,$y);$c=$bmp.GetPixel($x,$y)
   $alpha=if($rough){$o.A}elseif($o.R -lt 2){0}else{255}
   if($c.A -lt 128){$c=$o}
   $bmp.SetPixel($x,$y,[Drawing.Color]::FromArgb($alpha,$c.R,$c.G,$c.B))
  }}
  $reference.Dispose()
 }
 $bmp.Save($target,[Drawing.Imaging.ImageFormat]::Png);$bmp.Dispose()
 Write-Output "Packed $($s[0])"
}


