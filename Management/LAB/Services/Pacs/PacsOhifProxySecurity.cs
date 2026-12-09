using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace Management.Services.Pacs
{
    public static class PacsOhifProxySecurity
    {
        // Shared by YARP and the root-asset proxy. Only configuration differs.
        public static void ConfigureYarpTls(
            IConfiguration config, IHostEnvironment environment, SocketsHttpHandler handler) =>
            PacsTlsHandlerFactory.ConfigureYarp(config, environment, handler);

        public static AuthenticationHeaderValue? BuildAuthorizationHeader(
            IConfiguration config, IHostEnvironment environment)
        {
            if (PacsEndpointPolicy.IsLocalMode(config, environment)) return null;

            string username = config["PacsViewerProxy:Username"] ?? "";
            string password = config["PacsViewerProxy:Password"] ?? "";
            if (string.IsNullOrWhiteSpace(username) || username.Contains(':') ||
                string.IsNullOrEmpty(password))
                throw new InvalidOperationException("PACS_PROD_PROXY_CREDENTIALS_MISSING");

            string token = Convert.ToBase64String(Encoding.UTF8.GetBytes(username + ":" + password));
            return new AuthenticationHeaderValue("Basic", token);
        }
    }
}
