using System;
using System.Net;
using System.Text;
using System.Web.Mvc;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class TableController : BaseController
    {
        private readonly TableService tables = new TableService();
        private readonly QRCodeService qr = new QRCodeService();

        private ActionResult BadRequestUtf8(string message)
        {
            Response.StatusCode = (int)HttpStatusCode.BadRequest;
            Response.TrySkipIisCustomErrors = true;
            return Content(message, "text/plain", Encoding.UTF8);
        }

        [AllowAnonymous]
        public ActionResult OpenQr(string token)
        {
            if (String.IsNullOrWhiteSpace(token)) return HttpNotFound();
            var sessionInfo = tables.OpenSession(token);
            if (sessionInfo == null)
            {
                ViewBag.Message = "Ghế / Bàn này hiện đang tạm khóa hoặc hệ thống đang tạm ngưng nhận đơn.";
                return View("Unavailable");
            }
            Session["TableSessionID"] = sessionInfo.TableSessionID;
            Session["TableID"] = sessionInfo.TableID;
            Session["TableName"] = sessionInfo.TableName;
            Session["AreaName"] = sessionInfo.AreaName;
            Session.Remove("CustomerName");
            Session.Remove("CustomerPhone");
            return RedirectToAction("StartOrdering", "Customer");
        }

        [RequirePermission("Table.Manage")]
        public ActionResult Index()
        {
            return View(tables.List());
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Table.Manage")]
        public ActionResult GenerateCinemaSeats(string cinemaName, int seatCount, bool? syncExactCount)
        {
            try
            {
                int count = tables.GenerateCinemaSeats(cinemaName, seatCount, syncExactCount ?? true);
                AuditLogger.Write(CurrentUserId, "Table.GenerateCinemaSeats", "Table", cinemaName, "Khởi tạo " + count + " ghế cho " + cinemaName, ClientIp);
                return Json(new { success = true, count = count, message = "Đã khởi tạo và đồng bộ thành công " + count + " ghế (kèm mã QR riêng biệt) cho " + cinemaName + "!" });
            }
            catch (Exception ex)
            {
                return BadRequestUtf8(ex.Message);
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Table.Manage")]
        public ActionResult Create(Table model)
        {
            if (!ModelState.IsValid) return BadRequestUtf8("Dữ liệu ghế / bàn không hợp lệ.");
            if (String.IsNullOrWhiteSpace(model.Status)) model.Status = "Available";
            if (Array.IndexOf(new[] { "Available", "Occupied", "Locked" }, model.Status) < 0)
                return BadRequestUtf8("Trạng thái ghế / bàn không hợp lệ.");
            if (Request.Form["IsOrderingEnabled"] == null) model.IsOrderingEnabled = true;

            try
            {
                int id = tables.Create(model);
                AuditLogger.Write(CurrentUserId, "Table.Created", "Table", id.ToString(), model.TableCode + " - " + model.TableName, ClientIp);
                return Json(new
                {
                    success = true,
                    id = id,
                    tableName = model.TableName,
                    qrUrl = tables.QrUrl(model.QrToken),
                    imageUrl = Url.Action("QrCode", new { id = id, token = model.QrToken }),
                    token = model.QrToken
                });
            }
            catch (Exception ex)
            {
                return BadRequestUtf8("Không thể tạo ghế / bàn: " + ex.Message);
            }
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Table.Manage")]
        public ActionResult Update(Table model)
        {
            if (!ModelState.IsValid) return BadRequestUtf8("Dữ liệu ghế / bàn không hợp lệ.");
            if (Array.IndexOf(new[] { "Available", "Occupied", "Locked" }, model.Status) < 0)
                return BadRequestUtf8("Trạng thái không hợp lệ.");

            if (!String.IsNullOrWhiteSpace(model.AreaName) &&
                !String.IsNullOrWhiteSpace(model.TableName) &&
                model.TableName.IndexOf(model.AreaName.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
            {
                model.TableName = model.AreaName.Trim() + " - " + model.TableName.Trim();
            }

            model.IsActive = true;
            bool updated = tables.Update(model);
            if (updated) AuditLogger.Write(CurrentUserId, "Table.Updated", "Table", model.TableID.ToString(), model.TableCode, ClientIp);
            return updated ? (ActionResult)Json(new { success = true }) : HttpNotFound();
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Table.Manage")]
        public ActionResult Delete(int id)
        {
            bool deleted = tables.SoftDelete(id);
            if (!deleted) return BadRequestUtf8("Không thể xóa ghế đang có khách ngồi phục vụ.");
            AuditLogger.Write(CurrentUserId, "Table.Deleted", "Table", id.ToString(), null, ClientIp);
            return Json(new { success = true });
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Table.Manage")]
        public ActionResult DeleteCinemaHall(string areaName)
        {
            if (String.IsNullOrWhiteSpace(areaName)) return BadRequestUtf8("Tên rạp không hợp lệ.");
            int count = tables.DeleteCinemaHall(areaName.Trim());
            AuditLogger.Write(CurrentUserId, "Table.DeleteCinemaHall", "Table", areaName, "Đã xóa " + count + " ghế", ClientIp);
            return Json(new { success = true, count = count });
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Table.Manage")]
        public ActionResult RegenerateQr(int id)
        {
            string token = tables.RegenerateQr(id);
            if (token == null) return HttpNotFound();
            Table t = tables.Get(id);
            AuditLogger.Write(CurrentUserId, "Table.QrRegenerated", "Table", id.ToString(), t != null ? t.TableName : null, ClientIp);
            return Json(new
            {
                success = true,
                id = id,
                tableName = t != null ? t.TableName : ("Ghế #" + id),
                qrUrl = tables.QrUrl(token),
                imageUrl = Url.Action("QrCode", new { id = id, token = token }) + "&v=" + DateTime.UtcNow.Ticks,
                token = token
            });
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Table.Manage")]
        public ActionResult RegenerateAllQr(string areaName)
        {
            int count = tables.RegenerateAllQr(areaName);
            string scope = String.IsNullOrWhiteSpace(areaName) ? "toàn bộ hệ thống" : areaName.Trim();
            AuditLogger.Write(CurrentUserId, "Table.QrRegeneratedBulk", "Table", scope, "Tạo lại QR cho " + count + " ghế", ClientIp);
            return Json(new
            {
                success = true,
                count = count,
                message = "Đã tạo mới thành công " + count + " mã QR độc lập cho " + scope + " (không trùng lặp)!"
            });
        }

        [RequirePermission("Table.Manage")]
        public ActionResult QrCode(int id, string token, bool? download)
        {
            Table table = tables.Get(id);
            if (table == null) return HttpNotFound();

            string activeToken = !String.IsNullOrWhiteSpace(token) ? token : table.QrToken;
            if (String.IsNullOrWhiteSpace(activeToken))
            {
                activeToken = tables.RegenerateQr(id);
            }

            byte[] pngBytes = qr.GeneratePng(tables.QrUrl(activeToken), 420, 420);
            if (download == true)
            {
                return File(pngBytes, "image/png", (table.TableCode ?? ("Ghe_" + id)) + "_QR.png");
            }
            return File(pngBytes, "image/png");
        }

        [HttpPost, ValidateAntiForgeryToken, RequirePermission("Table.Manage")]
        public ActionResult CloseSession(int id)
        {
            bool closed = tables.CloseSession(id);
            if (closed)
            {
                AuditLogger.Write(CurrentUserId, "Table.SessionClosed", "Table", id.ToString(), null, ClientIp);
                TempData["Message"] = "Đã đóng phiên phục vụ của ghế thành công.";
            }
            else
            {
                TempData["Message"] = "Không thể đóng phiên khi ghế vẫn còn đơn hàng đang chờ duyệt hoặc đang chế biến.";
            }
            return RedirectToAction("Index");
        }
    }
}