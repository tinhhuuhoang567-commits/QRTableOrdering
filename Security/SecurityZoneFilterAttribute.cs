using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using QRTableOrdering.Config;

namespace QRTableOrdering.Security
{
    /// <summary>
    /// Lớp bảo mật 3 tầng:
    /// 1. Cách ly tên miền QR khách hàng (chặn tuyệt đối /Auth/Login và mọi Controller quản trị trên tên miền QR).
    /// 2. Khóa phiên thiết bị quét QR không cho phép truy cập trang đăng nhập.
    /// 3. Bắt buộc & xoay vòng Token ngẫu nhiên (/s-{secToken}/...) trên mọi đường dẫn của tài khoản đã đăng nhập.
    /// </summary>
    public sealed class SecurityZoneFilterAttribute : ActionFilterAttribute, IAuthorizationFilter
    {
        private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

        public static string NewToken()
        {
            byte[] bytes = new byte[20];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            StringBuilder sb = new StringBuilder(20);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(Alphabet[bytes[i] % Alphabet.Length]);
            }
            return sb.ToString();
        }

        public static bool IsCustomerQrDomainOrPort(HttpContextBase httpContext)
        {
            if (httpContext == null || httpContext.Request == null) return false;
            HttpRequestBase req = httpContext.Request;

            // 1. Nếu đi qua cổng 8081 (Cổng dành riêng cho Tunnel QR Khách hàng)
            if (req.Url != null && req.Url.Port == 8081)
            {
                return true;
            }

            // 2. Kiểm tra tên miền truy cập có trùng với QrPublicBaseUrl (khi tách 2 tên miền độc lập)
            string currentHost = req.Headers["X-Forwarded-Host"];
            if (String.IsNullOrWhiteSpace(currentHost)) currentHost = req.Headers["Host"];
            if (String.IsNullOrWhiteSpace(currentHost) && req.Url != null) currentHost = req.Url.Authority;

            if (!String.IsNullOrWhiteSpace(currentHost))
            {
                int commaIdx = currentHost.IndexOf(',');
                if (commaIdx > 0) currentHost = currentHost.Substring(0, commaIdx).Trim();

                string qrRaw = RuntimeSettings.Get("QrPublicBaseUrl", String.Empty);
                string adminRaw = RuntimeSettings.Get("PublicBaseUrl", String.Empty);

                Uri qrUri, adminUri;
                if (Uri.TryCreate(qrRaw, UriKind.Absolute, out qrUri))
                {
                    bool sameAsAdmin = Uri.TryCreate(adminRaw, UriKind.Absolute, out adminUri) &&
                                       String.Equals(qrUri.Authority, adminUri.Authority, StringComparison.OrdinalIgnoreCase);

                    if (!sameAsAdmin && String.Equals(currentHost, qrUri.Authority, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool IsCustomerLockedSession(HttpContextBase httpContext)
        {
            if (httpContext == null || httpContext.Session == null) return false;
            if (httpContext.User != null && httpContext.User.Identity != null && httpContext.User.Identity.IsAuthenticated)
            {
                return false;
            }
            return httpContext.Session["CustomerQrLocked"] != null || httpContext.Session["TableSessionID"] != null;
        }

        private static bool IsAllowedOnCustomerChannel(string controller, string action)
        {
            controller = (controller ?? String.Empty).ToLowerInvariant();
            action = (action ?? String.Empty).ToLowerInvariant();

            if (controller == "table" && action == "openqr") return true;
            if (controller == "customer" && action == "startordering") return true;
            if (controller == "product" && (action == "index" || action == "details")) return true;
            if (controller == "order" && (action == "checkout" || action == "create" || action == "myorder")) return true;
            if (controller == "payment" && (action == "start" || action == "simulatesuccess" || action == "return" || action == "momoreturn" || action == "notify" || action == "momoipn")) return true;
            if (controller == "home" && action == "index") return true;
            if (controller == "article" && (action == "index" || action == "details")) return true;
            if (controller == "banner" && action == "active") return true;

            return false;
        }

        public void OnAuthorization(AuthorizationContext filterContext)
        {
            if (filterContext == null || filterContext.HttpContext == null || filterContext.HttpContext.Request == null)
                return;

            HttpContextBase ctx = filterContext.HttpContext;
            HttpRequestBase req = ctx.Request;
            string controller = (filterContext.RouteData.Values["controller"] as string ?? String.Empty).ToLowerInvariant();
            string action = (filterContext.RouteData.Values["action"] as string ?? String.Empty).ToLowerInvariant();
            string secToken = filterContext.RouteData.Values["secToken"] as string;

            bool isAuth = ctx.User != null && ctx.User.Identity != null && ctx.User.Identity.IsAuthenticated;
            bool isQrChannel = IsCustomerQrDomainOrPort(ctx);

            // Khi khách quét mã QR (/q/{token}), đánh dấu khóa phiên thiết bị khách hàng (nếu chưa phải Admin)
            if (controller == "table" && action == "openqr" && !isAuth)
            {
                if (ctx.Session != null)
                {
                    ctx.Session["CustomerQrLocked"] = true;
                }
            }

            // TẦNG 1: Nếu truy cập từ Tên miền QR Khách hàng (hoặc cổng QR 8081), chặn tuyệt đối trang Login & toàn bộ trang Admin
            if (isQrChannel)
            {
                if (!String.IsNullOrEmpty(secToken) || !IsAllowedOnCustomerChannel(controller, action))
                {
                    filterContext.Result = new HttpNotFoundResult();
                    return;
                }
            }

            // TẦNG 2: Nếu thiết bị đang trong phiên quét QR của khách, chặn truy cập trang /Auth/Login (trừ khi mở cổng mật ?admin=1 trên tên miền chính)
            if (!isQrChannel && !isAuth && IsCustomerLockedSession(ctx))
            {
                if (controller == "auth" && action == "login")
                {
                    if (req.QueryString["admin"] == "1")
                    {
                        ctx.Session.Remove("CustomerQrLocked");
                    }
                    else
                    {
                        filterContext.Result = new HttpNotFoundResult();
                        return;
                    }
                }
            }

            // TẦNG 3: Nếu chưa đăng nhập mà cố tình gõ đường dẫn chứa /s-{secToken}/ của Admin -> Trả về 404
            if (!isAuth && !String.IsNullOrEmpty(secToken))
            {
                filterContext.Result = new HttpNotFoundResult();
                return;
            }

            // TẦNG 4: Nếu là tài khoản đã đăng nhập (Admin / Super Admin / Nhân viên) trên kênh Quản trị
            if (isAuth && !isQrChannel)
            {
                // Tự động gắn /s-{secToken}/ vào URL cho mọi yêu cầu GET trang giao diện nếu chưa có
                bool isPageGet = String.Equals(req.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase) &&
                                 !req.IsAjaxRequest() &&
                                 !(controller == "table" && (action == "qrcode" || action == "openqr")) &&
                                 !(controller == "report" && action == "export") &&
                                 !(controller == "banner" && action == "active") &&
                                 !(controller == "order" && action == "recentjson");

                if (isPageGet && String.IsNullOrWhiteSpace(secToken))
                {
                    string freshToken = NewToken();
                    string idVal = filterContext.RouteData.Values["id"] as string;
                    string targetPath = "/s-" + freshToken + "/" + controller + "/" + action;
                    if (!String.IsNullOrWhiteSpace(idVal))
                    {
                        targetPath += "/" + Uri.EscapeDataString(idVal);
                    }
                    if (req.Url != null && !String.IsNullOrEmpty(req.Url.Query))
                    {
                        targetPath += req.Url.Query;
                    }
                    filterContext.Result = new RedirectResult(targetPath, false);
                    return;
                }
            }
        }
    }
}