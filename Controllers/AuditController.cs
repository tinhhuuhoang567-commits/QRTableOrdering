using System;
using System.Web.Mvc;
using QRTableOrdering.DAO;
using QRTableOrdering.Security;

namespace QRTableOrdering.Controllers
{
    [SuperAdminOnly]
    public class AuditController : BaseController
    {
        public ActionResult Index(DateTime? from,DateTime? to)
        {
            DateTime? start=from.HasValue?(DateTime?)from.Value.Date:null;
            DateTime? end=to.HasValue?(DateTime?)to.Value.Date.AddDays(1):null;
            ViewBag.From=from;ViewBag.To=to;
            return View(new AuditDAO().List(start,end,500));
        }
    }
}
