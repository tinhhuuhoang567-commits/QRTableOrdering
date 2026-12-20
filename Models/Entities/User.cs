using System;
using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models.Entities
{
    public class User
    {
        public int UserID { get; set; }
        [Required, StringLength(80)] public string UserName { get; set; }
        [Required, StringLength(120)] public string DisplayName { get; set; }
        public string PasswordHash { get; set; }
        [EmailAddress, StringLength(254)] public string Email { get; set; }
        [StringLength(20)] public string Phone { get; set; }
        [Range(1, Int32.MaxValue)] public int RoleID { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
        public int FailedLoginCount { get; set; }
        public DateTime? LockedUntil { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
