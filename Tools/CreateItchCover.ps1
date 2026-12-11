Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$media = Join-Path $root 'Builds/Media'
New-Item -ItemType Directory -Force $media | Out-Null
$canvas = [System.Drawing.Bitmap]::new(1260,1000)
$g = [System.Drawing.Graphics]::FromImage($canvas)
$g.SmoothingMode = 'AntiAlias'
$g.InterpolationMode = 'HighQualityBicubic'
$g.TextRenderingHint = 'AntiAliasGridFit'
$g.Clear([System.Drawing.ColorTranslator]::FromHtml('#d8d1bd'))
$shadow = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(45,50,45,36))
$g.FillRectangle($shadow,65,56,1140,900)
$floor = [System.Drawing.Image]::FromFile((Join-Path $root 'Assets/Art/Final/PaperFloor.png'))
$g.DrawImage($floor,45,36,1140,900)
$ink = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#3f4749'))
$muted = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#76766c'))
$center = [System.Drawing.StringFormat]::new()
$center.Alignment = 'Center'
$title = [System.Drawing.Font]::new('Georgia',88,[System.Drawing.FontStyle]::Bold,[System.Drawing.GraphicsUnit]::Pixel)
$sub = [System.Drawing.Font]::new('Segoe UI',29,[System.Drawing.FontStyle]::Regular,[System.Drawing.GraphicsUnit]::Pixel)
$g.DrawString('DEVOLVE',$title,$ink,[System.Drawing.RectangleF]::new(80,100,1100,110),$center)
$g.DrawString('E S C A P E   T H E   F O L D',$sub,$muted,[System.Drawing.RectangleF]::new(80,225,1100,50),$center)
$dragon = [System.Drawing.Image]::FromFile((Join-Path $root 'Assets/Art/Final/Form1.png'))
$size = 530
$h = [int]($size * $dragon.Height / $dragon.Width)
$g.DrawImage($dragon,[int]((1260-$size)/2),300,$size,$h)
$small = [System.Drawing.Font]::new('Georgia',25,[System.Drawing.FontStyle]::Italic,[System.Drawing.GraphicsUnit]::Pixel)
$g.DrawString('Een paar vouwen kleiner. Een wereld verder.',$small,$muted,[System.Drawing.RectangleF]::new(80,865,1100,45),$center)
$canvas.Save((Join-Path $media 'DEVOLVE-cover.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$dragon.Dispose(); $floor.Dispose(); $g.Dispose(); $canvas.Dispose()
