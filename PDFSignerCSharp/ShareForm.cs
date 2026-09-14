using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text.Json;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Specialized;
using System.Diagnostics;

namespace GlowDigitTechnologiesPDFSigner
{
    public class EmailSettings
    {
        public string Host { get; set; } = "smtp.gmail.com";
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string SenderEmail { get; set; } = "";
        public string SenderPassword { get; set; } = "";
        public string LastRecipientEmail { get; set; } = "";
        public string LastSubject { get; set; } = "Signed Document Copy";
        public string LastBody { get; set; } = "Hello,\n\nPlease find attached the digitally signed copy of the PDF document.\n\nBest regards,\nSent via GlowDigit PDF Signer";
    }

    public partial class ShareForm : Form
    {
        private string signedFilePath;
        private EmailSettings emailSettings = new EmailSettings();
        private string settingsFilePath;

        // UI Controls
        private TabControl tabControlShare = null!;
        private TextBox txtWhatsAppNumber = null!;
        private TextBox txtSMTPHost = null!;
        private NumericUpDown numSMTPPort = null!;
        private CheckBox chkSMTPSSL = null!;
        private TextBox txtSenderEmail = null!;
        private TextBox txtSenderPassword = null!;
        private TextBox txtRecipientEmail = null!;
        private TextBox txtSubject = null!;
        private TextBox txtBody = null!;
        
        // Colors
        private readonly Color ColorPrimary = Color.FromArgb(0, 90, 158);
        private readonly Color ColorAccent = Color.FromArgb(0, 120, 215);
        private readonly Color ColorWhatsApp = Color.FromArgb(37, 211, 102);
        private readonly Color ColorBackground = Color.FromArgb(243, 242, 241);
        private readonly Color ColorCard = Color.White;
        private readonly Color ColorText = Color.FromArgb(32, 31, 30);
        private readonly Color ColorTextSecondary = Color.FromArgb(96, 94, 92);
        private readonly Color ColorBorder = Color.FromArgb(237, 235, 233);

        public ShareForm(string filePath)
        {
            this.signedFilePath = filePath;
            
            // Set settings path inside user's Local AppData
            string appDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GlowDigitPDFSigner");
            Directory.CreateDirectory(appDir);
            settingsFilePath = Path.Combine(appDir, "email_settings.json");

            InitializeComponent();
            LoadSettings();
        }

        private void InitializeComponent()
        {
            float dpiScale = this.DeviceDpi / 96f;

            this.Text = "Share Signed PDF Document";
            this.ClientSize = new Size((int)(590 * dpiScale), (int)(550 * dpiScale));
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Font = new Font("Segoe UI", 9F);
            this.BackColor = UITheme.ColorBackground;
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;

            // Root Layout
            TableLayoutPanel tlpMain = new TableLayoutPanel();
            tlpMain.Dock = DockStyle.Fill;
            tlpMain.Padding = new Padding((int)(16 * dpiScale));
            tlpMain.ColumnCount = 1;
            tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpMain.RowCount = 3;
            tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 0: Header
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // Row 1: Tab Control
            tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 2: Footer
            this.Controls.Add(tlpMain);

            // --- Header Section ---
            TableLayoutPanel tlpHeader = new TableLayoutPanel();
            tlpHeader.Dock = DockStyle.Fill;
            tlpHeader.Margin = new Padding(0, 0, 0, (int)(8 * dpiScale));
            tlpHeader.ColumnCount = 1;
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpHeader.RowCount = 2;
            tlpHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpMain.Controls.Add(tlpHeader, 0, 0);

            Label lblTitle = new Label();
            lblTitle.Text = "Share Document";
            lblTitle.Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold);
            lblTitle.ForeColor = UITheme.ColorAccent;
            lblTitle.Margin = new Padding(0, 0, 0, (int)(2 * dpiScale));
            lblTitle.AutoSize = true;
            tlpHeader.Controls.Add(lblTitle, 0, 0);

            Label lblDocPath = new Label();
            lblDocPath.Text = $"File: {Path.GetFileName(signedFilePath)}";
            lblDocPath.Font = new Font("Segoe UI Italic", 8.5F);
            lblDocPath.ForeColor = UITheme.ColorTextSecondary;
            lblDocPath.Margin = new Padding(0);
            lblDocPath.AutoSize = true;
            tlpHeader.Controls.Add(lblDocPath, 0, 1);

            // --- Tab Control ---
            tabControlShare = new TabControl();
            tabControlShare.Dock = DockStyle.Fill;
            tabControlShare.Margin = new Padding(0, 0, 0, (int)(8 * dpiScale));
            tabControlShare.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            tabControlShare.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabControlShare.DrawItem += (s, e) => {
                var tp = tabControlShare.TabPages[e.Index];
                var tabRect = tabControlShare.GetTabRect(e.Index);
                bool isSelected = tabControlShare.SelectedIndex == e.Index;
                
                // Draw tab background
                using (var bgBrush = new SolidBrush(isSelected ? Color.White : UITheme.ColorBackground))
                {
                    e.Graphics.FillRectangle(bgBrush, tabRect);
                }
                
                // Draw selection accent line
                if (isSelected)
                {
                    using (var accentBrush = new SolidBrush(UITheme.ColorAccent))
                    {
                        e.Graphics.FillRectangle(accentBrush, tabRect.X, tabRect.Bottom - 3, tabRect.Width, 3);
                    }
                }
                
                // Draw text
                Color textCol = isSelected ? UITheme.ColorText : UITheme.ColorTextSecondary;
                TextRenderer.DrawText(e.Graphics, tp.Text, tabControlShare.Font, tabRect, textCol, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            tlpMain.Controls.Add(tabControlShare, 0, 1);

            // --- WhatsApp Tab ---
            TabPage tabWhatsApp = new TabPage("WhatsApp");
            tabWhatsApp.BackColor = UITheme.ColorBackground;
            tabWhatsApp.Padding = new Padding((int)(8 * dpiScale));
            tabControlShare.TabPages.Add(tabWhatsApp);

            Panel pnlWhatsAppCard = new Panel();
            pnlWhatsAppCard.Dock = DockStyle.Fill;
            UITheme.StyleCard(pnlWhatsAppCard, 8);
            tabWhatsApp.Controls.Add(pnlWhatsAppCard);

            TableLayoutPanel tlpWhatsApp = new TableLayoutPanel();
            tlpWhatsApp.Dock = DockStyle.Fill;
            tlpWhatsApp.Padding = new Padding((int)(20 * dpiScale), (int)(16 * dpiScale), (int)(20 * dpiScale), (int)(16 * dpiScale));
            tlpWhatsApp.ColumnCount = 1;
            tlpWhatsApp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpWhatsApp.RowCount = 5;
            tlpWhatsApp.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Logo (50)
            tlpWhatsApp.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Title
            tlpWhatsApp.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Recipient input
            tlpWhatsApp.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Button
            tlpWhatsApp.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Instructions
            pnlWhatsAppCard.Controls.Add(tlpWhatsApp);

            // Logo
            Panel pnlWhatsAppIcon = new Panel();
            pnlWhatsAppIcon.Anchor = AnchorStyles.None;
            pnlWhatsAppIcon.Size = new Size((int)(50 * dpiScale), (int)(50 * dpiScale));
            pnlWhatsAppIcon.Margin = new Padding(0, 0, 0, (int)(6 * dpiScale));
            pnlWhatsAppIcon.Paint += (s, e) => {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                int w = pnlWhatsAppIcon.Width;
                int h = pnlWhatsAppIcon.Height;
                int size = Math.Min(w, h) - 2;
                e.Graphics.Clear(Color.White);
                
                using (var brush = new SolidBrush(ColorWhatsApp))
                {
                    e.Graphics.FillEllipse(brush, 1, 1, size, size);
                }
                
                int bubbleW = (int)(size * 0.45f);
                int bubbleH = (int)(size * 0.40f);
                int bubbleX = (size - bubbleW) / 2 + 1;
                int bubbleY = (size - bubbleH) / 2 + 1;
                
                using (var pen = new Pen(Color.White, (float)(size * 0.05f)))
                {
                    e.Graphics.DrawEllipse(pen, bubbleX, bubbleY, bubbleW, bubbleH);
                    var points = new Point[] {
                        new Point(bubbleX + (int)(bubbleW * 0.15f), bubbleY + (int)(bubbleH * 0.8f)),
                        new Point(bubbleX - (int)(bubbleW * 0.05f), bubbleY + (int)(bubbleH * 1.0f)),
                        new Point(bubbleX + (int)(bubbleW * 0.35f), bubbleY + (int)(bubbleH * 0.9f))
                    };
                    using (var tailBrush = new SolidBrush(Color.White))
                    {
                        e.Graphics.FillPolygon(tailBrush, points);
                    }
                }
            };
            tlpWhatsApp.Controls.Add(pnlWhatsAppIcon, 0, 0);

            Label lblWATitle = new Label();
            lblWATitle.Text = "Share Copy via WhatsApp";
            lblWATitle.Font = new Font("Segoe UI Semibold", 11.5F, FontStyle.Bold);
            lblWATitle.ForeColor = UITheme.ColorAccent;
            lblWATitle.TextAlign = ContentAlignment.TopCenter;
            lblWATitle.Dock = DockStyle.Fill;
            lblWATitle.Margin = new Padding(0, 0, 0, (int)(12 * dpiScale));
            lblWATitle.AutoSize = true;
            tlpWhatsApp.Controls.Add(lblWATitle, 0, 1);

            // Input field layout
            TableLayoutPanel tlpWAInput = new TableLayoutPanel();
            tlpWAInput.Dock = DockStyle.Fill;
            tlpWAInput.Margin = new Padding(0, 0, 0, (int)(12 * dpiScale));
            tlpWAInput.ColumnCount = 1;
            tlpWAInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpWAInput.RowCount = 2;
            tlpWAInput.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpWAInput.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpWhatsApp.Controls.Add(tlpWAInput, 0, 2);

            Label lblWANumber = new Label();
            lblWANumber.Text = "Recipient WhatsApp Number:";
            lblWANumber.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblWANumber.ForeColor = UITheme.ColorText;
            lblWANumber.Margin = new Padding(0, 0, 0, (int)(4 * dpiScale));
            lblWANumber.AutoSize = true;
            tlpWAInput.Controls.Add(lblWANumber, 0, 0);

            Panel pnlWANumberContainer = new Panel();
            pnlWANumberContainer.Dock = DockStyle.Fill;
            pnlWANumberContainer.Height = (int)(30 * dpiScale);
            pnlWANumberContainer.Margin = new Padding(0);
            tlpWAInput.Controls.Add(pnlWANumberContainer, 0, 1);

            txtWhatsAppNumber = new TextBox();
            txtWhatsAppNumber.PlaceholderText = "Country code + number (e.g. 919876543210)";
            txtWhatsAppNumber.Font = new Font("Segoe UI", 9F);
            pnlWANumberContainer.Controls.Add(txtWhatsAppNumber);
            UITheme.StyleTextBoxContainer(pnlWANumberContainer, txtWhatsAppNumber);

            Button btnWAOpen = new Button();
            btnWAOpen.Text = "Copy Signed PDF & Open WhatsApp";
            btnWAOpen.Dock = DockStyle.Fill;
            btnWAOpen.Height = (int)(40 * dpiScale);
            btnWAOpen.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            btnWAOpen.Margin = new Padding(0, 0, 0, (int)(16 * dpiScale));
            btnWAOpen.Click += BtnWAOpen_Click;
            UITheme.StyleButton(btnWAOpen, ColorWhatsApp, Color.FromArgb(30, 190, 90), Color.FromArgb(20, 160, 75), Color.White);
            tlpWhatsApp.Controls.Add(btnWAOpen, 0, 3);

            // Instructions Panel
            Panel pnlWAInstructions = new Panel();
            pnlWAInstructions.Dock = DockStyle.Fill;
            pnlWAInstructions.BackColor = UITheme.ColorBackground;
            pnlWAInstructions.Margin = new Padding(0);
            pnlWAInstructions.Paint += (s, e) => {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var rect = pnlWAInstructions.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = UITheme.GetRoundedRectanglePath(rect, 6))
                {
                    using (var brush = new SolidBrush(UITheme.ColorBackground))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    using (var pen = new Pen(UITheme.ColorBorder, 1))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            };
            tlpWhatsApp.Controls.Add(pnlWAInstructions, 0, 4);

            TableLayoutPanel tlpWAInstructions = new TableLayoutPanel();
            tlpWAInstructions.Dock = DockStyle.Fill;
            tlpWAInstructions.Padding = new Padding((int)(12 * dpiScale));
            tlpWAInstructions.ColumnCount = 1;
            tlpWAInstructions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpWAInstructions.RowCount = 2;
            tlpWAInstructions.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpWAInstructions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            pnlWAInstructions.Controls.Add(tlpWAInstructions);

            Label lblWAInstHeader = new Label();
            lblWAInstHeader.Text = "💡 How WhatsApp Sharing Works:";
            lblWAInstHeader.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblWAInstHeader.ForeColor = UITheme.ColorAccent;
            lblWAInstHeader.Margin = new Padding(0, 0, 0, (int)(4 * dpiScale));
            lblWAInstHeader.AutoSize = true;
            tlpWAInstructions.Controls.Add(lblWAInstHeader, 0, 0);

            Label lblWAInstText = new Label();
            lblWAInstText.Text = "1. The application will copy the signed PDF file to your Clipboard.\n" +
                                 "2. WhatsApp Web or Desktop will open the chat automatically.\n" +
                                 "3. Simply click the message box and press Ctrl + V to attach and send!";
            lblWAInstText.Font = new Font("Segoe UI", 8F);
            lblWAInstText.ForeColor = UITheme.ColorText;
            lblWAInstText.Margin = new Padding(0);
            lblWAInstText.AutoSize = true;
            lblWAInstText.Dock = DockStyle.Fill;
            tlpWAInstructions.Controls.Add(lblWAInstText, 0, 1);


            // --- Email Tab ---
            TabPage tabEmail = new TabPage("Email (SMTP)");
            tabEmail.BackColor = UITheme.ColorBackground;
            tabEmail.Padding = new Padding((int)(8 * dpiScale));
            tabControlShare.TabPages.Add(tabEmail);

            Panel pnlEmailCard = new Panel();
            pnlEmailCard.Dock = DockStyle.Fill;
            UITheme.StyleCard(pnlEmailCard, 8);
            tabEmail.Controls.Add(pnlEmailCard);

            TableLayoutPanel tlpEmail = new TableLayoutPanel();
            tlpEmail.Dock = DockStyle.Fill;
            tlpEmail.Padding = new Padding((int)(16 * dpiScale), (int)(10 * dpiScale), (int)(16 * dpiScale), (int)(10 * dpiScale));
            tlpEmail.ColumnCount = 1;
            tlpEmail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpEmail.RowCount = 9;
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 0: SMTP Host & Port (tlpSMTPRow)
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 1: Sender & Pass (tlpSenderRow)
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 2: Recipient Label
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 3: Recipient Input
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 4: Subject Label
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 5: Subject Input
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 6: Body Label
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // Row 7: Body Input (stretches to fill)
            tlpEmail.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Row 8: Send Button
            pnlEmailCard.Controls.Add(tlpEmail);

            // Row 0: SMTP Host, Port, SSL
            TableLayoutPanel tlpSMTPRow = new TableLayoutPanel();
            tlpSMTPRow.Dock = DockStyle.Fill;
            tlpSMTPRow.Margin = new Padding(0, 0, 0, (int)(6 * dpiScale));
            tlpSMTPRow.ColumnCount = 3;
            tlpSMTPRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            tlpSMTPRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)(85 * dpiScale)));
            tlpSMTPRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpSMTPRow.RowCount = 2;
            tlpSMTPRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpSMTPRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpEmail.Controls.Add(tlpSMTPRow, 0, 0);

            Label lblHost = new Label();
            lblHost.Text = "SMTP Host:";
            lblHost.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblHost.ForeColor = UITheme.ColorText;
            lblHost.Margin = new Padding(0, 0, (int)(12 * dpiScale), (int)(2 * dpiScale));
            lblHost.AutoSize = true;
            tlpSMTPRow.Controls.Add(lblHost, 0, 0);

            Panel pnlSMTPHost = new Panel();
            pnlSMTPHost.Dock = DockStyle.Fill;
            pnlSMTPHost.Height = (int)(28 * dpiScale);
            pnlSMTPHost.Margin = new Padding(0, 0, (int)(12 * dpiScale), 0);
            tlpSMTPRow.Controls.Add(pnlSMTPHost, 0, 1);

            txtSMTPHost = new TextBox();
            txtSMTPHost.Font = new Font("Segoe UI", 8.5F);
            pnlSMTPHost.Controls.Add(txtSMTPHost);
            UITheme.StyleTextBoxContainer(pnlSMTPHost, txtSMTPHost);

            Label lblPort = new Label();
            lblPort.Text = "Port:";
            lblPort.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblPort.ForeColor = UITheme.ColorText;
            lblPort.Margin = new Padding(0, 0, (int)(12 * dpiScale), (int)(2 * dpiScale));
            lblPort.AutoSize = true;
            tlpSMTPRow.Controls.Add(lblPort, 1, 0);

            numSMTPPort = new NumericUpDown();
            numSMTPPort.Dock = DockStyle.Fill;
            numSMTPPort.Height = (int)(28 * dpiScale);
            numSMTPPort.Margin = new Padding(0, 0, (int)(12 * dpiScale), 0);
            numSMTPPort.Maximum = 65535;
            numSMTPPort.Minimum = 1;
            numSMTPPort.Value = 587;
            numSMTPPort.Font = new Font("Segoe UI", 8.5F);
            numSMTPPort.BorderStyle = BorderStyle.FixedSingle;
            numSMTPPort.BackColor = Color.White;
            numSMTPPort.ForeColor = UITheme.ColorText;
            tlpSMTPRow.Controls.Add(numSMTPPort, 1, 1);

            chkSMTPSSL = new CheckBox();
            chkSMTPSSL.Text = "Enable SSL";
            chkSMTPSSL.Font = new Font("Segoe UI", 8.5F);
            chkSMTPSSL.ForeColor = UITheme.ColorText;
            chkSMTPSSL.Margin = new Padding(0);
            chkSMTPSSL.Anchor = AnchorStyles.Left;
            chkSMTPSSL.AutoSize = true;
            tlpSMTPRow.Controls.Add(chkSMTPSSL, 2, 1);

            // Row 1: Sender & Password
            TableLayoutPanel tlpSenderRow = new TableLayoutPanel();
            tlpSenderRow.Dock = DockStyle.Fill;
            tlpSenderRow.Margin = new Padding(0, 0, 0, (int)(6 * dpiScale));
            tlpSenderRow.ColumnCount = 2;
            tlpSenderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpSenderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpSenderRow.RowCount = 2;
            tlpSenderRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpSenderRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpEmail.Controls.Add(tlpSenderRow, 0, 1);

            Label lblSender = new Label();
            lblSender.Text = "Sender Email Address:";
            lblSender.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblSender.ForeColor = UITheme.ColorText;
            lblSender.Margin = new Padding(0, 0, (int)(12 * dpiScale), (int)(2 * dpiScale));
            lblSender.AutoSize = true;
            tlpSenderRow.Controls.Add(lblSender, 0, 0);

            Panel pnlSenderEmail = new Panel();
            pnlSenderEmail.Dock = DockStyle.Fill;
            pnlSenderEmail.Height = (int)(28 * dpiScale);
            pnlSenderEmail.Margin = new Padding(0, 0, (int)(12 * dpiScale), 0);
            tlpSenderRow.Controls.Add(pnlSenderEmail, 0, 1);

            txtSenderEmail = new TextBox();
            txtSenderEmail.Font = new Font("Segoe UI", 8.5F);
            pnlSenderEmail.Controls.Add(txtSenderEmail);
            UITheme.StyleTextBoxContainer(pnlSenderEmail, txtSenderEmail);

            Label lblPass = new Label();
            lblPass.Text = "App Password / SMTP Password:";
            lblPass.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblPass.ForeColor = UITheme.ColorText;
            lblPass.Margin = new Padding(0, 0, 0, (int)(2 * dpiScale));
            lblPass.AutoSize = true;
            tlpSenderRow.Controls.Add(lblPass, 1, 0);

            Panel pnlSenderPassword = new Panel();
            pnlSenderPassword.Dock = DockStyle.Fill;
            pnlSenderPassword.Height = (int)(28 * dpiScale);
            pnlSenderPassword.Margin = new Padding(0);
            tlpSenderRow.Controls.Add(pnlSenderPassword, 1, 1);

            txtSenderPassword = new TextBox();
            txtSenderPassword.PasswordChar = '●';
            txtSenderPassword.Font = new Font("Segoe UI", 8.5F);
            pnlSenderPassword.Controls.Add(txtSenderPassword);
            UITheme.StyleTextBoxContainer(pnlSenderPassword, txtSenderPassword);

            // Row 2: Recipient Label
            Label lblRecipient = new Label();
            lblRecipient.Text = "Recipient Email Address:";
            lblRecipient.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblRecipient.ForeColor = UITheme.ColorText;
            lblRecipient.Margin = new Padding(0, 0, 0, (int)(2 * dpiScale));
            lblRecipient.AutoSize = true;
            tlpEmail.Controls.Add(lblRecipient, 0, 2);

            // Row 3: Recipient Input
            Panel pnlRecipientEmail = new Panel();
            pnlRecipientEmail.Dock = DockStyle.Fill;
            pnlRecipientEmail.Height = (int)(28 * dpiScale);
            pnlRecipientEmail.Margin = new Padding(0, 0, 0, (int)(6 * dpiScale));
            tlpEmail.Controls.Add(pnlRecipientEmail, 0, 3);

            txtRecipientEmail = new TextBox();
            txtRecipientEmail.Font = new Font("Segoe UI", 8.5F);
            pnlRecipientEmail.Controls.Add(txtRecipientEmail);
            UITheme.StyleTextBoxContainer(pnlRecipientEmail, txtRecipientEmail);

            // Row 4: Subject Label
            Label lblSubject = new Label();
            lblSubject.Text = "Email Subject:";
            lblSubject.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblSubject.ForeColor = UITheme.ColorText;
            lblSubject.Margin = new Padding(0, (int)(4 * dpiScale), 0, (int)(2 * dpiScale));
            lblSubject.AutoSize = true;
            tlpEmail.Controls.Add(lblSubject, 0, 4);

            // Row 5: Subject Input
            Panel pnlSubject = new Panel();
            pnlSubject.Dock = DockStyle.Fill;
            pnlSubject.Height = (int)(28 * dpiScale);
            pnlSubject.Margin = new Padding(0, 0, 0, (int)(6 * dpiScale));
            tlpEmail.Controls.Add(pnlSubject, 0, 5);

            txtSubject = new TextBox();
            txtSubject.Font = new Font("Segoe UI", 8.5F);
            pnlSubject.Controls.Add(txtSubject);
            UITheme.StyleTextBoxContainer(pnlSubject, txtSubject);

            // Row 6: Body Label
            Label lblBody = new Label();
            lblBody.Text = "Email Message Body:";
            lblBody.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            lblBody.ForeColor = UITheme.ColorText;
            lblBody.Margin = new Padding(0, (int)(4 * dpiScale), 0, (int)(2 * dpiScale));
            lblBody.AutoSize = true;
            tlpEmail.Controls.Add(lblBody, 0, 6);

            // Row 7: Body Input (with multiline, scrollbars, and customized focus border container padding)
            Panel pnlBody = new Panel();
            pnlBody.Dock = DockStyle.Fill;
            pnlBody.Margin = new Padding(0, 0, 0, (int)(8 * dpiScale));
            pnlBody.Padding = new Padding(8, 6, 8, 6);
            tlpEmail.Controls.Add(pnlBody, 0, 7);

            txtBody = new TextBox();
            txtBody.Multiline = true;
            txtBody.ScrollBars = ScrollBars.Vertical;
            txtBody.BorderStyle = BorderStyle.None;
            txtBody.BackColor = UITheme.ColorInputBackground;
            txtBody.ForeColor = UITheme.ColorText;
            txtBody.Font = new Font("Segoe UI", 9F);
            txtBody.Dock = DockStyle.Fill;
            pnlBody.Controls.Add(txtBody);

            bool bodyFocused = false;
            txtBody.GotFocus += (s, e) => { bodyFocused = true; pnlBody.Invalidate(); };
            txtBody.LostFocus += (s, e) => { bodyFocused = false; pnlBody.Invalidate(); };
            pnlBody.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = pnlBody.ClientRectangle;
                rect.Width -= 1; rect.Height -= 1;
                using (var path = UITheme.GetRoundedRectanglePath(rect, 4))
                {
                    using (var brush = new SolidBrush(UITheme.ColorInputBackground))
                        e.Graphics.FillPath(brush, path);
                    Color borderCol = bodyFocused ? UITheme.ColorInputFocus : UITheme.ColorInputBorder;
                    int w = bodyFocused ? 2 : 1;
                    using (var pen = new Pen(borderCol, w))
                        e.Graphics.DrawPath(pen, path);
                }
            };

            // Row 8: Send Button
            Button btnSendEmail = new Button();
            btnSendEmail.Text = "Send Email Attachment";
            btnSendEmail.Dock = DockStyle.Fill;
            btnSendEmail.Height = (int)(38 * dpiScale);
            btnSendEmail.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            btnSendEmail.Click += BtnSendEmail_Click;
            UITheme.StyleButton(btnSendEmail, UITheme.ColorAccent, UITheme.ColorAccentHover, UITheme.ColorAccentPressed, Color.White);
            tlpEmail.Controls.Add(btnSendEmail, 0, 8);

            // --- Footer ---
            TableLayoutPanel tlpFooter = new TableLayoutPanel();
            tlpFooter.Dock = DockStyle.Fill;
            tlpFooter.Margin = new Padding(0);
            tlpFooter.ColumnCount = 2;
            tlpFooter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpFooter.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpFooter.RowCount = 1;
            tlpFooter.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpMain.Controls.Add(tlpFooter, 0, 2);

            Button btnClose = new Button();
            btnClose.Text = "Close Share Dashboard";
            btnClose.AutoSize = true;
            btnClose.Padding = new Padding((int)(16 * dpiScale), 0, (int)(16 * dpiScale), 0);
            btnClose.Height = (int)(32 * dpiScale);
            btnClose.DialogResult = DialogResult.OK;
            UITheme.StyleButton(btnClose, Color.FromArgb(243, 242, 241), Color.FromArgb(235, 235, 235), Color.FromArgb(225, 225, 225), UITheme.ColorText, 1, UITheme.ColorBorder);
            tlpFooter.Controls.Add(btnClose, 1, 0);
            this.CancelButton = btnClose;
        }

        private void LoadSettings()
        {
            if (File.Exists(settingsFilePath))
            {
                try
                {
                    string json = File.ReadAllText(settingsFilePath);
                    var loaded = JsonSerializer.Deserialize<EmailSettings>(json);
                    if (loaded != null)
                    {
                        emailSettings = loaded;
                    }
                }
                catch { /* Fail silently, use defaults */ }
            }

            // Populate settings fields
            txtSMTPHost.Text = emailSettings.Host;
            numSMTPPort.Value = emailSettings.Port;
            chkSMTPSSL.Checked = emailSettings.EnableSsl;
            txtSenderEmail.Text = emailSettings.SenderEmail;
            txtSenderPassword.Text = emailSettings.SenderPassword;
            txtRecipientEmail.Text = emailSettings.LastRecipientEmail;
            txtSubject.Text = emailSettings.LastSubject;
            txtBody.Text = emailSettings.LastBody;
        }

        private void SaveSettings()
        {
            emailSettings.Host = txtSMTPHost.Text;
            emailSettings.Port = (int)numSMTPPort.Value;
            emailSettings.EnableSsl = chkSMTPSSL.Checked;
            emailSettings.SenderEmail = txtSenderEmail.Text;
            emailSettings.SenderPassword = txtSenderPassword.Text;
            emailSettings.LastRecipientEmail = txtRecipientEmail.Text;
            emailSettings.LastSubject = txtSubject.Text;
            emailSettings.LastBody = txtBody.Text;

            try
            {
                string json = JsonSerializer.Serialize(emailSettings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(settingsFilePath, json);
            }
            catch { /* Fail silently */ }
        }

        private void BtnWAOpen_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtWhatsAppNumber.Text))
            {
                MessageBox.Show("Please enter a valid WhatsApp recipient phone number (including country code).", "WhatsApp Number Required", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string cleanNumber = System.Text.RegularExpressions.Regex.Replace(txtWhatsAppNumber.Text, @"[^\d]", "");
            if (cleanNumber.Length < 7)
            {
                MessageBox.Show("Please enter a complete phone number including your country code (e.g. 91 for India, followed by number).", "Invalid Phone Number", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // 1. Copy PDF path to Clipboard as a FileDropList
                var fileCollection = new StringCollection { signedFilePath };
                Clipboard.SetFileDropList(fileCollection);

                // 2. Open WA.me link
                string waUrl = $"https://wa.me/{cleanNumber}";
                Process.Start(new ProcessStartInfo
                {
                    FileName = waUrl,
                    UseShellExecute = true
                });

                MessageBox.Show("Document copied to Clipboard!\n\n1. WhatsApp chat will open in your default browser.\n2. Click inside the chat box.\n3. Press Ctrl + V to paste and instantly attach the file.", 
                    "Clipboard Ready", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to execute WhatsApp redirection: {ex.Message}", "WhatsApp Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSendEmail_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSMTPHost.Text) || string.IsNullOrWhiteSpace(txtSenderEmail.Text) || 
                string.IsNullOrWhiteSpace(txtSenderPassword.Text) || string.IsNullOrWhiteSpace(txtRecipientEmail.Text))
            {
                MessageBox.Show("Please complete all SMTP Server configurations and Recipient email inputs.", "Fields Required", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Save settings locally
            SaveSettings();

            Cursor.Current = Cursors.WaitCursor;
            Button? btn = sender as Button;
            if (btn != null) btn.Enabled = false;

            try
            {
                using (var mail = new MailMessage())
                {
                    mail.From = new MailAddress(txtSenderEmail.Text.Trim());
                    mail.To.Add(txtRecipientEmail.Text.Trim());
                    mail.Subject = txtSubject.Text.Trim();
                    mail.Body = txtBody.Text;
                    
                    // Attach signed PDF
                    mail.Attachments.Add(new Attachment(signedFilePath));

                    using (var smtp = new SmtpClient(txtSMTPHost.Text.Trim(), (int)numSMTPPort.Value))
                    {
                        smtp.Credentials = new NetworkCredential(txtSenderEmail.Text.Trim(), txtSenderPassword.Text);
                        smtp.EnableSsl = chkSMTPSSL.Checked;

                        smtp.Send(mail);
                    }
                }

                MessageBox.Show("Signed PDF document dispatched over email successfully!", "Email Dispatched", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to send email:\n{ex.Message}\n\nNote: For Gmail, please ensure you use a 16-character App Password rather than your standard account password.", "Email Delivery Failure", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
                if (btn != null) btn.Enabled = true;
            }
        }
    }
}
