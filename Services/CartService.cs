using System;
using System.Collections.Generic;
using QRTableOrdering.Models;

namespace QRTableOrdering.Services
{
    /// <summary>Normalizes untrusted cart lines before order totals are calculated from database prices.</summary>
    public static class CartService
    {
        public static IList<OrderLineRequest> Normalize(IEnumerable<OrderLineRequest> lines)
        {
            if (lines == null) throw new InvalidOperationException("Giỏ hàng đang trống.");
            var quantities = new Dictionary<int, int>();
            foreach (OrderLineRequest line in lines)
            {
                if (line == null || line.ProductID < 1 || line.Quantity < 1 || line.Quantity > 99)
                    throw new InvalidOperationException("Số lượng món không hợp lệ.");
                int quantity;
                bool exists = quantities.TryGetValue(line.ProductID, out quantity);
                if (!exists && quantities.Count >= 50) throw new InvalidOperationException("Giỏ hàng không được vượt quá 50 món khác nhau.");
                quantity = checked(quantity + line.Quantity);
                if (quantity > 99) throw new InvalidOperationException("Số lượng của mỗi món không được vượt quá 99.");
                quantities[line.ProductID] = quantity;
            }
            var normalized = new List<OrderLineRequest>();
            foreach (KeyValuePair<int, int> line in quantities)
                normalized.Add(new OrderLineRequest { ProductID = line.Key, Quantity = line.Value });
            if (normalized.Count == 0) throw new InvalidOperationException("Giỏ hàng đang trống.");
            return normalized;
        }
    }
}
