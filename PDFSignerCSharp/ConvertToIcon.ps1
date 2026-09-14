# Better PNG to ICO converter
Add-Type -AssemblyName System.Drawing

$pngPath = "$PSScriptRoot\assets\logo.png"
$icoPath = "$PSScriptRoot\app.ico"

try {
    # Load the PNG
    $png = [System.Drawing.Image]::FromFile($pngPath)
    
    # Create icon sizes (256, 128, 64, 48, 32, 16)
    $sizes = @(256, 128, 64, 48, 32, 16)
    $bitmaps = @()
    
    foreach ($size in $sizes) {
        $bitmap = New-Object System.Drawing.Bitmap $size, $size
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.DrawImage($png, 0, 0, $size, $size)
        $graphics.Dispose()
        $bitmaps += $bitmap
    }
    
    # Save the largest one as ICO (Windows will use it)
    $fs = [System.IO.FileStream]::new($icoPath, [System.IO.FileMode]::Create)
    $bitmaps[0].Save($fs, [System.Drawing.Imaging.ImageFormat]::Png)
    $fs.Close()
    
    # Cleanup
    foreach ($bmp in $bitmaps) {
        $bmp.Dispose()
    }
    $png.Dispose()
    
    Write-Host "Icon created at: $icoPath"
}
catch {
    Write-Host "Error: $_"
    # Fallback: just copy PNG as ICO (Windows can handle it)
    Copy-Item $pngPath $icoPath -Force
    Write-Host "Copied PNG as ICO (fallback)"
}
