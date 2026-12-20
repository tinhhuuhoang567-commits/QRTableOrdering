using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models.Entities
{
    public class Product
    {
        public int ProductID { get; set; }
        [Required, StringLength(40)] public string ProductCode { get; set; }
        [Required, StringLength(160)] public string ProductName { get; set; }
        [Range(1, int.MaxValue)] public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        [StringLength(1000)] public string Description { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal Price { get; set; }
        [StringLength(500)] public string ImagePath { get; set; }
        public bool IsAvailable { get; set; }
        public int DisplayOrder { get; set; }
    }
}
