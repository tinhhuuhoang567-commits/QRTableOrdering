namespace QRTableOrdering.Models.Entities
{
    public class OrderDetail
    {
        public long OrderItemID { get; set; }
        public long OrderID { get; set; }
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get { return UnitPrice * Quantity; } }
    }
}
