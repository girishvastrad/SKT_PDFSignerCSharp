# GlowDigit PDF Signer

**Enterprise Bulk Digital Signature Application (C# Edition)**

GlowDigit PDF Signer is a lightweight, high-performance desktop application for Windows designed to apply cryptographically secure, legally compliant digital signatures to PDF documents in bulk. Built natively in C# and targeting .NET 8.0, the application offers an integrated, ultra-fast, offline experience that ensures your sensitive business documents never leave the local environment.

---

## At a Glance

- **Product Type:** Enterprise PDF Digital Signature Software
- **Architecture:** Windows Desktop (win-x64, self-contained or installer)
- **Target Users:** Finance, Procurement, Legal, HR Departments, and CAs
- **License Model:** Perpetual License (Free 10-day trial available)

---

## Why GlowDigit PDF Signer?

Modern businesses handle thousands of sensitive PDFs daily—invoices, purchase orders, HR agreements, and legal contracts. Manually signing these documents is inefficient, error-prone, and poses significant operational overhead. While online signature platforms exist, they upload your private documents to third-party servers, presenting severe privacy, security, and regulatory compliance risks.

**GlowDigit PDF Signer solves this by running completely offline on your desktop.** It processes bulk files locally using your computer’s hardware, securing them with your own USB Token DSC or PFX files.

---

## Key Benefits

### 🛡️ Absolute Security and Privacy
Since the application runs entirely offline, your PDFs are never uploaded to the cloud or processed by external API servers. Your files remain on your workstation, fully complying with enterprise privacy guidelines and data residency laws.

### ⚡ Lightning-Fast Bulk Processing
Our multi-threaded signature engine can process hundreds of documents simultaneously. Simply select a folder containing PDFs, specify your signature configuration, and sign them all in seconds.

### 📜 Worldwide Legal Compliance
The cryptographic signatures applied by GlowDigit PDF Signer are PKCS#7 (CMS Detached) standard. They are fully compliant with:
- **Information Technology Act (India)**
- **eIDAS (European Union)**
- **ESIGN Act and UETA (United States)**

### 🔌 Seamless Token Integration
Communicates directly with physical USB smart card tokens (DSC) from major providers like HYP2003, ePass2003, Feitian, SafeNet, and others. If your token works with Windows, it works with GlowDigit.

---

## Main Dashboard Overview

The GlowDigit PDF Signer workspace is structured into a logical, numbered 4-step layout to streamline operations and eliminate the need for training:

![GlowDigit PDF Signer Main Dashboard](screenshots/01_main_dashboard.png)

1. **Source PDF Files:** Choose between signing a single file (with drag-and-drop support) or an entire directory.
2. **Destination Folder:** Choose where the newly signed files should be exported to prevent overwriting originals.
3. **Digital Certificate:** Choose to load a certificate from a physical USB smart card or browse a `.pfx`/`.p12` soft certificate file.
4. **Operations:** Customize the layout appearance of the visible signature, open the sharing dashboard, or execute the signing workflow.

---

## Getting Started in 3 Steps

1. **Select Input and Output:** Select your PDF file or directory, and set a destination folder.
2. **Load Certificate:** Insert your USB Token and click **Refresh** (or browse for your PFX file and enter the password).
3. **Sign:** Click **Apply Digital Signature**.

For detailed layout instructions, advanced configuration parameters, or support queries, please refer to the [User Guide (PDF)](../release/GlowDigit_PDF_Signer_User_Guide.pdf) and the [Product Brochure (PDF)](../release/GlowDigit_PDF_Signer_Brochure.pdf) in the release package.
