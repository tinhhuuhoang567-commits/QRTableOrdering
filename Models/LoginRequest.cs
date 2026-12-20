using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models
{
    public class LoginRequest
    {
        [Required, StringLength(80)] public string UserName { get; set; }
        [Required, StringLength(128)] public string Password { get; set; }
        public bool RememberMe { get; set; }
    }
}
