using System;
using System.Web;
using System.Web.Mvc;
using QRTableOrdering.Config;

namespace QRTableOrdering.Security
{
    public sealed class RequireHttpsIfConfiguredAttribute : FilterAttribute, IAuthorizationFilter
    {
        public static bool IsHttpsRequest(HttpRequestBase req)
        {
            if (req == null) return false;

            // 1. Hosting truyền thống có gắn chứng chỉ SSL trực tiếp trên IIS
            if (req.IsSecureConnection) return true;

            // 2. Chuẩn chung của Cloudflare, ngrok, Nginx, AWS, Azure, Load Balancer
            string forwardedProto = req.Headers["X-Forwarded-Proto"];
            if (!string.IsNullOrEmpty(forwardedProto) &&
                forwardedProto.IndexOf("https", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            // 3. Chuẩn riêng của Cloudflare (CF-Visitor)
            string cfVisitor = req.Headers["CF-Visitor"];
            if (!string.IsNullOrEmpty(cfVisitor) &&
                cfVisitor.IndexOf("\"scheme\":\"https\"", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            // 4. Chuẩn của Microsoft Azure / IIS Application Request Routing (ARR) / Proxy khác
            if (!string.IsNullOrEmpty(req.Headers["X-ARR-SSL"]) ||
                string.Equals(req.Headers["X-Forwarded-Ssl"], "on", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(req.Headers["Front-End-Https"], "on", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        public void OnAuthorization(AuthorizationContext filterContext)
        {
            if (filterContext == null || filterContext.HttpContext == null || filterContext.HttpContext.Request == null)
            {
                return;
            }

            if (!AppSettings.RequireHttps)
            {
                return;
            }

            var req = filterContext.HttpContext.Request;

            // Cho phép đi qua nếu đã là HTTPS (trên mọi loại host) hoặc đang test trực tiếp trên localhost
            if (IsHttpsRequest(req) || req.IsLocal)
            {
                return;
            }

            if (req.HttpMethod != "GET")
            {
                filterContext.Result = new HttpStatusCodeResult(403, "HTTPS is required.");
                return;
            }

            Uri publicUri;
            if (!Uri.TryCreate(AppSettings.PublicBaseUrl, UriKind.Absolute, out publicUri) ||
                (publicUri.Scheme != Uri.UriSchemeHttp && publicUri.Scheme != Uri.UriSchemeHttps))
            {
                filterContext.Result = new HttpStatusCodeResult(500, "PublicBaseUrl must be an absolute HTTP(S) URL.");
                return;
            }

            int httpsPort = publicUri.IsDefaultPort ? -1 : publicUri.Port;
            UriBuilder target = new UriBuilder(Uri.UriSchemeHttps, publicUri.Host, httpsPort)
            {
                Path = req.Url.AbsolutePath,
                Query = req.Url.Query.TrimStart('?')
            };
            filterContext.Result = new RedirectResult(target.Uri.AbsoluteUri, false);
        }
    }
}