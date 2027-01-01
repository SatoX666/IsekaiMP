param([string]$OutputPath = (Join-Path $PSScriptRoot '..\About\Preview.png'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$w=1280; $h=720
$bmp=[System.Drawing.Bitmap]::new($w,$h)
$g=[System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode=[System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint=[System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
function New-CoverColor([string]$hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
function Draw-CoverText([string]$text,[float]$x,[float]$y,[float]$size,[string]$color,[bool]$bold) {
    $style=if($bold){[System.Drawing.FontStyle]::Bold}else{[System.Drawing.FontStyle]::Regular}
    $font=[System.Drawing.Font]::new('Segoe UI',$size,$style,[System.Drawing.GraphicsUnit]::Pixel)
    $brush=[System.Drawing.SolidBrush]::new((New-CoverColor $color))
    $g.DrawString($text,$font,$brush,$x,$y)
    $brush.Dispose(); $font.Dispose()
}
function Get-CoverPolygon([double]$cx,[double]$cy,[double]$r,[int]$count,[double]$offset) {
    $points= [System.Collections.Generic.List[System.Drawing.PointF]]::new()
    for($i=0;$i -lt $count;$i++){
        $a=$offset+2*[Math]::PI*$i/$count
        $points.Add([System.Drawing.PointF]::new([float]($cx+$r*[Math]::Cos($a)),[float]($cy+$r*[Math]::Sin($a))))
    }
    return ,$points.ToArray()
}
try {
    $rect=[System.Drawing.Rectangle]::new(0,0,$w,$h)
    $bg=[System.Drawing.Drawing2D.LinearGradientBrush]::new($rect,(New-CoverColor '#101827'),(New-CoverColor '#192e42'),25.0)
    $g.FillRectangle($bg,$rect); $bg.Dispose()
    $path=[System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddEllipse(695,45,590,630)
    $glow=[System.Drawing.Drawing2D.PathGradientBrush]::new($path)
    $glow.CenterColor=[System.Drawing.Color]::FromArgb(190,35,135,150)
    $glow.SurroundColors=@([System.Drawing.Color]::FromArgb(0,20,45,60))
    $g.FillPath($glow,$path); $glow.Dispose(); $path.Dispose()
    $random=[System.Random]::new(42)
    for($i=0;$i -lt 235;$i++){
        $x=$random.Next(18,1260); $y=$random.Next(18,690); $r=$random.NextDouble()*1.7+0.5
        $star=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb($random.Next(35,120),165,210,220))
        $g.FillEllipse($star,[float]$x,[float]$y,[float]$r,[float]$r); $star.Dispose()
    }
    $cx=1001; $cy=350
    foreach($radius in @(226,215,180,167,119,108)){
        $pen=[System.Drawing.Pen]::new((New-CoverColor '#45c9c0'),2)
        $g.DrawEllipse($pen,[float]($cx-$radius),[float]($cy-$radius),[float](2*$radius),[float](2*$radius)); $pen.Dispose()
    }
    $gold=[System.Drawing.Pen]::new((New-CoverColor '#e9b86c'),3)
    foreach($radius in @(156,95)){
        $points=Get-CoverPolygon $cx $cy $radius 6 (-[Math]::PI/2)
        $g.DrawPolygon($gold,$points)
    }
    $points=Get-CoverPolygon $cx $cy 147 3 (-[Math]::PI/2)
    $g.DrawPolygon($gold,$points)
    $points=Get-CoverPolygon $cx $cy 147 3 ([Math]::PI/2)
    $g.DrawPolygon($gold,$points)
    for($i=0;$i -lt 48;$i++){
        $a=2*[Math]::PI*$i/48
        $r1=if($i%4 -eq 0){184}else{194}
        $r2=207
        $g.DrawLine($gold,[float]($cx+$r1*[Math]::Cos($a)),[float]($cy+$r1*[Math]::Sin($a)),[float]($cx+$r2*[Math]::Cos($a)),[float]($cy+$r2*[Math]::Sin($a)))
    }
    $gem=[System.Drawing.SolidBrush]::new((New-CoverColor '#e9b86c'))
    $g.FillPolygon($gem,(Get-CoverPolygon $cx $cy 35 4 (-[Math]::PI/2)))
    $gem.Dispose(); $gold.Dispose()
    $line=[System.Drawing.SolidBrush]::new((New-CoverColor '#45c9c0'))
    $g.FillRectangle($line,64,117,78,5); $line.Dispose()
    Draw-CoverText 'RIMWORLD  /  MOD PATCH' 64 66 23 '#45c9c0' $true
    Draw-CoverText 'ISEKAI' 58 146 86 '#f2eee3' $true
    Draw-CoverText 'MULTIPLAYER' 62 248 58 '#f2eee3' $true
    Draw-CoverText 'COMPATIBILITY' 62 315 54 '#f2eee3' $true
    Draw-CoverText 'MAGIC  /  CO-OP  /  RIMWORLD 1.6' 65 424 22 '#e9b86c' $true
    Draw-CoverText 'EXPERIMENTAL' 65 609 23 '#45c9c0' $true
    Draw-CoverText 'AI-GENERATED PATCH' 65 645 19 '#a8bdc9' $false
    $bmp.Save($OutputPath,[System.Drawing.Imaging.ImageFormat]::Png)
} finally { $g.Dispose(); $bmp.Dispose() }
