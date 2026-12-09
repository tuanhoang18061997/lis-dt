using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Management.Services.Pacs
{
    /// <summary>
    /// One TLS policy for OHIF YARP, OHIF root assets and Orthanc REST.
    /// Configured CA path + SHA256 are required outside Development.
    /// No custom trust and no certificate-validation bypass for Local HTTP.
    /// </summary>
    public static class PacsTlsHandlerFactory
    {
        public static void ValidatePinnedCa(IConfiguration config)
        {
            using var unused = LoadPinnedCa(config);
        }

        private static X509Certificate2 LoadPinnedCa(IConfiguration config)
        {
            var path = config["PacsTls:CaCertificatePath"];
            var expected = (config["PacsTls:CaCertificateSha256"] ?? "").Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) ||
                expected.Length != 64 || !System.Text.RegularExpressions.Regex.IsMatch(expected, "^[a-fA-F0-9]{64}$"))
                throw new InvalidOperationException("PACS_CA_CONFIGURATION_MISSING");

            byte[] bytes = File.ReadAllBytes(path);
            var actual = Convert.ToHexString(SHA256.HashData(bytes));
            if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("PACS_CA_SHA256_MISMATCH");

            using var pem = X509Certificate2.CreateFromPem(File.ReadAllText(path));
            return new X509Certificate2(pem.Export(X509ContentType.Cert));
        }

        private static bool Verify(
            X509Certificate2 ca, Uri approvedOrigin,
            Uri? requestedUri, X509Certificate? certificate, SslPolicyErrors errors)
        {
            if (requestedUri == null || certificate == null ||
                !PacsEndpointPolicy.SameOrigin(requestedUri, approvedOrigin) ||
                (errors & (SslPolicyErrors.RemoteCertificateNotAvailable |
                           SslPolicyErrors.RemoteCertificateNameMismatch)) != 0)
                return false;

            try
            {
                using var server = new X509Certificate2(certificate);
                using var chain = new X509Chain();
                chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                chain.ChainPolicy.CustomTrustStore.Add(ca);
                chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;
                // Private CA has no public CRL/OCSP endpoint; preserve current policy.
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.ApplicationPolicy.Add(new Oid("1.3.6.1.5.5.7.3.1"));
                return chain.Build(server);
            }
            catch (CryptographicException) { return false; }
        }

        public static void ConfigureYarp(
            IConfiguration config, IHostEnvironment environment, SocketsHttpHandler handler)
        {
            handler.AllowAutoRedirect = false;
            Uri viewer = PacsEndpointPolicy.GetViewerDestination(config, environment);
            if (PacsEndpointPolicy.IsLocalMode(config, environment)) return;

            using var ca = LoadPinnedCa(config);
            var caDer = ca.Export(X509ContentType.Cert);
            handler.SslOptions.RemoteCertificateValidationCallback =
                (sender, cert, chain, errors) =>
                {
                    using var trusted = new X509Certificate2(caDer);
                    // Destination verified at startup; redirect is disabled.
                    return Verify(trusted, viewer, viewer, cert, errors);
                };
        }

        public static HttpMessageHandler Create(IConfiguration config, IHostEnvironment environment)
        {
            var handler = new HttpClientHandler { AllowAutoRedirect = false };
            if (PacsEndpointPolicy.IsLocalMode(config, environment)) return handler;

            using var ca = LoadPinnedCa(config);
            byte[] caDer = ca.Export(X509ContentType.Cert);
            Uri approved = PacsEndpointPolicy.GetAllowedOrthancDestination(config, environment);
            handler.ServerCertificateCustomValidationCallback = (request, cert, chain, errors) =>
            {
                using var trusted = new X509Certificate2(caDer);
                return Verify(trusted, approved, request.RequestUri, cert, errors);
            };
            return handler;
        }
    }
}
