# GlowDigit Technologies PDF Signer - License Key Generator
# Usage: .\GenerateLicenseKey.ps1 [<HardwareID>] [<ExpiryMode>] [<CustomDate>]
#
# ExpiryMode options:
#   permanent  - License never expires
#   1year      - Expires 1 year from today (default)
#   6months    - Expires 6 months from today
#   1month     - Expires 1 month from today
#   custom     - Provide a specific expiry date
#
# Examples:
#   .\GenerateLicenseKey.ps1
#   .\GenerateLicenseKey.ps1 XF822g71LGycZ9kv
#   .\GenerateLicenseKey.ps1 XF822g71LGycZ9kv permanent
#   .\GenerateLicenseKey.ps1 XF822g71LGycZ9kv custom 2026-12-31

param(
    [Parameter(Mandatory = $false)]
    [string]$HardwareId,

    [Parameter(Mandatory = $false)]
    [string]$ExpiryMode = "",

    [Parameter(Mandatory = $false)]
    [string]$CustomDate = ""
)

# ─── Helper: AES encrypt (mirrors LicenseManager.EncryptString) ───────────────
function Protect-LicenseData {
    param([string]$PlainText, [string]$Key)

    $sha256   = [System.Security.Cryptography.SHA256]::Create()
    $keyBytes = $sha256.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($Key))

    $aes = [System.Security.Cryptography.Aes]::Create()
    $aes.Key = $keyBytes
    $aes.GenerateIV()

    $ms = New-Object System.IO.MemoryStream
    $ms.Write($aes.IV, 0, $aes.IV.Length)

    $cs = New-Object System.Security.Cryptography.CryptoStream(
        $ms,
        $aes.CreateEncryptor(),
        [System.Security.Cryptography.CryptoStreamMode]::Write
    )
    $plainBytes = [System.Text.Encoding]::UTF8.GetBytes($PlainText)
    $cs.Write($plainBytes, 0, $plainBytes.Length)
    $cs.FlushFinalBlock()
    $cs.Close()

    return [Convert]::ToBase64String($ms.ToArray())
}

$divider = "==================================================="

# ─── Prompt for Hardware ID if not supplied ───────────────────────────────────
if ([string]::IsNullOrWhiteSpace($HardwareId)) {
    $HardwareId = Read-Host "Enter customer Hardware ID"
}

# ─── Generate activation key (SHA256 hash, same as LicenseManager) ───────────
$hashInput = "GLOWDIGIT" + $HardwareId
$sha256    = [System.Security.Cryptography.SHA256]::Create()
$hashBytes = $sha256.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($hashInput))
$hex       = [BitConverter]::ToString($hashBytes).Replace("-", "").Substring(0, 20)
$licKey    = "$($hex.Substring(0,5))-$($hex.Substring(5,5))-$($hex.Substring(10,5))-$($hex.Substring(15,5))"

# ─── Display activation key ───────────────────────────────────────────────────
Write-Host ""
Write-Host $divider -ForegroundColor DarkGray
Write-Host "  GlowDigit Technologies PDF Signer - License Generator" -ForegroundColor White
Write-Host $divider -ForegroundColor DarkGray
Write-Host "  Hardware ID    : $HardwareId" -ForegroundColor Cyan
Write-Host "  Activation Key : $licKey" -ForegroundColor Green
Write-Host $divider -ForegroundColor DarkGray

# ─── Ask whether to generate a license.key file ──────────────────────────────
Write-Host ""
Write-Host "  Would you like to also generate a license.key file?" -ForegroundColor Yellow
Write-Host "  (Lets you set a specific expiry date)" -ForegroundColor DarkGray
$generateFile = Read-Host "  Generate license.key file? [Y/N]"

if ($generateFile -notmatch "^[Yy]") {
    Write-Host ""
    Write-Host "  Send the Activation Key above to the customer." -ForegroundColor White
    Write-Host ""
    exit 0
}

# ─── Prompt for expiry mode if not supplied ───────────────────────────────────
if ([string]::IsNullOrWhiteSpace($ExpiryMode)) {
    Write-Host ""
    Write-Host "  Select license expiry:" -ForegroundColor Yellow
    Write-Host "    [1] Permanent (never expires)"
    Write-Host "    [2] 1 Year from today"
    Write-Host "    [3] 6 Months from today"
    Write-Host "    [4] 1 Month from today"
    Write-Host "    [5] Custom date"
    $choice = Read-Host "  Enter choice (1-5)"

    switch ($choice) {
        "1" { $ExpiryMode = "permanent" }
        "2" { $ExpiryMode = "1year"     }
        "3" { $ExpiryMode = "6months"   }
        "4" { $ExpiryMode = "1month"    }
        "5" { $ExpiryMode = "custom"    }
        default {
            Write-Host "  Invalid choice. Defaulting to 1 Year." -ForegroundColor Red
            $ExpiryMode = "1year"
        }
    }
}

# ─── Resolve expiry date ──────────────────────────────────────────────────────
$today = [DateTime]::Today

switch ($ExpiryMode.ToLower()) {
    "permanent" {
        $expiryString  = "PERMANENT"
        $displayExpiry = "Never (Permanent)"
    }
    "1year" {
        $expiry        = $today.AddYears(1)
        $expiryString  = $expiry.ToString("O")
        $displayExpiry = $expiry.ToString("dd-MMM-yyyy")
    }
    "6months" {
        $expiry        = $today.AddMonths(6)
        $expiryString  = $expiry.ToString("O")
        $displayExpiry = $expiry.ToString("dd-MMM-yyyy")
    }
    "1month" {
        $expiry        = $today.AddMonths(1)
        $expiryString  = $expiry.ToString("O")
        $displayExpiry = $expiry.ToString("dd-MMM-yyyy")
    }
    "custom" {
        if ([string]::IsNullOrWhiteSpace($CustomDate)) {
            Write-Host ""
            Write-Host "  Enter expiry date (e.g. 2026-12-31 or 31/12/2026)" -ForegroundColor Yellow
            $CustomDate = Read-Host "  Expiry date"
        }

        $parsedDate = $null
        $formats    = @("yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy", "dd-MM-yyyy", "dd-MMM-yyyy")
        foreach ($fmt in $formats) {
            $result = [DateTime]::MinValue
            if ([DateTime]::TryParseExact(
                    $CustomDate, $fmt,
                    [System.Globalization.CultureInfo]::InvariantCulture,
                    [System.Globalization.DateTimeStyles]::None,
                    [ref]$result)) {
                $parsedDate = $result
                break
            }
        }

        if ($null -eq $parsedDate) {
            $result = [DateTime]::MinValue
            if ([DateTime]::TryParse($CustomDate, [ref]$result)) {
                $parsedDate = $result
            }
        }

        if ($null -eq $parsedDate -or $parsedDate -eq [DateTime]::MinValue) {
            Write-Host "  ERROR: Could not parse date '$CustomDate'. Use YYYY-MM-DD format." -ForegroundColor Red
            exit 1
        }

        $expiry        = $parsedDate
        $expiryString  = $expiry.ToString("O")
        $displayExpiry = $expiry.ToString("dd-MMM-yyyy")

        if ($expiry -le [DateTime]::Today) {
            Write-Host ""
            Write-Host "  WARNING: Expiry date '$displayExpiry' is today or in the past!" -ForegroundColor Red
            $confirm = Read-Host "  Continue anyway? [Y/N]"
            if ($confirm -notmatch "^[Yy]") { exit 0 }
        }
    }
    default {
        Write-Host "  ERROR: Unknown ExpiryMode '$ExpiryMode'." -ForegroundColor Red
        Write-Host "  Valid options: permanent, 1year, 6months, 1month, custom" -ForegroundColor Red
        exit 1
    }
}

# ─── Build and encrypt license payload (mirrors LicenseManager.cs) ────────────
$licenseData = "VALID:" + $HardwareId + ":" + $expiryString
$encrypted   = Protect-LicenseData -PlainText $licenseData -Key $HardwareId

# ─── Choose save path ─────────────────────────────────────────────────────────
Write-Host ""
$defaultPath = Join-Path $PSScriptRoot "license.key"
$savePath    = Read-Host "  Save to path (press Enter for: $defaultPath)"
if ([string]::IsNullOrWhiteSpace($savePath)) {
    $savePath = $defaultPath
}

[System.IO.File]::WriteAllText($savePath, $encrypted, [System.Text.Encoding]::ASCII)

# ─── Summary ──────────────────────────────────────────────────────────────────
Write-Host ""
Write-Host $divider -ForegroundColor DarkGray
Write-Host "  LICENSE GENERATED SUCCESSFULLY" -ForegroundColor Green
Write-Host $divider -ForegroundColor DarkGray
Write-Host "  Hardware ID    : $HardwareId" -ForegroundColor Cyan
Write-Host "  Expiry         : $displayExpiry" -ForegroundColor Cyan
Write-Host "  File saved to  : $savePath" -ForegroundColor Green
Write-Host $divider -ForegroundColor DarkGray
Write-Host ""
Write-Host "  Instructions for customer:" -ForegroundColor Yellow
Write-Host "  1. Copy license.key into the application install folder."
Write-Host "  2. Restart the application."
Write-Host ""
