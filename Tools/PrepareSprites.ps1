Add-Type -AssemblyName PresentationCore

$source = Join-Path $PSScriptRoot '..\Assets\Art\Incoming'
$target = Join-Path $PSScriptRoot '..\Assets\Art\Final'
New-Item -ItemType Directory -Force -Path $target | Out-Null

function Export-Region([string]$inputName, [string]$outputName, [int]$left, [int]$top, [int]$width, [int]$height, [bool]$trim = $true) {
    $stream = [IO.File]::OpenRead((Join-Path $source $inputName))
    try {
        $decoder = [System.Windows.Media.Imaging.BitmapDecoder]::Create($stream, [System.Windows.Media.Imaging.BitmapCreateOptions]::None, [System.Windows.Media.Imaging.BitmapCacheOption]::OnLoad)
        $bitmap = [System.Windows.Media.Imaging.FormatConvertedBitmap]::new($decoder.Frames[0], [System.Windows.Media.PixelFormats]::Bgra32, $null, 0)
        $rectangle = [System.Windows.Int32Rect]::new($left, $top, $width, $height)
        $pixels = [byte[]]::new($width * $height * 4)
        $bitmap.CopyPixels($rectangle, $pixels, $width * 4, 0)

        if ($trim) {
            $minX = $width; $minY = $height; $maxX = -1; $maxY = -1
            for ($y = 0; $y -lt $height; $y++) {
                for ($x = 0; $x -lt $width; $x++) {
                    $i = ($y * $width + $x) * 4
                    if ($pixels[$i + 3] -lt 55) {
                        $pixels[$i] = 0; $pixels[$i + 1] = 0; $pixels[$i + 2] = 0; $pixels[$i + 3] = 0
                        continue
                    }
                    if ($x -lt $minX) { $minX = $x }; if ($x -gt $maxX) { $maxX = $x }
                    if ($y -lt $minY) { $minY = $y }; if ($y -gt $maxY) { $maxY = $y }
                }
            }
            if ($maxX -lt $minX) { throw "Empty region: $outputName" }
            $margin = 8
            $minX = [Math]::Max(0, $minX - $margin); $minY = [Math]::Max(0, $minY - $margin)
            $maxX = [Math]::Min($width - 1, $maxX + $margin); $maxY = [Math]::Min($height - 1, $maxY + $margin)
            $croppedWidth = $maxX - $minX + 1; $croppedHeight = $maxY - $minY + 1
            $croppedPixels = [byte[]]::new($croppedWidth * $croppedHeight * 4)
            for ($row = 0; $row -lt $croppedHeight; $row++) {
                [Array]::Copy($pixels, (($row + $minY) * $width + $minX) * 4, $croppedPixels, $row * $croppedWidth * 4, $croppedWidth * 4)
            }
            $pixels = $croppedPixels; $width = $croppedWidth; $height = $croppedHeight
        }

        $image = [System.Windows.Media.Imaging.BitmapSource]::Create($width, $height, 96, 96, [System.Windows.Media.PixelFormats]::Bgra32, $null, $pixels, $width * 4)
        $encoder = [System.Windows.Media.Imaging.PngBitmapEncoder]::new()
        $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($image))
        $output = [IO.File]::Create((Join-Path $target $outputName))
        try { $encoder.Save($output) } finally { $output.Dispose() }
        Write-Output "$outputName ${width}x${height}"
    } finally { $stream.Dispose() }
}

$forms = 'Gemini_Generated_Image_druwb1druwb1druw.png'
Export-Region $forms 'Form1.png' 45 665 685 760
Export-Region $forms 'Form2.png' 725 755 530 565
Export-Region $forms 'Form3.png' 1240 875 390 315
Export-Region $forms 'Form4.png' 1630 895 190 265
Export-Region $forms 'PaperFragment.png' 1815 920 205 245

Export-Region '8a7723ed-2615-4aef-8cbc-7d877b421fe7.webp' 'Teleporter.png' 20 0 980 930
Export-Region 'a1150504-9051-467c-8865-7b7f596eeb0d.webp' 'SwitchInactive.png' 35 270 455 490
Export-Region 'a1150504-9051-467c-8865-7b7f596eeb0d.webp' 'SwitchActive.png' 530 270 455 490
Export-Region '57d4c7c2-fa89-4771-8dd3-df5944be8c63.webp' 'Exit.png' 0 0 1024 1024
Export-Region 'fe4af973-fc8a-48a3-83f8-c6871026f3b4.webp' 'PaperFloor.png' 0 0 1024 1024 $false
Export-Region 'a973be55-e453-4bad-9a43-1c402c9656c2.webp' 'WallHorizontal.png' 15 65 235 135
Export-Region 'a973be55-e453-4bad-9a43-1c402c9656c2.webp' 'WallVertical.png' 315 40 140 210
Export-Region 'a973be55-e453-4bad-9a43-1c402c9656c2.webp' 'WallCorner.png' 570 65 185 170
Export-Region 'a973be55-e453-4bad-9a43-1c402c9656c2.webp' 'WallT.png' 520 520 240 240
Export-Region 'a973be55-e453-4bad-9a43-1c402c9656c2.webp' 'WallCross.png' 520 775 240 240
Export-Region 'a973be55-e453-4bad-9a43-1c402c9656c2.webp' 'WallJoint.png' 835 830 130 130
Export-Region '2a42ba64-09b2-4f07-861c-b5cab45559e5.webp' 'DoorClosed.png' 60 105 905 340
Export-Region '2a42ba64-09b2-4f07-861c-b5cab45559e5.webp' 'DoorOpen.png' 65 590 260 360
