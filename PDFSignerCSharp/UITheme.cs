using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GlowDigitTechnologiesPDFSigner
{
    public static class UITheme
    {
        // Fluent Light Theme Colors
        public static readonly Color ColorBackground = Color.FromArgb(248, 250, 252); // #F8FAFC Background
        public static readonly Color ColorCard = Color.FromArgb(255, 255, 255);       // Pure white cards
        public static readonly Color ColorBorder = Color.FromArgb(209, 213, 219);     // #D1D5DB Border
        public static readonly Color ColorText = Color.FromArgb(32, 31, 30);          // #201f1e charcoal primary
        public static readonly Color ColorTextSecondary = Color.FromArgb(96, 94, 92);  // #605e5c medium grey
        
        // Accents (Microsoft Blue)
        public static readonly Color ColorAccent = Color.FromArgb(0, 120, 215);       // #0078d4
        public static readonly Color ColorAccentHover = Color.FromArgb(16, 110, 190);  // #106ebe
        public static readonly Color ColorAccentPressed = Color.FromArgb(0, 90, 158);  // #005a9e
        
        // Semantic states
        public static readonly Color ColorSuccess = Color.FromArgb(22, 163, 74);        // #16A34A
        public static readonly Color ColorSuccessBg = Color.FromArgb(240, 253, 244);    // #F0FDF4
        public static readonly Color ColorWarning = Color.FromArgb(250, 204, 21);       // #FACC15 Warning
        public static readonly Color ColorWarningBg = Color.FromArgb(254, 243, 199);    // #FEF3C7
        public static readonly Color ColorError = Color.FromArgb(220, 38, 38);          // #DC2626
        public static readonly Color ColorErrorBg = Color.FromArgb(254, 242, 242);      // #FEF2F2
        
        // Input fields
        public static readonly Color ColorInputBackground = Color.FromArgb(255, 255, 255);
        public static readonly Color ColorInputBorder = Color.FromArgb(161, 159, 157); // #a19f9d
        public static readonly Color ColorInputFocus = Color.FromArgb(0, 120, 215);

        /// <summary>
        /// Generates a rounded rectangle path using GDI+
        /// </summary>
        public static GraphicsPath GetRoundedRectanglePath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            
            if (radius <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }

            path.StartFigure();
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// Sets a white card style with rounded corners and subtle border
        /// </summary>
        public static void StyleCard(Panel card, int radius)
        {
            card.BackColor = ColorCard;
            card.Resize += (s, e) => {
                card.Invalidate();
            };
            card.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = card.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = GetRoundedRectanglePath(rect, radius))
                {
                    using (var brush = new SolidBrush(ColorCard))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    using (var pen = new Pen(ColorBorder, 1))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            };
        }

        /// <summary>
        /// Backward-compatible button styling — delegates to StyleRoundedButton with 6px radius.
        /// </summary>
        public static void StyleButton(Button btn, Color bg, Color hoverBg, Color pressedBg, Color fg, int borderWidth = 0, Color? borderColor = null)
        {
            StyleRoundedButton(btn, bg, hoverBg, pressedBg, fg, 6, borderWidth > 0 ? borderColor : null);
        }

        /// <summary>
        /// Owner-drawn rounded button with 6px corners, hover/pressed states, and optional border.
        /// </summary>
        public static void StyleRoundedButton(Button btn, Color bg, Color hoverBg, Color pressedBg, Color fg, int radius = 6, Color? borderColor = null)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btn.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btn.BackColor = Color.Transparent;
            btn.ForeColor = fg;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;

            string stateKey = "_btnState";
            btn.Tag = stateKey; // clear old tag

            // State tracking via name-based approach
            Color currentBg = bg;
            Color border = borderColor ?? Color.Transparent;

            // Remove previous paint handlers to avoid stacking
            // We use a unique key to track
            btn.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = btn.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = GetRoundedRectanglePath(rect, radius))
                {
                    using (var brush = new SolidBrush(currentBg))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    if (border != Color.Transparent)
                    {
                        using (var pen = new Pen(border, 1))
                        {
                            e.Graphics.DrawPath(pen, path);
                        }
                    }
                }
                // Draw text centered
                TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font, btn.ClientRectangle, btn.Enabled ? btn.ForeColor : ColorTextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };

            btn.MouseEnter += (s, e) => {
                if (btn.Enabled) { currentBg = hoverBg; btn.Invalidate(); }
            };
            btn.MouseLeave += (s, e) => {
                if (btn.Enabled) { currentBg = bg; btn.Invalidate(); }
            };
            btn.MouseDown += (s, e) => {
                if (btn.Enabled) { currentBg = pressedBg; btn.Invalidate(); }
            };
            btn.MouseUp += (s, e) => {
                if (btn.Enabled) { currentBg = hoverBg; btn.Invalidate(); }
            };
            btn.EnabledChanged += (s, e) => {
                currentBg = btn.Enabled ? bg : Color.FromArgb(240, 240, 240);
                btn.Invalidate();
            };
        }

        /// <summary>
        /// Wraps a TextBox in a custom-drawn panel container to paint rounded corners and focus border highlights.
        /// </summary>
        public static void StyleTextBoxContainer(Panel container, TextBox txt)
        {
            container.BackColor = ColorCard;
            txt.BorderStyle = BorderStyle.None;
            txt.BackColor = ColorInputBackground;
            txt.ForeColor = ColorText;
            txt.Font = new Font("Segoe UI", 9.5F);

            // Position TextBox inside container
            txt.Location = new Point(8, (container.Height - txt.Height) / 2);
            txt.Width = container.Width - 16;

            // Update textbox width dynamically and force full repaint to clear old borders on resize
            container.Resize += (s, e) => {
                txt.Width = container.Width - 16;
                txt.Location = new Point(8, (container.Height - txt.Height) / 2);
                container.Invalidate();
            };

            bool isFocused = false;
            txt.GotFocus += (s, e) => { isFocused = true; container.Invalidate(); };
            txt.LostFocus += (s, e) => { isFocused = false; container.Invalidate(); };

            container.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = container.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = GetRoundedRectanglePath(rect, 4))
                {
                    using (var brush = new SolidBrush(ColorInputBackground))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    Color borderCol = isFocused ? ColorInputFocus : ColorInputBorder;
                    int width = isFocused ? 2 : 1;
                    using (var pen = new Pen(borderCol, width))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            };
        }

        /// <summary>
        /// Styles a ComboBox custom dropdown select box inside a container panel.
        /// </summary>
        public static void StyleComboBoxContainer(Panel container, ComboBox cmb)
        {
            container.BackColor = ColorCard;
            cmb.FlatStyle = FlatStyle.Flat;
            cmb.BackColor = ColorInputBackground;
            cmb.ForeColor = ColorText;
            cmb.Font = new Font("Segoe UI", 9.5F);

            // Custom dropdown item drawing handler
            cmb.DrawMode = DrawMode.OwnerDrawFixed;
            cmb.DrawItem += (s, e) => {
                if (e.Index < 0) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                Color bg = isSelected ? ColorAccent : ColorInputBackground;
                Color fg = isSelected ? Color.White : ColorText;
                using (var brush = new SolidBrush(bg))
                {
                    e.Graphics.FillRectangle(brush, e.Bounds);
                }
                TextRenderer.DrawText(e.Graphics, cmb.Items[e.Index].ToString(), cmb.Font, e.Bounds, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            };

            cmb.Location = new Point(4, (container.Height - cmb.PreferredHeight) / 2);
            cmb.Width = container.Width - 8;

            // Update combobox width dynamically and force full repaint to clear old borders on resize
            container.Resize += (s, e) => {
                cmb.Width = container.Width - 8;
                cmb.Location = new Point(4, (container.Height - cmb.PreferredHeight) / 2);
                container.Invalidate();
            };

            bool isFocused = false;
            cmb.GotFocus += (s, e) => { isFocused = true; container.Invalidate(); };
            cmb.LostFocus += (s, e) => { isFocused = false; container.Invalidate(); };

            container.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = container.ClientRectangle;
                rect.Width -= 1;
                rect.Height -= 1;
                using (var path = GetRoundedRectanglePath(rect, 4))
                {
                    using (var brush = new SolidBrush(ColorInputBackground))
                    {
                        e.Graphics.FillPath(brush, path);
                    }
                    Color borderCol = isFocused ? ColorInputFocus : ColorInputBorder;
                    int width = isFocused ? 2 : 1;
                    using (var pen = new Pen(borderCol, width))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            };
        }

        /// <summary>
        /// Primary button: Solid accent background, white text, bold 10pt, 6px rounded corners.
        /// Use for the main call-to-action (e.g., "Apply Digital Signature").
        /// </summary>
        public static void StylePrimaryButton(Button btn)
        {
            btn.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            StyleRoundedButton(btn, ColorAccent, ColorAccentHover, ColorAccentPressed, Color.White);
        }

        /// <summary>
        /// Secondary button: White background, accent border, accent text, bold 9pt, 6px rounded corners.
        /// Use for important but non-primary actions (e.g., "Browse...", "Refresh").
        /// </summary>
        public static void StyleSecondaryButton(Button btn)
        {
            btn.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            StyleRoundedButton(btn, Color.White, Color.FromArgb(232, 243, 255), Color.FromArgb(204, 229, 255), ColorAccent, 6, ColorAccent);
        }

        /// <summary>
        /// Tertiary button: White background, light grey border, charcoal text, 9pt, 6px rounded corners.
        /// Use for supplementary actions (e.g., "Signature Appearance", "Share").
        /// </summary>
        public static void StyleTertiaryButton(Button btn)
        {
            btn.Font = new Font("Segoe UI", 9F);
            StyleRoundedButton(btn, Color.White, Color.FromArgb(243, 242, 241), Color.FromArgb(237, 235, 233), ColorText, 6, ColorBorder);
        }

        /// <summary>
        /// Styles the native Windows title bar using DWM API (Windows 11 caption/text coloring)
        /// </summary>
        public static void StyleTitleBar(Form form)
        {
            try
            {
                // DWMWA_CAPTION_COLOR = 35, DWMWA_TEXT_COLOR = 36
                int captionColor = 0xD47800; // Blue #0078D4 in COLORREF (BBGGRR -> D47800)
                int textColor = 0xFFFFFF;    // White #FFFFFF
                
                int hr = DwmSetWindowAttribute(form.Handle, 35, ref captionColor, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 36, ref textColor, sizeof(int));
            }
            catch
            {
                // Fallback gracefully on systems that do not support custom title bar colors
            }
        }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }
}

