using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models
{
    public class SystemSettingsViewModel
    {
        [Required, StringLength(100)] public string StoreName { get; set; }
        [StringLength(100)] public string BrandSubtitle { get; set; }
        [StringLength(500)] public string StoreLogoPath { get; set; }
        [StringLength(500)] public string PublicBaseUrl { get; set; }
        [StringLength(500)] public string QrPublicBaseUrl { get; set; }
        [Range(typeof(decimal), "1", "50000000")] public decimal MaximumOrderAmount { get; set; }
        [Required, StringLength(120)] public string PhoneRegex { get; set; }
        public bool OrdersEnabled { get; set; }
        public bool RequireHttps { get; set; }
    }
}