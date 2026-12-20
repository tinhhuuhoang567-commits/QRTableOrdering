using System;
using System.Collections.Generic;
using QRTableOrdering.Config;
using QRTableOrdering.DAO;
using QRTableOrdering.Models;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;

namespace QRTableOrdering.Services
{
    public class OrderService
    {
        private readonly OrderDAO orders;
        public OrderService() : this(new OrderDAO()) { }
        public OrderService(OrderDAO orders) { this.orders=orders; }

        public Order Create(long sessionId,string name,string phone,IList<OrderLineRequest> items)
        {
            name=(name??String.Empty).Trim(); phone=(phone??String.Empty).Trim();
            if(name.Length==0 || name.Length>120) throw new InvalidOperationException("Vui lòng nhập họ tên hợp lệ.");
            if(!AppSettings.IsValidPhone(phone)) throw new InvalidOperationException("Số điện thoại không hợp lệ.");
            return orders.CreatePending(sessionId,name,phone,items);
        }
        public IList<Order> List(string status,int take) { return orders.List(status,take); }
        public Order Get(long id) { return orders.Get(id); }
        public Order GetByCode(string code) { return orders.GetByCode(code); }
        public IList<OrderStatusChange> History(long id) { return orders.History(id); }
        public bool ChangeStatus(long id,string status,int? userId,string note,string ip)
        {
            bool changed=orders.ChangeStatus(id,status,userId,note);
            if(changed) AuditLogger.Write(userId,"Order.StatusChanged","Order",id.ToString(),status+"; "+note,ip);
            return changed;
        }
    }
}
