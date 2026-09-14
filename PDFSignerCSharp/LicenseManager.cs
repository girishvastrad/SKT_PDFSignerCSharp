using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Management;
using System.Linq;
using Microsoft.Win32;

namespace GlowDigitTechnologiesPDFSigner
{
    /// <summary>
    /// Manages license activation and validation
    /// </summary>
    public class LicenseManager
    {
        private static readonly string LICENSE_FILE = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "license.key");
        private const int TRIAL_DAYS = 10;
        
        // Secret registry key path for trial tracking
        private const string SECRET_REG_KEY = @"Software\Classes\CLSID\{A1B2C3D4-E5F6-7890-1234-56789ABCDEF0}";
        private const string SECRET_REG_VAL = "Data";

        /// <summary>
        /// Check if application is licensed
        /// </summary>
        public static bool IsLicensed()
        {
            try
            {
                if (!File.Exists(LICENSE_FILE))
                    return false;

                string encryptedLicense = File.ReadAllText(LICENSE_FILE);
                string hardwareId = GetHardwareId();
                
                // Decrypt and validate license
                string decrypted = DecryptString(encryptedLicense, hardwareId);
                
                if (decrypted.StartsWith("VALID:"))
                {
                    string[] parts = decrypted.Split(':');
                    if (parts.Length >= 3)
                    {
                        string licenseHwId = parts[1];
                        // Rejoin remaining parts since ISO date contains ':'
                        string expiryDate = string.Join(":", parts, 2, parts.Length - 2);
                        
                        if (licenseHwId == hardwareId)
                        {
                            if (expiryDate == "PERMANENT" || DateTime.Parse(expiryDate) > DateTime.Now)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            catch
            {
                // License validation failed
            }

            return false;
        }

        /// <summary>
        /// Check if trial period is valid
        /// </summary>
        public static bool IsTrialValid()
        {
            try
            {
                DateTime installDate = GetOrResetInstallDate();
                TimeSpan elapsed = DateTime.Now - installDate;
                return elapsed.TotalDays <= TRIAL_DAYS;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Returns the stored install date from a hidden registry key.
        /// If not found, initializes it to today.
        /// </summary>
        private static DateTime GetOrResetInstallDate()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(SECRET_REG_KEY, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(SECRET_REG_VAL);
                        if (val != null)
                        {
                            string content = val.ToString();
                            try
                            {
                                return DateTime.Parse(content);
                            }
                            catch
                            {
                                // Corrupt data, fall through to reset
                            }
                        }
                    }
                }
            }
            catch
            {
                // Access issues, fall through
            }

            // If we get here, either it's a fresh install or the key was deleted/corrupt.
            // Create/overwrite it with the current date.
            DateTime newInstallDate = DateTime.Now;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(SECRET_REG_KEY))
                {
                    if (key != null)
                    {
                        key.SetValue(SECRET_REG_VAL, newInstallDate.ToString("o")); // ISO 8601
                    }
                }
            }
            catch
            {
                // Ignore registry write errors, just use current date
            }

            return newInstallDate;
        }

        /// <summary>
        /// Get remaining trial days
        /// </summary>
        public static int GetRemainingTrialDays()
        {
            try
            {
                DateTime installDate = GetOrResetInstallDate();
                TimeSpan elapsed = DateTime.Now - installDate;
                int remaining = TRIAL_DAYS - (int)elapsed.TotalDays;
                return Math.Max(0, remaining);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Get the license expiry date (null if not licensed)
        /// </summary>
        public static DateTime? GetLicenseExpiryDate()
        {
            try
            {
                if (!File.Exists(LICENSE_FILE))
                    return null;

                string encryptedLicense = File.ReadAllText(LICENSE_FILE);
                string hardwareId = GetHardwareId();
                string decrypted = DecryptString(encryptedLicense, hardwareId);

                if (decrypted.StartsWith("VALID:"))
                {
                    string[] parts = decrypted.Split(':');
                    if (parts.Length >= 3)
                    {
                        string licenseHwId = parts[1];
                        // Rejoin remaining parts in case the ISO date contains ':'
                        string expiryDate = string.Join(":", parts, 2, parts.Length - 2);

                        if (licenseHwId == hardwareId)
                        {
                            if (expiryDate == "PERMANENT")
                                return DateTime.MaxValue;
                            return DateTime.Parse(expiryDate);
                        }
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        /// <summary>
        /// Activate license with key
        /// </summary>
        public static bool ActivateLicense(string licenseKey)
        {
            try
            {
                // Validate license key format
                if (string.IsNullOrWhiteSpace(licenseKey))
                    return false;

                // Remove dashes and spaces
                licenseKey = licenseKey.Replace("-", "").Replace(" ", "").ToUpper();

                // Validate the key against the expected hardware-bound key
                string hardwareId = GetHardwareId();
                string expectedKey = GenerateLicenseKey(hardwareId).Replace("-", "");

                if (licenseKey != expectedKey)
                    return false;

                // If a license.key file already exists (pre-placed with a custom expiry),
                // verify it decrypts correctly for this hardware — and keep it as-is so
                // the custom date is preserved.
                if (File.Exists(LICENSE_FILE))
                {
                    try
                    {
                        string existingEncrypted = File.ReadAllText(LICENSE_FILE);
                        string existingDecrypted = DecryptString(existingEncrypted, hardwareId);

                        if (existingDecrypted.StartsWith("VALID:"))
                        {
                            string[] parts = existingDecrypted.Split(':');
                            if (parts.Length >= 3 && parts[1] == hardwareId)
                            {
                                // The pre-placed file is valid for this machine — keep it.
                                return true;
                            }
                        }
                    }
                    catch
                    {
                        // Existing file is corrupt or for a different machine; fall through
                        // to generate a new 1-year license below.
                    }
                }

                // No valid pre-placed file found — generate a standard 1-year license.
                DateTime expiryDate = DateTime.Now.AddYears(1);
                string licenseData = $"VALID:{hardwareId}:{expiryDate:O}";
                string encrypted = EncryptString(licenseData, hardwareId);
                File.WriteAllText(LICENSE_FILE, encrypted);
                return true;
            }
            catch
            {
                // Activation failed
            }

            return false;
        }

        /// <summary>
        /// Get hardware ID for this machine
        /// </summary>
        public static string GetHardwareId()
        {
            try
            {
                string cpuId = GetCpuId();
                string diskId = GetDiskId();
                string combined = cpuId + diskId;

                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(combined));
                    return Convert.ToBase64String(hash).Substring(0, 16).Replace("/", "").Replace("+", "");
                }
            }
            catch
            {
                return "DEFAULT_HW_ID";
            }
        }

        private static string GetCpuId()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return obj["ProcessorId"]?.ToString() ?? "CPU";
                    }
                }
            }
            catch { }
            return "CPU";
        }

        private static string GetDiskId()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_DiskDrive"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string serial = obj["SerialNumber"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(serial))
                            return serial;
                    }
                }
            }
            catch { }
            return "DISK";
        }

        /// <summary>
        /// Generate license key for hardware ID (for testing/demo)
        /// </summary>
        public static string GenerateLicenseKey(string hardwareId)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes("GLOWDIGIT" + hardwareId));
                string key = BitConverter.ToString(hash).Replace("-", "").Substring(0, 20);
                
                // Format as XXXXX-XXXXX-XXXXX-XXXXX
                return $"{key.Substring(0, 5)}-{key.Substring(5, 5)}-{key.Substring(10, 5)}-{key.Substring(15, 5)}";
            }
        }

        private static string EncryptString(string plainText, string key)
        {
            byte[] keyBytes = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(key));
            using (Aes aes = Aes.Create())
            {
                aes.Key = keyBytes;
                aes.GenerateIV();

                using (MemoryStream ms = new MemoryStream())
                {
                    ms.Write(aes.IV, 0, aes.IV.Length);
                    using (CryptoStream cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                        cs.Write(plainBytes, 0, plainBytes.Length);
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        private static string DecryptString(string cipherText, string key)
        {
            byte[] keyBytes = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(key));
            byte[] cipherBytes = Convert.FromBase64String(cipherText);

            using (Aes aes = Aes.Create())
            {
                aes.Key = keyBytes;
                byte[] iv = new byte[16];
                Array.Copy(cipherBytes, 0, iv, 0, 16);
                aes.IV = iv;

                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(cipherBytes, 16, cipherBytes.Length - 16);
                    }
                    return Encoding.UTF8.GetString(ms.ToArray());
                }
            }
        }
    }
}
