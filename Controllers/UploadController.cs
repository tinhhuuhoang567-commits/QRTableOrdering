using System;
using System.IO;
using System.Web;
using System.Web.Mvc;
using QRTableOrdering.Security;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class UploadController : BaseController
    {
        private readonly ImageUploadService images=new ImageUploadService();

        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Product.Update")]
        public ActionResult ProductImage() { return SaveImage(Request.Files["file"]); }
        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Banner.Manage")]
        public ActionResult BannerImage() { return SaveImage(Request.Files["file"]); }
        [HttpPost,ValidateAntiForgeryToken,RequirePermission("Article.Manage")]
        public ActionResult ArticleImage() { return SaveImage(Request.Files["file"]); }

        private ActionResult SaveImage(HttpPostedFileBase file)
        {
            try
            {
                string root=Server.MapPath(System.Web.VirtualPathUtility.Combine(QRTableOrdering.Config.AppSettings.UploadFolder,"images"));
                string path=images.Save(file,root);
                AuditLogger.Write(CurrentUserId,"Image.Uploaded","Image",null,path,ClientIp);
                return Json(new { success=true,path=path });
            }
            catch(InvalidOperationException exception) { return new HttpStatusCodeResult(400,exception.Message); }
            catch(ArgumentException) { return new HttpStatusCodeResult(400,"Tệp ảnh không hợp lệ."); }
            catch(OutOfMemoryException) { return new HttpStatusCodeResult(400,"Tệp tải lên không phải ảnh hợp lệ."); }
        }
    }
}
