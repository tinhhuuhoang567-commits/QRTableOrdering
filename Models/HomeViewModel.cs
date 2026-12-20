using System.Collections.Generic;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.Models
{
    public class HomeViewModel
    {
        public string StoreName { get; set; }
        public IList<Banner> Banners { get; set; }
        public IList<Product> Products { get; set; }
        public IList<Article> Articles { get; set; }
    }
}
