# GlowDigit Technologies Bulk PDF Signer - C# Edition

## Overview

This is the C# .NET version of the Bulk PDF Signer application, featuring:
- **Better USB Token Support** - Native Windows certificate store access
- **HYP2003 Detection** - Automatic detection of USB cryptographic tokens
- **Professional Deployment** - Smaller executable, faster startup
- **iText7 Integration** - Industry-standard PDF signing library

## Features

✅ **Enhanced Certificate Detection**
- Native Windows Certificate Store access
- Automatic USB token/smart card detection
- HYP2003/ePass2003 support
- CSP provider identification

✅ **PDF Signing**
- Single file signing
- Batch folder signing
- Visible signature appearance
- Progress tracking

✅ **Certificate Sources**
- Smart Card / USB Token
- PFX/P12 files
- Windows Certificate Store

## Requirements

- .NET 6.0 Runtime or later
- Windows 7 or later
- For USB tokens: Appropriate drivers (e.g., HyperPKI for HYP2003)

## Building the Application

### Prerequisites

1. Install .NET 6.0 SDK or later
   - Download from: https://dotnet.microsoft.com/download

2. Verify installation:
   ```
   dotnet --version
   ```

### Build Steps

1. Open PowerShell in the project folder
2. Restore NuGet packages:
   ```
   dotnet restore
   ```

3. Build the application:
   ```
   dotnet build --configuration Release
   ```

4. Run the application:
   ```
   dotnet run
   ```

### Create Standalone Executable

To create a single-file executable:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The executable will be in: `bin\Release\net6.0-windows\win-x64\publish\`

## Usage

### With USB Token (HYP2003)

1. **Insert USB Token**
2. **Open Application**
3. **Select "Smart Card / USB Token"**
4. **Click "Refresh"**
5. **Select your certificate** - Will show "🔒 HYP2003 USB Token Detected"
6. **Choose source PDF(s)**
7. **Choose destination folder**
8. **Click "Apply Digital Signature"**

### With PFX File

1. **Select "PFX/P12 File"**
2. **Browse for PFX file**
3. **Enter password**
4. **Choose source PDF(s)**
5. **Choose destination folder**
6. **Click "Apply Digital Signature"**

## Advantages Over Python Version

### ✅ Better USB Token Support
- Native .NET crypto APIs
- More reliable certificate enumeration
- Better CSP integration

### ✅ Professional Deployment
- Single .exe file (with publish)
- No Python runtime needed
- Smaller file size (~50MB vs ~200MB)
- Faster startup time

### ✅ Native Windows Integration
- Direct Windows Certificate Store access
- Better smart card support
- Native UI controls

## Known Limitations

### ⚠️ Same as Python Version

**Signature Border:**
- Cannot be completely removed (PDF specification)
- Thin border is the minimum

**Green Checkmark:**
- Added by Adobe Reader during validation
- Cannot be embedded in signature

These are PDF specification limitations, not programming language limitations.

## Troubleshooting

### No Certificates Found

1. **Check Windows Certificate Manager:**
   - Press Win+R, type `certmgr.msc`
   - Navigate to Personal → Certificates
   - Verify certificate exists and has private key

2. **For USB Tokens:**
   - Verify driver is installed (e.g., HyperPKI)
   - Check Device Manager → Smart Card Readers
   - Ensure token is inserted properly

3. **Run as Administrator:**
   - Some certificates may require elevated permissions

### Build Errors

1. **Restore NuGet packages:**
   ```
   dotnet restore
   ```

2. **Clean and rebuild:**
   ```
   dotnet clean
   dotnet build
   ```

## Project Structure

```
PDFSignerCSharp/
├── PDFSignerCSharp.csproj  # Project file
├── Program.cs              # Entry point
├── MainForm.cs             # Main UI
├── CertificateManager.cs   # Certificate handling
├── PDFSigner.cs            # PDF signing logic
└── README.md               # This file
```

## Dependencies

- **iText7** (8.0.2) - PDF manipulation
- **iText7.bouncy-castle-adapter** (8.0.2) - Cryptography
- **Portable.BouncyCastle** (1.9.0) - Cryptographic operations

## License

© GlowDigit Technologies. All rights reserved.

## Support

For issues or questions, please contact GlowDigit Technologies support.
