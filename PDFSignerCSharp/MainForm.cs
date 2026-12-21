using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Collections.Generic;
using SysIO = System.IO;

namespace GlowDigitTechnologiesPDFSigner
{
    public partial class MainForm : Form
    {
        private CertificateManager certManager;
        private PDFSigner pdfSigner;
        private SignatureConfig signatureConfig;

        // UI Controls
        private TextBox txtSource = null!;
        private TextBox txtDestination = null!;
        private RadioButton rbSmartCard = null!;
        private RadioButton rbPFX = null!;
        private ComboBox cmbCertificate = null!;
        private Button btnRefreshCerts = null!;
        private TextBox txtPFXPath = null!;
        private TextBox txtPFXPassword = null!;
        private ToolStripStatusLabel lblLicenseStatus = null!;
        private ProgressBar progressBar = null!;
        private ToolStripStatusLabel lblStatus = null!;
        private Button btnShare = null!;

        // Modern UI layout controls
        private RadioButton rbSourceFile = null!;
        private RadioButton rbSourceFolder = null!;
        private CheckBox chkSameAsSource = null!;
        private Button btnBrowseDest = null!;
        private Button btnBrowsePFX = null!;
        private Panel pnlCertInfoCard = null!;
        private ListView lvwActivityLog = null!;

        // Redesigned dashboard and cert info controls
        private Label lblCertPlaceholder = null!;
        private Label lblDetailsHeaderTitle = null!;
        private TableLayoutPanel tlpCertInfo = null!;
        private Label lblCertNameVal = null!;
        private Label lblCertIssuedToVal = null!;
        private Label lblCertIssuedByVal = null!;
        private Label lblCertValidUntilVal = null!;
        private Label lblCertStatusVal = null!;
        
        private Label lblFilesProcessed = null!;
        private Label lblSuccessful = null!;
        private Label lblFailed = null!;
        private Label lblPercent = null!;

        // File sharing state tracking
        private string? lastSignedFilePath = null;

        // New Activity Log UI and status fields
        private Button lnkToggleLog = null!;
        private FlowLayoutPanel flpSummary = null!;
        private Label lblSummaryStatus = null!;
        private Label lblSummaryProcessed = null!;
        private Label lblSummarySuccess = null!;
        private Label lblSummaryFailed = null!;
        private Label lblSummaryDuration = null!;
        private Label lblSummaryProgress = null!;
        private Panel pnlLogContent = null!;
        private TextBox txtLogSearch = null!;
        private ComboBox cmbLogFilter = null!;
        private Panel pnlExecutionCard = null!;
        private TableLayoutPanel tlpExecutionCard = null!;
        private Panel pnlCanvas = null!;
        private TableLayoutPanel tlpMainCanvas = null!;

        
        private bool isLogExpanded = false;

        private class LogEntry
        {
            public string Message { get; set; } = "";
            public string Status { get; set; } = ""; // "info", "success", "warning", "error"
            public string Time { get; set; } = "";
        }
        private List<LogEntry> allLogEntries = new List<LogEntry>();

        private enum SigningState
        {
            Ready,
            Processing,
            Completed,
            Failed
        }
        private SigningState currentSigningState = SigningState.Ready;
        private System.Diagnostics.Stopwatch signingStopwatch = new System.Diagnostics.Stopwatch();
        private System.Windows.Forms.Timer durationTimer = null!;
        private int totalFilesCount = 0;
        private int processedFilesCount = 0;
        private int successfulFilesCount = 0;
        private int failedFilesCount = 0;
        private string currentSigningFileName = "";

        // Design System Colors (delegated to UITheme for consistency)

        public MainForm()
        {
            certManager = new CertificateManager();
            pdfSigner = new PDFSigner();
            signatureConfig = new SignatureConfig
            {
                ShowDate = Properties.Settings.Default.ShowSignatureTimestamp
            };
            
            durationTimer = new System.Windows.Forms.Timer();
            durationTimer.Interval = 1000;
            durationTimer.Tick += (s, e) => {
                UpdateSummaryStatusPanel();
            };
            
            InitializeComponent();
            LoadCertificates();
            UpdateLicenseStatus();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UITheme.StyleTitleBar(this);
        }

                private void InitializeComponent()
        {
            this.DoubleBuffered = true;
            this.SuspendLayout();

            float dpiScale = this.DeviceDpi / 96f;
            int browseBtnWidth = (int)(110 * dpiScale);
            int buttonWidth = (int)(190 * dpiScale);

            this.Text = "Sukirthi Technologies Bulk PDF Signer";
            this.Size = new Size((int)(850 * dpiScale), (int)(700 * dpiScale));
            this.MinimumSize = new Size((int)(820 * dpiScale), (int)(680 * dpiScale));
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            this.BackColor = UITheme.ColorBackground;
            
            // Set form icon
            try
            {
                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { /* Icon loading failed, use default */ }
            
            this.MainMenuStrip = CreateMenuBar();
            this.MainMenuStrip.BackColor = Color.White;
            this.Controls.Add(this.MainMenuStrip);

            // --- Footer / Status Row using StatusStrip ---
            StatusStrip statusStrip = new StatusStrip();
            statusStrip.BackColor = Color.White;
            statusStrip.Height = (int)(24 * dpiScale);
            statusStrip.Font = new Font("Segoe UI", 9F);
            statusStrip.ShowItemToolTips = true;
            statusStrip.Dock = DockStyle.Bottom;
            this.Controls.Add(statusStrip);

            lblLicenseStatus = new ToolStripStatusLabel();
            lblLicenseStatus.Text = "🔑 Licensed (364 days remaining)";
            lblLicenseStatus.ForeColor = UITheme.ColorSuccess;
            lblLicenseStatus.AutoSize = true;
            lblLicenseStatus.Spring = false;
            lblLicenseStatus.Margin = new Padding(10, 2, 10, 2);

            ToolStripStatusLabel lblSep1 = new ToolStripStatusLabel("│");
            lblSep1.ForeColor = UITheme.ColorBorder;

            lblStatus = new ToolStripStatusLabel();
            lblStatus.Text = "⚙️ Status: Ready";
            lblStatus.ForeColor = UITheme.ColorTextSecondary;
            lblStatus.AutoSize = true;
            lblStatus.Spring = false;
            lblStatus.Margin = new Padding(10, 2, 10, 2);

            ToolStripStatusLabel lblFooterCopyright = new ToolStripStatusLabel();
            lblFooterCopyright.Text = "Powered by Sukirthi Technologies";
            lblFooterCopyright.ForeColor = UITheme.ColorTextSecondary;
            lblFooterCopyright.AutoSize = true;
            lblFooterCopyright.Spring = false;
            lblFooterCopyright.Margin = new Padding(10, 2, 10, 2);

            ToolStripStatusLabel lblSep2 = new ToolStripStatusLabel("│");
            lblSep2.ForeColor = UITheme.ColorBorder;

            // Spacer to push copyright + version to the right
            ToolStripStatusLabel lblSpacer = new ToolStripStatusLabel();
            lblSpacer.Spring = true;
            lblSpacer.Text = "";

            ToolStripStatusLabel lblVersion = new ToolStripStatusLabel();
            lblVersion.Text = "Version 1.2.0";
            lblVersion.ForeColor = UITheme.ColorTextSecondary;
            lblVersion.AutoSize = true;
            lblVersion.Spring = false;
            lblVersion.Margin = new Padding(10, 2, 15, 2);

            statusStrip.Items.AddRange(new ToolStripItem[] { lblLicenseStatus, lblSep1, lblStatus, lblSpacer, lblFooterCopyright, lblSep2, lblVersion });

            // Root Panel container (compatibility wrapper, Dock = Fill)
            pnlCanvas = new Panel();
            pnlCanvas.SuspendLayout();
            pnlCanvas.Dock = DockStyle.Fill;
            pnlCanvas.AutoScroll = false;
            pnlCanvas.Padding = new Padding(0);
            pnlCanvas.Margin = new Padding(0);
            pnlCanvas.BackColor = UITheme.ColorBackground;
            this.Controls.Add(pnlCanvas);
            pnlCanvas.SendToBack();

            // Main Canvas TableLayoutPanel for responsive scaling (inside pnlCanvas)
            tlpMainCanvas = new TableLayoutPanel();
            tlpMainCanvas.SuspendLayout();
            tlpMainCanvas.Dock = DockStyle.Fill;
            tlpMainCanvas.Padding = new Padding(0, (int)(6 * dpiScale), 0, 0); // Top padding only
            tlpMainCanvas.Margin = new Padding(0);
            tlpMainCanvas.ColumnCount = 1;
            tlpMainCanvas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpMainCanvas.RowCount = 4;
            tlpMainCanvas.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(106 * dpiScale))); // Row 0: Source card row
            tlpMainCanvas.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(72 * dpiScale)));  // Row 1: Destination card row
            tlpMainCanvas.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(196 * dpiScale))); // Row 2: Certificate card row
            tlpMainCanvas.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));                   // Row 3: Operations card row (occupies remaining height)
            tlpMainCanvas.MinimumSize = new Size(780, (int)(500 * dpiScale));
            pnlCanvas.Controls.Add(tlpMainCanvas);

            // --- [1] Panel for Source Card ---
            Panel pnlSourceCard = new Panel();
            pnlSourceCard.SuspendLayout();
            pnlSourceCard.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlSourceCard.Height = (int)(98 * dpiScale);
            pnlSourceCard.Margin = new Padding((int)(12 * dpiScale), (int)(4 * dpiScale), (int)(12 * dpiScale), (int)(4 * dpiScale));
            UITheme.StyleCard(pnlSourceCard, 8);
            tlpMainCanvas.Controls.Add(pnlSourceCard, 0, 0);

            // Internal Layout for Source Card (Responsive TableLayoutPanel)
            TableLayoutPanel tlpSourceCard = new TableLayoutPanel();
            tlpSourceCard.Dock = DockStyle.Fill;
            // Scale top padding with DPI so content never clips against card border at any scale
            tlpSourceCard.Padding = new Padding(16, (int)(8 * dpiScale), 16, 4);
            tlpSourceCard.ColumnCount = 1;
            tlpSourceCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpSourceCard.RowCount = 3;
            tlpSourceCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(26 * dpiScale)));  // Row 0: Header (tall enough for 11pt Bold at any DPI)
            tlpSourceCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(32 * dpiScale)));  // Row 1: File Path Textbox + Browse Button
            tlpSourceCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // Row 2: Drag & Drop Panel (constrained)
            pnlSourceCard.Controls.Add(tlpSourceCard);

            // Header Row (title + radios)
            TableLayoutPanel tlpSourceHeaderRow = new TableLayoutPanel();
            tlpSourceHeaderRow.Dock = DockStyle.Fill;
            tlpSourceHeaderRow.Margin = new Padding(0);
            tlpSourceHeaderRow.ColumnCount = 2;
            tlpSourceHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpSourceHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpSourceHeaderRow.RowCount = 1;
            tlpSourceHeaderRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpSourceCard.Controls.Add(tlpSourceHeaderRow, 0, 0);

            Label lblSourceHeader = new Label();
            lblSourceHeader.Text = "1. Source PDF Files";
            lblSourceHeader.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            lblSourceHeader.ForeColor = UITheme.ColorAccent;
            lblSourceHeader.Margin = new Padding(0);
            lblSourceHeader.AutoSize = true;
            lblSourceHeader.Anchor = AnchorStyles.Left;
            lblSourceHeader.TextAlign = ContentAlignment.MiddleLeft;
            tlpSourceHeaderRow.Controls.Add(lblSourceHeader, 0, 0);

            FlowLayoutPanel flpSourceRadios = new FlowLayoutPanel();
            // Anchor Right+None centers vertically within the TLP cell
            flpSourceRadios.Anchor = AnchorStyles.Right;
            flpSourceRadios.Margin = new Padding(0);
            flpSourceRadios.FlowDirection = FlowDirection.LeftToRight;
            flpSourceRadios.WrapContents = false;
            flpSourceRadios.AutoSize = true;
            flpSourceRadios.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tlpSourceHeaderRow.Controls.Add(flpSourceRadios, 1, 0);

            rbSourceFile = new RadioButton();
            rbSourceFile.Text = "Single PDF File";
            rbSourceFile.Font = new Font("Segoe UI", 9F);
            rbSourceFile.Margin = new Padding(0, 0, 20, 0);
            rbSourceFile.AutoSize = true;
            rbSourceFile.Checked = true;
            rbSourceFile.CheckedChanged += SourceType_Changed;
            flpSourceRadios.Controls.Add(rbSourceFile);

            rbSourceFolder = new RadioButton();
            rbSourceFolder.Text = "PDF Folder";
            rbSourceFolder.Font = new Font("Segoe UI", 9F);
            rbSourceFolder.Margin = new Padding(0);
            rbSourceFolder.AutoSize = true;
            rbSourceFolder.CheckedChanged += SourceType_Changed;
            flpSourceRadios.Controls.Add(rbSourceFolder);

            TableLayoutPanel tlpSourceInput = new TableLayoutPanel();
            tlpSourceInput.Dock = DockStyle.Fill;
            tlpSourceInput.Margin = new Padding(0, 0, 0, 4);
            tlpSourceInput.ColumnCount = 2;
            tlpSourceInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpSourceInput.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, browseBtnWidth));
            tlpSourceInput.RowCount = 1;
            tlpSourceInput.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpSourceCard.Controls.Add(tlpSourceInput, 0, 1);

            Panel pnlSourcePathContainer = new Panel();
            pnlSourcePathContainer.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlSourcePathContainer.Height = (int)(28 * dpiScale);
            pnlSourcePathContainer.Margin = new Padding(0, 0, 15, 0);
            tlpSourceInput.Controls.Add(pnlSourcePathContainer, 0, 0);

            txtSource = new TextBox();
            txtSource.PlaceholderText = "Select a PDF file or folder to sign...";
            txtSource.Font = new Font("Segoe UI", 9F);
            pnlSourcePathContainer.Controls.Add(txtSource);
            UITheme.StyleTextBoxContainer(pnlSourcePathContainer, txtSource);

            Button btnBrowseSource = new Button();
            btnBrowseSource.Text = "📂 Browse...";
            btnBrowseSource.Anchor = AnchorStyles.Right;
            btnBrowseSource.Width = browseBtnWidth;
            btnBrowseSource.Height = (int)(30 * dpiScale);
            btnBrowseSource.Margin = new Padding(0);
            btnBrowseSource.Click += BrowseSourceGeneral_Click;
            UITheme.StyleSecondaryButton(btnBrowseSource);
            tlpSourceInput.Controls.Add(btnBrowseSource, 1, 0);

            // Modern Drag & Drop Panel (Compact Bar)
            Panel pnlDragDrop = new Panel();
            pnlDragDrop.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlDragDrop.Height = (int)(22 * dpiScale);
            pnlDragDrop.Margin = new Padding(0, 2, 0, 0);
            tlpSourceCard.Controls.Add(pnlDragDrop, 0, 2);
            pnlDragDrop.Resize += (s, e) => pnlDragDrop.Invalidate();

            Label lblDragDropInfo = new Label();
            lblDragDropInfo.Text = "☁️  Drag & drop PDF files or folders here to start signing";
            lblDragDropInfo.Font = new Font("Segoe UI", 9F);
            lblDragDropInfo.ForeColor = UITheme.ColorTextSecondary;
            lblDragDropInfo.Dock = DockStyle.Fill;
            lblDragDropInfo.TextAlign = ContentAlignment.MiddleCenter;
            pnlDragDrop.Controls.Add(lblDragDropInfo);

            pnlDragDrop.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = pnlDragDrop.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = UITheme.GetRoundedRectanglePath(rect, 6))
                {
                    using (var brush = new SolidBrush(Color.FromArgb(241, 245, 249)))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    using (var pen = new Pen(Color.FromArgb(148, 163, 184), 1))
                    {
                        pen.DashStyle = DashStyle.Dash;
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            };

            // Drag and Drop implementation
            DragEventHandler dragEnterHandler = (s, e) => {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    e.Effect = DragDropEffects.Copy;
                    pnlSourceCard.Tag = "dragging";
                    pnlSourceCard.Invalidate();
                }
            };
            DragEventHandler dragDropHandler = (s, e) => {
                pnlSourceCard.Tag = null;
                pnlSourceCard.Invalidate();
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    string path = files[0];
                    txtSource.Text = path;
                    if (SysIO.Directory.Exists(path))
                    {
                        rbSourceFolder.Checked = true;
                        AppendToLog($"Drag & Drop: Folder loaded: {path}");
                    }
                    else if (SysIO.File.Exists(path))
                    {
                        rbSourceFile.Checked = true;
                        AppendToLog($"Drag & Drop: File loaded: {path}");
                    }
                }
            };

            pnlSourceCard.AllowDrop = true;
            pnlSourceCard.DragEnter += dragEnterHandler;
            pnlSourceCard.DragLeave += (s, e) => { pnlSourceCard.Tag = null; pnlSourceCard.Invalidate(); };
            pnlSourceCard.DragDrop += dragDropHandler;

            pnlDragDrop.AllowDrop = true;
            pnlDragDrop.DragEnter += dragEnterHandler;
            pnlDragDrop.DragLeave += (s, e) => { pnlSourceCard.Tag = null; pnlSourceCard.Invalidate(); };
            pnlDragDrop.DragDrop += dragDropHandler;

            lblDragDropInfo.AllowDrop = true;
            lblDragDropInfo.DragEnter += dragEnterHandler;
            lblDragDropInfo.DragLeave += (s, e) => { pnlSourceCard.Tag = null; pnlSourceCard.Invalidate(); };
            lblDragDropInfo.DragDrop += dragDropHandler;

            pnlSourceCard.Resize += (s, e) => pnlSourceCard.Invalidate();
            pnlSourceCard.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = pnlSourceCard.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = UITheme.GetRoundedRectanglePath(rect, 8))
                {
                    using (var brush = new SolidBrush(UITheme.ColorCard))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    bool isDragging = pnlSourceCard.Tag as string == "dragging";
                    Color borderCol = isDragging ? UITheme.ColorAccent : UITheme.ColorBorder;
                    int width = isDragging ? 2 : 1;
                    using (var pen = new Pen(borderCol, width))
                    {
                        if (isDragging) pen.DashStyle = DashStyle.Dash;
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            };

            // --- [2] Panel for Destination Card ---
            Panel pnlDestCard = new Panel();
            pnlDestCard.SuspendLayout();
            pnlDestCard.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlDestCard.Height = (int)(66 * dpiScale);
            pnlDestCard.Margin = new Padding((int)(12 * dpiScale), (int)(4 * dpiScale), (int)(12 * dpiScale), (int)(4 * dpiScale));
            UITheme.StyleCard(pnlDestCard, 8);
            tlpMainCanvas.Controls.Add(pnlDestCard, 0, 1);

            // Internal Layout for Destination Card (Responsive TableLayoutPanel)
            TableLayoutPanel tlpDestCard = new TableLayoutPanel();
            tlpDestCard.Dock = DockStyle.Fill;
            tlpDestCard.Padding = new Padding(16, 4, 16, 4);
            tlpDestCard.ColumnCount = 1;
            tlpDestCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpDestCard.RowCount = 2;
            tlpDestCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(26 * dpiScale))); // Row 0: Header & Checkbox (tall enough for 11pt Bold at any DPI)
            tlpDestCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // Row 1: Input box + Browse
            pnlDestCard.Controls.Add(tlpDestCard);

            // Row 0: Header & Checkbox Row
            TableLayoutPanel tlpDestHeaderRow = new TableLayoutPanel();
            tlpDestHeaderRow.Dock = DockStyle.Fill;
            tlpDestHeaderRow.Margin = new Padding(0);
            tlpDestHeaderRow.ColumnCount = 2;
            tlpDestHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpDestHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpDestHeaderRow.RowCount = 1;
            tlpDestHeaderRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpDestCard.Controls.Add(tlpDestHeaderRow, 0, 0);

            Label lblDestHeader = new Label();
            lblDestHeader.Text = "2. Destination Folder";
            lblDestHeader.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            lblDestHeader.ForeColor = UITheme.ColorAccent;
            lblDestHeader.Margin = new Padding(0, 0, 20, 0);
            lblDestHeader.AutoSize = true;
            lblDestHeader.Anchor = AnchorStyles.Left;
            lblDestHeader.TextAlign = ContentAlignment.MiddleLeft;
            tlpDestHeaderRow.Controls.Add(lblDestHeader, 0, 0);

            chkSameAsSource = new CheckBox();
            chkSameAsSource.Text = "Save signed files in the same folder as source";
            chkSameAsSource.Font = new Font("Segoe UI", 9F);
            chkSameAsSource.Anchor = AnchorStyles.Right;
            chkSameAsSource.Margin = new Padding(0);
            chkSameAsSource.AutoSize = true;
            chkSameAsSource.Checked = true;
            chkSameAsSource.CheckedChanged += SameAsSource_Changed;
            tlpDestHeaderRow.Controls.Add(chkSameAsSource, 1, 0);

            TableLayoutPanel tlpDestInput = new TableLayoutPanel();
            tlpDestInput.Dock = DockStyle.Fill;
            tlpDestInput.Margin = new Padding(0);
            tlpDestInput.ColumnCount = 2;
            tlpDestInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpDestInput.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, browseBtnWidth));
            tlpDestInput.RowCount = 1;
            tlpDestInput.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpDestCard.Controls.Add(tlpDestInput, 0, 1);

            Panel pnlDestPathContainer = new Panel();
            pnlDestPathContainer.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlDestPathContainer.Height = (int)(28 * dpiScale);
            pnlDestPathContainer.Margin = new Padding(0, 0, 15, 0);
            pnlDestPathContainer.Enabled = false;
            tlpDestInput.Controls.Add(pnlDestPathContainer, 0, 0);

            txtDestination = new TextBox();
            txtDestination.PlaceholderText = "Select output directory...";
            txtDestination.Font = new Font("Segoe UI", 9F);
            pnlDestPathContainer.Controls.Add(txtDestination);
            UITheme.StyleTextBoxContainer(pnlDestPathContainer, txtDestination);

            btnBrowseDest = new Button();
            btnBrowseDest.Text = "📂 Browse...";
            btnBrowseDest.Anchor = AnchorStyles.Right;
            btnBrowseDest.Width = browseBtnWidth;
            btnBrowseDest.Height = (int)(30 * dpiScale);
            btnBrowseDest.Margin = new Padding(0);
            btnBrowseDest.Enabled = false;
            btnBrowseDest.Click += BrowseDestination_Click;
            UITheme.StyleSecondaryButton(btnBrowseDest);
            tlpDestInput.Controls.Add(btnBrowseDest, 1, 0);

            // --- [3] Panel for Certificate Card ---
            Panel pnlCertCard = new Panel();
            pnlCertCard.SuspendLayout();
            pnlCertCard.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlCertCard.Height = (int)(188 * dpiScale);
            pnlCertCard.Margin = new Padding((int)(12 * dpiScale), 4, (int)(12 * dpiScale), 4);
            UITheme.StyleCard(pnlCertCard, 8);
            tlpMainCanvas.Controls.Add(pnlCertCard, 0, 2);

            // Internal Layout for Certificate Card (Responsive TableLayoutPanel Stack)
            TableLayoutPanel tlpCertCard = new TableLayoutPanel();
            tlpCertCard.Dock = DockStyle.Fill;
            tlpCertCard.Padding = new Padding(16, 4, 16, 4);
            tlpCertCard.ColumnCount = 1;
            tlpCertCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpCertCard.RowCount = 7;
            tlpCertCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(26 * dpiScale))); // Row 0: Header (tall enough for 11pt Bold at any DPI)
            tlpCertCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(20 * dpiScale))); // Row 1: rbSmartCard
            tlpCertCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(30 * dpiScale))); // Row 2: tlpSmartCard
            tlpCertCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(20 * dpiScale))); // Row 3: rbPFX
            tlpCertCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(30 * dpiScale))); // Row 4: tlpPFXInput
            tlpCertCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Row 5: Certificate Details Card (fills remaining height)
            tlpCertCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(32 * dpiScale))); // Row 6: Action Buttons
            pnlCertCard.Controls.Add(tlpCertCard);

            Label lblCertTitle = new Label();
            lblCertTitle.Text = "3. Digital Certificate";
            lblCertTitle.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            lblCertTitle.ForeColor = UITheme.ColorAccent;
            lblCertTitle.Margin = new Padding(0);
            lblCertTitle.Dock = DockStyle.Fill;
            lblCertTitle.TextAlign = ContentAlignment.MiddleLeft;
            tlpCertCard.Controls.Add(lblCertTitle, 0, 0);

            rbSmartCard = new RadioButton();
            rbSmartCard.Text = "Smart Card / USB Token";
            rbSmartCard.Font = new Font("Segoe UI", 9F);
            rbSmartCard.Margin = new Padding(0, 2, 0, 2);
            rbSmartCard.AutoSize = true;
            rbSmartCard.Checked = true;
            rbSmartCard.CheckedChanged += CertificateType_Changed;
            tlpCertCard.Controls.Add(rbSmartCard, 0, 1);

            TableLayoutPanel tlpSmartCard = new TableLayoutPanel();
            tlpSmartCard.Dock = DockStyle.Fill;
            tlpSmartCard.Margin = new Padding(0, 0, 0, 4);
            tlpSmartCard.ColumnCount = 2;
            tlpSmartCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpSmartCard.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, browseBtnWidth));
            tlpSmartCard.RowCount = 1;
            tlpSmartCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpCertCard.Controls.Add(tlpSmartCard, 0, 2);

            Panel pnlCertSelectContainer = new Panel();
            pnlCertSelectContainer.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlCertSelectContainer.Height = (int)(26 * dpiScale);
            pnlCertSelectContainer.Margin = new Padding(0, 0, 15, 0);
            tlpSmartCard.Controls.Add(pnlCertSelectContainer, 0, 0);

            cmbCertificate = new ComboBox();
            cmbCertificate.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCertificate.Font = new Font("Segoe UI", 9F);
            cmbCertificate.SelectedIndexChanged += Certificate_Selected;
            pnlCertSelectContainer.Controls.Add(cmbCertificate);
            UITheme.StyleComboBoxContainer(pnlCertSelectContainer, cmbCertificate);

            btnRefreshCerts = new Button();
            btnRefreshCerts.Text = "🔄 Refresh";
            btnRefreshCerts.Anchor = AnchorStyles.Right;
            btnRefreshCerts.Width = browseBtnWidth;
            btnRefreshCerts.Height = (int)(28 * dpiScale);
            btnRefreshCerts.Margin = new Padding(0);
            btnRefreshCerts.Click += RefreshCertificates_Click;
            UITheme.StyleSecondaryButton(btnRefreshCerts);
            tlpSmartCard.Controls.Add(btnRefreshCerts, 1, 0);

            rbPFX = new RadioButton();
            rbPFX.Text = "PFX File";
            rbPFX.Font = new Font("Segoe UI", 9F);
            rbPFX.Margin = new Padding(0, 2, 0, 2);
            rbPFX.AutoSize = true;
            rbPFX.CheckedChanged += CertificateType_Changed;
            tlpCertCard.Controls.Add(rbPFX, 0, 3);

            TableLayoutPanel tlpPFXInput = new TableLayoutPanel();
            tlpPFXInput.Dock = DockStyle.Fill;
            tlpPFXInput.Margin = new Padding(0, 0, 0, 4);
            tlpPFXInput.ColumnCount = 3;
            tlpPFXInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
            tlpPFXInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            tlpPFXInput.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, browseBtnWidth));
            tlpPFXInput.RowCount = 1;
            tlpPFXInput.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpCertCard.Controls.Add(tlpPFXInput, 0, 4);

            Panel pnlPFXPathContainer = new Panel();
            pnlPFXPathContainer.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlPFXPathContainer.Height = (int)(26 * dpiScale);
            pnlPFXPathContainer.Margin = new Padding(0, 0, 15, 0);
            pnlPFXPathContainer.Enabled = false;
            tlpPFXInput.Controls.Add(pnlPFXPathContainer, 0, 0);

            txtPFXPath = new TextBox();
            txtPFXPath.PlaceholderText = "Select PFX Certificate File...";
            txtPFXPath.Font = new Font("Segoe UI", 9F);
            pnlPFXPathContainer.Controls.Add(txtPFXPath);
            UITheme.StyleTextBoxContainer(pnlPFXPathContainer, txtPFXPath);
            txtPFXPath.TextChanged += PFXData_Changed;

            Panel pnlPFXPasswordContainer = new Panel();
            pnlPFXPasswordContainer.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            pnlPFXPasswordContainer.Height = (int)(26 * dpiScale);
            pnlPFXPasswordContainer.Margin = new Padding(0, 0, 15, 0);
            pnlPFXPasswordContainer.Enabled = false;
            tlpPFXInput.Controls.Add(pnlPFXPasswordContainer, 1, 0);

            txtPFXPassword = new TextBox();
            txtPFXPassword.PasswordChar = '●';
            txtPFXPassword.PlaceholderText = "PFX Password";
            txtPFXPassword.Font = new Font("Segoe UI", 9F);
            pnlPFXPasswordContainer.Controls.Add(txtPFXPassword);
            UITheme.StyleTextBoxContainer(pnlPFXPasswordContainer, txtPFXPassword);
            txtPFXPassword.TextChanged += PFXData_Changed;

            btnBrowsePFX = new Button();
            btnBrowsePFX.Text = "📂 Browse PFX";
            btnBrowsePFX.Anchor = AnchorStyles.Right;
            btnBrowsePFX.Width = browseBtnWidth;
            btnBrowsePFX.Height = (int)(28 * dpiScale);
            btnBrowsePFX.Margin = new Padding(0);
            btnBrowsePFX.Enabled = false;
            btnBrowsePFX.Click += BrowsePFX_Click;
            UITheme.StyleSecondaryButton(btnBrowsePFX);
            tlpPFXInput.Controls.Add(btnBrowsePFX, 2, 0);

            // Certificate details sub-card with status indicators
            pnlCertInfoCard = new Panel();
            pnlCertInfoCard.Dock = DockStyle.Fill;
            pnlCertInfoCard.Margin = new Padding(0, 2, 0, 4);
            pnlCertInfoCard.Tag = "none";
            pnlCertInfoCard.Resize += (s, e) => pnlCertInfoCard.Invalidate();
            tlpCertCard.Controls.Add(pnlCertInfoCard, 0, 5);

            lblCertPlaceholder = new Label();
            lblCertPlaceholder.Text = "Please select a certificate to see details";
            lblCertPlaceholder.ForeColor = UITheme.ColorTextSecondary;
            lblCertPlaceholder.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            lblCertPlaceholder.Dock = DockStyle.Fill;
            lblCertPlaceholder.TextAlign = ContentAlignment.MiddleCenter;
            pnlCertInfoCard.Controls.Add(lblCertPlaceholder);

            // Table layout panel for detailed certificate info
            tlpCertInfo = new TableLayoutPanel();
            tlpCertInfo.Dock = DockStyle.Fill;
            tlpCertInfo.Padding = new Padding(15, 2, 15, 2);
            tlpCertInfo.ColumnCount = 2;
            tlpCertInfo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(45F * dpiScale)));
            tlpCertInfo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpCertInfo.RowCount = 1;
            tlpCertInfo.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpCertInfo.Visible = false;
            pnlCertInfoCard.Controls.Add(tlpCertInfo);

            Panel pnlCertBadge = new Panel();
            pnlCertBadge.Dock = DockStyle.Fill;
            tlpCertInfo.Controls.Add(pnlCertBadge, 0, 0);

            TableLayoutPanel tlpCertDetails = new TableLayoutPanel();
            tlpCertDetails.Dock = DockStyle.Fill;
            tlpCertDetails.ColumnCount = 2;
            tlpCertDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(130F * dpiScale)));
            tlpCertDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpCertDetails.RowCount = 6;
            tlpCertDetails.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 0: Title Header
            for (int i = 0; i < 5; i++)
            {
                tlpCertDetails.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
            }
            tlpCertInfo.Controls.Add(tlpCertDetails, 1, 0);

            // Add Details Header
            lblDetailsHeaderTitle = new Label();
            lblDetailsHeaderTitle.Text = "✓ Certificate Information";
            lblDetailsHeaderTitle.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            lblDetailsHeaderTitle.ForeColor = UITheme.ColorSuccess;
            lblDetailsHeaderTitle.Margin = new Padding(0, 0, 0, 2);
            lblDetailsHeaderTitle.AutoSize = true;
            tlpCertDetails.Controls.Add(lblDetailsHeaderTitle, 0, 0);
            tlpCertDetails.SetColumnSpan(lblDetailsHeaderTitle, 2);

            string[] keys = { "Certificate Name", "Issued To", "Issued By", "Valid Until", "Status" };
            Label[] keyLabels = new Label[5];
            Label[] valLabels = new Label[] {
                lblCertNameVal = new Label(),
                lblCertIssuedToVal = new Label(),
                lblCertIssuedByVal = new Label(),
                lblCertValidUntilVal = new Label(),
                lblCertStatusVal = new Label()
            };

            for (int i = 0; i < 5; i++)
            {
                keyLabels[i] = new Label();
                keyLabels[i].Text = keys[i] + ":";
                keyLabels[i].Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
                keyLabels[i].ForeColor = UITheme.ColorTextSecondary;
                keyLabels[i].Dock = DockStyle.Fill;
                keyLabels[i].TextAlign = ContentAlignment.MiddleLeft;
                keyLabels[i].Margin = new Padding(0, 1, 0, 1);
                keyLabels[i].AutoSize = true;

                valLabels[i].Text = "-";
                valLabels[i].Font = new Font("Segoe UI", 8F, FontStyle.Regular);
                valLabels[i].ForeColor = UITheme.ColorText;
                valLabels[i].Dock = DockStyle.Fill;
                valLabels[i].TextAlign = ContentAlignment.MiddleLeft;
                valLabels[i].Margin = new Padding(0, 1, 0, 1);
                valLabels[i].AutoEllipsis = true;
                valLabels[i].AutoSize = true;

                tlpCertDetails.Controls.Add(keyLabels[i], 0, i + 1);
                tlpCertDetails.Controls.Add(valLabels[i], 1, i + 1);
            }

            pnlCertBadge.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                string state = pnlCertInfoCard.Tag as string ?? "none";
                Color iconColor = UITheme.ColorTextSecondary;
                Color fillCol = Color.FromArgb(226, 232, 240);
                bool isSuccess = state == "valid";
                bool isError = state == "error";
                
                if (isSuccess)
                {
                    iconColor = UITheme.ColorSuccess;
                    fillCol = Color.FromArgb(220, 252, 231);
                }
                else if (isError)
                {
                    iconColor = UITheme.ColorError;
                    fillCol = Color.FromArgb(254, 226, 226);
                }

                int centerX = pnlCertBadge.Width / 2;
                int centerY = pnlCertBadge.Height / 2;
                int size = 28;
                Rectangle rect = new Rectangle(centerX - size/2, centerY - size/2, size, size);

                using (var brush = new SolidBrush(fillCol))
                {
                    e.Graphics.FillEllipse(brush, rect);
                }

                using (Pen pen = new Pen(iconColor, 2))
                {
                    if (isSuccess)
                    {
                        Point[] checkPoints = new Point[] {
                            new Point(rect.X + rect.Width * 3 / 10, rect.Y + rect.Height * 5 / 10),
                            new Point(rect.X + rect.Width * 45 / 100, rect.Y + rect.Height * 7 / 10),
                            new Point(rect.X + rect.Width * 7 / 10, rect.Y + rect.Height * 3 / 10)
                        };
                        e.Graphics.DrawLines(pen, checkPoints);
                    }
                    else if (isError)
                    {
                        e.Graphics.DrawLine(pen, rect.X + rect.Width * 3 / 10, rect.Y + rect.Height * 3 / 10, rect.Right - rect.Width * 3 / 10, rect.Bottom - rect.Height * 3 / 10);
                        e.Graphics.DrawLine(pen, rect.Right - rect.Width * 3 / 10, rect.Y + rect.Height * 3 / 10, rect.X + rect.Width * 3 / 10, rect.Bottom - rect.Height * 3 / 10);
                    }
                    else
                    {
                        using (var dotBrush = new SolidBrush(UITheme.ColorTextSecondary))
                        {
                            e.Graphics.FillEllipse(dotBrush, centerX - 1, centerY - 5, 2, 2);
                            e.Graphics.DrawLine(pen, centerX, centerY - 1, centerX, centerY + 5);
                        }
                    }
                }
            };

            pnlCertInfoCard.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                string state = pnlCertInfoCard.Tag as string ?? "none";
                Color bg = Color.FromArgb(248, 250, 252);
                Color border = Color.FromArgb(226, 232, 240);
                if (state == "valid")
                {
                    bg = UITheme.ColorSuccessBg;
                    border = UITheme.ColorSuccess;
                }
                else if (state == "error")
                {
                    bg = UITheme.ColorErrorBg;
                    border = UITheme.ColorError;
                }
                
                var rect = pnlCertInfoCard.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = UITheme.GetRoundedRectanglePath(rect, 8))
                {
                    using (var brush = new SolidBrush(bg))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    using (var pen = new Pen(border, 1))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            };

            // Cert Card Bottom Action Buttons
            TableLayoutPanel tlpCertActions = new TableLayoutPanel();
            tlpCertActions.Dock = DockStyle.Fill;
            tlpCertActions.Margin = new Padding(0, 2, 0, 0);
            tlpCertActions.Height = (int)(32 * dpiScale);
            tlpCertActions.ColumnCount = 2;
            tlpCertActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpCertActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpCertActions.RowCount = 1;
            tlpCertActions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpCertCard.Controls.Add(tlpCertActions, 0, 6);

            Button btnSigApp = new Button();
            btnSigApp.Text = "⚙ Signature Appearance";
            btnSigApp.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            btnSigApp.Height = (int)(28 * dpiScale);
            btnSigApp.Margin = new Padding(0, 0, 10, 0);
            btnSigApp.Click += SignatureAppearance_Click;
            UITheme.StyleTertiaryButton(btnSigApp);
            tlpCertActions.Controls.Add(btnSigApp, 0, 0);

            btnShare = new Button();
            btnShare.Text = "🔗 Share Signed PDF";
            btnShare.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            btnShare.Height = (int)(28 * dpiScale);
            btnShare.Margin = new Padding(10, 0, 0, 0);
            btnShare.Enabled = false;
            btnShare.Click += ShareSignedPDF_Click;
            UITheme.StyleTertiaryButton(btnShare);
            tlpCertActions.Controls.Add(btnShare, 1, 0);

            // --- [4] Panel for Operations Card ---
            pnlExecutionCard = new Panel();
            pnlExecutionCard.SuspendLayout();
            pnlExecutionCard.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            pnlExecutionCard.Margin = new Padding(0, 4, 0, (int)(10 * dpiScale));
            pnlExecutionCard.AutoSize = true;
            pnlExecutionCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            UITheme.StyleCard(pnlExecutionCard, 8);
            tlpMainCanvas.Controls.Add(pnlExecutionCard, 0, 3);

            // Internal Layout for Operations/Log Card (Responsive TableLayoutPanel)
            tlpExecutionCard = new TableLayoutPanel();
            tlpExecutionCard.Dock = DockStyle.Top;
            tlpExecutionCard.AutoSize = true;
            tlpExecutionCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tlpExecutionCard.Padding = new Padding(16, 8, 16, 8);
            tlpExecutionCard.ColumnCount = 1;
            tlpExecutionCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpExecutionCard.RowCount = 6;
            tlpExecutionCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(26 * dpiScale))); // Row 0: Header (tall enough for 11pt Bold at any DPI)
            tlpExecutionCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(42 * dpiScale))); // Row 1: Apply Digital Signature button
            tlpExecutionCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(54 * dpiScale))); // Row 2: Statistics cards (KPI Dashboard)
            tlpExecutionCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(20 * dpiScale))); // Row 3: Progress Bar
            tlpExecutionCard.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(32 * dpiScale))); // Row 4: View Activity Details row (includes bottom padding)
            tlpExecutionCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));                   // Row 5: Activity Details Content (collapsed by default)
            pnlExecutionCard.Controls.Add(tlpExecutionCard);

            Label lblExecutionHeader = new Label();
            lblExecutionHeader.Text = "4. Operations";
            lblExecutionHeader.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            lblExecutionHeader.ForeColor = UITheme.ColorAccent;
            lblExecutionHeader.Margin = new Padding(0);
            lblExecutionHeader.Dock = DockStyle.Fill;
            lblExecutionHeader.TextAlign = ContentAlignment.MiddleLeft;
            tlpExecutionCard.Controls.Add(lblExecutionHeader, 0, 0);

            Button btnSign = new Button();
            btnSign.Text = "Apply Digital Signature";
            btnSign.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            btnSign.Height = (int)(38 * dpiScale);
            btnSign.Margin = new Padding(0, 2, 0, 4);
            btnSign.Click += SignPDF_Click;
            UITheme.StylePrimaryButton(btnSign);
            btnSign.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            tlpExecutionCard.Controls.Add(btnSign, 0, 1);

            // Dashboard Grid
            TableLayoutPanel tlpDashboard = new TableLayoutPanel();
            tlpDashboard.Dock = DockStyle.Fill;
            tlpDashboard.Margin = new Padding(0, 2, 0, 2);
            tlpDashboard.Height = (int)(50 * dpiScale);
            tlpDashboard.ColumnCount = 3;
            tlpDashboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tlpDashboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tlpDashboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            tlpDashboard.RowCount = 1;
            tlpDashboard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpExecutionCard.Controls.Add(tlpDashboard, 0, 2);

            Panel CreateStatCard(string title, Label valLabel, Color valColor, string iconType)
            {
                Panel card = new Panel();
                card.Dock = DockStyle.Fill;
                card.Margin = new Padding(4, 0, 4, 0);
                card.BackColor = Color.FromArgb(248, 250, 252);
                card.Height = (int)(50 * dpiScale);

                TableLayoutPanel tlpLayout = new TableLayoutPanel();
                tlpLayout.Dock = DockStyle.Fill;
                tlpLayout.Padding = new Padding(8, 2, 8, 2);
                tlpLayout.ColumnCount = 2;
                tlpLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(30F * dpiScale)));
                tlpLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                tlpLayout.RowCount = 1;
                tlpLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                card.Controls.Add(tlpLayout);

                Panel iconPanel = new Panel();
                iconPanel.Dock = DockStyle.Fill;
                tlpLayout.Controls.Add(iconPanel, 0, 0);

                TableLayoutPanel tlpText = new TableLayoutPanel();
                tlpText.Dock = DockStyle.Fill;
                tlpText.Margin = new Padding(0);
                tlpText.Padding = new Padding(0);
                tlpText.RowCount = 2;
                tlpText.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)(12F * dpiScale)));
                tlpText.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                tlpLayout.Controls.Add(tlpText, 1, 0);

                Label titleLabel = new Label();
                titleLabel.Text = title;
                titleLabel.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                titleLabel.ForeColor = UITheme.ColorTextSecondary;
                titleLabel.Margin = new Padding(0);
                titleLabel.Padding = new Padding(0);
                titleLabel.Dock = DockStyle.Fill;
                titleLabel.TextAlign = ContentAlignment.BottomLeft;
                titleLabel.AutoSize = true;
                tlpText.Controls.Add(titleLabel, 0, 0);

                valLabel.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
                valLabel.ForeColor = valColor;
                valLabel.Margin = new Padding(0);
                valLabel.Padding = new Padding(0);
                valLabel.Dock = DockStyle.Fill;
                valLabel.TextAlign = ContentAlignment.MiddleLeft;
                valLabel.AutoSize = true;
                tlpText.Controls.Add(valLabel, 0, 1);

                iconPanel.Paint += (s, e) => {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    int cx = iconPanel.Width / 2;
                    int cy = iconPanel.Height / 2;
                    int size = 18;
                    Rectangle rect = new Rectangle(cx - size/2, cy - size/2, size, size);

                    Color fill = Color.FromArgb(226, 232, 240);
                    Color stroke = UITheme.ColorTextSecondary;

                    if (iconType == "processed")
                    {
                        fill = Color.FromArgb(219, 234, 254);
                        stroke = UITheme.ColorAccent;
                    }
                    else if (iconType == "success")
                    {
                        fill = Color.FromArgb(220, 252, 231);
                        stroke = UITheme.ColorSuccess;
                    }
                    else if (iconType == "failed")
                    {
                        fill = Color.FromArgb(254, 226, 226);
                        stroke = UITheme.ColorError;
                    }

                    using (var brush = new SolidBrush(fill))
                    {
                        e.Graphics.FillEllipse(brush, rect);
                    }

                    using (var pen = new Pen(stroke, 2))
                    {
                        if (iconType == "processed")
                        {
                            int w = 8;
                            int h = 11;
                            e.Graphics.DrawRectangle(pen, cx - w/2, cy - h/2, w, h);
                            e.Graphics.DrawLine(pen, cx - w/2 + 2, cy - h/2 + 3, cx + w/2 - 2, cy - h/2 + 3);
                            e.Graphics.DrawLine(pen, cx - w/2 + 2, cy - h/2 + 5, cx + w/2 - 2, cy - h/2 + 5);
                            e.Graphics.DrawLine(pen, cx - w/2 + 2, cy - h/2 + 8, cx + w/2 - 2, cy - h/2 + 8);
                        }
                        else if (iconType == "success")
                        {
                            Point[] pts = new Point[] {
                                new Point(cx - 5, cy),
                                new Point(cx - 1, cy + 3),
                                new Point(cx + 5, cy - 3)
                            };
                            e.Graphics.DrawLines(pen, pts);
                        }
                        else if (iconType == "failed")
                        {
                            e.Graphics.DrawLine(pen, cx - 3, cy - 3, cx + 3, cy + 3);
                            e.Graphics.DrawLine(pen, cx + 3, cy - 3, cx - 3, cy + 3);
                        }
                    }
                };

                card.Resize += (s, e) => card.Invalidate();
                card.Paint += (s, e) => {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    var rect = card.ClientRectangle;
                    rect.Width -= 1; rect.Height -= 1;
                    using (var path = UITheme.GetRoundedRectanglePath(rect, 6))
                    {
                        using (var pen = new Pen(UITheme.ColorBorder, 1))
                            e.Graphics.DrawPath(pen, path);
                    }
                };
                return card;
            }

            lblFilesProcessed = new Label();
            lblFilesProcessed.Text = "0/0";
            Panel pnlProcessed = CreateStatCard("Files Processed", lblFilesProcessed, UITheme.ColorText, "processed");
            tlpDashboard.Controls.Add(pnlProcessed, 0, 0);

            lblSuccessful = new Label();
            lblSuccessful.Text = "0";
            Panel pnlSuccess = CreateStatCard("Successful", lblSuccessful, UITheme.ColorSuccess, "success");
            tlpDashboard.Controls.Add(pnlSuccess, 1, 0);

            lblFailed = new Label();
            lblFailed.Text = "0";
            Panel pnlFailedCard = CreateStatCard("Failed", lblFailed, UITheme.ColorError, "failed");
            tlpDashboard.Controls.Add(pnlFailedCard, 2, 0);

            TableLayoutPanel tlpProgress = new TableLayoutPanel();
            tlpProgress.Dock = DockStyle.Fill;
            tlpProgress.Margin = new Padding(0, 2, 0, 2);
            tlpProgress.Height = (int)(16 * dpiScale);
            tlpProgress.ColumnCount = 2;
            tlpProgress.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpProgress.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(50F * dpiScale)));
            tlpProgress.RowCount = 1;
            tlpProgress.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpExecutionCard.Controls.Add(tlpProgress, 0, 3);

            progressBar = new ProgressBar();
            progressBar.Dock = DockStyle.Fill;
            progressBar.Height = (int)(16 * dpiScale);
            progressBar.Style = ProgressBarStyle.Continuous;
            tlpProgress.Controls.Add(progressBar, 0, 0);

            lblPercent = new Label();
            lblPercent.Text = "0%";
            lblPercent.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            lblPercent.ForeColor = UITheme.ColorTextSecondary;
            lblPercent.Dock = DockStyle.Fill;
            lblPercent.TextAlign = ContentAlignment.MiddleRight;
            tlpProgress.Controls.Add(lblPercent, 1, 0);

            // Log Header Panel (holds toggle button & summary stats flow panel as TableLayoutPanel to prevent overlap)
            TableLayoutPanel pnlLogHeader = new TableLayoutPanel();
            pnlLogHeader.Dock = DockStyle.Fill;
            pnlLogHeader.Margin = new Padding(0);
            pnlLogHeader.Height = (int)(32 * dpiScale);
            pnlLogHeader.Padding = new Padding(0, 0, 0, (int)(4 * dpiScale)); // 4 * dpiScale bottom padding to prevent clipping
            pnlLogHeader.ColumnCount = 2;
            pnlLogHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(150 * dpiScale)));
            pnlLogHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pnlLogHeader.RowCount = 1;
            pnlLogHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpExecutionCard.Controls.Add(pnlLogHeader, 0, 4);

            lnkToggleLog = new Button();
            lnkToggleLog.Text = "▶ View Activity Details";
            lnkToggleLog.FlatStyle = FlatStyle.Flat;
            lnkToggleLog.FlatAppearance.BorderSize = 0;
            lnkToggleLog.FlatAppearance.MouseOverBackColor = Color.Transparent;
            lnkToggleLog.FlatAppearance.MouseDownBackColor = Color.Transparent;
            lnkToggleLog.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            lnkToggleLog.ForeColor = UITheme.ColorAccent;
            lnkToggleLog.TextAlign = ContentAlignment.MiddleLeft;
            lnkToggleLog.Dock = DockStyle.Fill;
            lnkToggleLog.Cursor = Cursors.Hand;
            lnkToggleLog.Margin = new Padding(0);
            lnkToggleLog.Click += (s, e) => SetLogExpanded(!isLogExpanded);
            pnlLogHeader.Controls.Add(lnkToggleLog, 0, 0);

            // FlowLayoutPanel for Horizontal Summary Status next to the toggle button
            flpSummary = new FlowLayoutPanel();
            flpSummary.Dock = DockStyle.Fill;
            flpSummary.FlowDirection = FlowDirection.LeftToRight;
            flpSummary.WrapContents = false; // Prevent wrapping
            flpSummary.Margin = new Padding(0);
            flpSummary.Padding = new Padding(0, 4, 0, 0); // Removed left padding as it is in a separate column
            pnlLogHeader.Controls.Add(flpSummary, 1, 0);

            lblSummaryStatus = new Label { Text = "Status: Ready", Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold), ForeColor = UITheme.ColorTextSecondary, AutoSize = true, Margin = new Padding(0, 0, 15, 0) };
            lblSummaryProcessed = new Label { Text = "Files Processed: 0", Font = new Font("Segoe UI", 9F), ForeColor = UITheme.ColorTextSecondary, AutoSize = true, Margin = new Padding(0, 0, 15, 0) };
            lblSummarySuccess = new Label { Text = "Successful: 0", Font = new Font("Segoe UI", 9F), ForeColor = UITheme.ColorSuccess, AutoSize = true, Margin = new Padding(0, 0, 15, 0) };
            lblSummaryFailed = new Label { Text = "Failed: 0", Font = new Font("Segoe UI", 9F), ForeColor = UITheme.ColorError, AutoSize = true, Margin = new Padding(0, 0, 15, 0) };
            lblSummaryDuration = new Label { Text = "Duration: 0 sec", Font = new Font("Segoe UI", 9F), ForeColor = UITheme.ColorTextSecondary, AutoSize = true, Margin = new Padding(0, 0, 0, 0) };
            
            lblSummaryProgress = new Label { Text = "", Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold), ForeColor = UITheme.ColorAccent, AutoSize = true, Margin = new Padding(0) };
            lblSummaryProgress.Visible = false;

            flpSummary.Controls.Add(lblSummaryStatus);
            flpSummary.Controls.Add(lblSummaryProcessed);
            flpSummary.Controls.Add(lblSummarySuccess);
            flpSummary.Controls.Add(lblSummaryFailed);
            flpSummary.Controls.Add(lblSummaryDuration);
            flpSummary.Controls.Add(lblSummaryProgress);

            // Collapsible Log Content panel (initially invisible)
            pnlLogContent = new Panel();
            pnlLogContent.Dock = DockStyle.Fill;
            pnlLogContent.Margin = new Padding(0, 4, 0, 0);
            pnlLogContent.Visible = false;
            tlpExecutionCard.Controls.Add(pnlLogContent, 0, 5);

            // Toolbar panel inside collapsible content
            Panel pnlLogToolbar = new Panel();
            pnlLogToolbar.Dock = DockStyle.Top;
            pnlLogToolbar.Height = (int)(28 * dpiScale);
            pnlLogToolbar.Margin = new Padding(0, 0, 0, 4);
            pnlLogContent.Controls.Add(pnlLogToolbar);

            FlowLayoutPanel flpToolbarLeft = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
            pnlLogToolbar.Controls.Add(flpToolbarLeft);

            FlowLayoutPanel flpToolbarRight = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
            pnlLogToolbar.Controls.Add(flpToolbarRight);

            // Search logs box
            Panel pnlSearchContainer = new Panel { Width = (int)(150 * dpiScale), Height = (int)(24 * dpiScale), Margin = new Padding(0, 0, 10, 0) };
            txtLogSearch = new TextBox { PlaceholderText = "Search logs...", Font = new Font("Segoe UI", 8.5F) };
            txtLogSearch.TextChanged += (s, e) => UpdateLogView();
            pnlSearchContainer.Controls.Add(txtLogSearch);
            UITheme.StyleTextBoxContainer(pnlSearchContainer, txtLogSearch);
            flpToolbarLeft.Controls.Add(pnlSearchContainer);

            // Log filter dropdown
            Panel pnlFilterContainer = new Panel { Width = (int)(100 * dpiScale), Height = (int)(24 * dpiScale), Margin = new Padding(0) };
            cmbLogFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) };
            cmbLogFilter.Items.AddRange(new object[] { "All", "Info", "Success", "Warning", "Error" });
            cmbLogFilter.SelectedIndex = 0;
            cmbLogFilter.SelectedIndexChanged += (s, e) => UpdateLogView();
            pnlFilterContainer.Controls.Add(cmbLogFilter);
            UITheme.StyleComboBoxContainer(pnlFilterContainer, cmbLogFilter);
            flpToolbarLeft.Controls.Add(pnlFilterContainer);

            // Action buttons
            Button btnCopyLog = new Button { Text = "Copy Log", Height = (int)(24 * dpiScale), AutoSize = true, Margin = new Padding(0, 0, 5, 0) };
            UITheme.StyleSecondaryButton(btnCopyLog);
            btnCopyLog.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
            btnCopyLog.Click += (s, e) => CopyLogText();
            flpToolbarRight.Controls.Add(btnCopyLog);

            Button btnSaveLog = new Button { Text = "Save Log", Height = (int)(24 * dpiScale), AutoSize = true, Margin = new Padding(0, 0, 5, 0) };
            UITheme.StyleSecondaryButton(btnSaveLog);
            btnSaveLog.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
            btnSaveLog.Click += (s, e) => SaveLogToFile();
            flpToolbarRight.Controls.Add(btnSaveLog);

            Button btnClearView = new Button { Text = "Clear View", Height = (int)(24 * dpiScale), AutoSize = true, Margin = new Padding(0) };
            UITheme.StyleTertiaryButton(btnClearView);
            btnClearView.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
            btnClearView.Click += (s, e) => ClearLogView();
            flpToolbarRight.Controls.Add(btnClearView);

            // Log container for ListView
            Panel pnlLogListContainer = new Panel();
            pnlLogListContainer.Dock = DockStyle.Fill;
            pnlLogListContainer.Margin = new Padding(0, 4, 0, 0);
            pnlLogContent.Controls.Add(pnlLogListContainer);
            pnlLogListContainer.BringToFront(); // place it below the toolbar

            lvwActivityLog = new ListView();
            lvwActivityLog.View = View.Details;
            lvwActivityLog.FullRowSelect = true;
            lvwActivityLog.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            lvwActivityLog.BorderStyle = BorderStyle.None;
            lvwActivityLog.Font = new Font("Segoe UI", 9F);
            lvwActivityLog.BackColor = Color.White;
            lvwActivityLog.Dock = DockStyle.Fill;
            lvwActivityLog.Columns.Add("Time", (int)(90 * dpiScale));
            lvwActivityLog.Columns.Add("Status", (int)(100 * dpiScale));
            lvwActivityLog.Columns.Add("Message", (int)(800 * dpiScale));
            pnlLogListContainer.Controls.Add(lvwActivityLog);

            // Double buffering to prevent ListView flicker
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(lvwActivityLog, true);

            lvwActivityLog.OwnerDraw = true;
            lvwActivityLog.DrawColumnHeader += (s, e) => {
                e.DrawBackground();
                using (var brush = new SolidBrush(UITheme.ColorTextSecondary))
                {
                    e.Graphics.DrawString(e.Header.Text, new Font("Segoe UI Semibold", 9F, FontStyle.Bold), brush, e.Bounds.X + 8, e.Bounds.Y + 4);
                }
            };
            lvwActivityLog.DrawSubItem += (s, e) => {
                // Alternating row colors
                Color rowBg = e.ItemIndex % 2 == 0 ? Color.White : Color.FromArgb(248, 250, 252);
                if (e.Item.Selected)
                {
                    rowBg = Color.FromArgb(232, 243, 255); // Highlight selected
                }
                
                using (var bgBrush = new SolidBrush(rowBg))
                {
                    e.Graphics.FillRectangle(bgBrush, e.Bounds);
                }

                if (e.ColumnIndex == 0) // Time
                {
                    TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.Item.Font, e.Bounds, UITheme.ColorTextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                }
                else if (e.ColumnIndex == 1) // Status (Icon + Text)
                {
                    string status = e.Item.Tag as string ?? "info";
                    Color iconCol = UITheme.ColorAccent;
                    if (status == "success") iconCol = UITheme.ColorSuccess;
                    else if (status == "error") iconCol = UITheme.ColorError;
                    else if (status == "warning") iconCol = UITheme.ColorWarning;
                    
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    
                    int iconSize = 12;
                    int ix = e.Bounds.X + 8;
                    int iy = e.Bounds.Y + (e.Bounds.Height - iconSize) / 2;

                    if (status == "success")
                    {
                        // Green Check
                        using (var pen = new Pen(iconCol, 2))
                        {
                            e.Graphics.DrawLine(pen, ix + 2, iy + 6, ix + 5, iy + 9);
                            e.Graphics.DrawLine(pen, ix + 5, iy + 9, ix + 10, iy + 3);
                        }
                    }
                    else if (status == "error")
                    {
                        // Red Cross
                        using (var pen = new Pen(iconCol, 2))
                        {
                            e.Graphics.DrawLine(pen, ix + 2, iy + 2, ix + 10, iy + 10);
                            e.Graphics.DrawLine(pen, ix + 10, iy + 2, ix + 2, iy + 10);
                        }
                    }
                    else if (status == "warning")
                    {
                        // Yellow Warning Triangle
                        PointF[] triangle = {
                            new PointF(ix + 6, iy),
                            new PointF(ix, iy + 11),
                            new PointF(ix + 12, iy + 11)
                        };
                        using (var brush = new SolidBrush(iconCol))
                        {
                            e.Graphics.FillPolygon(brush, triangle);
                        }
                        // Draw warning symbol exclamation point (tiny vertical line and dot in white)
                        using (var pen = new Pen(Color.White, 1))
                        {
                            e.Graphics.DrawLine(pen, ix + 6, iy + 3, ix + 6, iy + 7);
                            e.Graphics.DrawLine(pen, ix + 6, iy + 9, ix + 6, iy + 10);
                        }
                    }
                    else // info
                    {
                        // Blue info circle
                        using (var brush = new SolidBrush(iconCol))
                        {
                            e.Graphics.FillEllipse(brush, ix, iy, iconSize, iconSize);
                        }
                        // Draw 'i' inside the circle
                        using (var font = new Font("Segoe UI", 7F, FontStyle.Bold))
                        {
                            TextRenderer.DrawText(e.Graphics, "i", font, new Rectangle(ix, iy - 1, iconSize, iconSize), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                        }
                    }

                    // Draw status text next to icon
                    Rectangle textRect = new Rectangle(e.Bounds.X + 26, e.Bounds.Y, e.Bounds.Width - 26, e.Bounds.Height);
                    TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.Item.Font, textRect, iconCol, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                }
                else // Message
                {
                    TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.Item.Font, e.Bounds, UITheme.ColorText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                }
            };

            lvwActivityLog.Paint += (s, e) => {
                if (lvwActivityLog.Items.Count == 0)
                {
                    var font = new Font("Segoe UI", 9.5F, FontStyle.Italic);
                    string placeholder = "Signing activity log will appear here...";
                    TextRenderer.DrawText(e.Graphics, placeholder, font, lvwActivityLog.ClientRectangle, UITheme.ColorTextSecondary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };

            pnlLogListContainer.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = pnlLogListContainer.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = UITheme.GetRoundedRectanglePath(rect, 4))
                {
                    using (var brush = new SolidBrush(Color.White))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    using (var pen = new Pen(UITheme.ColorBorder, 1))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            };

            this.Shown += MainForm_Shown;

            pnlExecutionCard.ResumeLayout(true);
            pnlCertCard.ResumeLayout(true);
            pnlDestCard.ResumeLayout(true);
            pnlSourceCard.ResumeLayout(true);
            tlpMainCanvas.ResumeLayout(true);
            pnlCanvas.ResumeLayout(true);
            this.ResumeLayout(true);
            this.PerformLayout();
        }

        private void MainForm_Shown(object? sender, EventArgs e)
        {
            BeginInvoke(new Action(() =>
            {
                SuspendLayout();
                pnlCanvas?.PerformLayout();
                tlpMainCanvas?.PerformLayout();
                PerformLayout();
                ResumeLayout(true);
            }));
        }

private void SourceType_Changed(object? sender, EventArgs e)
        {
            if (txtSource == null) return;
            txtSource.Text = "";
            AppendToLog(rbSourceFile.Checked ? "Source mode changed to: Single File" : "Source mode changed to: PDF Folder");
        }

        private void BrowseSourceGeneral_Click(object? sender, EventArgs e)
        {
            if (rbSourceFile.Checked)
            {
                BrowseSource_Click(sender, e);
            }
            else
            {
                BrowseSourceFolder_Click(sender, e);
            }
        }

        private void SameAsSource_Changed(object? sender, EventArgs e)
        {
            if (txtDestination == null || btnBrowseDest == null) return;
            bool useSourceDir = chkSameAsSource.Checked;
            
            var pnlDestContainer = txtDestination.Parent as Panel;
            if (pnlDestContainer != null) pnlDestContainer.Enabled = !useSourceDir;
            btnBrowseDest.Enabled = !useSourceDir;

            if (useSourceDir)
            {
                txtDestination.Text = "";
                AppendToLog("Output directory configured: Same as source folder");
            }
            else
            {
                AppendToLog("Output directory configured: Custom folder path");
            }
        }

        private void AppendToLog(string msg)
        {
            if (lvwActivityLog == null) return;
            
            string status = "info";
            string lower = msg.ToLowerInvariant();
            if (lower.Contains("successfully") || lower.Contains("success") || lower.Contains("signed:"))
                status = "success";
            else if (lower.Contains("failed") || lower.Contains("error") || lower.Contains("critical"))
                status = "error";
            else if (lower.Contains("warning"))
                status = "warning";

            if (lvwActivityLog.InvokeRequired)
            {
                lvwActivityLog.Invoke((MethodInvoker)delegate {
                    AddLogItem(msg, status);
                });
            }
            else
            {
                AddLogItem(msg, status);
            }
        }

        private void AddLogItem(string msg, string status)
        {
            var entry = new LogEntry
            {
                Message = msg,
                Status = status,
                Time = DateTime.Now.ToString("HH:mm:ss")
            };
            allLogEntries.Add(entry);
            UpdateLogView();
        }

        private void UpdateLogView()
        {
            if (lvwActivityLog == null) return;

            lvwActivityLog.BeginUpdate();
            lvwActivityLog.Items.Clear();

            string filter = cmbLogFilter.SelectedItem?.ToString() ?? "All";
            string search = txtLogSearch.Text.Trim().ToLowerInvariant();

            foreach (var entry in allLogEntries)
            {
                // Filter by status
                if (filter != "All")
                {
                    if (string.Equals(filter, "Info", StringComparison.OrdinalIgnoreCase) && entry.Status != "info") continue;
                    if (string.Equals(filter, "Success", StringComparison.OrdinalIgnoreCase) && entry.Status != "success") continue;
                    if (string.Equals(filter, "Warning", StringComparison.OrdinalIgnoreCase) && entry.Status != "warning") continue;
                    if (string.Equals(filter, "Error", StringComparison.OrdinalIgnoreCase) && entry.Status != "error") continue;
                }

                // Filter by search text
                if (!string.IsNullOrEmpty(search))
                {
                    if (!entry.Message.ToLowerInvariant().Contains(search) &&
                        !entry.Status.ToLowerInvariant().Contains(search) &&
                        !entry.Time.Contains(search))
                    {
                        continue;
                    }
                }

                ListViewItem item = new ListViewItem(entry.Time);
                item.Tag = entry.Status;
                item.SubItems.Add(entry.Status.ToUpperInvariant());
                item.SubItems.Add(entry.Message);
                lvwActivityLog.Items.Add(item);
            }

            lvwActivityLog.EndUpdate();

            // Auto-scroll to newest log entry
            if (lvwActivityLog.Items.Count > 0)
            {
                lvwActivityLog.EnsureVisible(lvwActivityLog.Items.Count - 1);
            }
        }

        private void SetLogExpanded(bool expand)
        {
            isLogExpanded = expand;
            float dpiScale = this.DeviceDpi / 96f;

            var tlp = pnlExecutionCard.Parent as TableLayoutPanel;
            if (tlp != null)
            {
                tlp.SuspendLayout();
                pnlExecutionCard.SuspendLayout();
                tlpExecutionCard.SuspendLayout();

                if (expand)
                {
                    pnlExecutionCard.AutoSize = false;
                    pnlExecutionCard.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
                    tlpExecutionCard.AutoSize = false;
                    tlpExecutionCard.Dock = DockStyle.Fill;
                    tlp.RowStyles[3] = new RowStyle(SizeType.Percent, 100F);
                    tlpExecutionCard.RowStyles[5] = new RowStyle(SizeType.Percent, 100F);
                }
                else
                {
                    pnlExecutionCard.AutoSize = true;
                    pnlExecutionCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                    pnlExecutionCard.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
                    tlpExecutionCard.AutoSize = true;
                    tlpExecutionCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                    tlpExecutionCard.Dock = DockStyle.Top;
                    tlp.RowStyles[3] = new RowStyle(SizeType.AutoSize);
                    tlpExecutionCard.RowStyles[5] = new RowStyle(SizeType.Absolute, 0);
                }

                lnkToggleLog.Text = expand ? "▼ Hide Activity Details" : "▶ View Activity Details";
                pnlLogContent.Visible = expand;

                tlpExecutionCard.ResumeLayout(true);
                pnlExecutionCard.ResumeLayout(true);
                tlp.ResumeLayout(true);
                
                tlpExecutionCard.PerformLayout();
                pnlExecutionCard.PerformLayout();
                tlp.PerformLayout();
            }
            this.PerformLayout();
        }

        private void UpdateSummaryStatusPanel()
        {
            if (lblSummaryStatus == null) return;

            // Handle UI thread safety
            if (this.InvokeRequired)
            {
                this.Invoke((MethodInvoker)delegate { UpdateSummaryStatusPanel(); });
                return;
            }

            if (currentSigningState == SigningState.Ready)
            {
                lblSummaryStatus.Text = "Status: Ready";
                lblSummaryStatus.ForeColor = UITheme.ColorTextSecondary;
                
                lblSummaryProcessed.Text = "Files Processed: 0";
                lblSummaryProcessed.Visible = true;
                
                lblSummarySuccess.Text = "Successful: 0";
                lblSummarySuccess.Visible = true;
                
                lblSummaryFailed.Text = "Failed: 0";
                lblSummaryFailed.Visible = true;
                
                lblSummaryDuration.Text = "Duration: 0 sec";
                lblSummaryDuration.Visible = true;
                
                lblSummaryProgress.Visible = false;
            }
            else if (currentSigningState == SigningState.Processing)
            {
                lblSummaryStatus.Text = string.IsNullOrEmpty(currentSigningFileName) ? "Current File: Preparing..." : $"Current File: {currentSigningFileName}";
                lblSummaryStatus.ForeColor = UITheme.ColorAccent;
                
                lblSummaryProgress.Text = $"Progress: {processedFilesCount} / {totalFilesCount}";
                lblSummaryProgress.Visible = true;

                lblSummaryProcessed.Visible = false;
                lblSummarySuccess.Visible = false;
                lblSummaryFailed.Visible = false;
                lblSummaryDuration.Visible = false;
            }
            else if (currentSigningState == SigningState.Completed)
            {
                lblSummaryStatus.Text = "✓ Signing completed successfully";
                lblSummaryStatus.ForeColor = UITheme.ColorSuccess;
                
                lblSummaryProcessed.Text = $"Files Processed: {processedFilesCount}";
                lblSummaryProcessed.Visible = true;
                
                lblSummarySuccess.Text = $"Successful: {successfulFilesCount}";
                lblSummarySuccess.Visible = true;
                
                lblSummaryFailed.Text = $"Failed: {failedFilesCount}";
                lblSummaryFailed.Visible = true;
                
                lblSummaryDuration.Text = $"Duration: {signingStopwatch.Elapsed.TotalSeconds:0.0} sec";
                lblSummaryDuration.Visible = true;
                
                lblSummaryProgress.Visible = false;
            }
            else if (currentSigningState == SigningState.Failed)
            {
                lblSummaryStatus.Text = "⚠ Signing completed with failures";
                lblSummaryStatus.ForeColor = UITheme.ColorError;
                
                lblSummaryProcessed.Text = $"Files Processed: {processedFilesCount}";
                lblSummaryProcessed.Visible = true;
                
                lblSummarySuccess.Text = $"Successful: {successfulFilesCount}";
                lblSummarySuccess.Visible = true;
                
                lblSummaryFailed.Text = $"Failed: {failedFilesCount}";
                lblSummaryFailed.Visible = true;
                
                lblSummaryDuration.Text = $"Duration: {signingStopwatch.Elapsed.TotalSeconds:0.0} sec";
                lblSummaryDuration.Visible = true;
                
                lblSummaryProgress.Visible = false;
            }
        }

        private void CopyLogText()
        {
            var sb = new System.Text.StringBuilder();
            foreach (ListViewItem item in lvwActivityLog.Items)
            {
                if (item.SubItems.Count >= 3)
                {
                    sb.AppendLine($"{item.Text} | {item.SubItems[1].Text} | {item.SubItems[2].Text}");
                }
            }
            string text = sb.ToString();
            if (!string.IsNullOrEmpty(text))
            {
                try
                {
                    Clipboard.SetText(text);
                    MessageBox.Show("Activity log copied to clipboard.", "Copied", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to copy to clipboard: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void SaveLogToFile()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*";
                sfd.Title = "Save Activity Log";
                sfd.FileName = $"ActivityLog_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var sb = new System.Text.StringBuilder();
                        foreach (ListViewItem item in lvwActivityLog.Items)
                        {
                            if (item.SubItems.Count >= 3)
                            {
                                sb.AppendLine($"{item.Text} | {item.SubItems[1].Text} | {item.SubItems[2].Text}");
                            }
                        }
                        SysIO.File.WriteAllText(sfd.FileName, sb.ToString());
                        MessageBox.Show("Activity log saved successfully.", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Failed to save log: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ClearLogView()
        {
            allLogEntries.Clear();
            lvwActivityLog.Items.Clear();
        }

        private MenuStrip CreateMenuBar()
        {
            MenuStrip menuStrip = new MenuStrip();
            menuStrip.Dock = DockStyle.Top;

            // Help Menu
            ToolStripMenuItem helpMenu = new ToolStripMenuItem("Help");
            
            ToolStripMenuItem licenseItem = new ToolStripMenuItem("Activate License");
            licenseItem.Click += ActivateLicense_Click;
            helpMenu.DropDownItems.Add(licenseItem);

            ToolStripMenuItem aboutItem = new ToolStripMenuItem("About");
            aboutItem.Click += About_Click;
            helpMenu.DropDownItems.Add(aboutItem);

            menuStrip.Items.Add(helpMenu);

            return menuStrip;
        }

        private void SignatureAppearance_Click(object? sender, EventArgs e)
        {
            var cert = GetSelectedCertificate();
            string? previewPdfPath = null;
            if (!string.IsNullOrWhiteSpace(txtSource.Text))
            {
                if (SysIO.File.Exists(txtSource.Text) &&
                    string.Equals(SysIO.Path.GetExtension(txtSource.Text), ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    previewPdfPath = txtSource.Text;
                }
                else if (SysIO.Directory.Exists(txtSource.Text))
                {
                    try
                    {
                        var pdfFiles = SysIO.Directory.GetFiles(txtSource.Text, "*.pdf", SysIO.SearchOption.TopDirectoryOnly);
                        if (pdfFiles.Length > 0)
                            previewPdfPath = pdfFiles[0];
                    }
                    catch { }
                }
            }

            using (var dialog = new SignatureAppearanceForm(signatureConfig, cert, previewPdfPath))
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    signatureConfig = dialog.GetConfig();
                    lblStatus.Text = "Status: Signature appearance updated";
                }
            }
        }

        private void About_Click(object? sender, EventArgs e)
        {
            MessageBox.Show(
                "Sukirthi Technologies Bulk PDF Signer\nVersion V1.1.0\n\n" +
                "Digital PDF Signing Application with USB Token Support\n\n" +
                "Support: support@sukirthi.com\n" +
                "Mobile: +91 78290 02828\n\n" +
                "Technology Partner: GlowDigit Technologies\n\n" +
                "© 2026 Sukirthi Technologies",
                "About",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void LoadCertificates()
        {
            try
            {
                var certs = certManager.ListCertificates();
                cmbCertificate.Items.Clear();
                
                foreach (var cert in certs)
                {
                    cmbCertificate.Items.Add(cert);
                }

                if (cmbCertificate.Items.Count > 0)
                    cmbCertificate.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading certificates: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

                private void UpdateLicenseStatus()
        {
            if (LicenseManager.IsLicensed())
            {
                DateTime? expiry = LicenseManager.GetLicenseExpiryDate();
                if (expiry != null && expiry != DateTime.MaxValue)
                {
                    int daysLeft = (int)(expiry.Value - DateTime.Now).TotalDays;
                    lblLicenseStatus.Text = $"✓ Licensed ({daysLeft} days remaining)";
                }
                else
                {
                    lblLicenseStatus.Text = "✓ Licensed";
                }
                lblLicenseStatus.ForeColor = UITheme.ColorSuccess;
            }
            else
            {
                int days = LicenseManager.GetRemainingTrialDays();
                lblLicenseStatus.Text = $"Trial: {days} days remaining";
                lblLicenseStatus.ForeColor = UITheme.ColorWarning;
            }
        }

private void CertificateType_Changed(object? sender, EventArgs e)
        {
            if (rbPFX == null || cmbCertificate == null || btnRefreshCerts == null || 
                txtPFXPath == null || txtPFXPassword == null || btnBrowsePFX == null) return;

            bool isPFX = rbPFX.Checked;
            
            var pnlCertSelectContainer = cmbCertificate.Parent as Panel;
            if (pnlCertSelectContainer != null) pnlCertSelectContainer.Enabled = !isPFX;
            btnRefreshCerts.Enabled = !isPFX;

            var pnlPFXPathContainer = txtPFXPath.Parent as Panel;
            if (pnlPFXPathContainer != null) pnlPFXPathContainer.Enabled = isPFX;
            btnBrowsePFX.Enabled = isPFX;

            var pnlPFXPasswordContainer = txtPFXPassword.Parent as Panel;
            if (pnlPFXPasswordContainer != null) pnlPFXPasswordContainer.Enabled = isPFX;
            
            UpdateCertificatePreview();
        }

        private void Certificate_Selected(object? sender, EventArgs e)
        {
            UpdateCertificatePreview();
        }

        private void PFXData_Changed(object? sender, EventArgs e)
        {
            if (rbPFX != null && rbPFX.Checked)
            {
                UpdateCertificatePreview();
            }
        }

        private System.Security.Cryptography.X509Certificates.X509Certificate2? GetSelectedCertificate()
        {
            if (rbSmartCard != null && rbSmartCard.Checked)
            {
                if (cmbCertificate?.SelectedItem is CertificateInfo certInfo)
                {
                    return certInfo.Certificate;
                }
            }
            else if (rbPFX != null && rbPFX.Checked)
            {
                if (txtPFXPath != null && txtPFXPassword != null &&
                    !string.IsNullOrWhiteSpace(txtPFXPath.Text) && 
                    !string.IsNullOrWhiteSpace(txtPFXPassword.Text))
                {
                    try
                    {
                        if (SysIO.File.Exists(txtPFXPath.Text))
                        {
                            return certManager.LoadPFXCertificate(txtPFXPath.Text, txtPFXPassword.Text);
                        }
                    }
                    catch
                    {
                        // Ignore
                    }
                }
            }
            return null;
        }

        private void UpdateCertificatePreview()
        {
            if (lblCertPlaceholder == null || tlpCertInfo == null || pnlCertInfoCard == null) return;

            bool isValid = false;
            bool isError = false;
            System.Security.Cryptography.X509Certificates.X509Certificate2? currentCert = null;

            if (rbSmartCard != null && rbSmartCard.Checked)
            {
                if (cmbCertificate?.SelectedItem is CertificateInfo certInfo)
                {
                    lblCertNameVal.Text = certInfo.Subject;
                    lblCertIssuedToVal.Text = certInfo.Subject;
                    lblCertIssuedByVal.Text = certInfo.Issuer;
                    lblCertValidUntilVal.Text = certInfo.NotAfter.ToString("dd-MMM-yyyy");
                    
                    if (certInfo.IsUSBToken)
                    {
                        lblCertStatusVal.Text = $"Valid ({certInfo.TokenType} USB Token)";
                        lblCertStatusVal.ForeColor = UITheme.ColorSuccess;
                    }
                    else
                    {
                        lblCertStatusVal.Text = "Valid";
                        lblCertStatusVal.ForeColor = UITheme.ColorSuccess;
                    }
                    currentCert = certInfo.Certificate;
                    isValid = true;
                }
                else
                {
                    lblCertNameVal.Text = "-";
                    lblCertIssuedToVal.Text = "-";
                    lblCertIssuedByVal.Text = "-";
                    lblCertValidUntilVal.Text = "-";
                    lblCertStatusVal.Text = "-";
                }
            }
            else if (rbPFX != null && rbPFX.Checked)
            {
                if (txtPFXPath != null && txtPFXPassword != null &&
                    !string.IsNullOrWhiteSpace(txtPFXPath.Text) && 
                    !string.IsNullOrWhiteSpace(txtPFXPassword.Text))
                {
                    try
                    {
                        if (SysIO.File.Exists(txtPFXPath.Text))
                        {
                            var cert = certManager.LoadPFXCertificate(txtPFXPath.Text, txtPFXPassword.Text);
                            if (cert != null)
                            {
                                currentCert = cert;
                                string subject = cert.Subject.Replace("CN=", "").Split(',')[0];
                                string issuer = cert.Issuer.Replace("CN=", "").Split(',')[0];
                                
                                lblCertNameVal.Text = subject;
                                lblCertIssuedToVal.Text = subject;
                                lblCertIssuedByVal.Text = issuer;
                                lblCertValidUntilVal.Text = cert.NotAfter.ToString("dd-MMM-yyyy");
                                lblCertStatusVal.Text = "Valid (PFX)";
                                lblCertStatusVal.ForeColor = UITheme.ColorSuccess;
                                isValid = true;
                            }
                            else
                            {
                                lblCertNameVal.Text = "-";
                                lblCertIssuedToVal.Text = "-";
                                lblCertIssuedByVal.Text = "-";
                                lblCertValidUntilVal.Text = "-";
                                lblCertStatusVal.Text = "Invalid PFX file or incorrect password";
                                lblCertStatusVal.ForeColor = UITheme.ColorError;
                                isError = true;
                            }
                        }
                        else
                        {
                            lblCertNameVal.Text = "-";
                            lblCertIssuedToVal.Text = "-";
                            lblCertIssuedByVal.Text = "-";
                            lblCertValidUntilVal.Text = "-";
                            lblCertStatusVal.Text = "PFX file does not exist";
                            lblCertStatusVal.ForeColor = UITheme.ColorError;
                            isError = true;
                        }
                    }
                    catch
                    {
                        lblCertNameVal.Text = "-";
                        lblCertIssuedToVal.Text = "-";
                        lblCertIssuedByVal.Text = "-";
                        lblCertValidUntilVal.Text = "-";
                        lblCertStatusVal.Text = "Invalid PFX file or incorrect password";
                        lblCertStatusVal.ForeColor = UITheme.ColorError;
                        isError = true;
                    }
                }
                else
                {
                    lblCertNameVal.Text = "-";
                    lblCertIssuedToVal.Text = "-";
                    lblCertIssuedByVal.Text = "-";
                    lblCertValidUntilVal.Text = "-";
                    lblCertStatusVal.Text = "-";
                }
            }

            lblCertPlaceholder.Visible = !isValid && !isError;
            tlpCertInfo.Visible = isValid || isError;

            if (isValid && currentCert != null)
            {
                signatureConfig.ValidationStatus = GetCertificateStatus(currentCert);
                
                // Extract CN for visible SignerName sync
                string cn = currentCert.GetNameInfo(System.Security.Cryptography.X509Certificates.X509NameType.SimpleName, false) ?? "";
                if (string.IsNullOrEmpty(cn))
                {
                    cn = currentCert.Subject.Replace("CN=", "").Split(',')[0].Trim();
                }
                if (signatureConfig.UseCertificateHolderName || string.IsNullOrEmpty(signatureConfig.SignerName))
                {
                    signatureConfig.SignerName = cn;
                }
                
                if (signatureConfig.ValidationStatus == SignatureValidityStatus.Valid)
                {
                    lblCertStatusVal.Text = "Valid";
                    lblCertStatusVal.ForeColor = UITheme.ColorSuccess;
                    pnlCertInfoCard.Tag = "valid";
                    lblDetailsHeaderTitle.Text = "✓ Valid";
                    lblDetailsHeaderTitle.ForeColor = UITheme.ColorSuccess;
                }
                else if (signatureConfig.ValidationStatus == SignatureValidityStatus.Expired)
                {
                    lblCertStatusVal.Text = "Expired";
                    lblCertStatusVal.ForeColor = UITheme.ColorWarning;
                    pnlCertInfoCard.Tag = "warning";
                    lblDetailsHeaderTitle.Text = "⚠ Expired";
                    lblDetailsHeaderTitle.ForeColor = UITheme.ColorWarning;
                }
                else if (signatureConfig.ValidationStatus == SignatureValidityStatus.Revoked)
                {
                    lblCertStatusVal.Text = "Revoked";
                    lblCertStatusVal.ForeColor = UITheme.ColorError;
                    pnlCertInfoCard.Tag = "error";
                    lblDetailsHeaderTitle.Text = "❌ Revoked";
                    lblDetailsHeaderTitle.ForeColor = UITheme.ColorError;
                }
                else
                {
                    lblCertStatusVal.Text = "Unknown Trust";
                    lblCertStatusVal.ForeColor = UITheme.ColorWarning;
                    pnlCertInfoCard.Tag = "warning";
                    lblDetailsHeaderTitle.Text = "⚠ Unknown Trust";
                    lblDetailsHeaderTitle.ForeColor = UITheme.ColorWarning;
                }
            }
            else if (isError)
            {
                pnlCertInfoCard.Tag = "error";
                lblDetailsHeaderTitle.Text = "❌ Certificate Error";
                lblDetailsHeaderTitle.ForeColor = UITheme.ColorError;
            }
            else
            {
                pnlCertInfoCard.Tag = "none";
                lblDetailsHeaderTitle.Text = "✓ Certificate Information";
                lblDetailsHeaderTitle.ForeColor = UITheme.ColorText;
            }

            pnlCertInfoCard.Invalidate();
        }

        private SignatureValidityStatus GetCertificateStatus(System.Security.Cryptography.X509Certificates.X509Certificate2 cert)
        {
            using (var chain = new System.Security.Cryptography.X509Certificates.X509Chain())
            {
                chain.ChainPolicy.RevocationMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck; // Use NoCheck for speed/offline capability unless requested
                chain.ChainPolicy.VerificationFlags = System.Security.Cryptography.X509Certificates.X509VerificationFlags.NoFlag;
                
                bool isValid = chain.Build(cert);
                SignatureValidityStatus computedStatus = SignatureValidityStatus.Unknown;
                
                if (isValid)
                {
                    computedStatus = SignatureValidityStatus.Valid;
                }
                else
                {
                    bool statusFound = false;
                    foreach (var status in chain.ChainStatus)
                    {
                        if (status.Status == System.Security.Cryptography.X509Certificates.X509ChainStatusFlags.Revoked)
                        {
                            computedStatus = SignatureValidityStatus.Revoked;
                            statusFound = true;
                            break;
                        }
                        if (status.Status == System.Security.Cryptography.X509Certificates.X509ChainStatusFlags.NotTimeValid)
                        {
                            computedStatus = SignatureValidityStatus.Expired;
                            statusFound = true;
                            break;
                        }
                        if (status.Status == System.Security.Cryptography.X509Certificates.X509ChainStatusFlags.NotSignatureValid)
                        {
                            computedStatus = SignatureValidityStatus.Invalid;
                            statusFound = true;
                            break;
                        }
                    }
                    if (!statusFound)
                    {
                        computedStatus = SignatureValidityStatus.Unknown;
                    }
                }
                
                System.Diagnostics.Debug.WriteLine("Certificate:");
                System.Diagnostics.Debug.WriteLine(cert.Subject);
                System.Diagnostics.Debug.WriteLine($"Chain Valid:\n{isValid}");
                foreach (var status in chain.ChainStatus)
                {
                    System.Diagnostics.Debug.WriteLine($"Chain Status: {status.Status} - {status.StatusInformation}");
                }
                System.Diagnostics.Debug.WriteLine($"Computed Status:\n{computedStatus}");
                
                return computedStatus;
            }
        }

        private void BrowseSource_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "PDF Files|*.pdf|All Files|*.*";
                ofd.Title = "Select PDF to Sign";
                
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtSource.Text = ofd.FileName;
                    
                    // Destination is optional for single files (defaults to same folder with _signed suffix)
                    // Auto-clear destination to use default behavior
                    txtDestination.Text = "";
                }
            }
        }

        private void BrowseSourceFolder_Click(object? sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Select Folder Containing PDF Files";
                
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    // Count PDF files in the selected folder
                    int pdfCount = SysIO.Directory.GetFiles(fbd.SelectedPath, "*.pdf").Length;
                    txtSource.Text = fbd.SelectedPath;
                    txtDestination.Text = "";
                    lblStatus.Text = $"Status: Folder selected: {pdfCount} PDF file(s) found";
                }
            }
        }

        private void BrowseDestination_Click(object? sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Select Output Folder";
                
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtDestination.Text = fbd.SelectedPath;
                }
            }
        }

        private void BrowsePFX_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "PFX Files|*.pfx;*.p12|All Files|*.*";
                ofd.Title = "Select PFX Certificate";
                
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtPFXPath.Text = ofd.FileName;
                }
            }
        }

        private void RefreshCertificates_Click(object? sender, EventArgs e)
        {
            LoadCertificates();
            lblStatus.Text = "Status: Certificates refreshed";
        }

        private void ActivateLicense_Click(object? sender, EventArgs e)
        {
            using (var activationForm = new LicenseActivationForm())
            {
                if (activationForm.ShowDialog() == DialogResult.OK)
                {
                    UpdateLicenseStatus();
                    MessageBox.Show("License activated successfully!", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private async void SignPDF_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSource.Text))
            {
                MessageBox.Show("Please select a source PDF file or folder.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Button? btnSign = sender as Button;

            try
            {
                if (btnSign != null) btnSign.Enabled = false;
                btnShare.Enabled = false;
                lastSignedFilePath = null;
                lvwActivityLog.Items.Clear();
                allLogEntries.Clear(); // Also clear our memory log buffer
                
                lblFilesProcessed.Text = "0/0";
                lblSuccessful.Text = "0";
                lblFailed.Text = "0";
                lblPercent.Text = "0%";

                // Load certificate
                if (rbSmartCard.Checked)
                {
                    if (cmbCertificate.SelectedItem is CertificateInfo certInfo)
                    {
                        pdfSigner.SetCertificate(certInfo.Certificate);
                    }
                    else
                    {
                        MessageBox.Show("Please select a certificate.", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(txtPFXPath.Text))
                    {
                        MessageBox.Show("Please select a PFX file.", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
 
                    var pfxCert = certManager.LoadPFXCertificate(txtPFXPath.Text, txtPFXPassword.Text);
                    if (pfxCert != null)
                    {
                        pdfSigner.SetCertificate(pfxCert);
                    }
                    else
                    {
                        MessageBox.Show("Failed to load PFX certificate.", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
 
                pdfSigner.SetConfig(signatureConfig);
 
                // Sign
                progressBar.Value = 0;
                lblStatus.Text = "Status: Signing...";
                Application.DoEvents();

                // Initialize tracking variables
                totalFilesCount = 0;
                processedFilesCount = 0;
                successfulFilesCount = 0;
                failedFilesCount = 0;
                currentSigningFileName = "";

                if (SysIO.File.Exists(txtSource.Text))
                {
                    totalFilesCount = 1;
                    currentSigningFileName = SysIO.Path.GetFileName(txtSource.Text);
                }
                else if (SysIO.Directory.Exists(txtSource.Text))
                {
                    try
                    {
                        var pdfFiles = SysIO.Directory.GetFiles(txtSource.Text, "*.pdf", SysIO.SearchOption.TopDirectoryOnly);
                        totalFilesCount = pdfFiles.Length;
                    }
                    catch { }
                }

                currentSigningState = SigningState.Processing;
                signingStopwatch.Restart();
                durationTimer.Start();
                UpdateSummaryStatusPanel();
 
                if (SysIO.File.Exists(txtSource.Text))
                {
                    // Single file - default to same folder as source with _signed suffix
                    string output;
                    if (!chkSameAsSource.Checked && !string.IsNullOrWhiteSpace(txtDestination.Text))
                    {
                        // User specified destination folder
                        string filename = SysIO.Path.GetFileNameWithoutExtension(txtSource.Text);
                        string extension = SysIO.Path.GetExtension(txtSource.Text);
                        output = SysIO.Path.Combine(txtDestination.Text, $"{filename}_signed{extension}");
                    }
                    else
                    {
                        // Default: same folder as source
                        string directory = SysIO.Path.GetDirectoryName(txtSource.Text) ?? "";
                        string filename = SysIO.Path.GetFileNameWithoutExtension(txtSource.Text);
                        string extension = SysIO.Path.GetExtension(txtSource.Text);
                        output = SysIO.Path.Combine(directory, $"{filename}_signed{extension}");
                    }
                    
                    AppendToLog($"Starting signature application on file: {SysIO.Path.GetFileName(txtSource.Text)}");
                    
                    if (rbSmartCard.Checked)
                    {
                        // Smart Card / USB Token: run on an STA background thread with the parent window handle set
                        pdfSigner.ParentWindowHandle = this.Handle;
                        await RunInSTAThread(() => pdfSigner.SignPDF(txtSource.Text, output));
                    }
                    else
                    {
                        // PFX File: run on background thread safely
                        await System.Threading.Tasks.Task.Run(() => pdfSigner.SignPDF(txtSource.Text, output));
                    }
                    
                    progressBar.Value = 100;
                    lblPercent.Text = "100%";
                    lblStatus.Text = "Status: Signing completed successfully!";
                    lblFilesProcessed.Text = "1/1";
                    lblSuccessful.Text = "1";
                    lblFailed.Text = "0";
                    AppendToLog($"Successfully signed file: {SysIO.Path.GetFileName(txtSource.Text)} -> {SysIO.Path.GetFileName(output)}");
                    
                    lastSignedFilePath = output;
                    btnShare.Enabled = true;

                    // Finalize tracking state for success
                    processedFilesCount = 1;
                    successfulFilesCount = 1;
                    failedFilesCount = 0;
                    currentSigningState = SigningState.Completed;
                    signingStopwatch.Stop();
                    durationTimer.Stop();
                    UpdateSummaryStatusPanel();
                    SetLogExpanded(false); // Automatically collapse Activity Log on success

                    var dialogResult = MessageBox.Show(
                        "PDF signed successfully!\n\nWould you like to open the Sharing Dashboard to send copies over Email or WhatsApp?", 
                        "Success",
                        MessageBoxButtons.YesNo, 
                        MessageBoxIcon.Information);
                        
                    if (dialogResult == DialogResult.Yes)
                    {
                        OpenShareDashboard();
                    }
                }
                else if (SysIO.Directory.Exists(txtSource.Text))
                {
                    // Folder
                    string output = chkSameAsSource.Checked ? null : txtDestination.Text;
                    AppendToLog($"Starting batch folder signature on directory: {txtSource.Text}");
                    
                    int successCount = 0;
                    int failedCount = 0;
                    
                    if (rbSmartCard.Checked)
                    {
                        // Smart Card / USB Token: run on an STA background thread with the parent window handle set
                        pdfSigner.ParentWindowHandle = this.Handle;
                        await RunInSTAThread(() => 
                            pdfSigner.SignFolder(txtSource.Text, output, (current, total, file, success, error) =>
                            {
                                this.Invoke(() =>
                                {
                                    progressBar.Value = (current * 100) / total;
                                    lblPercent.Text = $"{progressBar.Value}%";
                                    if (success) successCount++; else failedCount++;
                                    lblFilesProcessed.Text = $"{current}/{total}";
                                    lblSuccessful.Text = successCount.ToString();
                                    lblFailed.Text = failedCount.ToString();
                                    lblStatus.Text = success ? $"Status: Signed: {SysIO.Path.GetFileName(file)}" : $"Status: Error: {SysIO.Path.GetFileName(file)}";
                                    
                                    // Update progress KPIs
                                    processedFilesCount = current;
                                    totalFilesCount = total;
                                    successfulFilesCount = successCount;
                                    failedFilesCount = failedCount;
                                    currentSigningFileName = SysIO.Path.GetFileName(file);
                                    UpdateSummaryStatusPanel();

                                    AppendToLog(success ? $"Signed: {SysIO.Path.GetFileName(file)}" : $"Failed to sign: {SysIO.Path.GetFileName(file)} - {error}");
                                });
                            }));
                    }
                    else
                    {
                        // PFX File: run on background thread safely
                        await System.Threading.Tasks.Task.Run(() => 
                            pdfSigner.SignFolder(txtSource.Text, output, (current, total, file, success, error) =>
                            {
                                this.Invoke(() =>
                                {
                                    progressBar.Value = (current * 100) / total;
                                    lblPercent.Text = $"{progressBar.Value}%";
                                    if (success) successCount++; else failedCount++;
                                    lblFilesProcessed.Text = $"{current}/{total}";
                                    lblSuccessful.Text = successCount.ToString();
                                    lblFailed.Text = failedCount.ToString();
                                    lblStatus.Text = success ? $"Status: Signed: {SysIO.Path.GetFileName(file)}" : $"Status: Error: {SysIO.Path.GetFileName(file)}";
                                    
                                    // Update progress KPIs
                                    processedFilesCount = current;
                                    totalFilesCount = total;
                                    successfulFilesCount = successCount;
                                    failedFilesCount = failedCount;
                                    currentSigningFileName = SysIO.Path.GetFileName(file);
                                    UpdateSummaryStatusPanel();

                                    AppendToLog(success ? $"Signed: {SysIO.Path.GetFileName(file)}" : $"Failed to sign: {SysIO.Path.GetFileName(file)} - {error}");
                                });
                            }));
                    }
                    
                    lblStatus.Text = "Status: Batch signing completed!";
                    AppendToLog($"Batch signing completed. Total success: {successCount}, Total failed: {failedCount}");
                    
                    // Finalize tracking state
                    processedFilesCount = totalFilesCount;
                    successfulFilesCount = successCount;
                    failedFilesCount = failedCount;
                    currentSigningState = (failedFilesCount > 0) ? SigningState.Failed : SigningState.Completed;
                    signingStopwatch.Stop();
                    durationTimer.Stop();
                    UpdateSummaryStatusPanel();

                    if (currentSigningState == SigningState.Completed)
                    {
                        SetLogExpanded(false); // Automatically collapse Activity Log on success
                    }

                    MessageBox.Show($"All PDFs processed successfully!\n\nSuccess: {successCount}\nFailed: {failedCount}", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Status: Error occurred";
                AppendToLog($"CRITICAL ERROR: {ex.ToString()}");
                
                // Finalize tracking state on failure
                processedFilesCount = totalFilesCount > 0 ? totalFilesCount : 1;
                if (successfulFilesCount == 0) failedFilesCount = processedFilesCount;
                currentSigningState = SigningState.Failed;
                signingStopwatch.Stop();
                durationTimer.Stop();
                UpdateSummaryStatusPanel();

                MessageBox.Show($"Error signing PDF: {ex.ToString()}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (btnSign != null) btnSign.Enabled = true;
            }
        }
        private System.Threading.Tasks.Task RunInSTAThread(Action action)
        {
            var tcs = new System.Threading.Tasks.TaskCompletionSource();
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    action();
                    tcs.SetResult();
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
            return tcs.Task;
        }

        private void ShareSignedPDF_Click(object? sender, EventArgs e)
        {
            OpenShareDashboard();
        }

        private void OpenShareDashboard()
        {
            if (string.IsNullOrWhiteSpace(lastSignedFilePath) || !SysIO.File.Exists(lastSignedFilePath))
            {
                MessageBox.Show("No valid signed PDF file is loaded or available for sharing.", "Sharing Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var shareForm = new ShareForm(lastSignedFilePath))
            {
                shareForm.ShowDialog(this);
            }
        }

        private Button AddButton(string text, int x, int y, int width, int height, EventHandler clickHandler, Control parent)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(width, height);
            btn.MinimumSize = new Size(width, height);
            btn.AutoSize = true;
            btn.AutoSizeMode = AutoSizeMode.GrowOnly;
            btn.Click += clickHandler;
            parent.Controls.Add(btn);
            return btn;
        }
    }
}

