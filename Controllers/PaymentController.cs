using System;
using System.IO;
using System.Web.Mvc;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;
using QRTableOrdering.Services;
using QRTableOrdering.SignalR.Services;

namespace QRTableOrdering.Controllers
{
    public class PaymentController : BaseController
    {
        private readonly OrderService orders=new OrderService();
        private readonly PaymentService payments=new PaymentService();

        [AllowAnonymous]
        public ActionResult Start(long id)
        {
            if(CurrentTableSessionId==null) return RedirectToAction("StartOrdering","Customer");
            Order order=orders.Get(id);
            if(order==null || order.TableSessionID!=CurrentTableSessionId.Value) return HttpNotFound();
            if(order.OrderStatus!="PendingPayment" || (order.PaymentStatus!="Pending" && order.PaymentStatus!="Failed")) return new HttpStatusCodeResult(409,"Đơn hàng không cần thanh toán hoặc đã được thanh toán.");
            try { var result=payments.Start(order); return Redirect(result.PayUrl); }
            catch(Exception exception) { System.Diagnostics.Trace.TraceError("Unable to start MoMo payment for order {0}: {1}",id,exception);ViewBag.OrderId=id;ViewBag.Order=order;return View("Unavailable"); }
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public ActionResult SimulateSuccess(long id)
        {
            if (CurrentTableSessionId == null) return RedirectToAction("StartOrdering", "Customer");
            Order existing = orders.Get(id);
            if (existing == null || existing.TableSessionID != CurrentTableSessionId.Value) return HttpNotFound();

            PaymentCallbackResult result = payments.SimulateSuccess(id);
            if (result != null && result.NewlyPaid)
            {
                new NotificationService().NotifyNewOrder(result.Order);
            }
            return RedirectToAction("MyOrder", "Order", new { id = id });
        }

        [HttpPost,AllowAnonymous,ValidateInput(false)]
        public ActionResult Notify()
        {
            string body;
            using(StreamReader reader=new StreamReader(Request.InputStream)) body=reader.ReadToEnd();
            try
            {
                PaymentCallbackResult result=payments.ProcessCallback(body);
                if(result!=null && result.NewlyPaid) new NotificationService().NotifyNewOrder(result.Order);
                return new HttpStatusCodeResult(204);
            }
            catch(InvalidOperationException exception)
            { System.Diagnostics.Trace.TraceWarning("MoMo IPN rejected: {0}",exception.Message); return new HttpStatusCodeResult(400); }
            catch(ArgumentException exception)
            { System.Diagnostics.Trace.TraceWarning("Malformed MoMo IPN: {0}",exception.Message); return new HttpStatusCodeResult(400); }
            catch(Exception exception)
            { System.Diagnostics.Trace.TraceError("MoMo IPN processing failed: {0}",exception); return new HttpStatusCodeResult(500); }
        }

        [HttpPost,AllowAnonymous,ValidateInput(false)]
        public ActionResult MoMoIpn() { return Notify(); }

        [AllowAnonymous]
        public ActionResult Return(string orderId)
        {
            Order order=orders.GetByCode(orderId);
            if(order==null || CurrentTableSessionId==null || order.TableSessionID!=CurrentTableSessionId.Value) return RedirectToAction("Index","Home");
            return View(order);
        }

        [AllowAnonymous]
        public ActionResult MoMoReturn(string orderId) { return Return(orderId); }

        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Payment.Refund")]
        public ActionResult RequestRefund(long orderId,string note)
        {
            if(String.IsNullOrWhiteSpace(note)) return new HttpStatusCodeResult(400,"Nhập lý do hoàn tiền.");
            try { bool ok=payments.RequestRefund(orderId,note.Trim());if(ok)AuditLogger.Write(CurrentUserId,"Payment.RefundRequested","Order",orderId.ToString(),note,ClientIp);return ok?(ActionResult)RedirectToAction("Details","Order",new{id=orderId}):new HttpStatusCodeResult(409,"Đơn chưa ở trạng thái có thể hoàn tiền."); }
            catch(InvalidOperationException exception){return new HttpStatusCodeResult(409,exception.Message);}
        }

        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Payment.Refund")]
        public ActionResult ConfirmRefund(long orderId,string refundTransactionId,string note)
        {
            if(String.IsNullOrWhiteSpace(refundTransactionId)) return new HttpStatusCodeResult(400,"Nhập mã giao dịch hoàn tiền MoMo.");
            bool ok=payments.ConfirmRefund(orderId,refundTransactionId.Trim(),note);
            if(ok)AuditLogger.Write(CurrentUserId,"Payment.RefundConfirmed","Order",orderId.ToString(),refundTransactionId,ClientIp);
            return ok?(ActionResult)RedirectToAction("Details","Order",new{id=orderId}):new HttpStatusCodeResult(409,"Không tìm thấy yêu cầu hoàn tiền đang chờ.");
        }
    }
}
