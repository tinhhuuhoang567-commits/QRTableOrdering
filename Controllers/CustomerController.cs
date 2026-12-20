using System;
using System.Web.Mvc;
using QRTableOrdering.Config;

namespace QRTableOrdering.Controllers
{
    public class CustomerController : BaseController
    {
        [AllowAnonymous]
        public ActionResult StartOrdering()
        {
            if(CurrentTableSessionId==null || Session["TableName"]==null) return RedirectToAction("Index","Home");
            ViewBag.TableName=Session["TableName"];
            return View();
        }

        [HttpPost,AllowAnonymous,ValidateAntiForgeryToken]
        public ActionResult StartOrdering(string customerName,string customerPhone)
        {
            customerName=(customerName??String.Empty).Trim(); customerPhone=(customerPhone??String.Empty).Trim();
            if(CurrentTableSessionId==null || Session["TableName"]==null) return RedirectToAction("Index","Home");
            if(customerName.Length<2 || customerName.Length>120) ModelState.AddModelError("customerName","Vui lòng nhập họ tên hợp lệ.");
            if(!AppSettings.IsValidPhone(customerPhone)) ModelState.AddModelError("customerPhone","Số điện thoại không hợp lệ.");
            if(!ModelState.IsValid) { ViewBag.TableName=Session["TableName"]; return View(); }
            Session["CustomerName"]=customerName; Session["CustomerPhone"]=customerPhone;
            return RedirectToAction("Index","Product");
        }
    }
}
