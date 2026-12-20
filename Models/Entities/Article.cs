using System;
using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models.Entities
{
    public class Article
    {
        public int ArticleID { get; set; }
        [Required, StringLength(200)] public string Title { get; set; }
        [StringLength(220)] public string Slug { get; set; }
        [StringLength(500)] public string Summary { get; set; }
        [Required] public string Content { get; set; }
        [StringLength(500)] public string ImagePath { get; set; }
        [Required] public string Status { get; set; }
        public DateTime? PublishedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
