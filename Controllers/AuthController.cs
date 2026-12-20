using System;
using System.Web.Security;
using System.Web.Mvc;
using QRTableOrdering.Models;
using QRTableOrdering.Security;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class AuthController : BaseController
    {
        private readonly UserService users=new UserService();

        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        { ViewBag.ReturnUrl=returnUrl; return View(new LoginRequest()); }

        [HttpPost,AllowAnonymous,ValidateAntiForgeryToken]
        public ActionResult Login(LoginRequest model,string returnUrl)
        {
            if(!ModelState.IsValid) { ViewBag.ReturnUrl=returnUrl; return View(model); }
            var user=users.Authenticate(model.UserName,model.Password);
            if(user==null) { ModelState.AddModelError("","Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đang tạm khóa."); ViewBag.ReturnUrl=returnUrl; return View(model); }
            Session.Clear();
            Session["UserID"]=user.UserID; Session["DisplayName"]=user.DisplayName; Session["RoleName"]=user.RoleName;
            FormsAuthentication.SetAuthCookie(user.UserName,model.RememberMe);
            AuditLogger.Write(user.UserID,"Auth.Login","User",user.UserID.ToString(),null,ClientIp);
            if(!String.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index","Order");
        }

        [HttpPost,Authorize,ValidateAntiForgeryToken]
        public ActionResult Logout()
        { AuditLogger.Write(CurrentUserId,"Auth.Logout","User",CurrentUserId.HasValue?CurrentUserId.Value.ToString():null,null,ClientIp); FormsAuthentication.SignOut(); Session.Clear(); Session.Abandon(); return RedirectToAction("Login"); }

        [AllowAnonymous]
        public ActionResult Denied() { return new HttpStatusCodeResult(403,"Bạn không có quyền truy cập."); }
    }
}
