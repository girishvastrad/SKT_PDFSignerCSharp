using System;
using System.Collections.Generic;
using iText.Kernel.Font;
using iText.IO.Font.Constants;

namespace GlowDigitTechnologiesPDFSigner
{
    public class SignatureTextLine
    {
        public string Text { get; set; } = "";
        public bool IsBold { get; set; }
        public float YOffset { get; set; } // Baseline Y offset in points from bottom of text area
    }

    public class SignatureLayoutResult
    {
        public float FontSize { get; set; } = 10f;
        public float LineHeight { get; set; } = 12f;
        public List<SignatureTextLine> Lines { get; set; } = new List<SignatureTextLine>();
        public float RequiredHeight { get; set; }
        public float AvailableWidth { get; set; }
        public float AvailableHeight { get; set; }
        public string LayoutMode { get; set; } = "";
        
        // Coordinates of the image area (in points, relative to signature box)
        public float ImageX { get; set; }
        public float ImageY { get; set; }
        public float ImageWidth { get; set; }
        public float ImageHeight { get; set; }
        
        // Coordinates of the text area (in points, relative to signature box)
        public float TextX { get; set; }
        public float TextY { get; set; }
        public float TextWidth { get; set; }
        public float TextHeight { get; set; }
    }

    public class LayoutBlock
    {
        public int Priority { get; set; }
        public string FieldName { get; set; } = "";
        public List<string> RawLines { get; set; } = new List<string>();
        public bool IsBold { get; set; }
    }

    public static class SignatureLayoutEngine
    {
        public static SignatureLayoutResult CalculateLayout(
            SignatureConfig config,
            string signerName,
            string reasonText,
            string locationText,
            string contactText,
            bool showValidity,
            string dateTimeString,
            PdfFont fontRegular,
            PdfFont fontBold)
        {
            float width = config.Width;
            float height = config.Height;

            // Determine image and text areas
            SignatureRenderMode activeMode = config.UseHandwrittenSignatureImage ? config.RenderMode : SignatureRenderMode.TextOnly;

            float hPad = 4f;
            float vPad = 5f;

            float imageX = 0f, imageY = 0f, imageW = 0f, imageH = 0f;
            float textX = hPad, textY = vPad, textW = width - 2 * hPad, textH = height - 2 * vPad;

            if (activeMode == SignatureRenderMode.ImageAndText)
            {
                // Image occupies left 35%, Text occupies right 65%
                imageW = width * 0.35f;
                imageH = height - 2 * vPad;
                imageX = 0f;
                imageY = vPad;

                textX = imageW + hPad;
                textW = width * 0.65f - 2 * hPad;
            }
            else if (activeMode == SignatureRenderMode.ImageOnly)
            {
                imageW = width;
                imageH = height;
                imageX = 0f;
                imageY = 0f;

                textW = 0f;
                textH = 0f;
            }

            float badgePadding = 0f;
            if (showValidity && config.OverlayStyle == OverlayStyle.StatusBadge && activeMode != SignatureRenderMode.ImageOnly)
            {
                string badgeText = "UNKNOWN";
                switch (config.ValidationStatus)
                {
                    case SignatureValidityStatus.Valid:
                        badgeText = "VALID";
                        break;
                    case SignatureValidityStatus.Expired:
                        badgeText = "EXPIRED";
                        break;
                    case SignatureValidityStatus.Revoked:
                        badgeText = "REVOKED";
                        break;
                    case SignatureValidityStatus.Invalid:
                        badgeText = "INVALID";
                        break;
                }

                float badgeFontSize = Math.Max(5.0f, height * 0.08f);
                float textWidthInPoints = fontBold.GetWidth(badgeText, badgeFontSize);
                float badgeW = textWidthInPoints + 8f; // horizontal padding
                badgePadding = badgeW + 6f; // badge width + spacing

                if (textW > 120f)
                {
                    badgePadding = Math.Min(badgePadding, textW * 0.35f); // limit to max 35% of text width
                    textW -= badgePadding;
                }
            }

            var result = new SignatureLayoutResult
            {
                LayoutMode = activeMode.ToString(),
                AvailableWidth = textW,
                AvailableHeight = textH,
                ImageX = imageX,
                ImageY = imageY,
                ImageWidth = imageW,
                ImageHeight = imageH,
                TextX = textX,
                TextY = textY,
                TextWidth = textW,
                TextHeight = textH
            };

            if (activeMode == SignatureRenderMode.ImageOnly)
            {
                return result; // No text to layout
            }

            // Build all potential blocks
            var allBlocks = new List<LayoutBlock>();
            if (config.ShowSignerName)
            {
                allBlocks.Add(new LayoutBlock {
                    Priority = 1,
                    FieldName = "SignerName",
                    RawLines = new List<string> { "Digitally Signed By", signerName },
                    IsBold = true
                });
            }
            if (config.ShowDate)
            {
                allBlocks.Add(new LayoutBlock {
                    Priority = 2,
                    FieldName = "Date",
                    RawLines = new List<string> { $"Date: {dateTimeString}" },
                    IsBold = false
                });
            }
            if (config.ShowReason && !string.IsNullOrWhiteSpace(reasonText))
            {
                allBlocks.Add(new LayoutBlock {
                    Priority = 3,
                    FieldName = "Reason",
                    RawLines = new List<string> { $"Reason: {reasonText}" },
                    IsBold = false
                });
            }
            if (config.ShowLocation && !string.IsNullOrWhiteSpace(locationText))
            {
                allBlocks.Add(new LayoutBlock {
                    Priority = 4,
                    FieldName = "Location",
                    RawLines = new List<string> { $"Location: {locationText}" },
                    IsBold = false
                });
            }
            if (config.ShowContact && !string.IsNullOrWhiteSpace(contactText))
            {
                allBlocks.Add(new LayoutBlock {
                    Priority = 5,
                    FieldName = "Contact",
                    RawLines = new List<string> { $"Contact: {contactText}" },
                    IsBold = false
                });
            }
            if (showValidity && config.OverlayStyle == OverlayStyle.StatusBadge)
            {
                string statusText = "Status: ";
                switch (config.ValidationStatus)
                {
                    case SignatureValidityStatus.Valid: statusText += "VALID"; break;
                    case SignatureValidityStatus.Expired: statusText += "EXPIRED [?]"; break;
                    case SignatureValidityStatus.Revoked: statusText += "REVOKED [X]"; break;
                    case SignatureValidityStatus.Invalid: statusText += "INVALID [X]"; break;
                    default: statusText += "UNKNOWN [?]"; break;
                }
                allBlocks.Add(new LayoutBlock {
                    Priority = 6,
                    FieldName = "Status",
                    RawLines = new List<string> { statusText },
                    IsBold = false
                });
            }

            // We will try to fit blocks. If they don't fit, we drop the lowest priority block (last one in allBlocks)
            // and try again, until only SignerName block is left.
            bool layoutSuccess = false;
            float finalFontSize = 7.0f;
            float finalLineHeightFactor = 1.0f;
            var finalLines = new List<SignatureTextLine>();

            for (int k = allBlocks.Count; k >= 1; k--)
            {
                var currentBlocks = allBlocks.GetRange(0, k);

                // Try font sizes: 10.0 down to 7.0 (steps of 0.5)
                for (float size = 10.0f; size >= 7.0f; size -= 0.5f)
                {
                    // Try line spacing factors: 1.25f, 1.15f, 1.10f, 1.00f
                    float[] spacingFactors = { 1.25f, 1.15f, 1.10f, 1.00f };
                    foreach (float spacingFactor in spacingFactors)
                    {
                        var candidateLines = new List<SignatureTextLine>();

                        foreach (var block in currentBlocks)
                        {
                            PdfFont blockFont = block.IsBold ? fontBold : fontRegular;
                            foreach (var rawLine in block.RawLines)
                            {
                                var wrapped = WrapText(rawLine, textW, blockFont, size);
                                foreach (var lineText in wrapped)
                                {
                                    candidateLines.Add(new SignatureTextLine {
                                        Text = lineText,
                                        IsBold = block.IsBold
                                    });
                                }
                            }
                        }

                        float lineHeight = size * spacingFactor;
                        float totalHeight = candidateLines.Count * lineHeight;

                        if (totalHeight <= textH)
                        {
                            // Fits!
                            finalFontSize = size;
                            finalLineHeightFactor = spacingFactor;
                            finalLines = candidateLines;
                            layoutSuccess = true;
                            break;
                        }
                    }

                    if (layoutSuccess) break;
                }

                if (layoutSuccess) break;
            }

            // If we still haven't succeeded (even with only 1 block at 7 pt and 1.00 line spacing):
            if (!layoutSuccess && allBlocks.Count > 0)
            {
                // Force layout with only the first block and truncate with ellipsis
                var firstBlock = allBlocks[0];
                PdfFont blockFont = firstBlock.IsBold ? fontBold : fontRegular;
                
                finalFontSize = 7.0f;
                finalLineHeightFactor = 1.0f;
                float lineHeight = finalFontSize * finalLineHeightFactor;
                int maxLines = (int)Math.Max(1, Math.Floor(textH / lineHeight));

                var candidateLines = new List<SignatureTextLine>();
                foreach (var rawLine in firstBlock.RawLines)
                {
                    var wrapped = WrapText(rawLine, textW, blockFont, finalFontSize);
                    foreach (var lineText in wrapped)
                    {
                        candidateLines.Add(new SignatureTextLine {
                            Text = lineText,
                            IsBold = firstBlock.IsBold
                        });
                    }
                }

                if (candidateLines.Count > maxLines)
                {
                    finalLines = candidateLines.GetRange(0, maxLines);
                    var lastLine = finalLines[maxLines - 1];
                    lastLine.Text = TruncateWithEllipsis(lastLine.Text, textW, blockFont, finalFontSize);
                }
                else
                {
                    finalLines = candidateLines;
                }
            }

            // Calculate Y positions for the final lines
            // Y is measured from bottom-left of text area in points
            float finalLineHeight = finalFontSize * finalLineHeightFactor;
            float totalTextBlockHeight = finalLines.Count * finalLineHeight;
            float startY = textH - finalFontSize; // Top baseline position in points relative to text area bottom

            if (totalTextBlockHeight < textH)
            {
                float extraHeight = textH - totalTextBlockHeight;
                startY -= extraHeight / 2f;
            }

            float currentY = startY;
            foreach (var line in finalLines)
            {
                line.YOffset = currentY;
                currentY -= finalLineHeight;
            }

            result.FontSize = finalFontSize;
            result.LineHeight = finalLineHeight;
            result.Lines = finalLines;
            result.RequiredHeight = totalTextBlockHeight;

            return result;
        }

        public static List<string> WrapText(string text, float maxWidth, PdfFont font, float fontSize)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(text)) return lines;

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

        public static string TruncateWithEllipsis(string text, float maxWidth, PdfFont font, float fontSize)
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
    }
}
