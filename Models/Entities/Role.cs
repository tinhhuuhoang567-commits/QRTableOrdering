using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models.Entities
{
    public class Role
    {
        public int RoleID { get; set; }
        [Required, StringLength(80)] public string RoleName { get; set; }
        public bool IsSystem { get; set; }
        public bool IsActive { get; set; }
        public IList<string> Permissions { get; set; }
        public Role() { Permissions = new List<string>(); }
    }
}
