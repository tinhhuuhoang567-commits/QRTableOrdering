using System;
using System.Diagnostics;
using Microsoft.AspNet.SignalR;
using QRTableOrdering.Config;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.SignalR.Hubs;

namespace QRTableOrdering.SignalR.Services
{
    public class NotificationService
    {
        private static object BuildPayload(Order order)
        {
            return new
            {
                orderId = order.OrderID,
                orderCode = order.OrderCode,
                tableName = order.TableName,
                customerName = order.CustomerName,
                totalAmount = order.TotalAmount,
                paymentStatus = order.PaymentStatus,
                orderStatus = order.OrderStatus,
                createdAt = DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc).ToString("o")
            };
        }

        public void NotifyNewOrder(Order order)
        {
            if (order == null || !AppSettings.SignalREnabled) return;
            try
            {
                IHubContext context = GlobalHost.ConnectionManager.GetHubContext<OrderHub>();
                context.Clients.Group(OrderHub.AdminGroup).newOrder(BuildPayload(order));
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("SignalR NotifyNewOrder failed for order {0}: {1}", order.OrderID, ex.Message);
            }
        }

        public void NotifyOrderUpdated(Order order)
        {
            if (order == null || !AppSettings.SignalREnabled) return;
            try
            {
                IHubContext context = GlobalHost.ConnectionManager.GetHubContext<OrderHub>();
                context.Clients.Group(OrderHub.AdminGroup).orderUpdated(BuildPayload(order));
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("SignalR NotifyOrderUpdated failed for order {0}: {1}", order.OrderID, ex.Message);
            }
        }
    }
}
