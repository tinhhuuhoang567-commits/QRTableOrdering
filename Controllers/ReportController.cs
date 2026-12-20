using System;
using System.Text;
using System.Web.Mvc;
using QRTableOrdering.Security;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class ReportController : BaseController
    {
        private readonly ReportService reports=new ReportService();
        [RequirePermission("Report.View")]
        public ActionResult Index(DateTime? from,DateTime? to)
        {
            DateTime end=(to??DateTime.Today.AddDays(1)).Date;
            DateTime start=(from??end.AddDays(-30)).Date;
            try { ViewBag.From=start;ViewBag.To=end;ViewBag.Daily=reports.RevenueByDay(start,end);ViewBag.TopProducts=reports.TopProducts(start,end);return View(reports.Summary(start,end)); }
            catch(ArgumentException exception) { return new HttpStatusCodeResult(400,exception.Message); }
        }

        [RequirePermission("Report.View")]
        public ActionResult Export(DateTime? from,DateTime? to)
        {
            DateTime end=(to??DateTime.Today.AddDays(1)).Date;DateTime start=(from??end.AddDays(-30)).Date;
            try
            {
                var points=reports.RevenueByDay(start,end);StringBuilder csv=new StringBuilder();csv.AppendLine("Ngày,Doanh thu (VND),Số đơn");
                foreach(var point in points) csv.Append(point.Label).Append(',').Append(point.Revenue.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(point.Count).AppendLine();
                return File(Encoding.UTF8.GetBytes("\uFEFF"+csv.ToString()),"text/csv","bao-cao-doanh-thu.csv");
            }
            catch(ArgumentException exception) { return new HttpStatusCodeResult(400,exception.Message); }
        }
    }
}
