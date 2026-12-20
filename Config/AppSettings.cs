using System;
using System.Configuration;
using System.Text.RegularExpressions;
using System.Web;

namespace QRTableOrdering.Config
{
    public static class AppSettings
    {
        public static string StoreName
        {
            get { return GetString("StoreName", "BHD STAR CINEPLEX ORDER"); }
        }

        public static string BaseUrl
        {
            get { return GetString("BaseUrl", "http://localhost:8080").TrimEnd('/'); }
        }

        public static string ApplicationName
        {
            get
            {
                string name = RuntimeSettings.Get("ApplicationName", StoreName);
                if (String.IsNullOrWhiteSpace(name) ||
                    String.Equals(name, "QR Table Ordering Restaurant", StringComparison.OrdinalIgnoreCase) ||
                    String.Equals(name, "QR Table Ordering", StringComparison.OrdinalIgnoreCase))
                {
                    return "BHD STAR CINEPLEX ORDER";
                }
                return name;
            }
        }

        public static string BrandSubtitle
        {
            get { return RuntimeSettings.Get("BrandSubtitle", "ORDER · F&B LOUNGE"); }
        }

        public static string StoreLogoPath
        {
            get
            {
                string logo = RuntimeSettings.Get("StoreLogoPath", String.Empty);
                return String.IsNullOrWhiteSpace(logo) ? String.Empty : logo.Trim();
            }
        }

                /// <summary>
        /// Tên miền độc lập dành riêng cho Mã QR Khách hàng (Cách ly khỏi tên miền Web Admin chính)
        /// </summary>
        public static string QrPublicBaseUrl
        {
            get
            {
                string qrDomain = RuntimeSettings.Get("QrPublicBaseUrl", String.Empty);
                if (!String.IsNullOrWhiteSpace(qrDomain))
                {
                    return qrDomain.Trim().TrimEnd('/');
                }
                return PublicBaseUrl;
            }
        }

        public static string PublicBaseUrl
        {
            get
            {
                string configuredUrl = RuntimeSettings.Get("PublicBaseUrl", BaseUrl);
                if (!String.IsNullOrEmpty(configuredUrl))
                {
                    configuredUrl = configuredUrl.TrimEnd('/');
                }

                HttpContext context = HttpContext.Current;
                if (context != null && context.Request != null)
                {
                    HttpRequest req = context.Request;
                    string host = req.Headers["X-Forwarded-Host"];
                    if (String.IsNullOrEmpty(host))
                    {
                        host = req.Headers["Host"];
                    }
                    if (String.IsNullOrEmpty(host) && req.Url != null)
                    {
                        host = req.Url.Authority;
                    }

                    if (!String.IsNullOrEmpty(host))
                    {
                        int commaIdx = host.IndexOf(',');
                        if (commaIdx > 0)
                        {
                            host = host.Substring(0, commaIdx).Trim();
                        }

                        if (host.IndexOf("localhost", StringComparison.OrdinalIgnoreCase) < 0 &&
                            host.IndexOf("127.0.0.1", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            bool isHttps = IsRequestHttps(req);
                            string scheme = isHttps ? "https" : (req.Url != null ? req.Url.Scheme : "http");
                            return scheme + "://" + host.TrimEnd('/');
                        }
                    }
                }

                return configuredUrl;
            }
        }

        private static bool IsRequestHttps(HttpRequest req)
        {
            if (req == null) return false;
            if (req.IsSecureConnection) return true;

            string forwardedProto = req.Headers["X-Forwarded-Proto"];
            if (!String.IsNullOrEmpty(forwardedProto) &&
                forwardedProto.IndexOf("https", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            string cfVisitor = req.Headers["CF-Visitor"];
            if (!String.IsNullOrEmpty(cfVisitor) &&
                cfVisitor.IndexOf("\"scheme\":\"https\"", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (!String.IsNullOrEmpty(req.Headers["X-ARR-SSL"]) ||
                String.Equals(req.Headers["X-Forwarded-Ssl"], "on", StringComparison.OrdinalIgnoreCase) ||
                String.Equals(req.Headers["Front-End-Https"], "on", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        public static decimal MaxOrderTotalAmount
        {
            get { return GetDecimal("MaxOrderTotalAmount", 2000000m); }
        }

        public static decimal MaximumOrderAmount
        {
            get { return GetDecimal("MaximumOrderAmount", MaxOrderTotalAmount); }
        }

        public static bool OrdersEnabled
        {
            get { return GetBool("OrdersEnabled", true); }
        }

        public static string PhoneValidationRegex
        {
            get { return GetString("PhoneValidationRegex", @"^(03|05|07|08|09)[0-9]{8}$"); }
        }

        public static string PhoneRegex
        {
            get { return RuntimeSettings.Get("PhoneRegex", PhoneValidationRegex); }
        }

        public static int TableSessionTimeoutMinutes
        {
            get { return GetInt("TableSessionTimeoutMinutes", 120); }
        }

        public static int MaxLoginFailedAttempts
        {
            get { return GetInt("MaxLoginFailedAttempts", 5); }
        }

        public static int MaximumLoginAttempts
        {
            get { return MaxLoginFailedAttempts; }
        }

        public static int AccountLockoutMinutes
        {
            get { return GetInt("AccountLockoutMinutes", 15); }
        }

        public static int LoginLockoutMinutes
        {
            get { return AccountLockoutMinutes; }
        }

        public static int AdminSessionTimeoutMinutes
        {
            get { return GetInt("AdminSessionTimeoutMinutes", 60); }
        }

        public static int SessionTimeoutMinutes
        {
            get { return AdminSessionTimeoutMinutes; }
        }

        public static string QRTokenSecretKey
        {
            get { return GetString("QRTokenSecretKey", String.Empty); }
        }

        public static int MaxImageUploadSizeBytes
        {
            get { return GetInt("MaxImageUploadSizeBytes", 5 * 1024 * 1024); }
        }

        public static int MaximumImageUploadBytes
        {
            get { return MaxImageUploadSizeBytes; }
        }

        public static string[] AllowedImageExtensions
        {
            get { return new string[] { ".jpg", ".jpeg", ".png" }; }
        }

        public static string ProductImageFolder
        {
            get { return GetString("ProductImageFolder", "~/Uploads/Products/"); }
        }

        public static string BannerImageFolder
        {
            get { return GetString("BannerImageFolder", "~/Uploads/Banners/"); }
        }

        public static string ArticleImageFolder
        {
            get { return GetString("ArticleImageFolder", "~/Uploads/Articles/"); }
        }

        public static string LogoImageFolder
        {
            get { return GetString("LogoImageFolder", "~/Uploads/Logo/"); }
        }

        public static string NotificationAudioPath
        {
            get { return GetString("NotificationAudioPath", "~/Content/audio/new-order.wav"); }
        }

        public static string NotificationSoundPath
        {
            get { return NotificationAudioPath; }
        }

        public static string UploadFolder
        {
            get { return GetString("UploadFolder", "~/Uploads"); }
        }

        public static bool RequireHttps
        {
            get { return GetBool("RequireHttps", false); }
        }

        public static bool SignalREnabled
        {
            get { return GetBool("SignalREnabled", true); }
        }

        public static string DefaultCulture
        {
            get { return GetString("DefaultCulture", "vi-VN"); }
        }

        public static bool IsValidPhone(string phone)
        {
            try
            {
                return Regex.IsMatch(phone ?? String.Empty, PhoneRegex, RegexOptions.None, TimeSpan.FromMilliseconds(100));
            }
            catch (RegexMatchTimeoutException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static string GetString(string key, string defaultValue)
        {
            return RuntimeSettings.Get(key, defaultValue);
        }

        private static int GetInt(string key, int defaultValue)
        {
            string value = RuntimeSettings.Get(key, defaultValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
            int result;
            return int.TryParse(value, out result) ? result : defaultValue;
        }

        private static bool GetBool(string key, bool defaultValue)
        {
            bool result;
            return bool.TryParse(GetString(key, defaultValue.ToString()), out result) ? result : defaultValue;
        }

        private static decimal GetDecimal(string key, decimal defaultValue)
        {
            string value = RuntimeSettings.Get(key, defaultValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
            decimal result;
            return decimal.TryParse(value, out result) ? result : defaultValue;
        }
    }
}
