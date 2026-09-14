# Product Features

Explore the complete set of capabilities offered by **GlowDigit PDF Signer (Enterprise PDF Digital Signature Software)**. The application is built to combine high security with flexible configuration.

---

## 1. Digital Certificate Support

GlowDigit PDF Signer integrates directly with native Windows security APIs to provide broad compatibility with digital certificates.

- **USB Smart Card Tokens:** Native support for physical cryptographic USB tokens. Supported hardware includes:
  - `ePass2003` & `Feitian ePass2003`
  - `HyperPKI` / `HYP2003`
  - `SafeNet eToken`
  - `Proxkey` / `Watchdata`
- **PFX/P12 Credentials:** Load soft certificates (Personal Information Exchange `.pfx` or `.p12` format) from any local path with secure password validation.
- **Windows Certificate Store:** Auto-scans the Windows Personal certificate store to let users quickly select their registered digital identities.
- **Automated Validation:** Instantly verifies the certificate chain, expiration date, and trust status on load, displaying a clear green visual indicator for valid certificates.

![Certificate Selection Panel](screenshots/03_certificate_selection.png)

---

## 2. Advanced Signature Customization

Clicking **Signature Appearance** opens a complete layout designer to modify exactly how signatures appear on your documents.

- **Position & Size Control:** 
  - Choose placement presets: *Bottom-Right*, *Bottom-Left*, *Top-Right*, *Top-Left*, *Center*.
  - Set exact `X` / `Y` coordinates and dimensions in PDF points (1 pt = 1/72 inch).
  - **Drag-and-Drop Editor:** Reposition the signature box manually by dragging it inside the live page preview.
- **Layout & Render Modes:**
  - **Text Only:** Render certificate info in standard, readable typography.
  - **Image Only:** Render a corporate seal or handwritten signature image.
  - **Image & Text Split:** Side-by-side layout containing an image on the left and certificate details on the right.
  - **Image as Background:** Use a faded logo or emblem as the background behind the signature text.
- **Metadata Configuration:** Configure custom fields embedded in the signature:
  - *Signer Name* (Auto-extracted from certificate DN)
  - *Reason for Signing* (e.g., "Approved", "I am the author of this document")
  - *Location* (e.g., "Bangalore, India")
  - *Contact Info*
  - *Date & Time*
- **Visual Styles & Overlays:**
  - **Diagonal Watermark:** Print a semi-transparent text watermark across the signature box (e.g., "APPROVED", "CONFIDENTIAL").
  - **Status Badge Pill:** Add a green/red pill badge to show the signature status (e.g., "Validity Valid", "Digitally Signed").
  - **Handwritten Signature:** Import a scan of your physical signature (supports PNG with transparency).

![Signature Appearance Dialog](screenshots/04_signature_appearance.png)

---

## 3. High-Performance Bulk Signing

Optimized for high-volume corporate document processing.

- **Folder Batch Mode:** Select a source directory to automatically identify and sign all matching PDF files.
- **Multi-threaded Execution:** Runs batch tasks concurrently to minimize processing time for folders containing hundreds of files.
- **Real-Time Analytics:** The dashboard tracks:
  - *Processed Files:* Total count completed.
  - *Successful:* Number of successfully signed and saved PDFs.
  - *Failed:* Number of files skipped (e.g., due to write protection or password lock).
- **Live Activity Logs:** A collapsible log console streams diagnostic details, errors, and progress updates line-by-line.

![Bulk Signing Interface](screenshots/06_bulk_signing.png)

---

## 4. Security & Cryptographic Standards

- **PKCS#7 CMS Detached:** Signatures are applied as detached CMS envelopes, ensuring full compatibility with Adobe Acrobat, Nitro PDF, and other standard readers.
- **SHA-256 Hashing:** Uses secure cryptographic hashing algorithms.
- **TSA Timestamping:** Supports RFC 3161 Time Stamping Authority integration.
  - Configurable TSA Server URL and optional credentials.
  - Automatic fallback if the TSA server is unreachable.
  - Proves the exact signing time independent of the client machine’s clock.

---

## 5. Sharing Dashboard

After signing a document, GlowDigit PDF Signer lets you share the output immediately.

- **WhatsApp Web Integration:** Copies the signed file path to the Windows clipboard and launches WhatsApp Web. Simply select a contact and press `Ctrl + V` to paste and send.
- **Email (SMTP) Dispatch:** Send signed files as email attachments directly from the app. Supports custom SMTP host, port, SSL, authentication, sender identity, and multiple recipients.

---

## 6. Offline License Manager

- **Evaluation Trial:** Fully functional 10-day evaluation mode to test features before purchasing.
- **Hardware-Locked Binding:** Computes a unique, privacy-safe Hardware ID from the CPU and Hard Drive serial numbers.
- **Offline Key Activation:** Enter a 20-character license key (formatted as `XXXXX-XXXXX-XXXXX-XXXXX`) to activate the software permanently, without requiring an active internet connection.

