using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models.Entities
{
    public class Permission
    {
        public int PermissionID { get; set; }
        [Required, StringLength(100)] public string PermissionCode { get; set; }
        [StringLength(250)] public string Description { get; set; }
    }
}
