Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms

$screensDir = "screenshots"
New-Item -ItemType Directory -Force -Path $screensDir | Out-Null

# Wait for the app to appear
Start-Sleep -Seconds 2

# Take screenshot of entire screen
$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$bmp = New-Object System.Drawing.Bitmap($bounds.Width, $bounds.Height)
$graphics = [System.Drawing.Graphics]::FromImage($bmp)
$graphics.CopyFromScreen($bounds.X, $bounds.Y, 0, 0, $bounds.Size)
$bmp.Save("$screensDir\01_full_screen.png", [System.Drawing.Imaging.ImageFormat]::Png)

Write-Host "Screenshots saved to $screensDir/"
$graphics.Dispose()
$bmp.Dispose()
