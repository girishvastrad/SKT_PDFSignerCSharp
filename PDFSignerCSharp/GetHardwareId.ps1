# Get this machine's Hardware ID (same logic as LicenseManager.GetHardwareId())
$cpuId = (Get-WmiObject Win32_Processor).ProcessorId
$diskId = (Get-WmiObject Win32_DiskDrive | Select-Object -First 1).SerialNumber

Write-Host "CPU ID : $cpuId"
Write-Host "Disk ID: $diskId"

$combined = "$cpuId$diskId"
$sha256 = [System.Security.Cryptography.SHA256]::Create()
$bytes = [System.Text.Encoding]::UTF8.GetBytes($combined)
$hash = $sha256.ComputeHash($bytes)
$b64 = [Convert]::ToBase64String($hash).Substring(0, 16).Replace("/", "").Replace("+", "")

Write-Host ""
Write-Host "Hardware ID: $b64" -ForegroundColor Green
Write-Host ""

# Now generate the license key for this Hardware ID
$input2 = "GLOWDIGIT" + $b64
$bytes2 = [System.Text.Encoding]::UTF8.GetBytes($input2)
$hash2 = $sha256.ComputeHash($bytes2)
$hex = [BitConverter]::ToString($hash2).Replace("-", "").Substring(0, 20)
$key = "$($hex.Substring(0,5))-$($hex.Substring(5,5))-$($hex.Substring(10,5))-$($hex.Substring(15,5))"

Write-Host "License Key: $key" -ForegroundColor Cyan
