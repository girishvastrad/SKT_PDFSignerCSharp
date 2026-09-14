using System;
using System.Windows.Forms;

namespace GlowDigitTechnologiesPDFSigner
{
    /// <summary>
    /// License activation dialog
    /// </summary>
    public partial class LicenseActivationForm : Form
    {
        // UI Controls
        private TextBox? txtHardwareId;
        private TextBox? txtLicenseKey;
        private Label? lblTrialInfo;
        private Label? lblLicenseKeyLabel;
        private Label? lblInstructions;
        private Button? btnActivate;

        // Design System Colors
        private readonly System.Drawing.Color ColorPrimary = System.Drawing.Color.FromArgb(0, 90, 158);
        private readonly System.Drawing.Color ColorAccent = System.Drawing.Color.FromArgb(0, 120, 215);
        private readonly System.Drawing.Color ColorBackground = System.Drawing.Color.FromArgb(243, 242, 241);
        private readonly System.Drawing.Color ColorCard = System.Drawing.Color.White;
        private readonly System.Drawing.Color ColorText = System.Drawing.Color.FromArgb(32, 31, 30);
        private readonly System.Drawing.Color ColorBorder = System.Drawing.Color.FromArgb(237, 235, 233);

        public LicenseActivationForm()
        {
            InitializeComponent();
            LoadLicenseInfo();
        }

        private void InitializeComponent()
        {
            this.Text = "Product Activation";
            this.ClientSize = new System.Drawing.Size(550, 360);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = UITheme.ColorBackground;
            this.Font = new System.Drawing.Font("Segoe UI", 9F);

            // Title Label and Separator removed to save space

            // Main Card
            Panel pnlCard = new Panel();
            pnlCard.Location = new System.Drawing.Point(20, 20);
            pnlCard.Size = new System.Drawing.Size(510, 270);
            UITheme.StyleCard(pnlCard, 8);
            this.Controls.Add(pnlCard);

            // Hardware ID Section
            Label lblHardwareIdLabel = new Label();
            lblHardwareIdLabel.Text = "HARDWARE ID (Share this with support)";
            lblHardwareIdLabel.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            lblHardwareIdLabel.ForeColor = UITheme.ColorAccent;
            lblHardwareIdLabel.Location = new System.Drawing.Point(20, 20);
            lblHardwareIdLabel.AutoSize = true;
            pnlCard.Controls.Add(lblHardwareIdLabel);

            Panel pnlHardwareIdContainer = new Panel();
            pnlHardwareIdContainer.Location = new System.Drawing.Point(20, 45);
            pnlHardwareIdContainer.Size = new System.Drawing.Size(470, 30);
            pnlCard.Controls.Add(pnlHardwareIdContainer);

            txtHardwareId = new TextBox();
            txtHardwareId.ReadOnly = true;
            pnlHardwareIdContainer.Controls.Add(txtHardwareId);
            UITheme.StyleTextBoxContainer(pnlHardwareIdContainer, txtHardwareId);
            txtHardwareId.BackColor = System.Drawing.Color.FromArgb(248, 248, 248);

            // License Key Section
            lblLicenseKeyLabel = new Label();
            lblLicenseKeyLabel.Text = "ENTER LICENSE KEY";
            lblLicenseKeyLabel.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
            lblLicenseKeyLabel.ForeColor = UITheme.ColorAccent;
            lblLicenseKeyLabel.Location = new System.Drawing.Point(20, 95);
            lblLicenseKeyLabel.AutoSize = true;
            pnlCard.Controls.Add(lblLicenseKeyLabel);

            Panel pnlLicenseKeyContainer = new Panel();
            pnlLicenseKeyContainer.Location = new System.Drawing.Point(20, 120);
            pnlLicenseKeyContainer.Size = new System.Drawing.Size(470, 30);
            pnlCard.Controls.Add(pnlLicenseKeyContainer);

            txtLicenseKey = new TextBox();
            txtLicenseKey.PlaceholderText = "XXXXX-XXXXX-XXXXX-XXXXX";
            pnlLicenseKeyContainer.Controls.Add(txtLicenseKey);
            UITheme.StyleTextBoxContainer(pnlLicenseKeyContainer, txtLicenseKey);

            // Instructions
            lblInstructions = new Label();
            lblInstructions.Text = "To obtain a license key, please email support@sukirthi.com\nwith your Hardware ID or call +91 78290 02828.";
            lblInstructions.Location = new System.Drawing.Point(20, 160);
            lblInstructions.Size = new System.Drawing.Size(470, 60);
            lblInstructions.ForeColor = UITheme.ColorTextSecondary;
            pnlCard.Controls.Add(lblInstructions);

            // Trial Info
            lblTrialInfo = new Label();
            lblTrialInfo.Location = new System.Drawing.Point(20, 215);
            lblTrialInfo.Size = new System.Drawing.Size(470, 50);
            lblTrialInfo.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Italic);
            pnlCard.Controls.Add(lblTrialInfo);

            // Buttons
            Button btnCancel = new Button();
            btnCancel.Text = "Close";
            btnCancel.Size = new System.Drawing.Size(100, 35);
            btnCancel.Location = new System.Drawing.Point(430, 305);
            btnCancel.DialogResult = DialogResult.Cancel;
            StyleButton(btnCancel, false);
            this.Controls.Add(btnCancel);

            btnActivate = new Button();
            btnActivate.Text = "Activate Now";
            btnActivate.Size = new System.Drawing.Size(120, 35);
            btnActivate.Location = new System.Drawing.Point(300, 305);
            btnActivate.Click += BtnActivate_Click;
            StyleButton(btnActivate, true);
            this.Controls.Add(btnActivate);

            this.CancelButton = btnCancel;
        }

        private void StyleButton(Button btn, bool isPrimary)
        {
            if (isPrimary)
            {
                UITheme.StyleButton(btn, UITheme.ColorAccent, UITheme.ColorAccentHover, UITheme.ColorAccentPressed, System.Drawing.Color.White);
            }
            else
            {
                UITheme.StyleButton(btn, System.Drawing.Color.FromArgb(243, 242, 241), System.Drawing.Color.FromArgb(235, 235, 235), System.Drawing.Color.FromArgb(225, 225, 225), UITheme.ColorText, 1, UITheme.ColorBorder);
            }
        }

        private void LoadLicenseInfo()
        {
            if (txtHardwareId != null)
            {
                txtHardwareId.Text = LicenseManager.GetHardwareId();
            }

            DateTime? expiryDate = LicenseManager.GetLicenseExpiryDate();
            bool isLicensed = expiryDate != null && LicenseManager.IsLicensed();

            if (isLicensed)
            {
                // Hide activation controls
                if (lblLicenseKeyLabel != null) lblLicenseKeyLabel.Visible = false;
                if (txtLicenseKey != null)
                {
                    txtLicenseKey.Visible = false;
                    if (txtLicenseKey.Parent is Panel pnl) pnl.Visible = false;
                }
                if (btnActivate != null) btnActivate.Visible = false;

                if (lblInstructions != null) 
                {
                    lblInstructions.Text = "For support or license renewals, please email support@sukirthi.com\nor call +91 78290 02828.";
                    lblInstructions.Location = new System.Drawing.Point(20, 240);
                }

                if (lblTrialInfo != null)
                {
                    // Move it to where the hardware ID or license key was
                    lblTrialInfo.Location = new System.Drawing.Point(20, 90);
                    lblTrialInfo.Size = new System.Drawing.Size(470, 140);
                    lblTrialInfo.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
                    lblTrialInfo.ForeColor = System.Drawing.Color.FromArgb(16, 124, 16);

                    if (expiryDate == DateTime.MaxValue)
                    {
                        lblTrialInfo.Text = "✔ License: Active (Permanent)";
                    }
                    else
                    {
                        int daysLeft = (int)(expiryDate!.Value - DateTime.Now).TotalDays;
                        lblTrialInfo.Text = $"✔ License: Active\n\nExpiry Date: {expiryDate.Value:dd MMM yyyy}\nDays Remaining: {daysLeft}";
                    }
                }
                
                // Adjust card and window size
                this.ClientSize = new System.Drawing.Size(550, 390);
                foreach(Control c in this.Controls) {
                    if (c is Panel p && p.Dock != DockStyle.Top && p.Height > 10) {
                        p.Height = 310;
                    }
                    if (c is Button b) {
                        b.Top = 340;
                    }
                }
            }
            else
            {
                if (lblTrialInfo != null)
                {
                    int remainingDays = LicenseManager.GetRemainingTrialDays();
                    lblTrialInfo.Text = $"⚠ Trial Period: {remainingDays} days remaining";
                    lblTrialInfo.ForeColor = remainingDays > 7 ? System.Drawing.Color.FromArgb(216, 59, 1) : System.Drawing.Color.Red;
                }
            }
        }

        private void BtnActivate_Click(object? sender, EventArgs e)
        {
            if (txtLicenseKey == null || string.IsNullOrWhiteSpace(txtLicenseKey.Text))
            {
                MessageBox.Show("Please enter a license key.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (LicenseManager.ActivateLicense(txtLicenseKey.Text))
            {
                DateTime? expiry = LicenseManager.GetLicenseExpiryDate();
                string expiryMsg = expiry != null && expiry != DateTime.MaxValue
                    ? $"\nValid until: {expiry.Value:dd MMM yyyy}"
                    : "";
                MessageBox.Show($"License activated successfully!{expiryMsg}", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show("Invalid license key. Please check and try again.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

