using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models.Entities
{
    public class Category
    {
        public int CategoryID { get; set; }
        [Required, StringLength(100)] public string CategoryName { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
    }
}
