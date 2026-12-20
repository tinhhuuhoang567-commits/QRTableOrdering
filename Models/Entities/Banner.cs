using System;
using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models.Entities
{
    public class Banner
    {
        public int BannerID { get; set; }
        [Required, StringLength(160)] public string Title { get; set; }
        [Required, StringLength(500)] public string ImagePath { get; set; }
        [StringLength(500), Url] public string LinkUrl { get; set; }
        [StringLength(2000)] public string Content { get; set; }
        public int DisplayOrder { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
        public bool IsActive { get; set; }
    }
}
