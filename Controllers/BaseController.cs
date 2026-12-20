using System;
using System.Web.Mvc;

namespace QRTableOrdering.Controllers
{
    public abstract class BaseController : Controller
    {
        protected int? CurrentUserId
        {
            get { object value=Session["UserID"]; return value==null?(int?)null:Convert.ToInt32(value); }
        }
        protected string ClientIp
        {
            get { return Request==null?null:Request.UserHostAddress; }
        }
        protected bool HasGuestSession
        {
            get { return Session["TableSessionID"]!=null && Session["CustomerName"]!=null && Session["CustomerPhone"]!=null; }
        }
        protected long? CurrentTableSessionId
        {
            get { object value=Session["TableSessionID"]; return value==null?(long?)null:Convert.ToInt64(value); }
        }
    }
}
