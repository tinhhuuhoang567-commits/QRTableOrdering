using System;
using System.IO;
using System.Net;
using System.Text;
using System.Web;
using System.Web.Mvc;
using QRTableOrdering.Config;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class BannerController : BaseController
    {
        private readonly BannerService banners = new BannerService();

        private ActionResult BadRequestUtf8(string message)
        {
            Response.StatusCode = (int)HttpStatusCode.BadRequest;
            Response.TrySkipIisCustomErrors = true;
            return Content(message, "text/plain", Encoding.UTF8);
        }

        [AllowAnonymous]
        public ActionResult Active()
        {
            return Json(banners.List(true), JsonRequestBehavior.AllowGet);
        }

        [RequirePermission("Banner.Manage")]
        public ActionResult Index()
        {
            return View(banners.List(false));
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Banner.Manage")]
        public ActionResult Save(Banner model, HttpPostedFileBase imageFile)
        {
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                if (imageFile.ContentLength > AppSettings.MaxImageUploadSizeBytes)
                    return BadRequestUtf8("Dung lượng ảnh Banner vượt quá 5MB.");

                string ext = Path.GetExtension(imageFile.FileName ?? String.Empty).ToLowerInvariant();
                if (Array.IndexOf(new[] { ".jpg", ".jpeg", ".png", ".webp" }, ext) < 0)
                    return BadRequestUtf8("Chỉ chấp nhận ảnh Banner định dạng JPG, PNG hoặc WEBP.");

                string virtualFolder = AppSettings.BannerImageFolder;
                if (String.IsNullOrWhiteSpace(virtualFolder)) virtualFolder = "~/Uploads/Banners/";
                if (!virtualFolder.EndsWith("/")) virtualFolder += "/";
                string physicalFolder = Server.MapPath(virtualFolder);
                if (!Directory.Exists(physicalFolder)) Directory.CreateDirectory(physicalFolder);

                string fileName = "banner_" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext;
                imageFile.SaveAs(Path.Combine(physicalFolder, fileName));
                model.ImagePath = VirtualPathUtility.ToAbsolute(virtualFolder + fileName);
                ModelState.Remove("ImagePath");
            }

            if (String.IsNullOrWhiteSpace(model.ImagePath))
            {
                return BadRequestUtf8("Vui lòng chọn file ảnh Banner từ máy tính hoặc nhập đường dẫn ảnh.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequestUtf8("Thông tin banner không hợp lệ. Kiểm tra lại tiêu đề và liên kết.");
            }

            try
            {
                int id = banners.Save(model);
                if (id <= 0) return HttpNotFound();
                AuditLogger.Write(CurrentUserId, "Banner.Saved", "Banner", id.ToString(), model.Title, ClientIp);
                return Json(new { success = true, id = id, imagePath = model.ImagePath });
            }
            catch (InvalidOperationException exception)
            {
                return BadRequestUtf8(exception.Message);
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Banner.Manage")]
        public ActionResult Delete(int id)
        {
            bool ok = banners.Delete(id);
            if (ok) AuditLogger.Write(CurrentUserId, "Banner.Deleted", "Banner", id.ToString(), null, ClientIp);
            return Json(new { success = ok });
        }
    }
}