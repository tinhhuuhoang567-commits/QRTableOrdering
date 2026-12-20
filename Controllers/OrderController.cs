using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using QRTableOrdering.Models;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;
using QRTableOrdering.Services;
using QRTableOrdering.SignalR.Services;

namespace QRTableOrdering.Controllers
{
    public class OrderController : BaseController
    {
        private readonly OrderService orders=new OrderService();

        [RequirePermission("Order.View")]
        public ActionResult Index(string status)
        {
            ViewBag.Status=status;
            bool canViewCustomer=QRTableOrdering.Security.PermissionChecker.HasPermission(User.Identity.Name,"Order.Customer.View");
            ViewBag.CanViewCustomer=canViewCustomer;
            var rows=orders.List(status,200);
            if(!canViewCustomer) foreach(Order row in rows) row.CustomerPhone=null;
            return View(rows);
        }

        [HttpGet, RequirePermission("Order.View")]
        public ActionResult RecentJson(string status, int take = 100)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            bool canViewCustomer = PermissionChecker.HasPermission(User.Identity.Name, "Order.Customer.View");
            int safeTake = Math.Max(1, Math.Min(take, 200));
            var rows = orders.List(String.IsNullOrWhiteSpace(status) ? null : status, safeTake);
            var payload = rows.Select(o => new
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
            return Json(payload, JsonRequestBehavior.AllowGet);
        }

        [RequirePermission("Order.View")]
        public ActionResult Details(long id)
        { Order order=orders.Get(id); if(order==null)return HttpNotFound();bool canViewCustomer=QRTableOrdering.Security.PermissionChecker.HasPermission(User.Identity.Name,"Order.Customer.View");if(!canViewCustomer)order.CustomerPhone=null;ViewBag.History=orders.History(id);ViewBag.CanViewCustomer=canViewCustomer;return View(order); }

        [AllowAnonymous]
        public ActionResult Checkout()
        {
            if(!HasGuestSession) return RedirectToAction("StartOrdering","Customer");
            ViewBag.CustomerName=Session["CustomerName"]; ViewBag.CustomerPhone=Session["CustomerPhone"]; ViewBag.TableName=Session["TableName"]; ViewBag.MaximumOrderAmount=QRTableOrdering.Config.AppSettings.MaximumOrderAmount;
            return View();
        }

        [HttpPost,AllowAnonymous,ValidateAntiForgeryToken]
        public ActionResult Create(OrderCreateRequest model)
        {
            if(!HasGuestSession || !CurrentTableSessionId.HasValue) return RedirectToAction("StartOrdering","Customer");
            if(model==null || !ModelState.IsValid) { ViewBag.Error="Giỏ hàng không hợp lệ."; ViewBag.CustomerName=Session["CustomerName"];ViewBag.CustomerPhone=Session["CustomerPhone"];ViewBag.TableName=Session["TableName"];ViewBag.MaximumOrderAmount=QRTableOrdering.Config.AppSettings.MaximumOrderAmount;return View("Checkout",model); }
            try
            {
                Order order=orders.Create(CurrentTableSessionId.Value,(string)Session["CustomerName"],(string)Session["CustomerPhone"],model.Items);
                Session["LastOrderID"]=order.OrderID;
                new NotificationService().NotifyNewOrder(order);
                return RedirectToAction("Start","Payment",new { id=order.OrderID });
            }
            catch(InvalidOperationException exception)
            { ViewBag.Error=exception.Message; ViewBag.CustomerName=Session["CustomerName"]; ViewBag.CustomerPhone=Session["CustomerPhone"]; ViewBag.TableName=Session["TableName"]; ViewBag.MaximumOrderAmount=QRTableOrdering.Config.AppSettings.MaximumOrderAmount; return View("Checkout",model); }
        }

        [AllowAnonymous]
        public ActionResult MyOrder(long id)
        {
            Order order=orders.Get(id);
            if(order==null || CurrentTableSessionId==null || order.TableSessionID!=CurrentTableSessionId.Value) return HttpNotFound();
            return View("CustomerStatus",order);
        }

        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Order.Approve")]
        public ActionResult Approve(long id) { return Change(id,"Approved",null); }
        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Order.Cancel")]
        public ActionResult Reject(long id,string reason)
        { if(String.IsNullOrWhiteSpace(reason)) return new HttpStatusCodeResult(400,"Cần nhập lý do từ chối."); return Change(id,"Rejected",reason.Trim()); }
        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Order.Cancel")]
        public ActionResult Cancel(long id,string reason)
        { if(String.IsNullOrWhiteSpace(reason)) return new HttpStatusCodeResult(400,"Cần nhập lý do hủy đơn."); return Change(id,"Cancelled",reason.Trim()); }
        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Order.Approve")]
        public ActionResult Prepare(long id) { return Change(id,"Preparing",null); }
        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Order.Approve")]
        public ActionResult MarkReady(long id) { return Change(id,"Ready",null); }
        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Order.Approve")]
        public ActionResult Complete(long id) { return Change(id,"Completed",null); }

        private ActionResult Change(long id,string status,string reason)
        {
            try
            {
                bool changed=orders.ChangeStatus(id,status,CurrentUserId,reason,ClientIp);
                if(!changed)return HttpNotFound();
                new NotificationService().NotifyOrderUpdated(orders.Get(id));
                TempData["Message"]="Trạng thái đơn hàng đã được cập nhật.";
                return RedirectToAction("Details",new { id=id });
            }
            catch(InvalidOperationException exception) { return new HttpStatusCodeResult(409,exception.Message); }
        }
    }
}
