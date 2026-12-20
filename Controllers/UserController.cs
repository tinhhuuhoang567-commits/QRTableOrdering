using System;
using System.Web.Mvc;
using QRTableOrdering.DAO;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class UserController : BaseController
    {
        private readonly UserService users = new UserService();

        [RequirePermission("User.View")]
        public ActionResult Index()
        {
            ViewBag.CurrentUserId = CurrentUserId;
            return View(users.List());
        }

        [RequirePermission("User.Create")]
        public ActionResult Create()
        {
            ViewBag.Roles = new RoleDAO().List();
            return View(new User());
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("User.Create")]
        public ActionResult Create(User model, string password)
        {
            if (String.IsNullOrWhiteSpace(password) || password.Length < 10 || password.Length > 128)
                ModelState.AddModelError("password", "Mật khẩu phải dài từ 10 đến 128 ký tự.");
            if (!IsSuperAdmin && IsSuperAdminRole(model.RoleID))
                ModelState.AddModelError("RoleID", "Chỉ Super Admin được tạo tài khoản Super Admin.");
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = new RoleDAO().List();
                return View(model);
            }
            try
            {
                int id = users.Create(model, password);
                AuditLogger.Write(CurrentUserId, "User.Created", "User", id.ToString(), model.UserName, ClientIp);
                return RedirectToAction("Index");
            }
            catch (System.Data.SqlClient.SqlException)
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc dữ liệu đã tồn tại.");
                ViewBag.Roles = new RoleDAO().List();
                return View(model);
            }
        }

        [RequirePermission("User.Update")]
        public ActionResult Edit(int id)
        {
            User model = FindUser(id);
            if (model == null) return HttpNotFound();
            ViewBag.Roles = new RoleDAO().List();
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("User.Update")]
        public ActionResult Edit(int? id, User model)
        {
            if (model.UserID == 0 && id.HasValue) model.UserID = id.Value;

            User existing = FindUser(model.UserID);
            if (existing == null) return HttpNotFound();
            model.RoleName = existing.RoleName;
            if (String.IsNullOrWhiteSpace(model.UserName))
            {
                model.UserName = existing.UserName;
                ModelState.Remove("UserName");
            }
            bool isTargetSuperAdmin = String.Equals(existing.RoleName, "Super Admin", StringComparison.OrdinalIgnoreCase);
            if (isTargetSuperAdmin && !IsSuperAdmin)
                return new HttpStatusCodeResult(403, "Chỉ Super Admin được sửa tài khoản Super Admin.");
            if (isTargetSuperAdmin)
            {
                if (!model.IsActive)
                    ModelState.AddModelError("IsActive", "Tài khoản Super Admin là tài khoản OP gốc nắm mọi quyền, không thể bị vô hiệu hóa.");
                if (model.RoleID != 0 && model.RoleID != existing.RoleID)
                    ModelState.AddModelError("RoleID", "Tài khoản Super Admin là tài khoản OP gốc, không thể thay đổi vai trò.");
                model.IsActive = true;
                model.RoleID = existing.RoleID;
            }
            if (CurrentUserId == model.UserID && model.RoleID != existing.RoleID)
                return new HttpStatusCodeResult(403, "Không thể tự đổi vai trò của chính mình.");
            if (CurrentUserId == model.UserID && !model.IsActive)
                ModelState.AddModelError("IsActive", "Không thể tự vô hiệu hóa tài khoản đang đăng nhập.");
            if (!IsSuperAdmin && IsSuperAdminRole(model.RoleID))
                ModelState.AddModelError("RoleID", "Không thể nâng tài khoản lên Super Admin.");
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = new RoleDAO().List();
                return View(model);
            }

            bool ok = users.Update(model);
            if (ok)
            {
                AuditLogger.Write(CurrentUserId, "User.Updated", "User", model.UserID.ToString(), model.UserName ?? existing.UserName, ClientIp);
                return RedirectToAction("Index");
            }

            ModelState.AddModelError("", "Không thể cập nhật thông tin tài khoản.");
            ViewBag.Roles = new RoleDAO().List();
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("User.Disable")]
        public ActionResult Disable(int id)
        {
            if (CurrentUserId == id)
                return new HttpStatusCodeResult(409, "Không thể tự vô hiệu hóa tài khoản đang đăng nhập.");
            User existing = FindUser(id);
            if (existing == null) return HttpNotFound();
            if (String.Equals(existing.RoleName, "Super Admin", StringComparison.OrdinalIgnoreCase))
                return new HttpStatusCodeResult(403, "Tài khoản Super Admin là tài khoản OP gốc nắm mọi quyền, không thể bị vô hiệu hóa.");

            bool ok = users.Disable(id);
            if (ok) AuditLogger.Write(CurrentUserId, "User.Disabled", "User", id.ToString(), null, ClientIp);
            return Json(new { success = ok });
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("User.Disable")]
        public ActionResult Enable(int id)
        {
            User existing = FindUser(id);
            if (existing == null) return HttpNotFound();
            if (existing.RoleName == "Super Admin" && !IsSuperAdmin)
                return new HttpStatusCodeResult(403, "Chỉ Super Admin được mở khóa tài khoản Super Admin.");

            bool ok = users.Enable(id);
            if (ok) AuditLogger.Write(CurrentUserId, "User.Enabled", "User", id.ToString(), existing.UserName, ClientIp);
            return Json(new { success = ok });
        }

        private bool IsSuperAdminRole(int roleId)
        {
            foreach (var role in new RoleDAO().List())
                if (role.RoleID == roleId) return role.RoleName == "Super Admin";
            return false;
        }

        private bool IsSuperAdmin
        {
            get { return PermissionChecker.IsSuperAdmin(User.Identity.Name); }
        }

        private User FindUser(int id)
        {
            foreach (User user in users.List())
                if (user.UserID == id) return user;
            return null;
        }
    }
}