# Frequently Asked Questions (FAQ)

Find answers to common questions about using, configuring, and licensing **GlowDigit PDF Signer**.

---

## General Questions

### Q: Does GlowDigit PDF Signer send my documents to any server?
**A:** No. The application operates **completely offline**. All cryptographic hashing, PDF layout rendering, and signature wrapping are performed locally on your computer. Your files never leave your machine, making the application fully compliant with strict privacy regulations and corporate data protection policies.

### Q: Is there a version of GlowDigit PDF Signer for macOS or Linux?
**A:** No. GlowDigit PDF Signer is a native Windows Forms desktop application optimized for Microsoft Windows. It leverages native Windows Cryptographic Service Providers (CSP) to communicate with USB tokens, and requires Windows 7 SP1, 8.1, 10, or 11.

### Q: Can I run the application in a virtual machine (VM)?
**A:** Yes, the application will run in a VM. However, if you are using physical USB DSC tokens, you must configure your VM hypervisor (e.g., VirtualBox, VMware) to pass the USB hardware token through to the guest Windows operating system, and install the appropriate token drivers in the VM.

---

## Certificate & Token Questions

### Q: Why does the dropdown show "No Certificates Found" after inserting my USB token?
**A:** This typically happens because:
1. **Missing CSP Drivers:** You need to install the smart card driver software provided by your Certificate Authority (CA) or token vendor (e.g., ePass2003 Token Manager, HyperPKI driver).
2. **Token Connection:** The USB token is not fully inserted or is not receiving power. Check if the token's status LED is glowing.
3. **Registry/Store Issue:** The certificate is not registered in the Windows Certificate Store. Open Windows Certificate Manager (press `Win + R`, type `certmgr.msc`, and press Enter) and verify if your certificate appears under **Personal -> Certificates**.

After installing drivers or adjusting the token, click **Refresh** in Section 3 to reload.

### Q: What USB tokens are compatible with the software?
**A:** Any USB token that conforms to the Microsoft Cryptographic Service Provider (CSP) or Cryptography API: Next Generation (CNG) specifications. Popular compatible tokens include:
- HyperPKI (HYP2003)
- ePass2003 / Feitian ePass2003
- SafeNet eToken
- Proxkey / Watchdata

---

## Signature Layout & Appearance

### Q: Why does Adobe Acrobat Reader show a yellow question mark ("Signature Validity is UNKNOWN")?
**A:** Adobe Reader has its own independent trust list (AATL) which does not trust local, national, or enterprise CAs by default. To resolve this:
1. In Adobe Reader, go to **Edit -> Preferences -> Signatures**.
2. Under **Verification**, click **More...**.
3. Check the checkbox for **Validating Signatures using Windows Integration** (both for "Validating Signatures" and "Validating Certified Documents").
4. Click **OK**, then right-click your signature and select **Validate Signature**. The signature will turn into the official green checkmark.

### Q: Can I remove the thin border around the visible signature?
**A:** No. According to the PDF reference specification, visible digital signatures are represented as interactive form field annotations. To remain interactive and clickable (allowing readers to click the signature to view the cryptographic validation certificate), a border bounding box is required. GlowDigit PDF Signer uses a minimal 1-point border to keep the presentation neat and clean.

### Q: Can I sign multiple pages in a single document?
**A:** Yes. In the **Signature Appearance** settings, you can choose the **Page Selection** mode:
- **First Page:** Applies the signature only on page 1.
- **Last Page:** Applies the signature only on the final page of the PDF.
- **All Pages:** Digitally signs every page in the document.
- **Custom Page Range:** Input a comma-separated list of specific pages (e.g., `1, 3, 5`).

---

## Bulk Signing & Sharing

### Q: What happens if one file fails during a bulk signing operation?
**A:** GlowDigit PDF Signer uses a resilient execution model. If a file fails (for example, if it is password-locked, read-only, or open in another program), the application will:
1. Log the error in red inside the Activity Log.
2. Increment the **Failed** counter in the statistics panel.
3. **Continue signing the remaining files** in the batch without crashing.

### Q: How does the WhatsApp sharing feature work?
**A:** Since web browsers cannot directly access your local file system to upload files due to security restrictions, the **WhatsApp Sharing Dashboard** copies the signed PDF file itself to your Windows clipboard and opens WhatsApp Web/Desktop. Once the chat page opens, you simply click the chat box and press `Ctrl + V` (Paste) to attach the document and send it.

---

## Licensing & Activation

### Q: How do I obtain a permanent license key?
**A:** 
1. In the application menu, select **Help -> Activate License**.
2. Copy the 16-character **Hardware ID** shown on the screen.
3. Send an email with your Hardware ID to `contact.glowdigit@gmail.com` to request a quote or purchase.
4. You will receive a 20-character license key (formatted as `XXXXX-XXXXX-XXXXX-XXXXX`). Enter this key in the dialog and click **Activate Now** to permanently unlock the software.

### Q: Can I transfer my license to a new computer?
**A:** Licenses are bound to the unique hardware fingerprint of the workstation. If you migrate to a new computer, please contact us at `contact.glowdigit@gmail.com` with your old Hardware ID and new Hardware ID to request a key transfer.

