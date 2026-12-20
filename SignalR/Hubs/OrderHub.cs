using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNet.SignalR;
using QRTableOrdering.DAO;
using QRTableOrdering.Security;

namespace QRTableOrdering.SignalR.Hubs
{
    [Authorize]
    public class OrderHub : Hub
    {
        public const string AdminGroup = "order-viewers";

        private bool CanViewOrders()
        {
            return Context != null &&
                   Context.User != null &&
                   Context.User.Identity != null &&
                   Context.User.Identity.IsAuthenticated &&
                   PermissionChecker.HasPermission(Context.User.Identity.Name, "Order.View");
        }

        public override Task OnConnected()
        {
            if (!CanViewOrders())
            {
                return Groups.Remove(Context.ConnectionId, AdminGroup);
            }
            return Groups.Add(Context.ConnectionId, AdminGroup);
        }

        public override Task OnReconnected()
        {
            if (!CanViewOrders())
            {
                return Groups.Remove(Context.ConnectionId, AdminGroup);
            }
            return Groups.Add(Context.ConnectionId, AdminGroup);
        }

        public object GetRecentOrders(string status = null)
        {
            if (!CanViewOrders()) throw new UnauthorizedAccessException();
            bool canViewCustomer = PermissionChecker.HasPermission(Context.User.Identity.Name, "Order.Customer.View");
            var orders = new OrderDAO().List(String.IsNullOrWhiteSpace(status) ? null : status, 100);
            return orders.Select(o => new
            {
                orderId = o.OrderID,
                orderCode = o.OrderCode,
                tableName = o.TableName,
                customerName = o.CustomerName,
                customerPhone = canViewCustomer ? o.CustomerPhone : null,
                totalAmount = o.TotalAmount,
                paymentStatus = o.PaymentStatus,
                orderStatus = o.OrderStatus,
                createdAt = DateTime.SpecifyKind(o.CreatedAt, DateTimeKind.Utc).ToString("o")
            }).ToList();
        }
    }
}
