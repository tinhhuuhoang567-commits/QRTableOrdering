using System.Web.Mvc;
using QRTableOrdering.DAO;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;

namespace QRTableOrdering.Controllers
{
    [SuperAdminOnly]
    public class RoleController : BaseController
    {
        private readonly RoleDAO roles=new RoleDAO();
        public ActionResult Index() { ViewBag.Permissions=roles.Permissions(); return View(roles.List()); }

        [HttpPost,ValidateAntiForgeryToken]
        public ActionResult Save(Role model)
        {
            if(!ModelState.IsValid) return new HttpStatusCodeResult(400,"Thông tin vai trò không hợp lệ.");
            if(System.String.Equals(model.RoleName,"Super Admin",System.StringComparison.OrdinalIgnoreCase)) return new HttpStatusCodeResult(400,"Không thể tạo trùng vai trò hệ thống.");
            try { int id=roles.Save(model); AuditLogger.Write(CurrentUserId,"Role.Saved","Role",id.ToString(),model.RoleName,ClientIp); return Json(new { success=true,id=id }); }
            catch(System.InvalidOperationException exception) { return new HttpStatusCodeResult(409,exception.Message); }
            catch(System.Data.SqlClient.SqlException) { return new HttpStatusCodeResult(409,"Role name already exists."); }
        }
    }
}
