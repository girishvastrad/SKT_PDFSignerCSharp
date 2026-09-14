using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Collections.Generic;
using System.Linq;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Xobject;
using iText.Kernel.Pdf.Extgstate;
using iText.Signatures;
using iText.Kernel.Geom;
using iText.IO.Image;
using Org.BouncyCastle.X509;
using SysIO = System.IO;
using Rectangle = iText.Kernel.Geom.Rectangle;

namespace GlowDigitTechnologiesPDFSigner
{
    /// <summary>
    /// PDF Signer using iText7 7.2.5
    /// Works with .NET certificates and USB tokens
    /// </summary>
    public class PDFSigner
    {
        private X509Certificate2? certificate;
        private SignatureConfig config = new SignatureConfig();

        /// <summary>
        /// Parent window handle (HWND) for interactive PIN prompt dialogs
        /// </summary>
        public IntPtr ParentWindowHandle { get; set; } = IntPtr.Zero;

        /// <summary>
        /// Set the certificate to use for signing
        /// </summary>
        public void SetCertificate(X509Certificate2 cert)
        {
            if (cert == null)
                throw new ArgumentNullException(nameof(cert));

            if (!cert.HasPrivateKey)
                throw new Exception("Certificate does not have a private key");

            certificate = cert;
        }

        /// <summary>
        /// Set signature configuration
        /// </summary>
        public void SetConfig(SignatureConfig signatureConfig)
        {
            config = signatureConfig ?? new SignatureConfig();
        }

        /// <summary>
        /// Sign a single PDF file with page selection
        /// </summary>
        public void SignPDF(string inputPath, string? outputPath = null)
        {
            if (certificate == null)
                throw new Exception("No certificate set. Call SetCertificate first.");

            if (!SysIO.File.Exists(inputPath))
                throw new FileNotFoundException($"Input PDF not found: {inputPath}");

            // Default output to same folder as input
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                string directory = SysIO.Path.GetDirectoryName(inputPath) ?? "";
                string filename = SysIO.Path.GetFileNameWithoutExtension(inputPath);
                string extension = SysIO.Path.GetExtension(inputPath);
                outputPath = SysIO.Path.Combine(directory, $"{filename}_signed{extension}");
            }

            string? finalTemp = null;
            string? tempOutput = null;
            try
            {
                // Check if input file is accessible
                if (!SysIO.File.Exists(inputPath))
                    throw new FileNotFoundException($"Input PDF file not found: {inputPath}");

                // Try to open the file to check if it's accessible and is a valid PDF
                try
                {
                    using (var fs = SysIO.File.Open(inputPath, SysIO.FileMode.Open, SysIO.FileAccess.Read, SysIO.FileShare.Read))
                    {
                        // Validate PDF magic bytes (%PDF-)
                        if (fs.Length < 5)
                            throw new Exception($"The file '{SysIO.Path.GetFileName(inputPath)}' is empty or too small to be a valid PDF.");

                        var header = new byte[5];
                        fs.Read(header, 0, 5);
                        if (header[0] != '%' || header[1] != 'P' || header[2] != 'D' || header[3] != 'F' || header[4] != '-')
                            throw new Exception($"The file '{SysIO.Path.GetFileName(inputPath)}' is not a valid PDF file (missing PDF header). Please select a valid PDF document.");
                    }
                }
                catch (IOException)
                {
                    throw new IOException($"The file '{SysIO.Path.GetFileName(inputPath)}' is currently open in another application. Please close it and try again.");
                }

                // Get the private key
                RSA? privateKey = certificate.GetRSAPrivateKey();
                if (privateKey == null)
                    throw new Exception("Could not get RSA private key from certificate");

                // If it is RSACng and ParentWindowHandle is provided, bind the handle to ensure modal PIN prompt
                if (privateKey is RSACng rsaCng && ParentWindowHandle != IntPtr.Zero)
                {
                    try
                    {
                        rsaCng.Key.ParentWindowHandle = ParentWindowHandle;
                    }
                    catch
                    {
                        // Ignore handle setting failure in non-interactive/alternative environments
                    }
                }

                // Create external signature
                IExternalSignature externalSignature = new DotNetRSASignature(privateKey, certificate);

                // Build the FULL certificate chain for proper Adobe validation
                var chain = BuildCertificateChain(certificate);

                // Determine which pages to sign
                List<int> pagesToSign = GetPagesToSign(inputPath, config.PageSelection);

                // Determine if we are signing in-place
                bool isInPlace = string.Equals(inputPath, outputPath, StringComparison.OrdinalIgnoreCase);
                string finalTarget = outputPath;
                finalTemp = null;
                string? backupPath = null;

                if (isInPlace)
                {
                    finalTemp = SysIO.Path.Combine(SysIO.Path.GetDirectoryName(outputPath) ?? "", "temp_" + SysIO.Path.GetRandomFileName() + ".pdf");
                    finalTarget = finalTemp;
                }

                // Sign each page
                tempOutput = finalTarget;
                string currentInput = inputPath;

                for (int i = 0; i < pagesToSign.Count; i++)
                {
                    int pageNum = pagesToSign[i];
                    
                    // For multiple pages, use temp files for intermediates
                    if (i < pagesToSign.Count - 1)
                    {
                        tempOutput = SysIO.Path.GetTempFileName();
                    }
                    else
                    {
                        tempOutput = finalTarget;
                    }

                    SignSinglePage(currentInput, tempOutput, pageNum, externalSignature, chain);

                    // Clean up intermediate temp file if not first iteration
                    if (i > 0 && currentInput != inputPath && currentInput != finalTemp)
                    {
                        SysIO.File.Delete(currentInput);
                    }

                    currentInput = tempOutput;
                }

                // Perform safe backup-and-replace for in-place signing
                if (isInPlace && finalTemp != null)
                {
                    if (SysIO.File.Exists(finalTemp) && new SysIO.FileInfo(finalTemp).Length > 0)
                    {
                        backupPath = outputPath + ".bak";
                        if (SysIO.File.Exists(backupPath))
                        {
                            try { SysIO.File.Delete(backupPath); } catch {}
                        }
                        
                        // Backup original file
                        SysIO.File.Move(outputPath, backupPath);
                        
                        try
                        {
                            // Place signed file at the output location
                            SysIO.File.Move(finalTemp, outputPath);
                            
                            // Delete backup if successful
                            SysIO.File.Delete(backupPath);
                        }
                        catch
                        {
                            // Rollback from backup if anything goes wrong during replacement
                            if (SysIO.File.Exists(outputPath))
                            {
                                try { SysIO.File.Delete(outputPath); } catch {}
                            }
                            SysIO.File.Move(backupPath, outputPath);
                            throw;
                        }
                    }
                    else
                    {
                        throw new Exception("Signing completed but temporary output file is missing or empty.");
                    }
                }
            }
            catch (Exception ex)
            {
                // Clean up temp files if created
                if (tempOutput != null && tempOutput != outputPath && SysIO.File.Exists(tempOutput))
                {
                    try { SysIO.File.Delete(tempOutput); } catch {}
                }
                throw new Exception($"Failed to sign PDF: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Build the full certificate chain from Windows Certificate Store.
        /// Adobe needs the full chain (signing cert + intermediates + root) to validate trust.
        /// </summary>
        private Org.BouncyCastle.X509.X509Certificate[] BuildCertificateChain(X509Certificate2 signingCert)
        {
            var parser = new X509CertificateParser();
            var chainList = new List<Org.BouncyCastle.X509.X509Certificate>();
            
            // Add the signing certificate first
            chainList.Add(parser.ReadCertificate(signingCert.RawData));
            
            // Try to build the full chain using Windows certificate store
            try
            {
                using (var chain = new X509Chain())
                {
                    chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                    chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllFlags;
                    chain.Build(signingCert);
                    
                    // Add intermediate and root certificates
                    foreach (var element in chain.ChainElements)
                    {
                        var bcCert = parser.ReadCertificate(element.Certificate.RawData);
                        if (!chainList[0].Equals(bcCert))
                        {
                            chainList.Add(bcCert);
                        }
                    }
                }
            }
            catch
            {
                // If chain building fails, continue with just the signing certificate
            }
            
            return chainList.ToArray();
        }

        private void SignSinglePage(string inputPath, string outputPath, int pageNumber,
            IExternalSignature externalSignature, Org.BouncyCastle.X509.X509Certificate[] chain)
        {
            ITSAClient? tsaClient = GetTSAClient();
            bool signed = false;

            if (tsaClient != null)
            {
                try
                {
                    SignSinglePageInternal(inputPath, outputPath, pageNumber, externalSignature, chain, tsaClient);
                    signed = true;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"TSA signing failed, falling back to non-timestamped signature: {ex}");
                }
            }

            if (!signed)
            {
                SignSinglePageInternal(inputPath, outputPath, pageNumber, externalSignature, chain, null);
            }
        }

        private void SignSinglePageInternal(string inputPath, string outputPath, int pageNumber,
            IExternalSignature externalSignature, Org.BouncyCastle.X509.X509Certificate[] chain, ITSAClient? tsaClient)
        {
            using (PdfReader reader = new PdfReader(inputPath))
            using (SysIO.FileStream os = new SysIO.FileStream(outputPath, SysIO.FileMode.Create))
            {
                PdfSigner signer = new PdfSigner(reader, os, new StampingProperties().UseAppendMode());

                // Setup the signature appearance
                PdfSignatureAppearance appearance = signer.GetSignatureAppearance();
                appearance.SetRenderingMode(PdfSignatureAppearance.RenderingMode.DESCRIPTION);
                
                // Set metadata in the PDF signature dictionary
                if (!string.IsNullOrWhiteSpace(config.Reason))
                    appearance.SetReason(config.Reason);
                if (!string.IsNullOrWhiteSpace(config.Location))
                    appearance.SetLocation(config.Location);
                if (!string.IsNullOrWhiteSpace(config.ContactInfo))
                    appearance.SetContact(config.ContactInfo);

                // Set the certificate so iText can extract signer name
                appearance.SetCertificate(chain[0]);

                float width = config.Width;
                float height = config.Height;

                if (config.Visible)
                {
                    appearance.SetPageRect(new Rectangle(config.X, config.Y, config.Width, config.Height));
                    appearance.SetPageNumber(pageNumber);
                }

                var layer2   = appearance.GetLayer2();
                if (layer2.GetResources() == null)
                {
                    layer2.Put(iText.Kernel.Pdf.PdfName.Resources, new iText.Kernel.Pdf.PdfResources().GetPdfObject());
                }
                var pdfCanvas = new iText.Kernel.Pdf.Canvas.PdfCanvas(layer2, signer.GetDocument());

                // Try to load handwritten signature image if enabled
                ImageData? imageData = null;
                bool hasImage = false;
                if (config.UseHandwrittenSignatureImage && !string.IsNullOrWhiteSpace(config.HandwrittenSignatureImagePath))
                {
                    try
                    {
                        if (SysIO.File.Exists(config.HandwrittenSignatureImagePath))
                        {
                            imageData = ImageDataFactory.Create(config.HandwrittenSignatureImagePath);
                            hasImage = imageData != null;
                        }
                    }
                    catch
                    {
                        hasImage = false;
                    }
                }

                // If image loading fails, fallback to TextOnly
                SignatureRenderMode effectiveMode = hasImage ? config.RenderMode : SignatureRenderMode.TextOnly;

                // Validity indicator follows config, but suppressed for image-dominant modes
                // (ImageAsBackground, ImageOnly) where it would obscure the handwritten signature.
                bool showValidity = config.ShowValidityOverlay;
                if (effectiveMode == SignatureRenderMode.ImageAsBackground ||
                    effectiveMode == SignatureRenderMode.ImageOnly)
                {
                    showValidity = false;
                }

                string renderedIcon = "None";
                if (showValidity)
                {
                    if (config.OverlayStyle == OverlayStyle.DiagonalWatermark)
                    {
                        renderedIcon = config.ValidationStatus == SignatureValidityStatus.Valid ? "Green Checkmark" :
                                       (config.ValidationStatus == SignatureValidityStatus.Invalid || config.ValidationStatus == SignatureValidityStatus.Revoked) ? "Red Cross" :
                                       "Yellow Question Mark";
                    }
                    else
                    {
                        renderedIcon = config.ValidationStatus == SignatureValidityStatus.Valid ? "VALID (Status Badge)" :
                                       config.ValidationStatus == SignatureValidityStatus.Expired ? "EXPIRED (Status Badge)" :
                                       (config.ValidationStatus == SignatureValidityStatus.Revoked || config.ValidationStatus == SignatureValidityStatus.Invalid) ? "REVOKED/INVALID (Status Badge)" :
                                       "UNKNOWN (Status Badge)";
                    }
                }
                System.Diagnostics.Debug.WriteLine($"[PDFSigner.SignPDF] Rendered Status: {config.ValidationStatus}, Rendered Icon: {renderedIcon}");

                // Compute exact layout using the shared engine
                var fontRegular = iText.Kernel.Font.PdfFontFactory.CreateFont(
                    iText.IO.Font.Constants.StandardFonts.HELVETICA);
                var fontBold = iText.Kernel.Font.PdfFontFactory.CreateFont(
                    iText.IO.Font.Constants.StandardFonts.HELVETICA_BOLD);

                string signerName = config.UseCertificateHolderName 
                    ? GetSignerName(chain[0]) 
                    : (string.IsNullOrWhiteSpace(config.SignerName) ? GetSignerName(chain[0]) : config.SignerName);

                string dateTimeString = DateTime.Now.ToString("yyyy.MM.dd HH:mm:ss zzz");

                var layoutConfig = new SignatureConfig
                {
                    Width = config.Width,
                    Height = config.Height,
                    UseHandwrittenSignatureImage = hasImage,
                    RenderMode = config.RenderMode,
                    ShowSignerName = config.ShowSignerName,
                    ShowDate = config.ShowDate,
                    ShowReason = config.ShowReason,
                    ShowLocation = config.ShowLocation,
                    ShowContact = config.ShowContact,
                    OverlayStyle = config.OverlayStyle,
                    ValidationStatus = config.ValidationStatus
                };

                var layoutResult = SignatureLayoutEngine.CalculateLayout(
                    layoutConfig,
                    signerName,
                    config.Reason,
                    config.Location,
                    config.ContactInfo,
                    showValidity,
                    dateTimeString,
                    fontRegular,
                    fontBold
                );

                const float vPad  = 5f;

                // --- 1. Draw Image Background (if watermark mode) ---
                if (hasImage && effectiveMode == SignatureRenderMode.ImageAsBackground)
                {
                    pdfCanvas.SaveState();
                    var extGState = new PdfExtGState().SetFillOpacity(0.35f);
                    pdfCanvas.SetExtGState(extGState);
                    var bgRect = new Rectangle(0, 0, width, height);
                    pdfCanvas.AddImageFittedIntoRectangle(imageData, bgRect, false);
                    pdfCanvas.RestoreState();
                }

                // --- 2. Draw Diagonal Watermark (if enabled) ---
                if (showValidity && config.OverlayStyle == OverlayStyle.DiagonalWatermark)
                {
                    float opacity = config.OverlayOpacity / 100f;
                    iText.Kernel.Colors.Color overlayColor = new iText.Kernel.Colors.DeviceRgb(245, 158, 11); // Amber
                    
                    if (config.ValidationStatus == SignatureValidityStatus.Valid)
                    {
                        overlayColor = new iText.Kernel.Colors.DeviceRgb(22, 163, 74); // Green
                    }
                    else if (config.ValidationStatus == SignatureValidityStatus.Invalid || config.ValidationStatus == SignatureValidityStatus.Revoked)
                    {
                        overlayColor = new iText.Kernel.Colors.DeviceRgb(220, 38, 38); // Red
                    }
                    else if (config.ValidationStatus == SignatureValidityStatus.Expired)
                    {
                        overlayColor = new iText.Kernel.Colors.DeviceRgb(245, 158, 11); // Amber
                    }
                    
                    pdfCanvas.SaveState();
                    
                    float cx = width / 2f;
                    float cy = height / 2f;
                    float sz = height * 0.3f;
                    
                    if (effectiveMode == SignatureRenderMode.ImageAndText)
                    {
                        cx = layoutResult.TextX + layoutResult.TextWidth / 2f;
                        cy = layoutResult.TextY + layoutResult.TextHeight / 2f;
                        sz = Math.Min(layoutResult.TextWidth, layoutResult.TextHeight) * 0.3f;
                    }

                    if (config.ValidationStatus == SignatureValidityStatus.Valid)
                    {
                        // Draw vector checkmark
                        var extGState = new PdfExtGState().SetStrokeOpacity(opacity);
                        pdfCanvas.SetExtGState(extGState);
                        pdfCanvas.SetStrokeColor(overlayColor);
                        pdfCanvas.SetLineWidth(sz * 0.33f);
                        pdfCanvas.SetLineJoinStyle(iText.Kernel.Pdf.Canvas.PdfCanvasConstants.LineJoinStyle.ROUND);
                        pdfCanvas.SetLineCapStyle(iText.Kernel.Pdf.Canvas.PdfCanvasConstants.LineCapStyle.ROUND);
                        
                        pdfCanvas.MoveTo(cx - sz * 0.8f, cy);
                        pdfCanvas.LineTo(cx - sz * 0.2f, cy - sz * 0.6f);
                        pdfCanvas.LineTo(cx + sz * 0.8f, cy + sz * 0.8f);
                        pdfCanvas.Stroke();
                    }
                    else if (config.ValidationStatus == SignatureValidityStatus.Invalid || config.ValidationStatus == SignatureValidityStatus.Revoked)
                    {
                        // Draw vector X
                        var extGState = new PdfExtGState().SetStrokeOpacity(opacity);
                        pdfCanvas.SetExtGState(extGState);
                        pdfCanvas.SetStrokeColor(overlayColor);
                        pdfCanvas.SetLineWidth(sz * 0.33f);
                        pdfCanvas.SetLineJoinStyle(iText.Kernel.Pdf.Canvas.PdfCanvasConstants.LineJoinStyle.ROUND);
                        pdfCanvas.SetLineCapStyle(iText.Kernel.Pdf.Canvas.PdfCanvasConstants.LineCapStyle.ROUND);
                        
                        float xSz = sz * 1.33f;
                        pdfCanvas.MoveTo(cx - xSz, cy - xSz);
                        pdfCanvas.LineTo(cx + xSz, cy + xSz);
                        pdfCanvas.MoveTo(cx - xSz, cy + xSz);
                        pdfCanvas.LineTo(cx + xSz, cy - xSz);
                        pdfCanvas.Stroke();
                    }
                    else
                    {
                        // Draw ? as text
                        var extFillGState = new PdfExtGState().SetFillOpacity(opacity);
                        pdfCanvas.SetExtGState(extFillGState);
                        var markFont = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA_BOLD);
                        float markFontSize = Math.Max(12, Math.Min(layoutResult.TextWidth, layoutResult.TextHeight) * 0.8f);
                        float textW = markFont.GetWidth("?", markFontSize);
                        pdfCanvas.SetFillColor(overlayColor);
                        pdfCanvas.BeginText().SetFontAndSize(markFont, markFontSize);
                        pdfCanvas.SetTextMatrix(cx - textW / 2f, cy - markFontSize * 0.35f);
                        pdfCanvas.ShowText("?");
                        pdfCanvas.EndText();
                    }
                    
                    pdfCanvas.RestoreState();
                }

                // --- 3. Draw Image (if ImageOnly or ImageAndText) ---
                if (hasImage && effectiveMode == SignatureRenderMode.ImageOnly)
                {
                    var imgRect = new Rectangle(0, 0, width, height);
                    pdfCanvas.AddImageFittedIntoRectangle(imageData, imgRect, false);
                }
                else if (hasImage && effectiveMode == SignatureRenderMode.ImageAndText)
                {
                    var leftRect = new Rectangle(layoutResult.ImageX, layoutResult.ImageY, layoutResult.ImageWidth, layoutResult.ImageHeight);
                    pdfCanvas.AddImageFittedIntoRectangle(imageData, leftRect, false);
                }

                // --- 4. Draw Text (if not ImageOnly) ---
                if (effectiveMode != SignatureRenderMode.ImageOnly)
                {
                    pdfCanvas.BeginText();
                    foreach (var line in layoutResult.Lines)
                    {
                        var currentFont = line.IsBold ? fontBold : fontRegular;
                        pdfCanvas.SetFontAndSize(currentFont, layoutResult.FontSize);
                        pdfCanvas.SetTextMatrix(layoutResult.TextX, vPad + line.YOffset);
                        pdfCanvas.ShowText(line.Text);
                    }
                    pdfCanvas.EndText();
                }

                // --- 5. Draw Status Badge Pill (if enabled and style is StatusBadge) ---
                if (showValidity && config.OverlayStyle == OverlayStyle.StatusBadge)
                {
                    string badgeText = "UNKNOWN";
                    iText.Kernel.Colors.Color badgeBgColor = new iText.Kernel.Colors.DeviceRgb(245, 158, 11); // Amber
                    switch (config.ValidationStatus)
                    {
                        case SignatureValidityStatus.Valid:
                            badgeText = "VALID";
                            badgeBgColor = new iText.Kernel.Colors.DeviceRgb(22, 163, 74); // Green
                            break;
                        case SignatureValidityStatus.Expired:
                            badgeText = "EXPIRED";
                            badgeBgColor = new iText.Kernel.Colors.DeviceRgb(245, 158, 11); // Amber
                            break;
                        case SignatureValidityStatus.Revoked:
                            badgeText = "REVOKED";
                            badgeBgColor = new iText.Kernel.Colors.DeviceRgb(220, 38, 38); // Red
                            break;
                        case SignatureValidityStatus.Invalid:
                            badgeText = "INVALID";
                            badgeBgColor = new iText.Kernel.Colors.DeviceRgb(220, 38, 38); // Red
                            break;
                        default:
                            badgeText = "UNKNOWN";
                            badgeBgColor = new iText.Kernel.Colors.DeviceRgb(245, 158, 11); // Amber
                            break;
                    }

                    float badgeFontSize = Math.Max(5.0f, height * 0.08f);
                    float textW = fontBold.GetWidth(badgeText, badgeFontSize);
                    float badgeW = textW + 8f; // Dynamic horizontal padding
                    float badgeH = badgeFontSize + 4f;

                    float badgeX = layoutResult.TextX + layoutResult.TextWidth - badgeW;
                    float badgeY = height - vPad - badgeH - 2f;

                    // Only draw if there is reasonable space
                    if (badgeW < layoutResult.TextWidth && badgeH < height)
                    {
                        pdfCanvas.SaveState();
                        pdfCanvas.RoundRectangle(badgeX, badgeY, badgeW, badgeH, 3f);
                        pdfCanvas.SetFillColor(badgeBgColor);
                        pdfCanvas.Fill();

                        pdfCanvas.SetFillColor(iText.Kernel.Colors.DeviceRgb.WHITE);
                        pdfCanvas.BeginText();
                        pdfCanvas.SetFontAndSize(fontBold, badgeFontSize);
                        pdfCanvas.SetTextMatrix(badgeX + 4f, badgeY + 2.5f);
                        pdfCanvas.ShowText(badgeText);
                        pdfCanvas.EndText();
                        pdfCanvas.RestoreState();
                    }
                }

                // 65536 bytes: safely accommodates RSA-2048/4096 signature + full cert chain + TSA response
                signer.SignDetached(externalSignature, chain, null, null, tsaClient, 65536,
                    PdfSigner.CryptoStandard.CMS);
            }
        }

        /// <summary>
        /// Tries multiple public TSA servers in order and returns the first working one.
        /// Returns null if all fail — signing will proceed without a timestamp (degraded mode).
        /// 
        /// NOTE: Even with a valid timestamp, Adobe Acrobat only shows the green checkmark
        /// when the signing certificate's CA is trusted. For DSC certificates (Indian CAs),
        /// go to Adobe → Edit → Preferences → Signatures → Verification → More →
        /// "Windows Integration" and check "Validating Signatures" to use the Windows
        /// Certificate Store as a trust source.
        /// </summary>
        private static bool IsTsaReachable(string url)
        {
            try
            {
                if (!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
                {
                    return false;
                }

                using (var handler = new System.Net.Http.HttpClientHandler { UseDefaultCredentials = true })
                using (var client = new System.Net.Http.HttpClient(handler))
                {
                    client.Timeout = TimeSpan.FromMilliseconds(1200); // 1.2 seconds timeout
                    var response = client.GetAsync(url).GetAwaiter().GetResult();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static ITSAClient? GetTSAClient()
        {
            if (!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
            {
                return null; // Bypass immediately if completely offline
            }

            // Public TSA endpoints — tried in order, first reachable one is used
            var tsaUrls = new[]
            {
                "http://timestamp.digicert.com",       // DigiCert (most reliable)
                "http://timestamp.globalsign.com/tsa/r6advanced1",  // GlobalSign
                "http://tsa.sectigo.com",               // Sectigo / Comodo
                "http://timestamp.entrust.net/TSS/RFC3161sha2TS",   // Entrust
            };

            foreach (var url in tsaUrls)
            {
                try
                {
                    if (IsTsaReachable(url))
                    {
                        return new TSAClientBouncyCastle(url);
                    }
                }
                catch
                {
                    // Try next endpoint
                }
            }

            return null; // All TSA servers unavailable — signature will lack timestamp
        }

        private List<int> GetPagesToSign(string pdfPath, PageSelection selection)
        {
            List<int> pages = new List<int>();

            using (PdfReader reader = new PdfReader(pdfPath))
            using (PdfDocument pdfDoc = new PdfDocument(reader))
            {
                int totalPages = pdfDoc.GetNumberOfPages();

                switch (selection)
                {
                    case PageSelection.FirstPage:
                        pages.Add(1);
                        break;

                    case PageSelection.LastPage:
                        pages.Add(totalPages);
                        break;

                    case PageSelection.OddPages:
                        for (int i = 1; i <= totalPages; i += 2)
                            pages.Add(i);
                        break;

                    case PageSelection.EvenPages:
                        for (int i = 2; i <= totalPages; i += 2)
                            pages.Add(i);
                        break;

                    case PageSelection.AllPages:
                        for (int i = 1; i <= totalPages; i++)
                            pages.Add(i);
                        break;

                    case PageSelection.CustomPages:
                        if (!string.IsNullOrWhiteSpace(config.CustomPageNumber))
                        {
                            var parts = config.CustomPageNumber.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                            foreach (var part in parts)
                            {
                                if (int.TryParse(part.Trim(), out int val))
                                {
                                    if (val >= 1 && val <= totalPages && !pages.Contains(val))
                                    {
                                        pages.Add(val);
                                    }
                                }
                            }
                        }
                        // Fallback to first page if no valid pages parsed
                        if (pages.Count == 0)
                        {
                            pages.Add(1);
                        }
                        pages.Sort();
                        break;
                }
            }

            return pages;
        }

        /// <summary>
        /// Sign multiple PDF files
        /// </summary>
        public void SignMultiplePDFs(string[] inputPaths, string? outputFolder = null,
            Action<int, int, string, bool, string>? progressCallback = null)
        {
            // Default output folder to same as first file
            if (string.IsNullOrWhiteSpace(outputFolder) && inputPaths.Length > 0)
            {
                outputFolder = SysIO.Path.GetDirectoryName(inputPaths[0]) ?? "";
            }

            if (!SysIO.Directory.Exists(outputFolder))
            {
                SysIO.Directory.CreateDirectory(outputFolder!);
            }

            int total = inputPaths.Length;
            int current = 0;

            foreach (var inputPath in inputPaths)
            {
                current++;
                string fileNameWithoutExt = SysIO.Path.GetFileNameWithoutExtension(inputPath);
                string extension = SysIO.Path.GetExtension(inputPath);
                string outputFileName = $"{fileNameWithoutExt}_signed{extension}";
                string outputPath = SysIO.Path.Combine(outputFolder!, outputFileName);

                try
                {
                    SignPDF(inputPath, outputPath);
                    progressCallback?.Invoke(current, total, outputFileName, true, string.Empty);
                }
                catch (Exception ex)
                {
                    progressCallback?.Invoke(current, total, outputFileName, false, ex.Message);
                }
            }
        }

        /// <summary>
        /// Sign all PDFs in a folder
        /// </summary>
        public void SignFolder(string inputFolder, string? outputFolder = null,
            Action<int, int, string, bool, string>? progressCallback = null)
        {
            if (!SysIO.Directory.Exists(inputFolder))
                throw new DirectoryNotFoundException($"Input folder not found: {inputFolder}");

            // Default output to "Signed" subfolder in input folder
            if (string.IsNullOrWhiteSpace(outputFolder))
            {
                outputFolder = SysIO.Path.Combine(inputFolder, "Signed");
            }

            var pdfFiles = SysIO.Directory.GetFiles(inputFolder, "*.pdf", SysIO.SearchOption.TopDirectoryOnly);
            SignMultiplePDFs(pdfFiles, outputFolder, progressCallback);
        }

        /// <summary>
        /// Extracts the Common Name (CN) from a BouncyCastle certificate's subject DN.
        /// Falls back to the full subject DN string if CN is not present.
        /// </summary>
        private static string GetSignerName(Org.BouncyCastle.X509.X509Certificate cert)
        {
            var subjectDN = cert.SubjectDN;
            var cnValues = subjectDN.GetValueList(Org.BouncyCastle.Asn1.X509.X509Name.CN);
            if (cnValues != null && cnValues.Count > 0)
                return cnValues[cnValues.Count - 1]?.ToString() ?? subjectDN.ToString();
            return subjectDN.ToString();
        }

        private static string TruncateWithEllipsis(string text, float maxWidth, iText.Kernel.Font.PdfFont font, float fontSize)
        {
            float textWidth = font.GetWidth(text, fontSize);
            if (textWidth <= maxWidth) return text;

            string ellipsis = "...";
            float ellipsisWidth = font.GetWidth(ellipsis, fontSize);
            if (ellipsisWidth >= maxWidth) return ""; // Too small to show anything

            int len = text.Length;
            while (len > 0)
            {
                string sub = text.Substring(0, len) + ellipsis;
                if (font.GetWidth(sub, fontSize) <= maxWidth)
                {
                    return sub;
                }
                len--;
            }
            return ellipsis;
        }

        /// <summary>
        /// Splits text into lines that fit within maxChars, breaking at word boundaries.
        /// </summary>
        private static void WrapAndAdd(string text, int maxChars, List<string> lines)
        {
            while (text.Length > maxChars)
            {
                int breakAt = text.LastIndexOf(' ', maxChars);
                if (breakAt <= 0) breakAt = maxChars;
                lines.Add(text[..breakAt]);
                text = text[breakAt..].TrimStart();
            }
            if (text.Length > 0)
                lines.Add(text);
        }

        /// <summary>
        /// Splits text into lines that fit within maxWidth, using the actual font metrics.
        /// </summary>
        private static List<string> WrapTextToWidth(string text, float maxWidth, iText.Kernel.Font.PdfFont font, float fontSize)
        {
            var lines = new List<string>();
            string[] words = text.Split(' ');
            var currentLine = new System.Text.StringBuilder();

            foreach (var word in words)
            {
                if (string.IsNullOrEmpty(word)) continue;

                string testLine = currentLine.Length == 0 ? word : currentLine.ToString() + " " + word;
                float width = font.GetWidth(testLine, fontSize);
                if (width <= maxWidth)
                {
                    currentLine.Append(currentLine.Length == 0 ? word : " " + word);
                }
                else
                {
                    if (currentLine.Length > 0)
                    {
                        lines.Add(currentLine.ToString());
                        currentLine.Clear();
                    }

                    // Handle single words that are longer than the entire width by themselves
                    float wordWidth = font.GetWidth(word, fontSize);
                    if (wordWidth > maxWidth)
                    {
                        var wordBuilder = new System.Text.StringBuilder();
                        foreach (char c in word)
                        {
                            string nextPart = wordBuilder.ToString() + c;
                            if (font.GetWidth(nextPart, fontSize) <= maxWidth)
                            {
                                wordBuilder.Append(c);
                            }
                            else
                            {
                                if (wordBuilder.Length > 0)
                                {
                                    lines.Add(wordBuilder.ToString());
                                }
                                wordBuilder.Clear().Append(c);
                            }
                        }
                        if (wordBuilder.Length > 0)
                        {
                            currentLine.Append(wordBuilder.ToString());
                        }
                    }
                    else
                    {
                        currentLine.Append(word);
                    }
                }
            }

            if (currentLine.Length > 0)
            {
                lines.Add(currentLine.ToString());
            }

            return lines;
        }
    }

    /// <summary>
    /// .NET RSA signature implementation for iText7
    /// </summary>
    internal class DotNetRSASignature : IExternalSignature
    {
        private readonly RSA privateKey;
        private readonly X509Certificate2? certificate;
        private readonly string hashAlgorithm;

        public DotNetRSASignature(RSA privateKey, X509Certificate2? certificate = null, string hashAlgorithmName = "SHA-256")
        {
            this.privateKey = privateKey;
            this.certificate = certificate;
            this.hashAlgorithm = hashAlgorithmName;
        }

        public string GetHashAlgorithm()
        {
            return hashAlgorithm;
        }

        public string GetEncryptionAlgorithm()
        {
            return "RSA";
        }

        public byte[] Sign(byte[] message)
        {
            string algUpper = (hashAlgorithm ?? "SHA-256").ToUpperInvariant().Replace("-", "");
            HashAlgorithmName hashAlg = algUpper switch
            {
                "SHA256" => HashAlgorithmName.SHA256,
                "SHA384" => HashAlgorithmName.SHA384,
                "SHA512" => HashAlgorithmName.SHA512,
                _ => HashAlgorithmName.SHA256
            };

            // iText7 passes the already computed hash (digest) to Sign().
            // Under SHA-256, this hash is exactly 32 bytes.
            // If the message length matches the expected hash size, we use it directly.
            // Otherwise, we compute the hash locally to be absolutely safe.
            byte[] hash;
            int expectedLength = algUpper switch
            {
                "SHA256" => 32,
                "SHA384" => 48,
                "SHA512" => 64,
                _ => 32
            };

            if (message.Length == expectedLength)
            {
                hash = message;
            }
            else
            {
                // Fallback: if iText7 passed raw bytes instead of precomputed hash, compute it now
                using (var sha = algUpper switch
                {
                    "SHA256" => (HashAlgorithm)SHA256.Create(),
                    "SHA384" => (HashAlgorithm)SHA384.Create(),
                    "SHA512" => (HashAlgorithm)SHA512.Create(),
                    _ => (HashAlgorithm)SHA256.Create()
                })
                {
                    hash = sha.ComputeHash(message);
                }
            }

            string oid = algUpper switch
            {
                "SHA256" => CryptoConfig.MapNameToOID("SHA256") ?? "2.16.840.1.101.3.4.2.1",
                "SHA384" => CryptoConfig.MapNameToOID("SHA384") ?? "2.16.840.1.101.3.4.2.2",
                "SHA512" => CryptoConfig.MapNameToOID("SHA512") ?? "2.16.840.1.101.3.4.2.3",
                _ => CryptoConfig.MapNameToOID("SHA256") ?? "2.16.840.1.101.3.4.2.1"
            };

            // Try legacy CAPI RSACryptoServiceProvider first if certificate is available, to handle USB tokens.
            if (certificate != null)
            {
                try
                {
                    #pragma warning disable SYSLIB0026 // PrivateKey is obsolete
                    if (certificate.PrivateKey is RSACryptoServiceProvider rsaCsp)
                    {
                        return rsaCsp.SignHash(hash, oid);
                    }
                    #pragma warning restore SYSLIB0026
                }
                catch
                {
                    // Fall back to modern/Cng paths
                }
            }

            if (privateKey is RSACryptoServiceProvider rsaCspDirect)
            {
                return rsaCspDirect.SignHash(hash, oid);
            }
            else
            {
                // For modern CNG (RSACng) or generic RSA implementations, sign the hash using standard API
                try
                {
                    return privateKey.SignHash(hash, hashAlg, RSASignaturePadding.Pkcs1);
                }
                catch (CryptographicException) when (certificate != null)
                {
                    // Fallback in case CNG failed but we can still try to get the legacy PrivateKey
                    try
                    {
                        #pragma warning disable SYSLIB0026
                        var legacyKey = certificate.PrivateKey as RSACryptoServiceProvider;
                        #pragma warning restore SYSLIB0026
                        if (legacyKey != null)
                        {
                            return legacyKey.SignHash(hash, oid);
                        }
                    }
                    catch
                    {
                        // Ignore and rethrow original CNG exception
                    }
                    throw;
                }
            }
        }
    }
}
