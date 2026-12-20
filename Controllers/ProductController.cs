using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using QRTableOrdering.Config;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class ProductController : BaseController
    {
        private readonly ProductService products = new ProductService();

        [AllowAnonymous]
        public ActionResult Index()
        {
            if (!HasGuestSession) return RedirectToAction("StartOrdering", "Customer");
            ViewBag.Categories = products.Categories(true);
            return View(products.List(true));
        }

        [AllowAnonymous]
        public ActionResult Details(int id)
        {
            if (!HasGuestSession) return RedirectToAction("StartOrdering", "Customer");
            var product = products.Get(id);
            return product == null ? HttpNotFound() : (ActionResult)View(product);
        }

        [RequirePermission("Product.View")]
        public ActionResult Manage()
        {
            ViewBag.Categories = products.Categories(true);
            return View(products.List(false));
        }

        private ActionResult BadRequestText(string message)
        {
            Response.StatusCode = (int)HttpStatusCode.BadRequest;
            Response.TrySkipIisCustomErrors = true;
            return Content(message, "text/plain", System.Text.Encoding.UTF8);
        }

        private string ProcessUploadedImage(HttpPostedFileBase imageFile, out string errorMessage)
        {
            errorMessage = null;
            if (imageFile == null || imageFile.ContentLength <= 0)
            {
                return null;
            }

            int maxBytes = AppSettings.MaxImageUploadSizeBytes;
            if (imageFile.ContentLength > maxBytes)
            {
                errorMessage = "Dung lượng ảnh vượt quá giới hạn cho phép (Tối đa " + (maxBytes / (1024 * 1024)) + "MB).";
                return null;
            }

            string ext = Path.GetExtension(imageFile.FileName ?? String.Empty).ToLowerInvariant();
            string[] allowedExts = AppSettings.AllowedImageExtensions;
            bool isAllowed = false;
            for (int i = 0; i < allowedExts.Length; i++)
            {
                if (String.Equals(allowedExts[i], ext, StringComparison.OrdinalIgnoreCase))
                {
                    isAllowed = true;
                    break;
                }
            }

            if (!isAllowed)
            {
                errorMessage = "Định dạng ảnh không hợp lệ. Chỉ chấp nhận: " + String.Join(", ", allowedExts);
                return null;
            }

            string virtualFolder = AppSettings.ProductImageFolder;
            if (String.IsNullOrWhiteSpace(virtualFolder))
            {
                virtualFolder = "~/Uploads/Products/";
            }
            if (!virtualFolder.EndsWith("/"))
            {
                virtualFolder += "/";
            }

            string physicalFolder = Server.MapPath(virtualFolder);
            if (!Directory.Exists(physicalFolder))
            {
                Directory.CreateDirectory(physicalFolder);
            }

            string fileName = "product_" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext;
            string fullPath = Path.Combine(physicalFolder, fileName);
            imageFile.SaveAs(fullPath);

            return VirtualPathUtility.ToAbsolute(virtualFolder + fileName);
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Product.Create")]
        public ActionResult Create(Product model, HttpPostedFileBase imageFile)
        {
            if (!ModelState.IsValid)
            {
                string err = String.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return BadRequestText("Dữ liệu món ăn không hợp lệ: " + err);
            }

            string uploadError;
            string uploadedPath = ProcessUploadedImage(imageFile, out uploadError);
            if (uploadError != null)
            {
                return BadRequestText(uploadError);
            }
            if (!String.IsNullOrEmpty(uploadedPath))
            {
                model.ImagePath = uploadedPath;
            }

            try
            {
                int id = products.Save(model);
                AuditLogger.Write(CurrentUserId, "Product.Created", "Product", id.ToString(), model.ProductCode, ClientIp);
                return Json(new { success = id > 0, id = id, imagePath = model.ImagePath });
            }
            catch (InvalidOperationException exception)
            {
                return BadRequestText(exception.Message);
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                Response.StatusCode = (int)HttpStatusCode.Conflict;
                Response.TrySkipIisCustomErrors = true;
                if (sqlEx.Number == 2627 || sqlEx.Number == 2601)
                    return Content("Mã món (" + model.ProductCode + ") đã tồn tại trong hệ thống. Vui lòng chọn mã khác!", "text/plain", System.Text.Encoding.UTF8);
                return Content("Lỗi cơ sở dữ liệu: " + sqlEx.Message, "text/plain", System.Text.Encoding.UTF8);
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Product.Update")]
        public ActionResult Update(Product model, HttpPostedFileBase imageFile)
        {
            if (!ModelState.IsValid)
            {
                string err = String.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return BadRequestText("Dữ liệu món ăn không hợp lệ: " + err);
            }

            string uploadError;
            string uploadedPath = ProcessUploadedImage(imageFile, out uploadError);
            if (uploadError != null)
            {
                return BadRequestText(uploadError);
            }
            if (!String.IsNullOrEmpty(uploadedPath))
            {
                model.ImagePath = uploadedPath;
            }
            else if (String.IsNullOrWhiteSpace(model.ImagePath) && model.ProductID > 0)
            {
                var existing = products.Get(model.ProductID);
                if (existing != null)
                {
                    model.ImagePath = existing.ImagePath;
                }
            }

            try
            {
                int id = products.Save(model);
                if (id > 0) AuditLogger.Write(CurrentUserId, "Product.Updated", "Product", id.ToString(), model.ProductCode, ClientIp);
                return id > 0 ? (ActionResult)Json(new { success = true, imagePath = model.ImagePath }) : HttpNotFound();
            }
            catch (InvalidOperationException exception)
            {
                return BadRequestText(exception.Message);
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                Response.StatusCode = (int)HttpStatusCode.Conflict;
                Response.TrySkipIisCustomErrors = true;
                if (sqlEx.Number == 2627 || sqlEx.Number == 2601)
                    return Content("Mã món (" + model.ProductCode + ") bị trùng với món khác!", "text/plain", System.Text.Encoding.UTF8);
                return Content("Lỗi cơ sở dữ liệu: " + sqlEx.Message, "text/plain", System.Text.Encoding.UTF8);
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Product.Update")]
        public ActionResult Delete(int id)
        {
            bool deleted = products.Delete(id);
            if (deleted) AuditLogger.Write(CurrentUserId, "Product.SoftDeleted", "Product", id.ToString(), null, ClientIp);
            return Json(new { success = deleted });
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Product.Update")]
        public ActionResult SaveCategory(Category model)
        {
            if (!ModelState.IsValid) return BadRequestText("Tên danh mục không hợp lệ.");
            return Json(new { success = products.SaveCategory(model) });
        }
    }
}
