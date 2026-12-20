using System;
using System.Collections.Generic;

namespace QRTableOrdering.Models.Entities
{
    public class Order
    {
        public long OrderID { get; set; }
        public string OrderCode { get; set; }
        public int TableID { get; set; }
        public long TableSessionID { get; set; }
        public string TableName { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string PaymentStatus { get; set; }
        public string OrderStatus { get; set; }
        public decimal TotalAmount { get; set; }
        public string RejectReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public IList<OrderDetail> Items { get; set; }
        public Order() { Items = new List<OrderDetail>(); }
    }
}
