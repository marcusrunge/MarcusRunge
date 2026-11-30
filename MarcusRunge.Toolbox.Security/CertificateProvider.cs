using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace MarcusRunge.Toolbox.Security
{
    /// <summary>
    /// This class provides functionality to create self-signed certificates for development and testing purposes. It allows you to generate a certificate with a specified common name, RSA key size, and validity period. The generated certificate is exported in PKCS#12 format and can be loaded into the Windows certificate store or used directly in applications that require SSL/TLS certificates.
    /// </summary>
    /// <remarks>
    /// Uses RSA (default 2048 bit), SHA-256, and RSASignaturePadding.Pkcs1. Adds
    /// BasicConstraints, KeyUsage (DigitalSignature, KeyEncipherment), EnhancedKeyUsage (Server Authentication),
    /// SubjectAlternativeName and SubjectKeyIdentifier. Exports as PKCS#12 (PFX) with the specified password
    /// and loads the certificate with X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.Exportable.
    /// Validity start is UTC-Now minus five minutes; validity duration defaults to 5 years.
    /// </remarks>
    [SupportedOSPlatform("windows")]
    public class CertificateProvider
    {
        /// <summary>
        /// Creates a self-signed certificate for development and testing purposes.
        /// </summary>
        /// <param name="password">The password for the PKCS#12 export.</param>
        /// <param name="commonName">The common name for the certificate.</param>
        /// <param name="rsaKeySize">The size of the RSA key (default is 2048).</param>
        /// <param name="years">The number of years the certificate is valid (default is 5).</param>
        /// <returns>The created X509Certificate2 instance.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="password"/> or <paramref name="commonName"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="commonName"/> is not a valid DNS name.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="rsaKeySize"/> is less than 2048 bits, greater than 16384 bits, or not divisible by 8; or <paramref name="years"/> is not positive or exceeds the supported date range.</exception>
        public static X509Certificate2 CreateCertificate(string password, string commonName, int rsaKeySize = 2048, int years = 5)
        {
            ArgumentNullException.ThrowIfNull(password);
            ArgumentNullException.ThrowIfNull(commonName);
            if (Uri.CheckHostName(commonName) != UriHostNameType.Dns) throw new ArgumentException("The common name must be a valid DNS name.", nameof(commonName));
            if (rsaKeySize is < 2048 or > 16384 || rsaKeySize % 8 != 0) throw new ArgumentOutOfRangeException(nameof(rsaKeySize), "The RSA key size must be between 2048 and 16384 bits and divisible by 8.");
            if (years <= 0) throw new ArgumentOutOfRangeException(nameof(years), "The validity period must be positive.");

            var now = DateTimeOffset.UtcNow;
            if (years > DateTime.MaxValue.Year - now.Year) throw new ArgumentOutOfRangeException(nameof(years), "The validity period exceeds the supported date range.");

            using var rsa = RSA.Create(rsaKeySize);
            var subjectName = new X500DistinguishedNameBuilder();
            subjectName.AddCommonName(commonName);
            var request = new CertificateRequest(subjectName.Build(), rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            // Add Basic Constraints extension (not a CA, no path length constraint, critical)
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            // Add Key Usage extension (Digital Signature and Key Encipherment, critical)
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
            // Add Enhanced Key Usage extension (Server Authentication, not critical)
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            [
                new Oid("1.3.6.1.5.5.7.3.1") // Server Authentication
            ], false));
            // Add Subject Alternative Name extension with the common name as a DNS name
            var sanBuilder = new SubjectAlternativeNameBuilder();
            sanBuilder.AddDnsName(commonName);
            request.CertificateExtensions.Add(sanBuilder.Build());
            // Add Subject Key Identifier extension (not critical)
            request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));
            using var certificate = request.CreateSelfSigned(now.AddMinutes(-5), now.AddYears(years));
            certificate.FriendlyName = commonName;

            var pfx = certificate.Export(X509ContentType.Pfx, password);
            try
            {
                return X509CertificateLoader.LoadPkcs12(pfx, password, X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.Exportable);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(pfx);
            }
        }
    }
}