using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace QRTableOrdering.Models
{
    public class OrderCreateRequest
    {
        [Required] public IList<OrderLineRequest> Items { get; set; }
        public OrderCreateRequest() { Items = new List<OrderLineRequest>(); }
    }
}
