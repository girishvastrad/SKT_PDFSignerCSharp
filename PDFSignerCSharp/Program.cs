using System;
using System.Windows.Forms;
using System.Threading;

namespace GlowDigitTechnologiesPDFSigner
{
    internal static class Program
    {
        private static Mutex? mutex = null;
        private const string APP_GUID = "8F6F0AC4-B9A1-45fd-A8CF-72F04E6BDD11";

        [STAThread]
        static void Main()
        {
            // Check for single instance
            bool createdNew;
            mutex = new Mutex(true, APP_GUID, out createdNew);

            if (!createdNew)
            {
                MessageBox.Show("Sukirthi Technologies PDF Signer is already running.", 
                    "Already Running", 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Information);
                return;
            }

            // Configure DPI awareness
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Check license status
            if (!LicenseManager.IsLicensed())
            {
                if (!LicenseManager.IsTrialValid())
                {
                    MessageBox.Show("Your trial period has expired. Please activate a license to continue.",
                        "Trial Expired", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    
                    using (var activationForm = new LicenseActivationForm())
                    {
                        if (activationForm.ShowDialog() != DialogResult.OK)
                        {
                            return; // Exit if not activated
                        }
                    }
                }
            }

            Application.Run(new MainForm());
            
            // Release mutex when application closes
            mutex?.ReleaseMutex();
        }
    }
}
