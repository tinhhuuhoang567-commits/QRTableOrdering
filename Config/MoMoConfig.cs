using System;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace QRTableOrdering.Config
{
    public static class MoMoConfig
    {
        public static string PartnerCode { get { return GetConfig("MoMo:PartnerCode", "MOMO"); } }
        public static string AccessKey { get { return GetConfig("MoMo:AccessKey", ""); } }
        public static string SecretKey { get { return GetConfig("MoMo:SecretKey", ""); } }
        public static string PaymentEndpoint { get { return GetConfig("MoMo:PaymentEndpoint", "https://test-payment.momo.vn/v2/gateway/api/create"); } }
        public static string Endpoint { get { return PaymentEndpoint; } }
        public static string QueryEndpoint { get { return GetConfig("MoMo:QueryEndpoint", "https://test-payment.momo.vn/v2/gateway/api/query"); } }
        public static string ReturnUrl { get { return GetConfig("MoMo:ReturnUrl", AppSettings.PublicBaseUrl + "/Payment/MoMoReturn"); } }
        public static string IpnUrl { get { return GetConfig("MoMo:IpnUrl", AppSettings.PublicBaseUrl + "/Payment/MoMoIpn"); } }
        public static string NotifyUrl { get { return IpnUrl; } }
        public static string RequestType { get { return GetConfig("MoMo:RequestType", "captureWallet"); } }
        public static string Language { get { return GetConfig("MoMo:Language", "vi"); } }

        public static void Validate()
        {
            if (string.IsNullOrWhiteSpace(PartnerCode) || string.IsNullOrWhiteSpace(AccessKey) || string.IsNullOrWhiteSpace(SecretKey) ||
                PartnerCode.StartsWith("MOMO_", StringComparison.OrdinalIgnoreCase) || AccessKey.StartsWith("MOMO_", StringComparison.OrdinalIgnoreCase) ||
                SecretKey.StartsWith("MOMO_", StringComparison.OrdinalIgnoreCase) || PartnerCode.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) ||
                AccessKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) || SecretKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase))
            {
                throw new ConfigurationErrorsException("Hãy cấu hình đầy đủ MoMo:PartnerCode, MoMo:AccessKey và MoMo:SecretKey trong Web.config.");
            }
            Uri endpoint, returnUrl, ipnUrl;
            if (!Uri.TryCreate(PaymentEndpoint, UriKind.Absolute, out endpoint) || endpoint.Scheme != Uri.UriSchemeHttps ||
                !Uri.TryCreate(ReturnUrl, UriKind.Absolute, out returnUrl) || (returnUrl.Scheme != Uri.UriSchemeHttp && returnUrl.Scheme != Uri.UriSchemeHttps) ||
                !Uri.TryCreate(IpnUrl, UriKind.Absolute, out ipnUrl) || ipnUrl.Scheme != Uri.UriSchemeHttps)
            {
                throw new ConfigurationErrorsException("URL tích hợp MoMo không hợp lệ.");
            }
        }

        public static string ComputeHmacSha256(string rawData)
        {
            if (string.IsNullOrEmpty(SecretKey))
                throw new InvalidOperationException("Chưa cấu hình MoMo:SecretKey trong Web.config.");

            byte[] keyBytes = Encoding.UTF8.GetBytes(SecretKey);
            byte[] messageBytes = Encoding.UTF8.GetBytes(rawData);

            using (var hmac = new HMACSHA256(keyBytes))
            {
                byte[] hashMessage = hmac.ComputeHash(messageBytes);
                StringBuilder hex = new StringBuilder(hashMessage.Length * 2);
                foreach (byte b in hashMessage) hex.AppendFormat("{0:x2}", b);
                return hex.ToString();
            }
        }

        public static bool VerifySignature(string rawData, string momoSignature)
        {
            if (string.IsNullOrWhiteSpace(momoSignature)) return false;
            string expectedSignature = ComputeHmacSha256(rawData);
            return string.Equals(expectedSignature, momoSignature, StringComparison.OrdinalIgnoreCase);
        }

        private static string GetConfig(string key, string defaultValue)
        {
            string value = ConfigurationManager.AppSettings[key];
            return !string.IsNullOrWhiteSpace(value) ? value.Trim() : defaultValue;
        }
    }
}