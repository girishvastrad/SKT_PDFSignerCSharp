using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

namespace GlowDigitTechnologiesPDFSigner
{
    /// <summary>
    /// Modern Enterprise-grade Signature Appearance Settings configuration dialog
    /// </summary>
    public partial class SignatureAppearanceForm : Form
    {
        private SignatureConfig config;

        // UI Controls - Left Configuration Panel
        private CheckBox chkVisible = null!;
        private CheckBox chkShowValidity = null!;
        private CheckBox chkShowTimestamp = null!;
        private ComboBox cmbOverlayStyle = null!;
        private ComboBox cmbPresetPosition = null!;
        private NumericUpDown numX = null!;
        private NumericUpDown numY = null!;
        private NumericUpDown numWidth = null!;
        private NumericUpDown numHeight = null!;
        
        // RadioButtons for modern Page Selection
        private RadioButton rbFirstPage = null!;
        private RadioButton rbLastPage = null!;
        private RadioButton rbAllPages = null!;
        private RadioButton rbCustomPage = null!;
        private TextBox txtCustomPage = null!;
        private Label lblPageError = null!;
        private ToolTip pageRangeToolTip = new ToolTip();
        
        private TextBox txtReason = null!;
        private TextBox txtLocation = null!;
        private TextBox txtContact = null!;
        
        // Handwritten signature UI Controls
        private CheckBox chkUseImage = null!;
        private ComboBox cmbRenderMode = null!;
        private TextBox txtImagePath = null!;
        private Button btnBrowseImage = null!;
        private PictureBox picImagePreview = null!;
        private Label lblPreviewPlaceholder = null!;
        
        // Signer Name visible appearance controls
        private CheckBox chkUseCertName = null!;
        private TextBox txtSignerName = null!;
        private Label lblSignerName = null!;
        private string certificateCN = "";
        private bool hasCertificate = false;  // true when a valid cert was passed to the form
        private SignatureValidityStatus originalValidationStatus;
        private Label lblSignatureImage = null!;
        private TableLayoutPanel tlpImageInput = null!;
        private Panel pnlPreviewBorder = null!;
        private Label lblWarning = null!;

        // Estimator controls
        private Label lblAvailableSize = null!;
        private Label lblRequiredSize = null!;
        private Label lblFitStatus = null!;
        private ToolTip sizeWarningToolTip = new ToolTip();

        // Mouse dragging state
        private bool isDraggingSignature = false;
        private Point dragStartMousePos;
        private float dragStartSigX;
        private float dragStartSigY;

        // Layout controls
        private Panel pnlDetails = null!;
        private Panel pnlHandwrittenContent = null!;
        private Panel pnlDetailsContent = null!;
        private Label lblDetailsHeader = null!;
        private Panel pnlCustomPageContainer = null!;

        // Right Panel - Live Preview Panel
        private Panel pnlLivePreview = null!;
        private SplitContainer splitMain = null!;

        // Real PDF preview state
        private readonly string? _previewPdfPath;
        private readonly PdfPreviewRenderer _pdfRenderer = new PdfPreviewRenderer();
        private Bitmap? _currentPageBitmap;
        private int _currentPageIndex = 0;
        private float _currentPageWidthPt = 600f;
        private float _currentPageHeightPt = 842f;
        private bool _isLoadingPdf = false;
        private bool _pdfLoadFailed = false;
        private bool _pageRenderFailed = false;
        private string? _previewErrorMessage;
        private System.Threading.CancellationTokenSource? _renderCts;
        private Button btnPrevPage = null!;
        private Button btnNextPage = null!;
        private Label lblPageNav = null!;
        private Button btnRetryPreview = null!;
        
        // Zoom and status displays
        private float zoomFactor = 1.0f; // 1.0 = Fit Page
        private string zoomMode = "Fit";
#if DEBUG
        private Label lblDimensions = null!;
        private Label lblCoordinates = null!;
#endif
        private Button btnReset = null!;

        // Colors matching modern theme
        private readonly Color ColorPrimary = Color.FromArgb(0, 90, 158);
        private readonly Color ColorAccent = Color.FromArgb(0, 120, 215);
        private readonly Color ColorAccentHover = Color.FromArgb(16, 110, 190);
        private readonly Color ColorAccentPressed = Color.FromArgb(0, 90, 158);
        private readonly Color ColorBackground = Color.FromArgb(245, 247, 250);
        private readonly Color ColorCard = Color.White;
        private readonly Color ColorText = Color.FromArgb(32, 31, 30);
        private readonly Color ColorTextSecondary = Color.FromArgb(96, 94, 92);
        private readonly Color ColorBorder = Color.FromArgb(224, 224, 224);

        public SignatureAppearanceForm(SignatureConfig currentConfig, System.Security.Cryptography.X509Certificates.X509Certificate2? selectedCert, string? previewPdfPath = null)
        {
            _previewPdfPath = previewPdfPath;
            originalValidationStatus = currentConfig.ValidationStatus;
            config = new SignatureConfig
            {
                Reason = currentConfig.Reason,
                Location = currentConfig.Location,
                ContactInfo = currentConfig.ContactInfo,
                Visible = currentConfig.Visible,
                PageSelection = currentConfig.PageSelection,
                CustomPageNumber = currentConfig.CustomPageNumber,
                X = currentConfig.X,
                Y = currentConfig.Y,
                Width = currentConfig.Width,
                Height = currentConfig.Height,
                RenderMode = currentConfig.RenderMode,
                HandwrittenSignatureImagePath = currentConfig.HandwrittenSignatureImagePath,
                UseHandwrittenSignatureImage = currentConfig.UseHandwrittenSignatureImage,
                UseCertificateHolderName = currentConfig.UseCertificateHolderName,
                SignerName = currentConfig.SignerName,
                ShowSignerName = currentConfig.ShowSignerName,
                ShowDate = currentConfig.ShowDate,
                ShowReason = currentConfig.ShowReason,
                ShowLocation = currentConfig.ShowLocation,
                ShowContact = currentConfig.ShowContact,
                ShowValidityOverlay = currentConfig.ShowValidityOverlay,
                OverlayOpacity = currentConfig.OverlayOpacity,
                ValidationStatus = currentConfig.ValidationStatus,
                OverlayStyle = currentConfig.OverlayStyle
            };

            if (selectedCert != null)
            {
                hasCertificate = true;
                certificateCN = selectedCert.GetNameInfo(System.Security.Cryptography.X509Certificates.X509NameType.SimpleName, false) ?? "";
                if (string.IsNullOrEmpty(certificateCN))
                {
                    certificateCN = selectedCert.Subject.Replace("CN=", "").Split(',')[0].Trim();
                }
            }

            InitializeComponent();
            LoadConfig();
            
            // Wire up real-time updates for Live Preview
            AttachRealtimePreviewEvents();
            this.Load += SignatureAppearanceForm_Load;
        }

        private void InitializeComponent()
        {
            float dpiScale = this.DeviceDpi / 96f;
            int footerHeight = (int)(46 * dpiScale);

            this.Text = "Signature Appearance Settings";
            this.Size = new Size(1100, 700);
            this.MinimumSize = new Size(1000, 640);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Font = new Font("Segoe UI", 9F);
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;

            // Root layout: Single column layout with SplitContainer
            TableLayoutPanel tlpMain = new TableLayoutPanel();
            tlpMain.Dock = DockStyle.Fill;
            tlpMain.ColumnCount = 1;
            tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpMain.RowCount = 2;
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, footerHeight));
            this.Controls.Add(tlpMain);

            // Draggable Splitter
            splitMain = new SplitContainer();
            splitMain.Dock = DockStyle.Fill;
            splitMain.Orientation = Orientation.Vertical;
            splitMain.BorderStyle = BorderStyle.None;
            splitMain.SplitterWidth = (int)(6 * dpiScale);
            splitMain.FixedPanel = FixedPanel.Panel1;
            tlpMain.Controls.Add(splitMain, 0, 0);

            // Left Configuration Panel — no scrollbar is the goal
            Panel pnlLeftScroll = new Panel();
            pnlLeftScroll.Dock = DockStyle.Fill;
            pnlLeftScroll.AutoScroll = true;
            pnlLeftScroll.Padding = new Padding((int)(12 * dpiScale), (int)(6 * dpiScale), (int)(6 * dpiScale), (int)(6 * dpiScale));
            splitMain.Panel1.Controls.Add(pnlLeftScroll);

            TableLayoutPanel tlpLeftConfigs = new TableLayoutPanel();
            tlpLeftConfigs.Dock = DockStyle.Top;
            tlpLeftConfigs.AutoSize = true;
            tlpLeftConfigs.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tlpLeftConfigs.ColumnCount = 1;
            tlpLeftConfigs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpLeftConfigs.RowCount = 5;
            for (int i = 0; i < 5; i++)
                tlpLeftConfigs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pnlLeftScroll.Controls.Add(tlpLeftConfigs);

            pnlLeftScroll.Resize += (s, e) => {
                tlpLeftConfigs.Width = pnlLeftScroll.ClientSize.Width - 8;
            };

            // Card factory — ultra compact 6 * dpiScale gap
            Panel CreateCard(int rowIdx)
            {
                Panel card = new Panel();
                card.Dock = DockStyle.Fill;
                card.AutoSize = true;
                card.Margin = new Padding(0, 0, 0, (int)(6 * dpiScale));
                UITheme.StyleCard(card, 6);
                tlpLeftConfigs.Controls.Add(card, 0, rowIdx);
                return card;
            }

            // Right Preview Container
            Panel pnlRightContainer = new Panel();
            pnlRightContainer.Dock = DockStyle.Fill;
            pnlRightContainer.Padding = new Padding(4, 8, 10, 4);
            splitMain.Panel2.Controls.Add(pnlRightContainer);

            Panel pnlPreviewCard = new Panel();
            pnlPreviewCard.Dock = DockStyle.Fill;
            UITheme.StyleCard(pnlPreviewCard, 8);
            pnlRightContainer.Controls.Add(pnlPreviewCard);

            // Preview Header
            TableLayoutPanel tlpPreviewHeader = new TableLayoutPanel();
            tlpPreviewHeader.Location = new Point((int)(10 * dpiScale), (int)(4 * dpiScale));
            tlpPreviewHeader.Size = new Size(pnlPreviewCard.Width - (int)(20 * dpiScale), (int)(26 * dpiScale));
            tlpPreviewHeader.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
#if DEBUG
            tlpPreviewHeader.ColumnCount = 4;
            tlpPreviewHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(122 * dpiScale)));
            tlpPreviewHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpPreviewHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(66 * dpiScale)));
            tlpPreviewHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(66 * dpiScale)));
#else
            tlpPreviewHeader.ColumnCount = 2;
            tlpPreviewHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(122 * dpiScale)));
            tlpPreviewHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
#endif
            tlpPreviewHeader.RowCount = 1;
            tlpPreviewHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            pnlPreviewCard.Controls.Add(tlpPreviewHeader);

            Label lblPreviewTitle = new Label();
            lblPreviewTitle.Text = "Live Placement Preview";
            lblPreviewTitle.Font = new Font("Segoe UI Semibold", 8.0F, FontStyle.Bold);
            lblPreviewTitle.ForeColor = Color.FromArgb(50, 49, 48);
            lblPreviewTitle.Dock = DockStyle.Fill;
            lblPreviewTitle.TextAlign = ContentAlignment.MiddleLeft;
            tlpPreviewHeader.Controls.Add(lblPreviewTitle, 0, 0);

            FlowLayoutPanel flpZoom = new FlowLayoutPanel();
            flpZoom.Dock = DockStyle.Fill;
            flpZoom.FlowDirection = FlowDirection.LeftToRight;
            flpZoom.WrapContents = false;
            flpZoom.Margin = new Padding(0);
            tlpPreviewHeader.Controls.Add(flpZoom, 1, 0);

            void StyleZoomButton(Button btn, string mode, float factor, int widthPx = 32)
            {
                btn.Size = new Size((int)(widthPx * dpiScale), (int)(20 * dpiScale));
                btn.Font = new Font("Segoe UI", 6.8F);
                btn.Margin = new Padding((int)(1 * dpiScale), (int)(3 * dpiScale), (int)(1 * dpiScale), 0);
                UITheme.StyleSecondaryButton(btn);
                btn.Click += (s, e) => {
                    zoomMode = mode;
                    zoomFactor = factor;
                    UpdateScrollBars();
                    pnlLivePreview.Invalidate();
                };
                flpZoom.Controls.Add(btn);
            }

            StyleZoomButton(new Button { Text = "25%" }, "Value", 0.25f, 32);
            StyleZoomButton(new Button { Text = "50%" }, "Value", 0.50f, 32);
            StyleZoomButton(new Button { Text = "100%" }, "Value", 1.0f, 36);
            StyleZoomButton(new Button { Text = "Fit" }, "Fit", 1.0f, 26);

            Button btnResetZoom = new Button { Text = "Reset Zoom" };
            btnResetZoom.Size = new Size((int)(68 * dpiScale), (int)(20 * dpiScale));
            btnResetZoom.Font = new Font("Segoe UI", 6.8F);
            btnResetZoom.Margin = new Padding((int)(1 * dpiScale), (int)(3 * dpiScale), (int)(1 * dpiScale), 0);
            UITheme.StyleSecondaryButton(btnResetZoom);
            btnResetZoom.Click += (s, e) => {
                zoomMode = "Value";
                zoomFactor = 1.0f;
                UpdateScrollBars();
                pnlLivePreview.Invalidate();
            };
            flpZoom.Controls.Add(btnResetZoom);

            Button btnCenterPage = new Button { Text = "Center Page" };
            btnCenterPage.Size = new Size((int)(72 * dpiScale), (int)(20 * dpiScale));
            btnCenterPage.Font = new Font("Segoe UI", 6.8F);
            btnCenterPage.Margin = new Padding((int)(1 * dpiScale), (int)(3 * dpiScale), (int)(3 * dpiScale), 0);
            UITheme.StyleSecondaryButton(btnCenterPage);
            btnCenterPage.Click += (s, e) => {
                CenterPage();
            };
            flpZoom.Controls.Add(btnCenterPage);

            btnPrevPage = new Button { Text = "◀" };
            btnPrevPage.Size = new Size((int)(20 * dpiScale), (int)(20 * dpiScale));
            btnPrevPage.Font = new Font("Segoe UI", 6.8F);
            btnPrevPage.Margin = new Padding((int)(1 * dpiScale), (int)(3 * dpiScale), (int)(1 * dpiScale), 0);
            btnPrevPage.Enabled = false;
            UITheme.StyleSecondaryButton(btnPrevPage);
            btnPrevPage.Click += async (s, e) => await NavigateToPageAsync(_currentPageIndex - 1);
            flpZoom.Controls.Add(btnPrevPage);

            lblPageNav = new Label();
            lblPageNav.Text = "0 / 0";
            lblPageNav.Font = new Font("Segoe UI", 7.0F);
            lblPageNav.ForeColor = ColorTextSecondary;
            lblPageNav.AutoSize = false;
            lblPageNav.Size = new Size((int)(34 * dpiScale), (int)(20 * dpiScale));
            lblPageNav.TextAlign = ContentAlignment.MiddleCenter;
            lblPageNav.Margin = new Padding(0, (int)(3 * dpiScale), 0, 0);
            flpZoom.Controls.Add(lblPageNav);

            btnNextPage = new Button { Text = "▶" };
            btnNextPage.Size = new Size((int)(20 * dpiScale), (int)(20 * dpiScale));
            btnNextPage.Font = new Font("Segoe UI", 6.8F);
            btnNextPage.Margin = new Padding((int)(1 * dpiScale), (int)(3 * dpiScale), (int)(1 * dpiScale), 0);
            btnNextPage.Enabled = false;
            UITheme.StyleSecondaryButton(btnNextPage);
            btnNextPage.Click += async (s, e) => await NavigateToPageAsync(_currentPageIndex + 1);
            flpZoom.Controls.Add(btnNextPage);

#if DEBUG
            lblDimensions = new Label();
            lblDimensions.Text = "200 × 100 pt";
            lblDimensions.Font = new Font("Segoe UI", 7.5F);
            lblDimensions.ForeColor = ColorTextSecondary;
            lblDimensions.Dock = DockStyle.Fill;
            lblDimensions.TextAlign = ContentAlignment.MiddleRight;
            tlpPreviewHeader.Controls.Add(lblDimensions, 2, 0);

            lblCoordinates = new Label();
            lblCoordinates.Text = "X=350 Y=36";
            lblCoordinates.Font = new Font("Segoe UI", 7.5F);
            lblCoordinates.ForeColor = ColorTextSecondary;
            lblCoordinates.Dock = DockStyle.Fill;
            lblCoordinates.TextAlign = ContentAlignment.MiddleRight;
            tlpPreviewHeader.Controls.Add(lblCoordinates, 3, 0);
#endif

            pnlLivePreview = new Panel();
            pnlLivePreview.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            pnlLivePreview.Location = new Point((int)(10 * dpiScale), (int)(32 * dpiScale));
            pnlLivePreview.Size = new Size(pnlPreviewCard.Width - (int)(20 * dpiScale), pnlPreviewCard.Height - (int)(42 * dpiScale));
            pnlLivePreview.BackColor = Color.FromArgb(225, 228, 232);
            pnlLivePreview.AutoScroll = true;
            pnlLivePreview.Paint += PnlLivePreview_Paint;
            pnlLivePreview.MouseDown += PnlLivePreview_MouseDown;
            pnlLivePreview.MouseMove += PnlLivePreview_MouseMove;
            pnlLivePreview.MouseUp += PnlLivePreview_MouseUp;
            pnlPreviewCard.Controls.Add(pnlLivePreview);

            btnRetryPreview = new Button { Text = "Retry Preview" };
            btnRetryPreview.Size = new Size((int)(96 * dpiScale), (int)(26 * dpiScale));
            btnRetryPreview.Font = new Font("Segoe UI Semibold", 8.0F, FontStyle.Bold);
            btnRetryPreview.Visible = false;
            UITheme.StyleSecondaryButton(btnRetryPreview);
            btnRetryPreview.Click += async (s, e) =>
            {
                btnRetryPreview.Visible = false;
                if (_pdfRenderer.IsLoaded)
                    await NavigateToPageAsync(_currentPageIndex);
                else
                    await LoadPreviewPdfAsync();
            };
            pnlLivePreview.Controls.Add(btnRetryPreview);

            pnlPreviewCard.Resize += (s, e) => {
                pnlLivePreview.Size = new Size(pnlPreviewCard.Width - (int)(20 * dpiScale), pnlPreviewCard.Height - (int)(42 * dpiScale));
                UpdateScrollBars();
                pnlLivePreview.Invalidate();
            };

            pnlLivePreview.Resize += (s, e) => {
                UpdateScrollBars();
                pnlLivePreview.Invalidate();
            };

            // ================================================================
            // CARD 1: Visible Signature & Validity Overlay
            // ================================================================
            Panel pnlVisibility = CreateCard(0);

            TableLayoutPanel tlpVisibility = new TableLayoutPanel();
            tlpVisibility.Dock = DockStyle.Fill;
            tlpVisibility.AutoSize = true;
            tlpVisibility.Padding = new Padding((int)(8 * dpiScale), (int)(6 * dpiScale), (int)(8 * dpiScale), (int)(6 * dpiScale));
            tlpVisibility.ColumnCount = 1;
            tlpVisibility.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpVisibility.RowCount = 3;
            for (int i = 0; i < 3; i++)
                tlpVisibility.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pnlVisibility.Controls.Add(tlpVisibility);

            Label lblVisibilityHeader = new Label();
            lblVisibilityHeader.Text = "Visible Signature";
            lblVisibilityHeader.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold); // Stronger card header
            lblVisibilityHeader.ForeColor = ColorPrimary;
            lblVisibilityHeader.Margin = new Padding((int)(4 * dpiScale), 0, 0, (int)(2 * dpiScale));
            lblVisibilityHeader.AutoSize = true;
            tlpVisibility.Controls.Add(lblVisibilityHeader, 0, 0);

            FlowLayoutPanel flpVisibilityChecks = new FlowLayoutPanel();
            flpVisibilityChecks.Dock = DockStyle.Fill;
            flpVisibilityChecks.AutoSize = true;
            flpVisibilityChecks.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flpVisibilityChecks.FlowDirection = FlowDirection.LeftToRight;
            flpVisibilityChecks.WrapContents = false;
            flpVisibilityChecks.Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            tlpVisibility.Controls.Add(flpVisibilityChecks, 0, 1);

            Font checkFont = new Font("Segoe UI", 7.5F);

            chkVisible = new CheckBox();
            chkVisible.Text = "Enable visible signature stamp";
            chkVisible.Font = checkFont;
            chkVisible.ForeColor = ColorText;
            chkVisible.Margin = new Padding(0, 0, (int)(2 * dpiScale), 0);
            chkVisible.AutoSize = true;
            chkVisible.CheckedChanged += ChkVisible_CheckedChanged;
            flpVisibilityChecks.Controls.Add(chkVisible);

            Label lblSep1 = new Label();
            lblSep1.Text = "|";
            lblSep1.Font = checkFont;
            lblSep1.ForeColor = Color.FromArgb(180, 180, 180);
            lblSep1.AutoSize = true;
            lblSep1.Margin = new Padding(0, (int)(2 * dpiScale), (int)(2 * dpiScale), 0);
            flpVisibilityChecks.Controls.Add(lblSep1);

            chkShowValidity = new CheckBox();
            chkShowValidity.Text = "Show Signature Validity Indicator";
            chkShowValidity.Font = checkFont;
            chkShowValidity.ForeColor = ColorText;
            chkShowValidity.Margin = new Padding(0, 0, (int)(2 * dpiScale), 0);
            chkShowValidity.AutoSize = true;
            chkShowValidity.CheckedChanged += (s, e) => {
                cmbOverlayStyle.Enabled = chkShowValidity.Checked;
                if (cmbOverlayStyle.Parent is Panel p) p.Enabled = chkShowValidity.Checked;
                pnlLivePreview.Invalidate();
            };
            flpVisibilityChecks.Controls.Add(chkShowValidity);

            Label lblSep2 = new Label();
            lblSep2.Text = "|";
            lblSep2.Font = checkFont;
            lblSep2.ForeColor = Color.FromArgb(180, 180, 180);
            lblSep2.AutoSize = true;
            lblSep2.Margin = new Padding(0, (int)(2 * dpiScale), (int)(2 * dpiScale), 0);
            flpVisibilityChecks.Controls.Add(lblSep2);

            chkShowTimestamp = new CheckBox();
            chkShowTimestamp.Text = "Show Signature Timestamp";
            chkShowTimestamp.Font = checkFont;
            chkShowTimestamp.ForeColor = ColorText;
            chkShowTimestamp.Checked = true;
            chkShowTimestamp.Margin = new Padding(0, 0, 0, 0);
            chkShowTimestamp.AutoSize = true;
            chkShowTimestamp.CheckedChanged += (s, e) => {
                UpdateSizeWarning();
                pnlLivePreview.Invalidate();
            };
            flpVisibilityChecks.Controls.Add(chkShowTimestamp);

            // Overlay Style — indented under validity checkbox
            TableLayoutPanel tlpOverlay = new TableLayoutPanel();
            tlpOverlay.Dock = DockStyle.Fill;
            tlpOverlay.AutoSize = true;
            tlpOverlay.Margin = new Padding((int)(18 * dpiScale), (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            tlpOverlay.ColumnCount = 2;
            tlpOverlay.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(85 * dpiScale)));
            tlpOverlay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpOverlay.RowCount = 1;
            tlpOverlay.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpVisibility.Controls.Add(tlpOverlay, 0, 2);

            Label lblOverlayStyle = new Label();
            lblOverlayStyle.Text = "Overlay Style:";
            lblOverlayStyle.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold); // Stronger label
            lblOverlayStyle.ForeColor = ColorText;
            lblOverlayStyle.Dock = DockStyle.Fill;
            lblOverlayStyle.TextAlign = ContentAlignment.MiddleLeft;
            lblOverlayStyle.Margin = new Padding(0);
            tlpOverlay.Controls.Add(lblOverlayStyle, 0, 0);

            Panel pnlStyleContainer = new Panel();
            pnlStyleContainer.Dock = DockStyle.Fill;
            pnlStyleContainer.Margin = new Padding(0);
            pnlStyleContainer.Height = (int)(28 * dpiScale); // Consistent height
            tlpOverlay.Controls.Add(pnlStyleContainer, 1, 0);

            cmbOverlayStyle = new ComboBox();
            cmbOverlayStyle.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbOverlayStyle.Font = new Font("Segoe UI", 8.5F); // More readable font size
            cmbOverlayStyle.Items.Add("Diagonal Watermark");
            cmbOverlayStyle.Items.Add("Status Badge Text");
            cmbOverlayStyle.SelectedIndexChanged += (s, e) => pnlLivePreview.Invalidate();
            pnlStyleContainer.Controls.Add(cmbOverlayStyle);
            UITheme.StyleComboBoxContainer(pnlStyleContainer, cmbOverlayStyle);

            // ================================================================
            // CARD 1: Position & Page Selection (Merged)
            // ================================================================
            Panel pnlPositionPage = CreateCard(1);

            TableLayoutPanel tlpPositionPage = new TableLayoutPanel();
            tlpPositionPage.Dock = DockStyle.Fill;
            tlpPositionPage.AutoSize = true;
            tlpPositionPage.Padding = new Padding((int)(12 * dpiScale), (int)(6 * dpiScale), (int)(12 * dpiScale), (int)(6 * dpiScale));
            tlpPositionPage.ColumnCount = 1;
            tlpPositionPage.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpPositionPage.RowCount = 9;
            for (int i = 0; i < 9; i++)
                tlpPositionPage.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pnlPositionPage.Controls.Add(tlpPositionPage);

            // Row 0: Header
            Label lblPosPageHeader = new Label();
            lblPosPageHeader.Text = "Position & Page Selection";
            lblPosPageHeader.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            lblPosPageHeader.ForeColor = ColorPrimary;
            lblPosPageHeader.Margin = new Padding(0, 0, 0, (int)(2 * dpiScale));
            lblPosPageHeader.AutoSize = true;
            tlpPositionPage.Controls.Add(lblPosPageHeader, 0, 0);

            // Row 1: Preset selector Row
            TableLayoutPanel tlpPreset = new TableLayoutPanel();
            tlpPreset.Dock = DockStyle.Top;
            tlpPreset.AutoSize = true;
            tlpPreset.Margin = new Padding(0, 2, 0, 4);
            tlpPreset.ColumnCount = 2;
            tlpPreset.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(80 * dpiScale)));
            tlpPreset.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpPreset.RowCount = 1;
            tlpPreset.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpPositionPage.Controls.Add(tlpPreset, 0, 1);

            Label lblPresetLabel = new Label();
            lblPresetLabel.Text = "Preset:";
            lblPresetLabel.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblPresetLabel.ForeColor = ColorText;
            lblPresetLabel.Dock = DockStyle.Fill;
            lblPresetLabel.TextAlign = ContentAlignment.MiddleLeft;
            tlpPreset.Controls.Add(lblPresetLabel, 0, 0);

            Panel pnlPresetComboContainer = new Panel();
            pnlPresetComboContainer.Dock = DockStyle.Fill;
            pnlPresetComboContainer.Height = (int)(28 * dpiScale);
            tlpPreset.Controls.Add(pnlPresetComboContainer, 1, 0);

            cmbPresetPosition = new ComboBox();
            cmbPresetPosition.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPresetPosition.Font = new Font("Segoe UI", 8.5F);
            pnlPresetComboContainer.Controls.Add(cmbPresetPosition);
            UITheme.StyleComboBoxContainer(pnlPresetComboContainer, cmbPresetPosition);
            cmbPresetPosition.Items.AddRange(new object[] {
                "Bottom-Left", "Bottom-Right", "Top-Left", "Top-Right", "Center", "Custom"
            });
            cmbPresetPosition.SelectedIndexChanged += PresetPosition_Changed;

            // Row 2: Coordinate 2x2 inputs
            TableLayoutPanel tlpCoords = new TableLayoutPanel();
            tlpCoords.Dock = DockStyle.Top;
            tlpCoords.AutoSize = true;
            tlpCoords.Margin = new Padding(0, 4, 0, 4);
            tlpCoords.ColumnCount = 2;
            tlpCoords.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpCoords.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpCoords.RowCount = 4;
            for (int i = 0; i < 4; i++)
                tlpCoords.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpPositionPage.Controls.Add(tlpCoords, 0, 2);

            Label lblX = new Label { Text = "X Position (pt)", Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold), ForeColor = ColorText, TextAlign = ContentAlignment.BottomLeft, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 8, 1) };
            tlpCoords.Controls.Add(lblX, 0, 0);
            Label lblY = new Label { Text = "Y Position (pt)", Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold), ForeColor = ColorText, TextAlign = ContentAlignment.BottomLeft, Dock = DockStyle.Fill, Margin = new Padding(8, 2, 0, 1) };
            tlpCoords.Controls.Add(lblY, 1, 0);

            numX = new NumericUpDown { Maximum = 2000, Minimum = 0, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 8, 4), Height = (int)(28 * dpiScale) };
            tlpCoords.Controls.Add(numX, 0, 1);
            numY = new NumericUpDown { Maximum = 2000, Minimum = 0, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), Margin = new Padding(8, 1, 0, 4), Height = (int)(28 * dpiScale) };
            tlpCoords.Controls.Add(numY, 1, 1);

            Label lblWidth = new Label { Text = "Width (pt)", Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold), ForeColor = ColorText, TextAlign = ContentAlignment.BottomLeft, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 1) };
            tlpCoords.Controls.Add(lblWidth, 0, 2);
            Label lblHeight = new Label { Text = "Height (pt)", Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold), ForeColor = ColorText, TextAlign = ContentAlignment.BottomLeft, Dock = DockStyle.Fill, Margin = new Padding(8, 4, 0, 1) };
            tlpCoords.Controls.Add(lblHeight, 1, 2);

            numWidth = new NumericUpDown { Maximum = 1000, Minimum = 20, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 1, 8, 2), Height = (int)(28 * dpiScale) };
            tlpCoords.Controls.Add(numWidth, 0, 3);
            numHeight = new NumericUpDown { Maximum = 1000, Minimum = 20, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9F), Margin = new Padding(8, 1, 0, 2), Height = (int)(28 * dpiScale) };
            tlpCoords.Controls.Add(numHeight, 1, 3);

            // Row 3: Preset Chips (BL, BR, TL, TR, C)
            FlowLayoutPanel flpPresetChips = new FlowLayoutPanel();
            flpPresetChips.Dock = DockStyle.Top;
            flpPresetChips.AutoSize = true;
            flpPresetChips.FlowDirection = FlowDirection.LeftToRight;
            flpPresetChips.Margin = new Padding(0, 2, 0, 4);
            tlpPositionPage.Controls.Add(flpPresetChips, 0, 3);

            Button CreatePresetChip(string text, string tooltip, int index)
            {
                Button btn = new Button();
                btn.Text = text;
                btn.Font = new Font("Segoe UI Semibold", 7.5F, FontStyle.Bold);
                btn.Size = new Size((int)(34 * dpiScale), (int)(22 * dpiScale));
                btn.Margin = new Padding(0, 2, (int)(4 * dpiScale), 2);
                UITheme.StyleSecondaryButton(btn);
                
                ToolTip tt = new ToolTip();
                tt.SetToolTip(btn, tooltip);

                btn.Click += (s, e) => {
                    cmbPresetPosition.SelectedIndex = index;
                };
                return btn;
            }

            flpPresetChips.Controls.Add(CreatePresetChip("BL", "Bottom Left (X=36, Y=36)", 0));
            flpPresetChips.Controls.Add(CreatePresetChip("BR", "Bottom Right (X=350, Y=36)", 1));
            flpPresetChips.Controls.Add(CreatePresetChip("TL", "Top Left (X=36, Y=700)", 2));
            flpPresetChips.Controls.Add(CreatePresetChip("TR", "Top Right (X=350, Y=700)", 3));
            flpPresetChips.Controls.Add(CreatePresetChip("C", "Center (X=200, Y=371)", 4));

            // Row 4: Live Content Estimator
            TableLayoutPanel tlpEstimator = new TableLayoutPanel();
            tlpEstimator.Dock = DockStyle.Top;
            tlpEstimator.AutoSize = true;
            tlpEstimator.Margin = new Padding(0, 2, 0, 4);
            tlpEstimator.ColumnCount = 3;
            tlpEstimator.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            tlpEstimator.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            tlpEstimator.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            tlpEstimator.RowCount = 1;
            tlpEstimator.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpPositionPage.Controls.Add(tlpEstimator, 0, 4);

            lblAvailableSize = new Label { Font = new Font("Segoe UI", 7.5F), ForeColor = ColorTextSecondary, AutoSize = true, Margin = new Padding(0, 2, 4, 2) };
            lblRequiredSize = new Label { Font = new Font("Segoe UI", 7.5F), ForeColor = ColorTextSecondary, AutoSize = true, Margin = new Padding(4, 2, 4, 2) };
            lblFitStatus = new Label { Font = new Font("Segoe UI Semibold", 7.5F, FontStyle.Bold), AutoSize = true, Margin = new Padding(4, 2, 0, 2) };

            tlpEstimator.Controls.Add(lblAvailableSize, 0, 0);
            tlpEstimator.Controls.Add(lblRequiredSize, 1, 0);
            tlpEstimator.Controls.Add(lblFitStatus, 2, 0);

            // Warning Label with compact warning icon
            lblWarning = new Label();
            lblWarning.Text = "⚠ Signature may be clipped";
            lblWarning.Font = new Font("Segoe UI Semibold", 8.0F, FontStyle.Bold);
            lblWarning.ForeColor = Color.FromArgb(220, 38, 38);
            lblWarning.Margin = new Padding(0, 2, 0, 4);
            lblWarning.AutoSize = true;
            lblWarning.Visible = false;
            tlpPositionPage.Controls.Add(lblWarning, 0, 5);

            // Row 6: Page Selection (Horizontal Layout)
            TableLayoutPanel tlpPages = new TableLayoutPanel();
            tlpPages.Dock = DockStyle.Top;
            tlpPages.AutoSize = true;
            tlpPages.Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            tlpPages.ColumnCount = 2;
            tlpPages.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(110 * dpiScale)));
            tlpPages.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpPages.RowCount = 1;
            tlpPages.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpPositionPage.Controls.Add(tlpPages, 0, 6);

            Label lblApplySignatureTo = new Label();
            lblApplySignatureTo.Text = "Pages:";
            lblApplySignatureTo.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblApplySignatureTo.ForeColor = ColorText;
            lblApplySignatureTo.Margin = new Padding(0, 0, (int)(8 * dpiScale), 0);
            lblApplySignatureTo.Dock = DockStyle.Fill;
            lblApplySignatureTo.TextAlign = ContentAlignment.MiddleLeft;
            tlpPages.Controls.Add(lblApplySignatureTo, 0, 0);

            TableLayoutPanel tlpPageOptions = new TableLayoutPanel();
            tlpPageOptions.Dock = DockStyle.Fill;
            tlpPageOptions.AutoSize = true;
            tlpPageOptions.Margin = new Padding(0);
            tlpPageOptions.ColumnCount = 5;
            tlpPageOptions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpPageOptions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpPageOptions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpPageOptions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpPageOptions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpPageOptions.RowCount = 1;
            tlpPageOptions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpPages.Controls.Add(tlpPageOptions, 1, 0);

            rbFirstPage = new RadioButton { Text = "First", Checked = true, Font = new Font("Segoe UI", 8.5F), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, (int)(8 * dpiScale), 0), TabIndex = 0 };
            rbFirstPage.CheckedChanged += PageRadioButton_CheckedChanged;
            tlpPageOptions.Controls.Add(rbFirstPage, 0, 0);

            rbLastPage = new RadioButton { Text = "Last", Font = new Font("Segoe UI", 8.5F), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, (int)(8 * dpiScale), 0), TabIndex = 1 };
            rbLastPage.CheckedChanged += PageRadioButton_CheckedChanged;
            tlpPageOptions.Controls.Add(rbLastPage, 1, 0);

            rbAllPages = new RadioButton { Text = "All", Font = new Font("Segoe UI", 8.5F), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, (int)(8 * dpiScale), 0), TabIndex = 2 };
            rbAllPages.CheckedChanged += PageRadioButton_CheckedChanged;
            tlpPageOptions.Controls.Add(rbAllPages, 2, 0);

            rbCustomPage = new RadioButton { Text = "Custom:", Font = new Font("Segoe UI", 8.5F), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, (int)(4 * dpiScale), 0), TabIndex = 3 };
            rbCustomPage.CheckedChanged += PageRadioButton_CheckedChanged;
            tlpPageOptions.Controls.Add(rbCustomPage, 3, 0);

            pnlCustomPageContainer = new Panel { AutoSize = false, Height = (int)(28 * dpiScale), Width = (int)(120 * dpiScale), Anchor = AnchorStyles.Left, Margin = new Padding(0) };
            txtCustomPage = new TextBox { Font = new Font("Segoe UI", 8.5F), PlaceholderText = "Example: 1-3,5,8", TabIndex = 4 };
            txtCustomPage.TextChanged += (s, e) => { ValidateCustomPage(); pnlLivePreview.Invalidate(); };
            pageRangeToolTip.SetToolTip(txtCustomPage, "Supported examples:\n1\n1-5\n1,3,5\n1-3,5,8-10");
            pnlCustomPageContainer.Controls.Add(txtCustomPage);
            UITheme.StyleTextBoxContainer(pnlCustomPageContainer, txtCustomPage);
            tlpPageOptions.Controls.Add(pnlCustomPageContainer, 4, 0);

            // Row 7: Page range validation error label
            lblPageError = new Label();
            lblPageError.ForeColor = Color.FromArgb(220, 38, 38);
            lblPageError.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
            lblPageError.Margin = new Padding((int)(110 * dpiScale), 0, 0, (int)(2 * dpiScale));
            lblPageError.AutoSize = true;
            lblPageError.Visible = false;
            tlpPositionPage.Controls.Add(lblPageError, 0, 7);

            // Row 8: Set Position Button & Reset Position Button side by side
            TableLayoutPanel tlpButtonsRow = new TableLayoutPanel();
            tlpButtonsRow.Dock = DockStyle.Top;
            tlpButtonsRow.AutoSize = true;
            tlpButtonsRow.Margin = new Padding(0, (int)(4 * dpiScale), 0, 0);
            tlpButtonsRow.ColumnCount = 2;
            tlpButtonsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpButtonsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpButtonsRow.RowCount = 1;
            tlpButtonsRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpPositionPage.Controls.Add(tlpButtonsRow, 0, 8);

            Button btnSetPosition = new Button();
            btnSetPosition.Text = "Set Position";
            btnSetPosition.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            btnSetPosition.Height = (int)(26 * dpiScale);
            btnSetPosition.Dock = DockStyle.Fill;
            btnSetPosition.Margin = new Padding(0, (int)(2 * dpiScale), (int)(4 * dpiScale), (int)(2 * dpiScale));
            UITheme.StyleSecondaryButton(btnSetPosition);
            btnSetPosition.Click += (s, e) => {
                numX.Value = 36;
                numY.Value = 36;
                numWidth.Value = 200;
                numHeight.Value = 100;
                cmbPresetPosition.SelectedIndex = 0; // Bottom-Left
            };
            tlpButtonsRow.Controls.Add(btnSetPosition, 0, 0);

            Button btnResetPosition2 = new Button();
            btnResetPosition2.Text = "Reset Position";
            btnResetPosition2.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            btnResetPosition2.Height = (int)(26 * dpiScale);
            btnResetPosition2.Dock = DockStyle.Fill;
            btnResetPosition2.Margin = new Padding((int)(4 * dpiScale), (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            UITheme.StyleSecondaryButton(btnResetPosition2);
            btnResetPosition2.Click += (s, e) => {
                numX.Value = 36;
                numY.Value = 36;
                numWidth.Value = 200;
                numHeight.Value = 100;
                cmbPresetPosition.SelectedIndex = 0; // Bottom-Left
            };
            tlpButtonsRow.Controls.Add(btnResetPosition2, 1, 0);

            // ================================================================
            // CARD 2: Handwritten Signature (Collapsible)
            // ================================================================
            Panel pnlHandwritten = CreateCard(2);

            TableLayoutPanel tlpHandwrittenRoot = new TableLayoutPanel();
            tlpHandwrittenRoot.Dock = DockStyle.Fill;
            tlpHandwrittenRoot.AutoSize = true;
            tlpHandwrittenRoot.Padding = new Padding((int)(12 * dpiScale), (int)(6 * dpiScale), (int)(12 * dpiScale), (int)(6 * dpiScale));
            tlpHandwrittenRoot.ColumnCount = 1;
            tlpHandwrittenRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpHandwrittenRoot.RowCount = 3;
            for (int i = 0; i < 3; i++)
                tlpHandwrittenRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pnlHandwritten.Controls.Add(tlpHandwrittenRoot);

            Label lblHandwrittenHeader = new Label();
            lblHandwrittenHeader.Text = "Handwritten Signature";
            lblHandwrittenHeader.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            lblHandwrittenHeader.ForeColor = ColorPrimary;
            lblHandwrittenHeader.Margin = new Padding(0, 0, 0, (int)(2 * dpiScale));
            lblHandwrittenHeader.AutoSize = true;
            tlpHandwrittenRoot.Controls.Add(lblHandwrittenHeader, 0, 0);

            chkUseImage = new CheckBox();
            chkUseImage.Text = "Enable Signature Image Overlay";
            chkUseImage.Font = new Font("Segoe UI", 8.5F);
            chkUseImage.Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            chkUseImage.AutoSize = true;
            chkUseImage.CheckedChanged += (s, e) => {
                pnlHandwrittenContent.Visible = chkUseImage.Checked;
                Properties.Settings.Default.HandwrittenExpanded = chkUseImage.Checked;
                UpdateImageControlsState();
                pnlLivePreview.Invalidate();
            };
            tlpHandwrittenRoot.Controls.Add(chkUseImage, 0, 1);

            pnlHandwrittenContent = new Panel();
            pnlHandwrittenContent.Dock = DockStyle.Fill;
            pnlHandwrittenContent.AutoSize = true;
            pnlHandwrittenContent.Margin = new Padding(0);
            tlpHandwrittenRoot.Controls.Add(pnlHandwrittenContent, 0, 2);

            TableLayoutPanel tlpHandwritten = new TableLayoutPanel();
            tlpHandwritten.Dock = DockStyle.Fill;
            tlpHandwritten.AutoSize = true;
            tlpHandwritten.Padding = new Padding(0);
            tlpHandwritten.ColumnCount = 2;
            tlpHandwritten.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(110 * dpiScale)));
            tlpHandwritten.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpHandwritten.RowCount = 5;
            for (int i = 0; i < 5; i++)
                tlpHandwritten.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pnlHandwrittenContent.Controls.Add(tlpHandwritten);

            Label lblRenderMode = new Label();
            lblRenderMode.Text = "Layout Mode:";
            lblRenderMode.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblRenderMode.ForeColor = ColorText;
            lblRenderMode.Dock = DockStyle.Fill;
            lblRenderMode.TextAlign = ContentAlignment.MiddleLeft;
            lblRenderMode.Margin = new Padding(0, (int)(2 * dpiScale), (int)(8 * dpiScale), (int)(2 * dpiScale));
            tlpHandwritten.Controls.Add(lblRenderMode, 0, 0);

            Panel pnlRenderModeContainer = new Panel();
            pnlRenderModeContainer.Dock = DockStyle.Fill;
            pnlRenderModeContainer.Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            pnlRenderModeContainer.Height = (int)(28 * dpiScale);
            tlpHandwritten.Controls.Add(pnlRenderModeContainer, 1, 0);

            cmbRenderMode = new ComboBox();
            cmbRenderMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbRenderMode.Font = new Font("Segoe UI", 8.5F);
            pnlRenderModeContainer.Controls.Add(cmbRenderMode);
            UITheme.StyleComboBoxContainer(pnlRenderModeContainer, cmbRenderMode);
            cmbRenderMode.Items.AddRange(new object[] {
                "Text Only", "Image Only", "Image & Text (Split)", "Image as Background"
            });
            cmbRenderMode.SelectedIndexChanged += (s, e) => {
                UpdateImageControlsState();
                UpdateSizeWarning();
                pnlLivePreview.Invalidate();
            };

            chkUseCertName = new CheckBox();
            chkUseCertName.Text = "Use Certificate Holder Name";
            chkUseCertName.Font = new Font("Segoe UI", 8.5F);
            chkUseCertName.Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            chkUseCertName.AutoSize = true;
            chkUseCertName.CheckedChanged += ChkUseCertName_CheckedChanged;
            tlpHandwritten.Controls.Add(chkUseCertName, 1, 1);

            lblSignerName = new Label();
            lblSignerName.Text = "Signer Name:";
            lblSignerName.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblSignerName.ForeColor = ColorText;
            lblSignerName.Dock = DockStyle.Fill;
            lblSignerName.TextAlign = ContentAlignment.MiddleLeft;
            lblSignerName.Margin = new Padding(0, (int)(2 * dpiScale), (int)(8 * dpiScale), (int)(2 * dpiScale));
            tlpHandwritten.Controls.Add(lblSignerName, 0, 2);

            Panel pnlSignerNameContainer = new Panel();
            pnlSignerNameContainer.Dock = DockStyle.Fill;
            pnlSignerNameContainer.Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            pnlSignerNameContainer.Height = (int)(28 * dpiScale);
            tlpHandwritten.Controls.Add(pnlSignerNameContainer, 1, 2);

            txtSignerName = new TextBox();
            txtSignerName.Font = new Font("Segoe UI", 8.5F);
            txtSignerName.TextChanged += (s, e) => pnlLivePreview.Invalidate();
            pnlSignerNameContainer.Controls.Add(txtSignerName);
            UITheme.StyleTextBoxContainer(pnlSignerNameContainer, txtSignerName);

            lblSignatureImage = new Label();
            lblSignatureImage.Text = "Signature Image:";
            lblSignatureImage.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblSignatureImage.ForeColor = ColorText;
            lblSignatureImage.Dock = DockStyle.Fill;
            lblSignatureImage.TextAlign = ContentAlignment.MiddleLeft;
            lblSignatureImage.Margin = new Padding(0, (int)(2 * dpiScale), (int)(8 * dpiScale), (int)(2 * dpiScale));
            tlpHandwritten.Controls.Add(lblSignatureImage, 0, 3);

            tlpImageInput = new TableLayoutPanel();
            tlpImageInput.Dock = DockStyle.Fill;
            tlpImageInput.Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale));
            tlpImageInput.Height = (int)(28 * dpiScale);
            tlpImageInput.ColumnCount = 2;
            tlpImageInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpImageInput.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpImageInput.RowCount = 1;
            tlpImageInput.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpHandwritten.Controls.Add(tlpImageInput, 1, 3);

            Panel pnlImagePathContainer = new Panel();
            pnlImagePathContainer.Dock = DockStyle.Fill;
            pnlImagePathContainer.Margin = new Padding(0, 0, (int)(4 * dpiScale), 0);
            tlpImageInput.Controls.Add(pnlImagePathContainer, 0, 0);

            txtImagePath = new TextBox();
            txtImagePath.Font = new Font("Segoe UI", 8.5F);
            pnlImagePathContainer.Controls.Add(txtImagePath);
            UITheme.StyleTextBoxContainer(pnlImagePathContainer, txtImagePath);
            txtImagePath.TextChanged += TxtImagePath_TextChanged;

            btnBrowseImage = new Button();
            btnBrowseImage.Text = "Browse";
            btnBrowseImage.Dock = DockStyle.Fill;
            btnBrowseImage.Margin = new Padding(0);
            btnBrowseImage.AutoSize = true;
            btnBrowseImage.Padding = new Padding((int)(8 * dpiScale), 0, (int)(8 * dpiScale), 0);
            btnBrowseImage.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            btnBrowseImage.Click += BtnBrowseImage_Click;
            UITheme.StyleSecondaryButton(btnBrowseImage);
            tlpImageInput.Controls.Add(btnBrowseImage, 1, 0);

            pnlPreviewBorder = new Panel();
            pnlPreviewBorder.Dock = DockStyle.Fill;
            pnlPreviewBorder.Height = (int)(88 * dpiScale);
            pnlPreviewBorder.Margin = new Padding(0, (int)(4 * dpiScale), 0, (int)(2 * dpiScale));
            pnlPreviewBorder.Padding = new Padding(4);
            tlpHandwritten.Controls.Add(pnlPreviewBorder, 0, 4);
            tlpHandwritten.SetColumnSpan(pnlPreviewBorder, 2);
            UITheme.StyleCard(pnlPreviewBorder, 4);

            picImagePreview = new PictureBox();
            picImagePreview.Dock = DockStyle.Fill;
            picImagePreview.Margin = new Padding(0);
            picImagePreview.BorderStyle = BorderStyle.None;
            picImagePreview.SizeMode = PictureBoxSizeMode.Zoom;
            picImagePreview.BackColor = Color.White;
            pnlPreviewBorder.Controls.Add(picImagePreview);

            lblPreviewPlaceholder = new Label();
            lblPreviewPlaceholder.Text = "Signature Preview";
            lblPreviewPlaceholder.Font = new Font("Segoe UI", 8F, FontStyle.Italic);
            lblPreviewPlaceholder.ForeColor = ColorTextSecondary;
            lblPreviewPlaceholder.TextAlign = ContentAlignment.MiddleCenter;
            lblPreviewPlaceholder.Dock = DockStyle.Fill;
            picImagePreview.Controls.Add(lblPreviewPlaceholder);

            // ================================================================
            // CARD 3: Advanced Signature Details (Collapsible)
            // ================================================================
            pnlDetails = CreateCard(3);

            TableLayoutPanel tlpDetailsRoot = new TableLayoutPanel();
            tlpDetailsRoot.Dock = DockStyle.Fill;
            tlpDetailsRoot.AutoSize = true;
            tlpDetailsRoot.Padding = new Padding((int)(12 * dpiScale), (int)(6 * dpiScale), (int)(12 * dpiScale), (int)(6 * dpiScale));
            tlpDetailsRoot.ColumnCount = 1;
            tlpDetailsRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpDetailsRoot.RowCount = 2;
            tlpDetailsRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpDetailsRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pnlDetails.Controls.Add(tlpDetailsRoot);

            lblDetailsHeader = new Label();
            lblDetailsHeader.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            lblDetailsHeader.ForeColor = ColorPrimary;
            lblDetailsHeader.Margin = new Padding(0, 0, 0, (int)(2 * dpiScale));
            lblDetailsHeader.AutoSize = true;
            lblDetailsHeader.Cursor = Cursors.Hand;
            lblDetailsHeader.Click += (s, e) => ToggleAdvanced();
            tlpDetailsRoot.Controls.Add(lblDetailsHeader, 0, 0);

            pnlDetailsContent = new Panel();
            pnlDetailsContent.Dock = DockStyle.Fill;
            pnlDetailsContent.AutoSize = true;
            pnlDetailsContent.Margin = new Padding(0);
            tlpDetailsRoot.Controls.Add(pnlDetailsContent, 0, 1);

            TableLayoutPanel tlpDetails = new TableLayoutPanel();
            tlpDetails.Dock = DockStyle.Fill;
            tlpDetails.AutoSize = true;
            tlpDetails.Padding = new Padding(0);
            tlpDetails.ColumnCount = 2;
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(110 * dpiScale)));
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpDetails.RowCount = 3;
            for (int i = 0; i < 3; i++)
                tlpDetails.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            pnlDetailsContent.Controls.Add(tlpDetails);

            // Row 0: Reason
            Label lblReason = new Label {
                Text = "Reason:",
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = ColorText,
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, (int)(2 * dpiScale), (int)(8 * dpiScale), (int)(2 * dpiScale))
            };
            tlpDetails.Controls.Add(lblReason, 0, 0);

            Panel pnlReason = new Panel {
                Dock = DockStyle.Fill,
                Height = (int)(28 * dpiScale),
                Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale))
            };
            txtReason = new TextBox { Font = new Font("Segoe UI", 9.5F), TabIndex = 0, TextAlign = HorizontalAlignment.Left, Margin = new Padding(0) };
            txtReason.TextChanged += (s, e) => { pnlLivePreview.Invalidate(); };
            pnlReason.Controls.Add(txtReason);
            UITheme.StyleTextBoxContainer(pnlReason, txtReason);
            tlpDetails.Controls.Add(pnlReason, 1, 0);

            // Row 1: Location
            Label lblLoc = new Label {
                Text = "Location:",
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = ColorText,
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, (int)(2 * dpiScale), (int)(8 * dpiScale), (int)(2 * dpiScale))
            };
            tlpDetails.Controls.Add(lblLoc, 0, 1);

            Panel pnlLoc = new Panel {
                Dock = DockStyle.Fill,
                Height = (int)(28 * dpiScale),
                Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale))
            };
            txtLocation = new TextBox { Font = new Font("Segoe UI", 9.5F), TabIndex = 1, TextAlign = HorizontalAlignment.Left, Margin = new Padding(0) };
            txtLocation.TextChanged += (s, e) => { pnlLivePreview.Invalidate(); };
            pnlLoc.Controls.Add(txtLocation);
            UITheme.StyleTextBoxContainer(pnlLoc, txtLocation);
            tlpDetails.Controls.Add(pnlLoc, 1, 1);

            // Row 2: Contact
            Label lblContact = new Label {
                Text = "Contact:",
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = ColorText,
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, (int)(2 * dpiScale), (int)(8 * dpiScale), (int)(2 * dpiScale))
            };
            tlpDetails.Controls.Add(lblContact, 0, 2);

            Panel pnlContact = new Panel {
                Dock = DockStyle.Fill,
                Height = (int)(28 * dpiScale),
                Margin = new Padding(0, (int)(2 * dpiScale), 0, (int)(2 * dpiScale))
            };
            txtContact = new TextBox { Font = new Font("Segoe UI", 9.5F), TabIndex = 2, TextAlign = HorizontalAlignment.Left, Margin = new Padding(0) };
            txtContact.TextChanged += (s, e) => { pnlLivePreview.Invalidate(); };
            pnlContact.Controls.Add(txtContact);
            UITheme.StyleTextBoxContainer(pnlContact, txtContact);
            tlpDetails.Controls.Add(pnlContact, 1, 2);

            // Reset button
            btnReset = new Button();
            btnReset.Text = "Reset to Defaults";
            btnReset.Height = (int)(30 * dpiScale);
            btnReset.AutoSize = true;
            btnReset.Padding = new Padding((int)(12 * dpiScale), 0, (int)(12 * dpiScale), 0);
            btnReset.Margin = new Padding(0, (int)(4 * dpiScale), 0, (int)(4 * dpiScale));
            btnReset.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            btnReset.Click += BtnReset_Click;
            UITheme.StyleSecondaryButton(btnReset);
            tlpLeftConfigs.Controls.Add(btnReset, 0, 4);

            // ================================================================
            // Footer — Save Changes more prominent and dynamic AutoSize
            // ================================================================
            Panel pnlFooter = new Panel();
            pnlFooter.Dock = DockStyle.Fill;
            pnlFooter.BackColor = Color.White;
            pnlFooter.Padding = new Padding(0, 0, (int)(12 * dpiScale), 0);
            tlpMain.Controls.Add(pnlFooter, 0, 1);

            TableLayoutPanel tlpFooterButtons = new TableLayoutPanel();
            tlpFooterButtons.Dock = DockStyle.Right;
            tlpFooterButtons.AutoSize = true;
            tlpFooterButtons.ColumnCount = 2;
            tlpFooterButtons.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpFooterButtons.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpFooterButtons.RowCount = 1;
            tlpFooterButtons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            pnlFooter.Controls.Add(tlpFooterButtons);

            Button btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Dock = DockStyle.Fill;
            btnCancel.AutoSize = true;
            btnCancel.Padding = new Padding((int)(16 * dpiScale), 0, (int)(16 * dpiScale), 0);
            btnCancel.Margin = new Padding((int)(4 * dpiScale), (int)(6 * dpiScale), (int)(4 * dpiScale), (int)(6 * dpiScale));
            btnCancel.DialogResult = DialogResult.Cancel;
            UITheme.StyleTertiaryButton(btnCancel);
            tlpFooterButtons.Controls.Add(btnCancel, 0, 0);

            Button btnOK = new Button();
            btnOK.Text = "💾  Save Changes";
            btnOK.Dock = DockStyle.Fill;
            btnOK.AutoSize = true;
            btnOK.Padding = new Padding((int)(16 * dpiScale), 0, (int)(16 * dpiScale), 0);
            btnOK.Margin = new Padding((int)(4 * dpiScale), (int)(6 * dpiScale), (int)(4 * dpiScale), (int)(6 * dpiScale));
            btnOK.Click += BtnOK_Click;
            UITheme.StylePrimaryButton(btnOK);
            tlpFooterButtons.Controls.Add(btnOK, 1, 0);

            pnlFooter.BringToFront();

            this.AcceptButton = btnOK;
            this.CancelButton = btnCancel;

            numX.ValueChanged += Numeric_ValueChanged;
            numY.ValueChanged += Numeric_ValueChanged;
            numWidth.ValueChanged += Numeric_ValueChanged;
            numHeight.ValueChanged += Numeric_ValueChanged;

#if DEBUG
            numX.ValueChanged += UpdateDisplayCoordinates;
            numY.ValueChanged += UpdateDisplayCoordinates;
            numWidth.ValueChanged += UpdateDisplayCoordinates;
            numHeight.ValueChanged += UpdateDisplayCoordinates;
#endif
        }


#if DEBUG
        private void UpdateDisplayCoordinates(object? sender, EventArgs e)
        {
            if (lblDimensions != null)
            {
                lblDimensions.Text = $"{(int)numWidth.Value} × {(int)numHeight.Value} pt";
            }
            if (lblCoordinates != null)
            {
                lblCoordinates.Text = $"X={(int)numX.Value} Y={(int)numY.Value}";
            }
        }
#endif

        private void BtnReset_Click(object? sender, EventArgs e)
        {
            chkVisible.Checked = true;
            chkShowTimestamp.Checked = true;
            txtReason.Text = "I am the author of this document";
            txtLocation.Text = "";
            txtContact.Text = "";
            numX.Value = 36;
            numY.Value = 36;
            numWidth.Value = 200;
            numHeight.Value = 100;
            rbFirstPage.Checked = true;
            txtCustomPage.Text = "1";
            chkUseImage.Checked = false;
            cmbRenderMode.SelectedIndex = 0;
            txtImagePath.Text = "";
            pnlCustomPageContainer.Visible = false;
            ValidateCustomPage();
            pnlLivePreview.Invalidate();
        }

        private Panel CreateCard(int x, int y, int width, int height, Panel parent)
        {
            Panel card = new Panel();
            card.Location = new Point(x, y);
            card.Size = new Size(width, height);
            UITheme.StyleCard(card, 8);
            parent.Controls.Add(card);
            return card;
        }

        private void ChkVisible_CheckedChanged(object? sender, EventArgs e)
        {
            bool enabled = chkVisible.Checked;
            cmbPresetPosition.Enabled = enabled;
            if (cmbPresetPosition.Parent is Panel pnl) pnl.Enabled = enabled;
            numX.Enabled = enabled;
            numY.Enabled = enabled;
            numWidth.Enabled = enabled;
            numHeight.Enabled = enabled;
            UpdateImageControlsState();
            pnlLivePreview.Invalidate();
        }

        private void ChkUseImage_CheckedChanged(object? sender, EventArgs e)
        {
            UpdateImageControlsState();
            pnlLivePreview.Invalidate();
        }

        private void ChkUseCertName_CheckedChanged(object? sender, EventArgs e)
        {
            if (chkUseCertName.Checked)
            {
                txtSignerName.Text = string.IsNullOrEmpty(certificateCN) ? "Girishkumar Vastrad" : certificateCN;
                txtSignerName.ReadOnly = true;
            }
            else
            {
                txtSignerName.ReadOnly = false;
            }
            pnlLivePreview.Invalidate();
        }

        private void UpdateImageControlsState()
        {
            bool visibleAndUsing = chkVisible.Checked && chkUseImage.Checked;
            chkUseImage.Enabled = chkVisible.Checked;
            
            // Layout mode is effectively TextOnly if image overlay is disabled or visibility is unchecked
            SignatureRenderMode activeMode = (chkVisible.Checked && chkUseImage.Checked)
                ? (SignatureRenderMode)cmbRenderMode.SelectedIndex
                : SignatureRenderMode.TextOnly;

            // Enable/disable cmbRenderMode based on chkUseImage
            cmbRenderMode.Enabled = chkVisible.Checked && chkUseImage.Checked;
            if (cmbRenderMode.Parent is Panel pnlCmb) pnlCmb.Enabled = chkVisible.Checked && chkUseImage.Checked;

            // Validity indicator is meaningful when visible and layout mode supports it (TextOnly or ImageAndText).
            // It does not require a certificate to be selected, to allow previewing validity indicators.
            bool supportsValidity = chkVisible.Checked &&
                (activeMode == SignatureRenderMode.TextOnly || activeMode == SignatureRenderMode.ImageAndText);
            chkShowValidity.Enabled = supportsValidity;
            if (chkShowTimestamp != null)
            {
                chkShowTimestamp.Enabled = chkVisible.Checked && activeMode != SignatureRenderMode.ImageOnly;
            }

            if (!supportsValidity)
            {
                cmbOverlayStyle.Enabled = false;
                if (cmbOverlayStyle.Parent is Panel pStyle) pStyle.Enabled = false;
            }
            else
            {
                cmbOverlayStyle.Enabled = chkShowValidity.Checked;
                if (cmbOverlayStyle.Parent is Panel pStyle) pStyle.Enabled = chkShowValidity.Checked;
            }

            // Visibility Rules based on activeMode:
            if (activeMode == SignatureRenderMode.TextOnly)
            {
                // Show Signer Name controls
                chkUseCertName.Visible = true;
                lblSignerName.Visible = true;
                if (txtSignerName.Parent is Panel pnlS) pnlS.Visible = true;

                // Hide Image controls
                lblSignatureImage.Visible = false;
                tlpImageInput.Visible = false;
                pnlPreviewBorder.Visible = false;
            }
            else if (activeMode == SignatureRenderMode.ImageOnly)
            {
                // Hide Signer Name controls
                chkUseCertName.Visible = false;
                lblSignerName.Visible = false;
                if (txtSignerName.Parent is Panel pnlS) pnlS.Visible = false;

                // Show Image controls
                lblSignatureImage.Visible = true;
                tlpImageInput.Visible = true;
                pnlPreviewBorder.Visible = true;

                // Collapse Advanced Details card by default
                pnlDetailsContent.Visible = false;
                lblDetailsHeader.Text = "▶ Advanced Signature Details";
            }
            else // Split (2) or Background (3)
            {
                // Show all controls
                chkUseCertName.Visible = true;
                lblSignerName.Visible = true;
                if (txtSignerName.Parent is Panel pnlS) pnlS.Visible = true;

                lblSignatureImage.Visible = true;
                tlpImageInput.Visible = true;
                pnlPreviewBorder.Visible = true;
            }

            // Enablement based on visibleAndUsing or visible state
            bool isVisible = chkVisible.Checked;
            chkUseCertName.Enabled = isVisible;
            // When image overlay is active, the signer name is always editable so the user
            // can set a custom display name regardless of the cert-name checkbox state.
            txtSignerName.Enabled = isVisible && (chkUseImage.Checked || !chkUseCertName.Checked);
            lblSignerName.Enabled = isVisible;
            
            lblSignatureImage.Enabled = visibleAndUsing;
            txtImagePath.Enabled = visibleAndUsing;
            if (txtImagePath.Parent is Panel pnlImg) pnlImg.Enabled = visibleAndUsing;
            btnBrowseImage.Enabled = visibleAndUsing;
            picImagePreview.Enabled = visibleAndUsing;
        }

        private void PageRadioButton_CheckedChanged(object? sender, EventArgs e)
        {
            bool customChecked = rbCustomPage.Checked;
            pnlCustomPageContainer.Visible = customChecked;
            txtCustomPage.Enabled = customChecked;
            pnlCustomPageContainer.Enabled = customChecked;
            ValidateCustomPage();
            pnlLivePreview.Invalidate();
        }

        private void ValidateCustomPage()
        {
            if (lblPageError == null || txtCustomPage == null) return;
            if (rbCustomPage.Checked)
            {
                if (ValidatePageRange(txtCustomPage.Text, out string error))
                {
                    lblPageError.Visible = false;
                }
                else
                {
                    lblPageError.Text = "⚠ " + error;
                    lblPageError.Visible = true;
                }
            }
            else
            {
                lblPageError.Visible = false;
            }
        }

        private bool ValidatePageRange(string input, out string errorMessage)
        {
            errorMessage = "";
            if (string.IsNullOrWhiteSpace(input))
            {
                errorMessage = "Page range cannot be empty.";
                return false;
            }

            string cleaned = input.Replace(" ", "");

            foreach (char c in cleaned)
            {
                if (!char.IsDigit(c) && c != ',' && c != '-')
                {
                    errorMessage = "Only numbers, commas, and hyphens are allowed.";
                    return false;
                }
            }

            if (cleaned.StartsWith(",") || cleaned.EndsWith(",") || cleaned.Contains(",,"))
            {
                errorMessage = "Invalid comma placement.";
                return false;
            }

            string[] parts = cleaned.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                errorMessage = "Invalid page range format.";
                return false;
            }

            foreach (string part in parts)
            {
                if (part.StartsWith("-") || part.EndsWith("-") || part.Contains("--"))
                {
                    errorMessage = "Invalid hyphen placement.";
                    return false;
                }

                if (part.Contains('-'))
                {
                    string[] rangeParts = part.Split('-');
                    if (rangeParts.Length != 2)
                    {
                        errorMessage = "Invalid range format (e.g., 1-5).";
                        return false;
                    }
                    if (!int.TryParse(rangeParts[0], out int start) || !int.TryParse(rangeParts[1], out int end))
                    {
                        errorMessage = "Ranges must contain valid numbers.";
                        return false;
                    }
                    if (start <= 0 || end <= 0)
                    {
                        errorMessage = "Page numbers must be greater than 0.";
                        return false;
                    }
                    if (start > end)
                    {
                        errorMessage = "Start page must be less than or equal to end page (e.g., 1-5).";
                        return false;
                    }
                }
                else
                {
                    if (!int.TryParse(part, out int page))
                    {
                        errorMessage = "Invalid page number.";
                        return false;
                    }
                    if (page <= 0)
                    {
                        errorMessage = "Page numbers must be greater than 0.";
                        return false;
                    }
                }
            }

            return true;
        }

        private void TxtImagePath_TextChanged(object? sender, EventArgs e)
        {
            try
            {
                string path = txtImagePath.Text.Trim();
                if (System.IO.File.Exists(path))
                {
                    picImagePreview.Image = Image.FromFile(path);
                    lblPreviewPlaceholder.Visible = false;
                }
                else
                {
                    picImagePreview.Image = null;
                    lblPreviewPlaceholder.Visible = true;
                }
            }
            catch
            {
                picImagePreview.Image = null;
                lblPreviewPlaceholder.Visible = true;
            }
            UpdateSizeWarning();
            pnlLivePreview.Invalidate();
        }

        private void BtnBrowseImage_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp|All Files|*.*";
                ofd.Title = "Select Handwritten Signature Image";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtImagePath.Text = ofd.FileName;
                }
            }
        }

        private void PresetPosition_Changed(object? sender, EventArgs e)
        {
            if (cmbPresetPosition.SelectedIndex < 4) // Not Custom
            {
                numX.ValueChanged -= Numeric_ValueChanged;
                numY.ValueChanged -= Numeric_ValueChanged;
                numWidth.ValueChanged -= Numeric_ValueChanged;
                numHeight.ValueChanged -= Numeric_ValueChanged;

                switch (cmbPresetPosition.SelectedIndex)
                {
                    case 0: // Bottom-Left
                        numX.Value = 36;
                        numY.Value = 36;
                        break;
                    case 1: // Bottom-Right
                        numX.Value = 350;
                        numY.Value = 36;
                        break;
                    case 2: // Top-Left
                        numX.Value = 36;
                        numY.Value = 700;
                        break;
                    case 3: // Top-Right
                        numX.Value = 350;
                        numY.Value = 700;
                        break;
                }
                numWidth.Value = 200;
                numHeight.Value = 100;

                numX.ValueChanged += Numeric_ValueChanged;
                numY.ValueChanged += Numeric_ValueChanged;
                numWidth.ValueChanged += Numeric_ValueChanged;
                numHeight.ValueChanged += Numeric_ValueChanged;
            }
            pnlLivePreview.Invalidate();
        }

        private void Numeric_ValueChanged(object? sender, EventArgs e)
        {
            if (cmbPresetPosition.SelectedIndex != 4)
            {
                cmbPresetPosition.SelectedIndexChanged -= PresetPosition_Changed;
                cmbPresetPosition.SelectedIndex = 4; // Set to Custom
                cmbPresetPosition.SelectedIndexChanged += PresetPosition_Changed;
            }
            pnlLivePreview.Invalidate();
        }

        private void AttachRealtimePreviewEvents()
        {
            // Attach invalidators to repaint preview mockup instantly
            chkVisible.CheckedChanged += (s, e) => { pnlLivePreview.Invalidate(); UpdateSizeWarning(); };
            chkUseImage.CheckedChanged += (s, e) => { pnlLivePreview.Invalidate(); UpdateSizeWarning(); };
            numX.ValueChanged += (s, e) => pnlLivePreview.Invalidate();
            numY.ValueChanged += (s, e) => pnlLivePreview.Invalidate();
            numWidth.ValueChanged += (s, e) => { pnlLivePreview.Invalidate(); UpdateSizeWarning(); };
            numHeight.ValueChanged += (s, e) => { pnlLivePreview.Invalidate(); UpdateSizeWarning(); };
        }

        private void PnlLivePreview_Paint(object? sender, PaintEventArgs e)
        {
            // Set high-quality anti-aliasing hints for rendering
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            const float vPad = 5f;
            float dpiScale = this.DeviceDpi / 96f;

            // Apply scrollbar translation
            e.Graphics.TranslateTransform(pnlLivePreview.AutoScrollPosition.X, pnlLivePreview.AutoScrollPosition.Y);

            Rectangle rectSheet = GetSheetLayout();
            int sheetX = rectSheet.X;
            int sheetY = rectSheet.Y;
            int sheetW = rectSheet.Width;
            int sheetH = rectSheet.Height;

            float margin = 12f * dpiScale;
            float viewportW = pnlLivePreview.ClientSize.Width;
            float viewportH = pnlLivePreview.ClientSize.Height;
            int canvasW = Math.Max((int)viewportW, (int)(sheetW + 2 * margin));
            int canvasH = Math.Max((int)viewportH, (int)(sheetH + 2 * margin));

            // Draw subtle smooth page shadow
            using (SolidBrush shadowOuter = new SolidBrush(Color.FromArgb(15, 0, 0, 0)))
            using (SolidBrush shadowInner = new SolidBrush(Color.FromArgb(30, 0, 0, 0)))
            {
                e.Graphics.FillRectangle(shadowOuter, sheetX + 3, sheetY + 3, sheetW + 1, sheetH + 1);
                e.Graphics.FillRectangle(shadowInner, sheetX + 5, sheetY + 5, sheetW - 1, sheetH - 1);
            }

            // Draw white page background
            using (SolidBrush pageBrush = new SolidBrush(Color.White))
            {
                e.Graphics.FillRectangle(pageBrush, rectSheet);
            }

            // Draw real rendered PDF page if loaded, clear error if failed, or simulated template when no PDF is selected
            if (_currentPageBitmap != null)
            {
                e.Graphics.DrawImage(_currentPageBitmap, rectSheet);
                using (Pen pageBorder = new Pen(Color.FromArgb(180, 182, 185), 1))
                {
                    e.Graphics.DrawRectangle(pageBorder, rectSheet);
                }
            }
            else if (_pdfLoadFailed || _pageRenderFailed)
            {
                using (Pen pageBorder = new Pen(Color.FromArgb(220, 180, 180), 1))
                {
                    e.Graphics.DrawRectangle(pageBorder, rectSheet);
                }

                string errTitle = "Unable to render PDF preview";
                string errDetail = string.IsNullOrWhiteSpace(_previewErrorMessage)
                    ? "Ensure the selected file is a valid, unlocked PDF document."
                    : _previewErrorMessage;
                using (Font titleFont = new Font("Segoe UI Semibold", 10F, FontStyle.Bold))
                using (Font detailFont = new Font("Segoe UI", 8.5F, FontStyle.Regular))
                using (SolidBrush errBrush = new SolidBrush(Color.FromArgb(185, 28, 28)))
                using (SolidBrush detailBrush = new SolidBrush(ColorTextSecondary))
                using (StringFormat sfErr = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    RectangleF rTitle = new RectangleF(sheetX + 16, sheetY + sheetH / 2f - 48, sheetW - 32, 26);
                    RectangleF rDetail = new RectangleF(sheetX + 16, sheetY + sheetH / 2f - 20, sheetW - 32, 48);
                    e.Graphics.DrawString(errTitle, titleFont, errBrush, rTitle, sfErr);
                    e.Graphics.DrawString(errDetail, detailFont, detailBrush, rDetail, sfErr);
                }
            }
            else
            {
                using (Pen pageBorder = new Pen(Color.FromArgb(180, 182, 185), 1))
                {
                    e.Graphics.DrawRectangle(pageBorder, rectSheet);
                }

                // Simulated blank PDF page template when no PDF is selected (or while initial page loads)
                using (Pen textLinePen = new Pen(Color.FromArgb(230, 232, 235), 3))
                {
                    int startLineY = sheetY + 30;
                    int endLineY = sheetY + sheetH - 40;
                    for (int ly = startLineY; ly < endLineY; ly += 18)
                    {
                        if (ly > sheetY + 40 && ly < sheetY + 120) continue;
                        e.Graphics.DrawLine(textLinePen, sheetX + 20, ly, sheetX + sheetW - 20, ly);
                    }
                }

                using (SolidBrush brandBrush = new SolidBrush(Color.FromArgb(120, 150, 180)))
                {
                    e.Graphics.FillRectangle(brandBrush, sheetX + 20, sheetY + 15, sheetW * 0.35f, 8);
                }

                if (_isLoadingPdf)
                {
                    using (Font msgFont = new Font("Segoe UI", 8.5F, FontStyle.Italic))
                    using (SolidBrush msgBrush = new SolidBrush(ColorTextSecondary))
                    {
                        e.Graphics.DrawString("Loading PDF preview...", msgFont, msgBrush, sheetX + 12, sheetY + sheetH - 24);
                    }
                }
            }

            // If signature stamp not visible, skip stamp drawing
            if (!chkVisible.Checked)
            {
                return;
            }

            // Draw signature box using the ACTUAL PDF page dimensions in points
            float pdfDocW = _currentPageWidthPt > 0 ? _currentPageWidthPt : 600f;
            float pdfDocH = _currentPageHeightPt > 0 ? _currentPageHeightPt : 842f;

            float scaleX = sheetW / pdfDocW;
            float scaleY = sheetH / pdfDocH;

            float sigX = (float)numX.Value;
            float sigY = (float)numY.Value;
            float sigW = (float)numWidth.Value;
            float sigH = (float)numHeight.Value;

            // Map points from PDF standard (Bottom-Left origin) to GDI+ window drawing (Top-Left origin)
            float drawW = sigW * scaleX;
            float drawH = sigH * scaleY;
            float drawX = sheetX + (sigX * scaleX);
            float drawY = sheetY + sheetH - ((sigY + sigH) * scaleY);

            // Clip boundaries to sheet representation safely
            RectangleF sigRect = new RectangleF(drawX, drawY, drawW, drawH);

            // Draw signature box shadow for depth
            using (SolidBrush stampShadow = new SolidBrush(Color.FromArgb(12, 0, 0, 0)))
            {
                e.Graphics.FillRectangle(stampShadow, drawX + 2, drawY + 2, drawW, drawH);
            }

            // Draw digital signature box mockup with clean border (increased border width and background opacity)
            using (SolidBrush sigBg = new SolidBrush(Color.FromArgb(40, ColorAccent.R, ColorAccent.G, ColorAccent.B)))
            {
                e.Graphics.FillRectangle(sigBg, sigRect);
            }
            using (Pen sigPen = new Pen(ColorAccent, 2.5f))
            {
                e.Graphics.DrawRectangle(sigPen, drawX, drawY, drawW, drawH);
            }

            // Draw simple preview elements inside signature box depending on RenderMode
            bool hasImg = chkUseImage.Checked && !string.IsNullOrWhiteSpace(txtImagePath.Text) && System.IO.File.Exists(txtImagePath.Text);
            SignatureRenderMode activeMode = hasImg ? (SignatureRenderMode)cmbRenderMode.SelectedIndex : SignatureRenderMode.TextOnly;

            // Validity indicator follows the checkbox, but is suppressed for image-dominant modes
            // (ImageAsBackground, ImageOnly) where it would obscure the handwritten signature.
            bool showValidity = chkShowValidity.Checked;
            if (activeMode == SignatureRenderMode.ImageAsBackground ||
                activeMode == SignatureRenderMode.ImageOnly)
            {
                showValidity = false;
            }

            // Use the shared layout engine with iText7 Helvetica font to calculate layout
            var fontRegular = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA);
            var fontBold = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA_BOLD);

            string previewSignerName = chkUseCertName.Checked 
                ? (string.IsNullOrEmpty(certificateCN) ? "Girishkumar Vastrad" : certificateCN) 
                : txtSignerName.Text;
            if (string.IsNullOrWhiteSpace(previewSignerName))
            {
                previewSignerName = "Girishkumar Vastrad"; // Generic placeholder for preview
            }

            var layoutConfig = new SignatureConfig {
                Width = sigW,
                Height = sigH,
                UseHandwrittenSignatureImage = chkUseImage.Checked,
                // Use the effective render mode: if overlay is off, force TextOnly regardless of combobox value.
                RenderMode = chkUseImage.Checked ? (SignatureRenderMode)cmbRenderMode.SelectedIndex : SignatureRenderMode.TextOnly,
                ShowSignerName = config.ShowSignerName,
                ShowDate = chkShowTimestamp.Checked,
                ShowReason = config.ShowReason,
                ShowLocation = config.ShowLocation,
                ShowContact = config.ShowContact,
                OverlayStyle = cmbOverlayStyle.SelectedIndex == 0 ? OverlayStyle.DiagonalWatermark : OverlayStyle.StatusBadge,
                ValidationStatus = hasCertificate ? config.ValidationStatus : SignatureValidityStatus.Unknown
            };

            string dateTimeString = DateTime.Now.ToString("yyyy.MM.dd HH:mm:ss zzz");

            var layoutResult = SignatureLayoutEngine.CalculateLayout(
                layoutConfig,
                previewSignerName,
                txtReason.Text,
                txtLocation.Text,
                txtContact.Text,
                showValidity,
                dateTimeString,
                fontRegular,
                fontBold
            );

            string renderedIcon = "None";
            if (showValidity)
            {
                var effStatus = hasCertificate ? config.ValidationStatus : SignatureValidityStatus.Unknown;
                if (cmbOverlayStyle.SelectedIndex == 0) // Diagonal Watermark
                {
                    renderedIcon = effStatus == SignatureValidityStatus.Valid ? "Green Checkmark" :
                                   (effStatus == SignatureValidityStatus.Invalid || effStatus == SignatureValidityStatus.Revoked) ? "Red Cross" :
                                   "Yellow Question Mark";
                }
                else // Status Badge
                {
                    renderedIcon = effStatus == SignatureValidityStatus.Valid ? "VALID ✓ (Green Badge)" :
                                   effStatus == SignatureValidityStatus.Expired ? "EXPIRED ? (Amber Badge)" :
                                   (effStatus == SignatureValidityStatus.Revoked || effStatus == SignatureValidityStatus.Invalid) ? "REVOKED/INVALID X (Red Badge)" :
                                   "UNKNOWN ? (Amber Badge)";
                }
            }
            System.Diagnostics.Debug.WriteLine($"[SignatureAppearanceForm.PnlLivePreview_Paint] Rendered Status: {config.ValidationStatus}, Rendered Icon: {renderedIcon}");

            // Draw Diagonal Watermark behind text/images if enabled and style is DiagonalWatermark
            if (showValidity && cmbOverlayStyle.SelectedIndex == 0)
            {
                string mark = "?";
                int opacity = Math.Min(255, Math.Max(120, (int)(255 * config.OverlayOpacity / 100.0))); // Max visibility limit
                Color overlayColor = Color.FromArgb(opacity, 245, 158, 11); // Amber (Default/Unknown)
                
                var effStatus = hasCertificate ? config.ValidationStatus : SignatureValidityStatus.Unknown;
                if (effStatus == SignatureValidityStatus.Valid)
                {
                    mark = "✓";
                    overlayColor = Color.FromArgb(opacity, 22, 163, 74); // Green
                }
                else if (effStatus == SignatureValidityStatus.Invalid || effStatus == SignatureValidityStatus.Revoked)
                {
                    mark = "X";
                    overlayColor = Color.FromArgb(opacity, 220, 38, 38); // Red
                }
                else if (effStatus == SignatureValidityStatus.Expired)
                {
                    mark = "?";
                    overlayColor = Color.FromArgb(opacity, 245, 158, 11); // Amber
                }

                // Center in the text side if split mode, otherwise center in the full signature box
                float textXInPixels = drawX;
                float textWInPixels = drawW;
                float textYInPixels = drawY;
                float textHInPixels = drawH;

                if (activeMode == SignatureRenderMode.ImageAndText)
                {
                    textXInPixels = drawX + layoutResult.TextX * scaleX;
                    textWInPixels = layoutResult.TextWidth * scaleX;
                    textYInPixels = drawY + (sigH - (layoutResult.TextY + layoutResult.TextHeight)) * scaleY;
                    textHInPixels = layoutResult.TextHeight * scaleY;
                }

                float circleD = Math.Min(textWInPixels, textHInPixels) * 0.65f;
                float circleX = textXInPixels + (textWInPixels - circleD) / 2f;
                float circleY = textYInPixels + (textHInPixels - circleD) / 2f;
                RectangleF rectCircle = new RectangleF(circleX, circleY, circleD, circleD);

                int baseOpacity = config.OverlayOpacity;
                int bgOpacity = Math.Min(120, (int)(baseOpacity * 1.5f));
                if (bgOpacity < 35) bgOpacity = 35; // Guarantee soft seal visibility
                int fgOpacity = Math.Min(255, (int)(baseOpacity * 2.5f));
                if (fgOpacity < 180) fgOpacity = 180; // Guarantee symbol visibility

                using (SolidBrush sealBg = new SolidBrush(Color.FromArgb(bgOpacity, overlayColor.R, overlayColor.G, overlayColor.B)))
                {
                    e.Graphics.FillEllipse(sealBg, rectCircle);
                }
                using (Pen sealPen = new Pen(Color.FromArgb(fgOpacity, overlayColor.R, overlayColor.G, overlayColor.B), 1.5f))
                {
                    e.Graphics.DrawEllipse(sealPen, rectCircle);
                }

                using (Font watermarkFont = new Font("Segoe UI", Math.Max(12, circleD * 0.5f), FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    SizeF size = e.Graphics.MeasureString(mark, watermarkFont);
                    float watermarkX = circleX + (circleD - size.Width) / 2f;
                    float watermarkY = circleY + (circleD - size.Height) / 2f;
                    
                      // Subtle white shadow border for readability over any image or text background
                      using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(180, 255, 255, 255)))
                      {
                          e.Graphics.DrawString(mark, watermarkFont, shadowBrush, watermarkX + 1f, watermarkY + 1f);
                          e.Graphics.DrawString(mark, watermarkFont, shadowBrush, watermarkX - 1f, watermarkY - 1f);
                      }
                      using (SolidBrush b = new SolidBrush(Color.FromArgb(fgOpacity, overlayColor.R, overlayColor.G, overlayColor.B)))
                      {
                          e.Graphics.DrawString(mark, watermarkFont, b, watermarkX, watermarkY);
                      }
                }
            }

            if (activeMode == SignatureRenderMode.ImageOnly && picImagePreview.Image != null)
            {
                e.Graphics.DrawImage(picImagePreview.Image, sigRect);
            }
            else
            {
                // For TextOnly, Split (ImageAndText), and Background (ImageAsBackground)
                if (activeMode == SignatureRenderMode.ImageAndText)
                {
                    float imgDrawX = drawX + layoutResult.ImageX * scaleX;
                    float imgDrawY = drawY + (sigH - (layoutResult.ImageY + layoutResult.ImageHeight)) * scaleY;
                    float imgDrawW = layoutResult.ImageWidth * scaleX;
                    float imgDrawH = layoutResult.ImageHeight * scaleY;
                    RectangleF imgPart = new RectangleF(imgDrawX + 2, imgDrawY + 2, imgDrawW - 4, imgDrawH - 4);
                    if (picImagePreview.Image != null)
                    {
                        e.Graphics.DrawImage(picImagePreview.Image, imgPart);
                    }
                    else
                    {
                        using (Pen imgBorder = new Pen(Color.LightGray, 1))
                        {
                            e.Graphics.DrawRectangle(imgBorder, imgPart.X, imgPart.Y, imgPart.Width, imgPart.Height);
                        }
                    }
                }
                else if (activeMode == SignatureRenderMode.ImageAsBackground && picImagePreview.Image != null)
                {
                    // Draw transparent/faded background image preview matching PDF's 0.35 opacity
                    try
                    {
                        float opacity = 0.35f;
                        float[][] colorMatrixElements = {
                            new float[] {1,  0,  0,  0,  0},
                            new float[] {0,  1,  0,  0,  0},
                            new float[] {0,  0,  1,  0,  0},
                            new float[] {0,  0,  0,  opacity,  0},
                            new float[] {0,  0,  0,  0,  1}
                        };
                        System.Drawing.Imaging.ColorMatrix colorMatrix = new System.Drawing.Imaging.ColorMatrix(colorMatrixElements);
                        using (System.Drawing.Imaging.ImageAttributes imageAttributes = new System.Drawing.Imaging.ImageAttributes())
                        {
                            imageAttributes.SetColorMatrix(colorMatrix, System.Drawing.Imaging.ColorMatrixFlag.Default, System.Drawing.Imaging.ColorAdjustType.Bitmap);
                            e.Graphics.DrawImage(
                                picImagePreview.Image,
                                Rectangle.Round(sigRect),
                                0, 0, picImagePreview.Image.Width, picImagePreview.Image.Height,
                                GraphicsUnit.Pixel,
                                imageAttributes
                            );
                        }
                    }
                    catch
                    {
                        e.Graphics.DrawImage(picImagePreview.Image, sigRect);
                    }
                }

                // Draw lines with Segoe UI font and ellipsis on horizontal overflow if there are lines to draw
                if (layoutResult.Lines.Count > 0)
                {
                    float previewFontSize = layoutResult.FontSize * scaleY;
                    if (previewFontSize <= 0f) previewFontSize = 1f;

                    using (Font previewFont = new Font("Segoe UI", previewFontSize, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Font boldFont = new Font("Segoe UI", previewFontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush textBrush = new SolidBrush(ColorPrimary))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Trimming = StringTrimming.EllipsisCharacter;
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        
                        float textXInPixels = drawX + layoutResult.TextX * scaleX;
                        float textWInPixels = layoutResult.TextWidth * scaleX;
                        float lineHeightInPixels = layoutResult.LineHeight * scaleY;

                        foreach (var line in layoutResult.Lines)
                        {
                            float lineTopInPoints = vPad + line.YOffset + layoutResult.FontSize;
                            float screenTopY = drawY + (sigH - lineTopInPoints) * scaleY;

                            RectangleF lineRect = new RectangleF(textXInPixels, screenTopY, textWInPixels, lineHeightInPixels + 2f);
                            Font drawFont = line.IsBold ? boldFont : previewFont;
                            e.Graphics.DrawString(line.Text, drawFont, textBrush, lineRect, sf);
                        }
                    }
                }
            }

            // Draw Status Badge Pill in the top-right corner if overlay style is Status Badge
            if (showValidity && cmbOverlayStyle.SelectedIndex == 1)
            {
                using (Font badgeFont = new Font("Segoe UI Semibold", Math.Max(7.0F, drawH * 0.08F), FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    string badgeText = "";
                    Color badgeBgColor = Color.Gray;
                    var effStatus = hasCertificate ? config.ValidationStatus : SignatureValidityStatus.Unknown;
                    switch (effStatus)
                    {
                        case SignatureValidityStatus.Valid:
                            badgeText = "VALID ✓";
                            badgeBgColor = Color.FromArgb(22, 163, 74);
                            break;
                        case SignatureValidityStatus.Expired:
                            badgeText = "EXPIRED ?";
                            badgeBgColor = Color.FromArgb(245, 158, 11);
                            break;
                        case SignatureValidityStatus.Revoked:
                            badgeText = "REVOKED X";
                            badgeBgColor = Color.FromArgb(220, 38, 38);
                            break;
                        case SignatureValidityStatus.Invalid:
                            badgeText = "INVALID X";
                            badgeBgColor = Color.FromArgb(220, 38, 38);
                            break;
                        default:
                            badgeText = "UNKNOWN ?";
                            badgeBgColor = Color.FromArgb(245, 158, 11); // Amber
                            break;
                    }

                    float textXInPixels = drawX;
                    float textWInPixels = drawW;
                    if (activeMode == SignatureRenderMode.ImageAndText)
                    {
                        textXInPixels = drawX + layoutResult.TextX * scaleX;
                        textWInPixels = layoutResult.TextWidth * scaleX;
                    }

                    SizeF badgeSize = e.Graphics.MeasureString(badgeText, badgeFont);
                    float badgeW = badgeSize.Width + 8f; // horizontal padding
                    float badgeH = badgeSize.Height + 4f; // vertical padding
                    float badgeX = textXInPixels + textWInPixels - badgeW - 4f;
                    float badgeY = drawY + 4f;

                    // Only draw if there is reasonable space
                    if (badgeW < textWInPixels && badgeH < drawH - 8f)
                    {
                        RectangleF rectBadge = new RectangleF(badgeX, badgeY, badgeW, badgeH);
                        Rectangle rInt = Rectangle.Round(rectBadge);
                        using (var path = UITheme.GetRoundedRectanglePath(rInt, 3))
                        {
                            using (SolidBrush badgeBgBrush = new SolidBrush(badgeBgColor))
                            {
                                e.Graphics.FillPath(badgeBgBrush, path);
                            }
                        }
                        using (SolidBrush badgeTextBrush = new SolidBrush(Color.White))
                        {
                            e.Graphics.DrawString(badgeText, badgeFont, badgeTextBrush, badgeX + 4f, badgeY + 2f);
                        }
                    }
                }
            }

#if DEBUG
            // Draw temporary diagnostics in the bottom-left corner of the canvas
            using (Font diagFont = new Font("Consolas", 8F, FontStyle.Regular))
            using (SolidBrush diagBrush = new SolidBrush(Color.FromArgb(120, 120, 120)))
            {
                string diagText = $"Available Area: {(int)sigW} × {(int)sigH}\n" +
                                 $"Required Area: {(int)layoutResult.TextWidth} × {(int)layoutResult.RequiredHeight}\n" +
                                 $"Font Size: {layoutResult.FontSize} pt\n" +
                                 $"Layout Mode: {layoutResult.LayoutMode}";
                e.Graphics.DrawString(diagText, diagFont, diagBrush, 10, canvasH - 65);
            }
#endif
        }

        private void LoadConfig()
        {
            cmbPresetPosition.SelectedIndexChanged -= PresetPosition_Changed;

            chkVisible.Checked = config.Visible;
            chkShowValidity.Checked = config.ShowValidityOverlay;
            chkShowTimestamp.Checked = config.ShowDate;
            if (config.OverlayStyle == OverlayStyle.DiagonalWatermark)
                cmbOverlayStyle.SelectedIndex = 0;
            else
                cmbOverlayStyle.SelectedIndex = 1;
            txtReason.Text = config.Reason;
            txtLocation.Text = config.Location;
            txtContact.Text = config.ContactInfo;
            
            numX.Value = (decimal)config.X;
            numY.Value = (decimal)config.Y;
            numWidth.Value = (decimal)config.Width;
            numHeight.Value = (decimal)config.Height;

            // Bind modern PageSelection option controls
            switch (config.PageSelection)
            {
                case PageSelection.FirstPage:
                    rbFirstPage.Checked = true;
                    break;
                case PageSelection.LastPage:
                    rbLastPage.Checked = true;
                    break;
                case PageSelection.AllPages:
                    rbAllPages.Checked = true;
                    break;
                case PageSelection.CustomPages:
                    rbCustomPage.Checked = true;
                    break;
                default:
                    rbFirstPage.Checked = true;
                    break;
            }
            txtCustomPage.Text = config.CustomPageNumber ?? "1";
            txtCustomPage.Enabled = rbCustomPage.Checked;
            if (txtCustomPage.Parent is Panel pnl) pnl.Enabled = rbCustomPage.Checked;
            pnlCustomPageContainer.Visible = rbCustomPage.Checked;
            ValidateCustomPage();

            // Handwritten signature settings
            chkUseImage.Checked = config.UseHandwrittenSignatureImage;
            cmbRenderMode.SelectedIndex = (int)config.RenderMode;
            txtImagePath.Text = config.HandwrittenSignatureImagePath ?? "";

            chkUseCertName.CheckedChanged -= ChkUseCertName_CheckedChanged;
            chkUseCertName.Checked = config.UseCertificateHolderName;
            chkUseCertName.CheckedChanged += ChkUseCertName_CheckedChanged;

            txtSignerName.Text = config.SignerName;
            if (chkUseCertName.Checked)
            {
                txtSignerName.Text = string.IsNullOrEmpty(certificateCN) ? (string.IsNullOrEmpty(config.SignerName) ? "Girishkumar Vastrad" : config.SignerName) : certificateCN;
                txtSignerName.ReadOnly = true;
            }
            else
            {
                txtSignerName.ReadOnly = false;
            }

            UpdateImageControlsState();

            // Detect Preset
            if (config.X == 36 && config.Y == 36 && config.Width == 200 && config.Height == 100)
                cmbPresetPosition.SelectedIndex = 0;
            else if (config.X == 350 && config.Y == 36 && config.Width == 200 && config.Height == 100)
                cmbPresetPosition.SelectedIndex = 1;
            else if (config.X == 36 && config.Y == 700 && config.Width == 200 && config.Height == 100)
                cmbPresetPosition.SelectedIndex = 2;
            else if (config.X == 350 && config.Y == 700 && config.Width == 200 && config.Height == 100)
                cmbPresetPosition.SelectedIndex = 3;
            else if (config.X == 200 && config.Y == 371 && config.Width == 200 && config.Height == 100)
                cmbPresetPosition.SelectedIndex = 4; // Center
            else
                cmbPresetPosition.SelectedIndex = 5; // Custom

            cmbPresetPosition.SelectedIndexChanged += PresetPosition_Changed;

            // Load panel expand/collapse states from registry settings
            bool detailsExpanded = Properties.Settings.Default.AdvancedDetailsExpanded;
            pnlDetailsContent.Visible = detailsExpanded;
            lblDetailsHeader.Text = (detailsExpanded ? "▼" : "▶") + " Advanced Signature Details";

            // Handwritten signature section expanded if image overlay enabled
            pnlHandwrittenContent.Visible = chkUseImage.Checked;

            UpdateSizeWarning();
        }

        private void ToggleAdvanced()
        {
            bool isExpanded = !pnlDetailsContent.Visible;
            pnlDetailsContent.Visible = isExpanded;
            Properties.Settings.Default.AdvancedDetailsExpanded = isExpanded;
            lblDetailsHeader.Text = (isExpanded ? "▼" : "▶") + " Advanced Signature Details";
        }

        private void CenterPage()
        {
            if (pnlLivePreview == null) return;
            int scrollX = Math.Max(0, (pnlLivePreview.AutoScrollMinSize.Width - pnlLivePreview.ClientSize.Width) / 2);
            int scrollY = Math.Max(0, (pnlLivePreview.AutoScrollMinSize.Height - pnlLivePreview.ClientSize.Height) / 2);
            pnlLivePreview.AutoScrollPosition = new Point(scrollX, scrollY);
        }

        private Rectangle GetSheetLayout()
        {
            float dpiScale = this.DeviceDpi / 96f;
            float margin = 12f * dpiScale;
            float aspect = (_currentPageWidthPt > 0 && _currentPageHeightPt > 0)
                ? (_currentPageHeightPt / _currentPageWidthPt)
                : 1.414f;

            float viewportW = pnlLivePreview.ClientSize.Width;
            float viewportH = pnlLivePreview.ClientSize.Height;

            float maxWidth = viewportW - 2f * margin;
            float maxHeight = viewportH - 2f * margin;

            if (maxWidth <= 0f) maxWidth = 10f;
            if (maxHeight <= 0f) maxHeight = 10f;

            float baseW = maxWidth;
            float baseH = baseW * aspect;
            if (baseH > maxHeight)
            {
                baseH = maxHeight;
                baseW = baseH / aspect;
            }

            int sheetW = (int)baseW;
            int sheetH = (int)baseH;
            if (zoomMode == "Value")
            {
                sheetW = (int)(baseW * zoomFactor);
                sheetH = (int)(baseH * zoomFactor);
            }

            int canvasW = Math.Max((int)viewportW, (int)(sheetW + 2 * margin));
            int canvasH = Math.Max((int)viewportH, (int)(sheetH + 2 * margin));

            int sheetX = (canvasW - sheetW) / 2;
            int sheetY = (canvasH - sheetH) / 2;

            return new Rectangle(sheetX, sheetY, sheetW, sheetH);
        }

        private void PnlLivePreview_MouseDown(object? sender, MouseEventArgs e)
        {
            if (!chkVisible.Checked || e.Button != MouseButtons.Left) return;

            Rectangle rectSheet = GetSheetLayout();
            int sheetX = rectSheet.X;
            int sheetY = rectSheet.Y;
            int sheetW = rectSheet.Width;
            int sheetH = rectSheet.Height;

            float pdfDocW = _currentPageWidthPt > 0 ? _currentPageWidthPt : 600f;
            float pdfDocH = _currentPageHeightPt > 0 ? _currentPageHeightPt : 842f;

            float scaleX = sheetW / pdfDocW;
            float scaleY = sheetH / pdfDocH;

            float sigX = (float)numX.Value;
            float sigY = (float)numY.Value;
            float sigW = (float)numWidth.Value;
            float sigH = (float)numHeight.Value;

            float drawW = sigW * scaleX;
            float drawH = sigH * scaleY;
            float drawX = sheetX + (sigX * scaleX);
            float drawY = sheetY + sheetH - ((sigY + sigH) * scaleY);

            float canvasMouseX = e.X - pnlLivePreview.AutoScrollPosition.X;
            float canvasMouseY = e.Y - pnlLivePreview.AutoScrollPosition.Y;

            if (canvasMouseX >= drawX && canvasMouseX <= drawX + drawW &&
                canvasMouseY >= drawY && canvasMouseY <= drawY + drawH)
            {
                isDraggingSignature = true;
                dragStartMousePos = e.Location;
                dragStartSigX = sigX;
                dragStartSigY = sigY;
                pnlLivePreview.Cursor = Cursors.SizeAll;
            }
        }

        private void PnlLivePreview_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!isDraggingSignature)
            {
                if (chkVisible.Checked)
                {
                    Rectangle rectSheet = GetSheetLayout();
                    int sheetX = rectSheet.X;
                    int sheetY = rectSheet.Y;
                    int sheetW = rectSheet.Width;
                    int sheetH = rectSheet.Height;

                    float pdfDocW = 600f;
                    float pdfDocH = 842f;

                    float scaleX = sheetW / pdfDocW;
                    float scaleY = sheetH / pdfDocH;

                    float sigX = (float)numX.Value;
                    float sigY = (float)numY.Value;
                    float sigW = (float)numWidth.Value;
                    float sigH = (float)numHeight.Value;

                    float drawW = sigW * scaleX;
                    float drawH = sigH * scaleY;
                    float drawX = sheetX + (sigX * scaleX);
                    float drawY = sheetY + sheetH - ((sigY + sigH) * scaleY);

                    float canvasMouseX = e.X - pnlLivePreview.AutoScrollPosition.X;
                    float canvasMouseY = e.Y - pnlLivePreview.AutoScrollPosition.Y;

                    if (canvasMouseX >= drawX && canvasMouseX <= drawX + drawW &&
                        canvasMouseY >= drawY && canvasMouseY <= drawY + drawH)
                    {
                        pnlLivePreview.Cursor = Cursors.SizeAll;
                    }
                    else
                    {
                        pnlLivePreview.Cursor = Cursors.Default;
                    }
                }
                return;
            }

            Rectangle rect = GetSheetLayout();
            int sW = rect.Width;
            int sH = rect.Height;

            float pW = _currentPageWidthPt > 0 ? _currentPageWidthPt : 600f;
            float pH = _currentPageHeightPt > 0 ? _currentPageHeightPt : 842f;

            float sX = sW / pW;
            float sY = sH / pH;

            float deltaX = (e.X - dragStartMousePos.X) / sX;
            float deltaY = -(e.Y - dragStartMousePos.Y) / sY;

            float newSigX = dragStartSigX + deltaX;
            float newSigY = dragStartSigY + deltaY;

            float maxSigX = pW - (float)numWidth.Value;
            float maxSigY = pH - (float)numHeight.Value;

            if (newSigX < 0) newSigX = 0;
            if (newSigX > maxSigX) newSigX = maxSigX;
            if (newSigY < 0) newSigY = 0;
            if (newSigY > maxSigY) newSigY = maxSigY;

            if (cmbPresetPosition.SelectedIndex != 5)
            {
                cmbPresetPosition.SelectedIndexChanged -= PresetPosition_Changed;
                cmbPresetPosition.SelectedIndex = 5; // Custom
                cmbPresetPosition.SelectedIndexChanged += PresetPosition_Changed;
            }

            numX.Value = (decimal)newSigX;
            numY.Value = (decimal)newSigY;
            pnlLivePreview.Invalidate();
        }

        private void PnlLivePreview_MouseUp(object? sender, MouseEventArgs e)
        {
            if (isDraggingSignature)
            {
                isDraggingSignature = false;
                pnlLivePreview.Cursor = Cursors.Default;
            }
        }

        private void BtnOK_Click(object? sender, EventArgs e)
        {
            if (rbCustomPage.Checked)
            {
                if (!ValidatePageRange(txtCustomPage.Text, out string error))
                {
                    MessageBox.Show("Please fix the page selection error: " + error, "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCustomPage.Focus();
                    return;
                }
            }

            if (chkVisible.Checked)
            {
                SignatureRenderMode activeMode = chkUseImage.Checked ? (SignatureRenderMode)cmbRenderMode.SelectedIndex : SignatureRenderMode.TextOnly;
                if (activeMode != SignatureRenderMode.ImageOnly)
                {
                    if (string.IsNullOrWhiteSpace(txtSignerName.Text))
                    {
                        MessageBox.Show("Please enter a Signer Name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtSignerName.Focus();
                        return;
                    }
                }
            }

            config.Visible = chkVisible.Checked;
            // Save user intent directly. Image-mode suppression is applied at render time
            // in both the live preview and PDFSigner, so the stored value reflects what the user chose.
            config.ShowValidityOverlay = chkShowValidity.Checked;
            config.ShowDate = chkShowTimestamp.Checked;
            Properties.Settings.Default.ShowSignatureTimestamp = chkShowTimestamp.Checked;
            config.OverlayStyle = cmbOverlayStyle.SelectedIndex == 0 ? OverlayStyle.DiagonalWatermark : OverlayStyle.StatusBadge;
            config.Reason = txtReason.Text;
            config.Location = txtLocation.Text;
            config.ContactInfo = txtContact.Text;
            config.X = (float)numX.Value;
            config.Y = (float)numY.Value;
            config.Width = (float)numWidth.Value;
            config.Height = (float)numHeight.Value;

            // Bind values back to Config Selection
            if (rbFirstPage.Checked) config.PageSelection = PageSelection.FirstPage;
            else if (rbLastPage.Checked) config.PageSelection = PageSelection.LastPage;
            else if (rbAllPages.Checked) config.PageSelection = PageSelection.AllPages;
            else if (rbCustomPage.Checked) config.PageSelection = PageSelection.CustomPages;

            config.CustomPageNumber = txtCustomPage.Text;

            config.UseHandwrittenSignatureImage = chkUseImage.Checked;
            // When image overlay is disabled, force TextOnly and clear the image path so no
            // stale settings can accidentally trigger image rendering in PDFSigner.
            if (chkUseImage.Checked)
            {
                config.RenderMode = (SignatureRenderMode)cmbRenderMode.SelectedIndex;
                config.HandwrittenSignatureImagePath = string.IsNullOrWhiteSpace(txtImagePath.Text) ? null : txtImagePath.Text;
            }
            else
            {
                config.RenderMode = SignatureRenderMode.TextOnly;
                config.HandwrittenSignatureImagePath = null;
            }

            config.UseCertificateHolderName = chkUseCertName.Checked;
            config.SignerName = txtSignerName.Text;

            System.Diagnostics.Debug.WriteLine($"Original ValidationStatus: {originalValidationStatus}");
            System.Diagnostics.Debug.WriteLine($"New ValidationStatus: {config.ValidationStatus}");
            if (config.ValidationStatus != originalValidationStatus)
            {
                System.Diagnostics.Debug.WriteLine("ValidationStatus changed during dialog save");
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        public SignatureConfig GetConfig()
        {
            return config;
        }

        private void UpdateSizeWarning()
        {
            if (lblWarning == null || numWidth == null || numHeight == null || cmbRenderMode == null)
                return;

            float w = (float)numWidth.Value;
            float h = (float)numHeight.Value;

            bool hasImg = chkUseImage.Checked && !string.IsNullOrWhiteSpace(txtImagePath.Text) && System.IO.File.Exists(txtImagePath.Text);
            SignatureRenderMode activeMode = hasImg ? (SignatureRenderMode)cmbRenderMode.SelectedIndex : SignatureRenderMode.TextOnly;

            // Compute actual required size using layout engine
            float reqW = 200f;
            float reqH = 100f;
            bool isTooSmall = false;
            string clipDetails = "";

            try
            {
                var fontRegular = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA);
                var fontBold = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA_BOLD);

                string previewSignerName = chkUseCertName.Checked 
                    ? (string.IsNullOrEmpty(certificateCN) ? "Girishkumar Vastrad" : certificateCN) 
                    : txtSignerName.Text;
                if (string.IsNullOrWhiteSpace(previewSignerName))
                {
                    previewSignerName = "Girishkumar Vastrad";
                }

                var layoutConfig = new SignatureConfig {
                    Width = w,
                    Height = h,
                    UseHandwrittenSignatureImage = chkUseImage.Checked,
                    RenderMode = activeMode,
                    ShowSignerName = config.ShowSignerName,
                    ShowDate = chkShowTimestamp.Checked,
                    ShowReason = config.ShowReason,
                    ShowLocation = config.ShowLocation,
                    ShowContact = config.ShowContact,
                    OverlayStyle = cmbOverlayStyle.SelectedIndex == 0 ? OverlayStyle.DiagonalWatermark : OverlayStyle.StatusBadge,
                    ValidationStatus = hasCertificate ? config.ValidationStatus : SignatureValidityStatus.Unknown
                };

                string dateTimeString = DateTime.Now.ToString("yyyy.MM.dd HH:mm:ss zzz");

                var layoutResult = SignatureLayoutEngine.CalculateLayout(
                    layoutConfig,
                    previewSignerName,
                    txtReason.Text,
                    txtLocation.Text,
                    txtContact.Text,
                    chkShowValidity.Checked,
                    dateTimeString,
                    fontRegular,
                    fontBold
                );

                reqW = layoutResult.TextWidth;
                reqH = layoutResult.RequiredHeight;

                if (activeMode == SignatureRenderMode.TextOnly)
                {
                    if (w < reqW || h < reqH)
                    {
                        isTooSmall = true;
                        clipDetails = $"Text requires at least {reqW:0}x{reqH:0} pt.";
                    }
                }
                else if (activeMode == SignatureRenderMode.ImageAndText)
                {
                    if (w < reqW + 80f || h < Math.Max(reqH, 80f))
                    {
                        isTooSmall = true;
                        clipDetails = $"Split layout requires at least {(reqW + 80f):0}x{Math.Max(reqH, 80f):0} pt.";
                    }
                }
                else
                {
                    if (w < 40f || h < 40f)
                    {
                        isTooSmall = true;
                        clipDetails = "Image requires at least 40x40 pt.";
                    }
                }
            }
            catch
            {
                if (activeMode == SignatureRenderMode.TextOnly && (w < 250f || h < 80f))
                {
                    isTooSmall = true;
                    clipDetails = "Requires at least 250x80 pt.";
                }
                else if (activeMode == SignatureRenderMode.ImageAndText && (w < 300f || h < 120f))
                {
                    isTooSmall = true;
                    clipDetails = "Requires at least 300x120 pt.";
                }
            }

            lblAvailableSize.Text = $"Avail: {(int)w}×{(int)h} pt";
            lblRequiredSize.Text = $"Req: {(int)reqW}×{(int)reqH} pt";

            if (isTooSmall)
            {
                lblFitStatus.Text = "Fit: ⚠ Tight";
                lblFitStatus.ForeColor = Color.FromArgb(220, 38, 38);
                lblWarning.Text = "⚠ Signature may be clipped";
                lblWarning.Visible = true;
                sizeWarningToolTip.SetToolTip(lblFitStatus, clipDetails);
                sizeWarningToolTip.SetToolTip(lblWarning, clipDetails);
            }
            else
            {
                lblFitStatus.Text = "Fit: ✓ Good";
                lblFitStatus.ForeColor = Color.FromArgb(22, 163, 74);
                lblWarning.Visible = false;
                sizeWarningToolTip.SetToolTip(lblFitStatus, "Signature details fit within the selected area.");
                sizeWarningToolTip.SetToolTip(lblWarning, "");
            }
        }

        private async void SignatureAppearanceForm_Load(object? sender, EventArgs e)
        {
            float dpiScale = this.DeviceDpi / 96f;
            
            // Set min sizes after form is fully loaded to prevent invalid layout boundaries exceptions
            splitMain.Panel1MinSize = (int)(350 * dpiScale);
            splitMain.Panel2MinSize = (int)(500 * dpiScale);

            LoadSplitterDistance();
            UpdateScrollBars();
            await LoadPreviewPdfAsync();
        }

        private async System.Threading.Tasks.Task LoadPreviewPdfAsync()
        {
            if (string.IsNullOrWhiteSpace(_previewPdfPath) || !System.IO.File.Exists(_previewPdfPath))
            {
                UpdatePageNavControls();
                pnlLivePreview.Invalidate();
                return;
            }

            _isLoadingPdf = true;
            _pdfLoadFailed = false;
            _pageRenderFailed = false;
            _previewErrorMessage = null;
            btnRetryPreview.Visible = false;
            pnlLivePreview.Invalidate();

            bool loaded = await _pdfRenderer.LoadAsync(_previewPdfPath);
            if (this.IsDisposed) return;

            _isLoadingPdf = false;
            if (!loaded)
            {
                _pdfLoadFailed = true;
                _previewErrorMessage = _pdfRenderer.LastError;
                ShowRetryButton();
                UpdatePageNavControls();
                pnlLivePreview.Invalidate();
                return;
            }

            _currentPageIndex = 0;
            await NavigateToPageAsync(0);
        }

        private async System.Threading.Tasks.Task NavigateToPageAsync(int pageIndex0Based)
        {
            if (!_pdfRenderer.IsLoaded) return;
            if (pageIndex0Based < 0 || pageIndex0Based >= _pdfRenderer.PageCount) return;

            _renderCts?.Cancel();
            _renderCts?.Dispose();
            _renderCts = new System.Threading.CancellationTokenSource();
            var ct = _renderCts.Token;

            _currentPageIndex = pageIndex0Based;
            _pageRenderFailed = false;
            _previewErrorMessage = null;
            btnRetryPreview.Visible = false;

            SizeF pagePt = _pdfRenderer.GetPageSizePoints(_currentPageIndex);
            _currentPageWidthPt = pagePt.Width > 0 ? pagePt.Width : 600f;
            _currentPageHeightPt = pagePt.Height > 0 ? pagePt.Height : 842f;

            UpdatePageNavControls();
            UpdateScrollBars();
            pnlLivePreview.Invalidate();

            int targetWidth = Math.Max(1000, pnlLivePreview.ClientSize.Width * 2);
            Bitmap? bmp = await _pdfRenderer.RenderPageAsync(_currentPageIndex, targetWidth, ct);
            if (this.IsDisposed || ct.IsCancellationRequested)
            {
                bmp?.Dispose();
                return;
            }

            var oldBmp = _currentPageBitmap;
            _currentPageBitmap = bmp;
            oldBmp?.Dispose();

            if (bmp == null)
            {
                _pageRenderFailed = true;
                _previewErrorMessage = _pdfRenderer.LastError;
                ShowRetryButton();
            }

            pnlLivePreview.Invalidate();
        }

        private void ShowRetryButton()
        {
            if (btnRetryPreview == null || pnlLivePreview == null) return;
            btnRetryPreview.Location = new Point(
                Math.Max(8, (pnlLivePreview.ClientSize.Width - btnRetryPreview.Width) / 2),
                Math.Max(8, pnlLivePreview.ClientSize.Height / 2 + 34));
            btnRetryPreview.Visible = true;
            btnRetryPreview.BringToFront();
        }

        private void UpdatePageNavControls()
        {
            if (lblPageNav == null || btnPrevPage == null || btnNextPage == null) return;
            if (!_pdfRenderer.IsLoaded)
            {
                lblPageNav.Text = "0 / 0";
                btnPrevPage.Enabled = false;
                btnNextPage.Enabled = false;
                return;
            }

            lblPageNav.Text = $"{_currentPageIndex + 1} / {_pdfRenderer.PageCount}";
            btnPrevPage.Enabled = _currentPageIndex > 0;
            btnNextPage.Enabled = _currentPageIndex < _pdfRenderer.PageCount - 1;
        }

        private void LoadSplitterDistance()
        {
            int minPanel1 = splitMain.Panel1MinSize;
            int minPanel2 = splitMain.Panel2MinSize;
            int totalWidth = splitMain.Width;
            if (totalWidth <= 0) totalWidth = this.ClientSize.Width;
            if (totalWidth <= 0) totalWidth = 1100;

            float dpiScale = this.DeviceDpi / 96f;
            int minVisibleChecksDist = (int)(540 * dpiScale);

            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\GlowDigit\PDFSigner"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppearanceSplitterDistance");
                        if (val is int dist)
                        {
                            int maxDist = totalWidth - minPanel2;
                            if (dist < minVisibleChecksDist) dist = minVisibleChecksDist;
                            if (dist < minPanel1) dist = minPanel1;
                            if (dist > maxDist) dist = maxDist;
                            if (dist >= minPanel1 && dist <= maxDist)
                            {
                                splitMain.SplitterDistance = dist;
                                return;
                            }
                        }
                    }
                }
            }
            catch { }

            // Default: ~50% of total width so all three horizontal checkboxes fit cleanly
            int calcDefault = Math.Max((int)(totalWidth * 0.50f), minVisibleChecksDist);
            if (calcDefault < minPanel1) calcDefault = minPanel1;
            int maxCalc = totalWidth - minPanel2;
            if (calcDefault > maxCalc) calcDefault = maxCalc;
            splitMain.SplitterDistance = calcDefault;
        }

        private void SaveSplitterDistance()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\GlowDigit\PDFSigner"))
                {
                    if (key != null)
                    {
                        key.SetValue("AppearanceSplitterDistance", splitMain.SplitterDistance);
                    }
                }
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveSplitterDistance();
            _renderCts?.Cancel();
            _renderCts?.Dispose();
            _renderCts = null;
            _currentPageBitmap?.Dispose();
            _currentPageBitmap = null;
            _pdfRenderer.Dispose();
            base.OnFormClosing(e);
        }

        private void UpdateScrollBars()
        {
            if (pnlLivePreview == null) return;

            float dpiScale = this.DeviceDpi / 96f;
            float margin = 12f * dpiScale;
            float aspect = (_currentPageWidthPt > 0 && _currentPageHeightPt > 0)
                ? (_currentPageHeightPt / _currentPageWidthPt)
                : 1.414f;

            float viewportW = pnlLivePreview.ClientSize.Width;
            float viewportH = pnlLivePreview.ClientSize.Height;

            float maxWidth = viewportW - 2f * margin;
            float maxHeight = viewportH - 2f * margin;

            if (maxWidth <= 0f) maxWidth = 10f;
            if (maxHeight <= 0f) maxHeight = 10f;

            float baseW = maxWidth;
            float baseH = baseW * aspect;
            if (baseH > maxHeight)
            {
                baseH = maxHeight;
                baseW = baseH / aspect;
            }

            int sheetW = (int)baseW;
            int sheetH = (int)baseH;
            if (zoomMode == "Value")
            {
                sheetW = (int)(baseW * zoomFactor);
                sheetH = (int)(baseH * zoomFactor);
            }

            int reqW = (int)(sheetW + 2 * margin);
            int reqH = (int)(sheetH + 2 * margin);

            Size newMinSize = new Size(reqW, reqH);
            if (pnlLivePreview.AutoScrollMinSize != newMinSize)
            {
                pnlLivePreview.AutoScrollMinSize = newMinSize;
            }
        }
    }
}

namespace GlowDigitTechnologiesPDFSigner.Properties
{
    internal class Settings
    {
        private static readonly Settings defaultInstance = new Settings();
        public static Settings Default => defaultInstance;
        
        public bool AdvancedDetailsExpanded
        {
            get => GetRegistryValue("AdvancedDetailsExpanded", false);
            set => SetRegistryValue("AdvancedDetailsExpanded", value);
        }
        
        public bool HandwrittenExpanded
        {
            get => GetRegistryValue("HandwrittenExpanded", false);
            set => SetRegistryValue("HandwrittenExpanded", value);
        }

        public bool ShowSignatureTimestamp
        {
            get => GetRegistryValue("ShowSignatureTimestamp", true);
            set => SetRegistryValue("ShowSignatureTimestamp", value);
        }
        
        private bool GetRegistryValue(string name, bool defaultValue)
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\GlowDigit\PDFSigner"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(name);
                        if (val is int i) return i != 0;
                        if (val is string s && bool.TryParse(s, out bool b)) return b;
                    }
                }
            }
            catch {}
            return defaultValue;
        }
        
        private void SetRegistryValue(string name, bool value)
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\GlowDigit\PDFSigner"))
                {
                    if (key != null)
                    {
                        key.SetValue(name, value ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
                    }
                }
            }
            catch {}
        }
    }
}
