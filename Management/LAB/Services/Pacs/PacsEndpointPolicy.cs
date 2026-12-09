using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System;
using System.Net;

namespace Management.Services.Pacs
{
    /// <summary>
    /// PACS endpoint guard for both Local and Production. No IP, port,
    /// hostname or certificate fingerprint is compiled into the assembly.
    /// The environment determines the MINIMUM security policy; IConfiguration
    /// chooses the actual endpoints and credentials.
    /// </summary>
    public static class PacsEndpointPolicy
    {
        private const string LocalMode = "LocalHttp";
        private const string PrivateCaMode = "PinnedHttpsBasic";
        private const string ViewerAddressKey =
            "ReverseProxy:Clusters:ohif-cluster:Destinations:ohif-destination:Address";

        public static bool IsLocalMode(IConfiguration configuration, IHostEnvironment environment)
        {
            string mode = configuration["PacsViewerProxy:Mode"]?.Trim() ?? "";
            if (environment.IsDevelopment())
            {
                if (!string.Equals(mode, LocalMode, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        "PACS_SECURITY_MODE_INVALID: Development requires LocalHttp.");
                return true;
            }

            if (!string.Equals(mode, PrivateCaMode, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "PACS_SECURITY_MODE_INVALID: non-Development requires PinnedHttpsBasic.");
            return false;
        }

        public static Uri GetViewerDestination(IConfiguration configuration, IHostEnvironment environment)
        {
            var uri = ParseRootUri(configuration[ViewerAddressKey], "PACS_VIEWER_DESTINATION_INVALID");
            RequireTransport(uri, IsLocalMode(configuration, environment), "PACS_VIEWER_DESTINATION_BLOCKED");
            return uri;
        }

        public static Uri GetAllowedOrthancDestination(IConfiguration configuration, IHostEnvironment environment)
        {
            var uri = ParseRootUri(configuration["Pacs:OrthancBaseUrl"], "PACS_ORTHANC_ALLOWLIST_MISSING");
            RequireTransport(uri, IsLocalMode(configuration, environment), "PACS_ORTHANC_ALLOWLIST_INVALID");
            return uri;
        }

        public static void ValidateOrthancBaseUrl(
            IConfiguration configuration, IHostEnvironment environment, string baseUrl)
        {
            var expected = GetAllowedOrthancDestination(configuration, environment);
            var actual = ParseRootUri(baseUrl, "PACS_ORTHANC_SQL_URL_INVALID");
            bool local = IsLocalMode(configuration, environment);
            RequireTransport(actual, local, "PACS_ORTHANC_SQL_URL_BLOCKED");

            // localhost and 127.0.0.1 are interchangeable only for Local DEV.
            bool sameHost = local
                ? IsLoopback(actual) && IsLoopback(expected)
                : string.Equals(actual.Host, expected.Host, StringComparison.OrdinalIgnoreCase);
            if (!sameHost || actual.Port != expected.Port || actual.Scheme != expected.Scheme)
                throw new InvalidOperationException(
                    "PACS_ORTHANC_SQL_URL_MISMATCH: SQL PacsConfigs must match configured PACS destination.");
        }

        public static void ValidateDicomEndpointIfLocal(
            IConfiguration configuration, IHostEnvironment environment, string host, int port)
        {
            if (!IsLocalMode(configuration, environment)) return;
            if (!int.TryParse(configuration["Pacs:LocalPacsDicomPort"], out int approvedPort) ||
                approvedPort <= 0 || approvedPort > 65535)
                throw new InvalidOperationException("PACS_DEV_DICOM_PORT_NOT_CONFIGURED");

            if (string.IsNullOrWhiteSpace(host) ||
                !(string.Equals(host.Trim(), "localhost", StringComparison.OrdinalIgnoreCase) ||
                  (IPAddress.TryParse(host.Trim(), out IPAddress? ip) && IPAddress.IsLoopback(ip))) ||
                port != approvedPort)
                throw new InvalidOperationException("PACS_DEV_DICOM_ENDPOINT_BLOCKED");
        }

        public static void ValidateStartup(IConfiguration configuration, IHostEnvironment environment)
        {
            var viewer = GetViewerDestination(configuration, environment);
            var orthanc = GetAllowedOrthancDestination(configuration, environment);

            if (!IsLocalMode(configuration, environment))
            {
                // Same pinned HTTPS origin for both clients in this deployment.
                // Multiple independent PACS gateways require separate per-target trust profiles.
                if (!SameOrigin(viewer, orthanc))
                    throw new InvalidOperationException("PACS_PROD_ORIGIN_MISMATCH");
                if (string.IsNullOrWhiteSpace(configuration["PacsViewerProxy:Username"]) ||
                    string.IsNullOrEmpty(configuration["PacsViewerProxy:Password"]))
                    throw new InvalidOperationException("PACS_PROD_PROXY_CREDENTIALS_MISSING");
                PacsTlsHandlerFactory.ValidatePinnedCa(configuration);
            }
        }

        public static bool SameOrigin(Uri a, Uri b) =>
            a.Scheme == b.Scheme && a.Port == b.Port &&
            string.Equals(a.Host, b.Host, StringComparison.OrdinalIgnoreCase);

        private static Uri ParseRootUri(string? raw, string errorCode)
        {
            if (string.IsNullOrWhiteSpace(raw) ||
                !Uri.TryCreate(raw.Trim(), UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) ||
                uri.AbsolutePath != "/")
                throw new InvalidOperationException(errorCode);
            return uri;
        }

        private static void RequireTransport(Uri uri, bool local, string errorCode)
        {
            if (local)
            {
                if (uri.Scheme != Uri.UriSchemeHttp || !IsLoopback(uri))
                    throw new InvalidOperationException(errorCode);
            }
            else if (uri.Scheme != Uri.UriSchemeHttps || IsLoopback(uri))
            {
                throw new InvalidOperationException(errorCode);
            }
        }

        private static bool IsLoopback(Uri uri)
        {
            if (string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)) return true;
            return IPAddress.TryParse(uri.Host, out IPAddress? address) && IPAddress.IsLoopback(address);
        }
    }
}
