using System;
using System.IO;
using System.Web;
using System.Web.Mvc;
using QRTableOrdering.Config;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class ArticleController : BaseController
    {
        private readonly ArticleService articles = new ArticleService();

        [AllowAnonymous]
        public ActionResult Index() { return View(articles.List(true)); }

        [AllowAnonymous]
        public ActionResult Details(string slug)
        {
            Article article = articles.Get(slug);
            return article == null ? HttpNotFound() : (ActionResult)View(article);
        }

        [RequirePermission("Article.Manage")]
        public ActionResult Manage() { return View(articles.List(false)); }

        [RequirePermission("Article.Manage")]
        public ActionResult Create() { return View("Edit", new Article { Status = "Published" }); }

        [RequirePermission("Article.Manage")]
        public ActionResult Edit(int id)
        {
            Article article = articles.GetById(id);
            return article == null ? HttpNotFound() : (ActionResult)View(article);
        }

        [HttpPost, ValidateAntiForgeryToken, ValidateInput(false), RequirePermission("Article.Manage")]
        public ActionResult Save(Article model, HttpPostedFileBase imageFile)
        {
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                if (imageFile.ContentLength > AppSettings.MaxImageUploadSizeBytes)
                {
                    ModelState.AddModelError("ImagePath", "Dung lượng ảnh vượt quá 5MB.");
                }
                else
                {
                    string ext = Path.GetExtension(imageFile.FileName ?? String.Empty).ToLowerInvariant();
                    if (Array.IndexOf(new[] { ".jpg", ".jpeg", ".png", ".webp" }, ext) < 0)
                    {
                        ModelState.AddModelError("ImagePath", "Chỉ chấp nhận ảnh JPG, PNG hoặc WEBP.");
                    }
                    else
                    {
                        string virtualFolder = AppSettings.ArticleImageFolder;
                        if (String.IsNullOrWhiteSpace(virtualFolder)) virtualFolder = "~/Uploads/Articles/";
                        if (!virtualFolder.EndsWith("/")) virtualFolder += "/";
                        string physicalFolder = Server.MapPath(virtualFolder);
                        if (!Directory.Exists(physicalFolder)) Directory.CreateDirectory(physicalFolder);

                        string fileName = "article_" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext;
                        imageFile.SaveAs(Path.Combine(physicalFolder, fileName));
                        model.ImagePath = VirtualPathUtility.ToAbsolute(virtualFolder + fileName);
                    }
                }
            }

            if (!ModelState.IsValid) return View("Edit", model);
            try
            {
                int id = articles.Save(model, CurrentUserId);
                if (id <= 0) return HttpNotFound();
                AuditLogger.Write(CurrentUserId, "Article.Saved", "Article", id.ToString(), model.Slug, ClientIp);
                TempData["Message"] = "Đã lưu bài viết thành công.";
                return RedirectToAction("Manage");
            }
            catch (System.Data.SqlClient.SqlException)
            {
                ModelState.AddModelError("Slug", "Slug bài viết đã tồn tại. Vui lòng chọn tiêu đề hoặc slug khác.");
                return View("Edit", model);
            }
            catch (InvalidOperationException exception)
            {
                ModelState.AddModelError("Slug", exception.Message);
                return View("Edit", model);
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Article.Manage")]
        public ActionResult Delete(int id)
        {
            bool ok = articles.Delete(id);
            if (ok) AuditLogger.Write(CurrentUserId, "Article.Deleted", "Article", id.ToString(), null, ClientIp);
            return Json(new { success = ok });
        }
    }
}