using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using QRTableOrdering.Config;
using QRTableOrdering.Models;
using QRTableOrdering.Security;

namespace QRTableOrdering.Controllers
{
    [SuperAdminOnly]
    public class SettingsController : BaseController
    {
        public ActionResult Index()
        {
            return View(new SystemSettingsViewModel
            {
                StoreName = AppSettings.ApplicationName,
                BrandSubtitle = AppSettings.BrandSubtitle,
                StoreLogoPath = AppSettings.StoreLogoPath,
                PublicBaseUrl = RuntimeSettings.Get("PublicBaseUrl", AppSettings.BaseUrl),
                QrPublicBaseUrl = AppSettings.QrPublicBaseUrl,
                MaximumOrderAmount = Decimal.Truncate(AppSettings.MaximumOrderAmount),
                PhoneRegex = AppSettings.PhoneRegex,
                OrdersEnabled = AppSettings.OrdersEnabled,
                RequireHttps = AppSettings.RequireHttps
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Index(SystemSettingsViewModel model, HttpPostedFileBase logoFile, bool? removeLogo)
        {
            try
            {
                new Regex(model.PhoneRegex ?? String.Empty, RegexOptions.None, TimeSpan.FromMilliseconds(100));
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError("PhoneRegex", "Biểu thức chính quy (Regex) số điện thoại không hợp lệ.");
            }

            if (model.MaximumOrderAmount != decimal.Truncate(model.MaximumOrderAmount))
            {
                ModelState.AddModelError("MaximumOrderAmount", "Giới hạn giá trị đơn (VND) phải là số nguyên.");
            }

            string currentLogo = AppSettings.StoreLogoPath;
            if (removeLogo == true)
            {
                currentLogo = String.Empty;
            }

            if (logoFile != null && logoFile.ContentLength > 0)
            {
                if (logoFile.ContentLength > AppSettings.MaxImageUploadSizeBytes)
                {
                    ModelState.AddModelError("StoreLogoPath", "Dung lượng ảnh Logo vượt quá giới hạn 5MB.");
                }
                else
                {
                    string ext = Path.GetExtension(logoFile.FileName ?? String.Empty).ToLowerInvariant();
                    string[] allowed = new string[] { ".png", ".jpg", ".jpeg", ".webp", ".svg", ".gif" };
                    if (Array.IndexOf(allowed, ext) < 0)
                    {
                        ModelState.AddModelError("StoreLogoPath", "Chỉ chấp nhận file ảnh Logo định dạng PNG, JPG, WEBP, SVG hoặc GIF.");
                    }
                    else
                    {
                        string virtualDir = AppSettings.LogoImageFolder;
                        if (String.IsNullOrWhiteSpace(virtualDir)) virtualDir = "~/Uploads/Logo/";
                        if (!virtualDir.EndsWith("/")) virtualDir += "/";
                        string physicalDir = Server.MapPath(virtualDir);
                        if (!Directory.Exists(physicalDir)) Directory.CreateDirectory(physicalDir);

                        string fileName = "cinema_logo_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext;
                        logoFile.SaveAs(Path.Combine(physicalDir, fileName));
                        currentLogo = VirtualPathUtility.ToAbsolute(virtualDir + fileName);
                    }
                }
            }
            else if (!String.IsNullOrWhiteSpace(model.StoreLogoPath) && removeLogo != true)
            {
                currentLogo = model.StoreLogoPath.Trim();
            }

            model.StoreLogoPath = currentLogo;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            RuntimeSettings.Save("ApplicationName", (model.StoreName ?? "BHD STAR CINEPLEX ORDER").Trim(), CurrentUserId);
            RuntimeSettings.Save("BrandSubtitle", String.IsNullOrWhiteSpace(model.BrandSubtitle) ? "ORDER · F&B LOUNGE" : model.BrandSubtitle.Trim(), CurrentUserId);
            RuntimeSettings.Save("StoreLogoPath", currentLogo ?? String.Empty, CurrentUserId);

            if (!String.IsNullOrWhiteSpace(model.PublicBaseUrl))
            {
                RuntimeSettings.Save("PublicBaseUrl", model.PublicBaseUrl.Trim().TrimEnd('/'), CurrentUserId);
            }
            if (!String.IsNullOrWhiteSpace(model.QrPublicBaseUrl))
            {
                RuntimeSettings.Save("QrPublicBaseUrl", model.QrPublicBaseUrl.Trim().TrimEnd('/'), CurrentUserId);
            }

            RuntimeSettings.Save("MaximumOrderAmount", Decimal.Truncate(model.MaximumOrderAmount).ToString(System.Globalization.CultureInfo.InvariantCulture), CurrentUserId);
            RuntimeSettings.Save("PhoneRegex", model.PhoneRegex.Trim(), CurrentUserId);
            RuntimeSettings.Save("OrdersEnabled", model.OrdersEnabled ? "true" : "false", CurrentUserId);
            RuntimeSettings.Save("RequireHttps", model.RequireHttps ? "true" : "false", CurrentUserId);

            AuditLogger.Write(CurrentUserId, "Settings.Updated", "Settings", null, "Cập nhật cấu hình, Logo & Tên miền QR", ClientIp);
            TempData["Message"] = "Đã lưu cấu hình hệ thống, Logo và Tên miền QR thành công!";
            return RedirectToAction("Index");
        }
    }
}