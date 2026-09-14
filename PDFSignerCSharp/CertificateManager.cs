using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Linq;

namespace GlowDigitTechnologiesPDFSigner
{
    /// <summary>
    /// Certificate information class
    /// </summary>
    public class CertificateInfo
    {
        public string Subject { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public DateTime NotBefore { get; set; }
        public DateTime NotAfter { get; set; }
        public bool IsValid { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public string StoreLocation { get; set; } = string.Empty;
        public bool IsUSBToken { get; set; }
        public string? TokenType { get; set; }
        public string? CSPProvider { get; set; }
        public X509Certificate2 Certificate { get; set; } = null!;
        
        public override string ToString()
        {
            return Subject;
        }
    }

    /// <summary>
    /// Certificate Manager for Windows Certificate Store
    /// Provides enhanced USB token and smart card detection
    /// </summary>
    public class CertificateManager
    {
        private static readonly string[] HYP2003_PROVIDERS = new[]
        {
            "ePass2003",
            "HyperPKI",
            "Feitian",
            "ePass 2003",
            "Feitian ePass2003"
        };

        /// <summary>
        /// List all certificates with private keys from Windows Certificate Store
        /// </summary>
        public List<CertificateInfo> ListSystemCertificates()
        {
            var certificates = new List<CertificateInfo>();

            // Search in Current User stores
            certificates.AddRange(EnumerateCertificates(StoreLocation.CurrentUser, StoreName.My));
            certificates.AddRange(EnumerateCertificates(StoreLocation.CurrentUser, StoreName.Root));
            certificates.AddRange(EnumerateCertificates(StoreLocation.CurrentUser, StoreName.CertificateAuthority));

            // Also search Local Machine stores (for some USB tokens)
            try
            {
                certificates.AddRange(EnumerateCertificates(StoreLocation.LocalMachine, StoreName.My));
            }
            catch
            {
                // May not have permission, skip
            }

            // Remove duplicates based on serial number
            return certificates
                .GroupBy(c => c.SerialNumber)
                .Select(g => g.First())
                .ToList();
        }

        /// <summary>
        /// List all certificates (alias for ListSystemCertificates)
        /// </summary>
        public List<CertificateInfo> ListCertificates()
        {
            return ListSystemCertificates();
        }

        /// <summary>
        /// Enumerate certificates from a specific store
        /// </summary>
        private List<CertificateInfo> EnumerateCertificates(StoreLocation location, StoreName storeName)
        {
            var certificates = new List<CertificateInfo>();

            try
            {
                using (var store = new X509Store(storeName, location))
                {
                    store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

                    foreach (X509Certificate2 cert in store.Certificates)
                    {
                        try
                        {
                            // Only include certificates with private keys
                            if (cert.HasPrivateKey)
                            {
                                var certInfo = new CertificateInfo
                                {
                                    Subject = GetSubjectCN(cert),
                                    Issuer = GetIssuerCN(cert),
                                    SerialNumber = cert.SerialNumber,
                                    NotBefore = cert.NotBefore,
                                    NotAfter = cert.NotAfter,
                                    IsValid = IsCertificateValid(cert),
                                    StoreName = storeName.ToString(),
                                    StoreLocation = location.ToString(),
                                    Certificate = cert
                                };

                                // Detect USB token
                                DetectUSBToken(cert, certInfo);

                                certificates.Add(certInfo);
                            }
                        }
                        catch
                        {
                            // Skip certificates that can't be processed
                            continue;
                        }
                    }

                    store.Close();
                }
            }
            catch
            {
                // Store not accessible, return empty list
            }

            return certificates;
        }

        /// <summary>
        /// Detect if certificate is from USB token (HYP2003, etc.)
        /// </summary>
        private void DetectUSBToken(X509Certificate2 cert, CertificateInfo certInfo)
        {
            try
            {
                // Get the private key using modern API
                var rsa = cert.GetRSAPrivateKey();
                if (rsa is RSACryptoServiceProvider rsaCsp)
                {
                    var cspKeyContainerInfo = rsaCsp.CspKeyContainerInfo;
                    var providerName = cspKeyContainerInfo.ProviderName;

                    // Check if provider name matches HYP2003 patterns
                    foreach (var provider in HYP2003_PROVIDERS)
                    {
                        if (providerName != null && 
                            providerName.IndexOf(provider, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            certInfo.IsUSBToken = true;
                            certInfo.TokenType = "HYP2003";
                            certInfo.CSPProvider = providerName;
                            break;
                        }
                    }

                    // Check for other smart card providers
                    if (!certInfo.IsUSBToken && providerName != null)
                    {
                        if (providerName.Contains("Smart Card", StringComparison.OrdinalIgnoreCase) ||
                            providerName.Contains("Token", StringComparison.OrdinalIgnoreCase))
                        {
                            certInfo.IsUSBToken = true;
                            certInfo.TokenType = "Smart Card/Token";
                            certInfo.CSPProvider = providerName;
                        }
                    }
                }
                else if (rsa is RSACng rsaCng)
                {
                    // CNG (Cryptography Next Generation) keys
                    var key = rsaCng.Key;
                    var providerName = key.Provider.Provider;

                    if (providerName != null)
                    {
                        if (providerName.Contains("Smart Card", StringComparison.OrdinalIgnoreCase) ||
                            providerName.Contains("Token", StringComparison.OrdinalIgnoreCase))
                        {
                            certInfo.IsUSBToken = true;
                            certInfo.TokenType = "Smart Card/Token (CNG)";
                            certInfo.CSPProvider = providerName;
                        }
                    }
                }
            }
            catch
            {
                // Error detecting token, leave as false
            }
        }

        /// <summary>
        /// Get Common Name from subject
        /// </summary>
        private string GetSubjectCN(X509Certificate2 cert)
        {
            var subject = cert.Subject;
            var parts = subject.Split(',');
            foreach (var part in parts)
            {
                var trimmed = part.Trim();
                if (trimmed.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
                {
                    return trimmed.Substring(3);
                }
            }
            return subject;
        }

        /// <summary>
        /// Get Common Name from issuer
        /// </summary>
        private string GetIssuerCN(X509Certificate2 cert)
        {
            var issuer = cert.Issuer;
            var parts = issuer.Split(',');
            foreach (var part in parts)
            {
                var trimmed = part.Trim();
                if (trimmed.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
                {
                    return trimmed.Substring(3);
                }
            }
            return issuer;
        }

        /// <summary>
        /// Check if certificate is currently valid
        /// </summary>
        private bool IsCertificateValid(X509Certificate2 cert)
        {
            var now = DateTime.Now;
            return now >= cert.NotBefore && now <= cert.NotAfter;
        }

        /// <summary>
        /// Load certificate from PFX file
        /// </summary>
        public X509Certificate2 LoadPFXCertificate(string pfxPath, string password)
        {
            try
            {
                var cert = new X509Certificate2(pfxPath, password, 
                    X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);
                
                if (!cert.HasPrivateKey)
                {
                    throw new Exception("Certificate does not have a private key");
                }

                return cert;
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to load PFX certificate: {ex.Message}", ex);
            }
        }
    }
}
