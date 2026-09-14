namespace GlowDigitTechnologiesPDFSigner
{
    /// <summary>
    /// Page selection options for PDF signing
    /// </summary>
    public enum PageSelection
    {
        FirstPage,
        LastPage,
        OddPages,
        EvenPages,
        AllPages,
        CustomPages
    }

    public enum SignatureRenderMode
    {
        TextOnly,
        ImageOnly,
        ImageAndText,
        ImageAsBackground
    }

    public enum SignatureValidityStatus
    {
        Valid,
        Unknown,
        Invalid,
        Expired,
        Revoked
    }

    public enum OverlayStyle
    {
        DiagonalWatermark,
        StatusBadge
    }

    /// <summary>
    /// Configuration for PDF signature
    /// </summary>
    public class SignatureConfig
    {
        public string Reason { get; set; } = "I am the author of this document";
        public string Location { get; set; } = "";
        public string ContactInfo { get; set; } = "";
        public bool Visible { get; set; } = true;
        public PageSelection PageSelection { get; set; } = PageSelection.FirstPage;
        public string CustomPageNumber { get; set; } = "1";
        
        // Overlay Settings
        public bool ShowValidityOverlay { get; set; } = true;
        public int OverlayOpacity { get; set; } = 30;
        public SignatureValidityStatus ValidationStatus { get; set; } = SignatureValidityStatus.Unknown;
        public OverlayStyle OverlayStyle { get; set; } = OverlayStyle.DiagonalWatermark;
        
        // Signature position (in points from bottom-left)
        public float X { get; set; } = 36;
        public float Y { get; set; } = 36;
        public float Width { get; set; } = 200;
        public float Height { get; set; } = 100;

        // Handwritten signature image configuration
        public SignatureRenderMode RenderMode { get; set; } = SignatureRenderMode.TextOnly;
        public string? HandwrittenSignatureImagePath { get; set; } = null;
        public bool UseHandwrittenSignatureImage { get; set; } = false;

        // Signer name and visible signature fields settings
        public bool UseCertificateHolderName { get; set; } = true;
        public string SignerName { get; set; } = "";
        
        // Extensibility options for visible signature details
        public bool ShowSignerName { get; set; } = true;
        public bool ShowDate { get; set; } = true;
        public bool ShowReason { get; set; } = true;
        public bool ShowLocation { get; set; } = true;
        public bool ShowContact { get; set; } = true;
    }
}
