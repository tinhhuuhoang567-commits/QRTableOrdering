using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models
{
    public class OrderLineRequest
    {
        [Range(1, int.MaxValue)] public int ProductID { get; set; }
        [Range(1, 99)] public int Quantity { get; set; }
    }
}
