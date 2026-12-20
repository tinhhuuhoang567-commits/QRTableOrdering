using System;

namespace QRTableOrdering.Models.Entities
{
    public class Payment
    {
        public long PaymentID { get; set; }
        public long OrderID { get; set; }
        public string Provider { get; set; }
        public string RequestId { get; set; }
        public string TransactionId { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public string PayUrl { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
