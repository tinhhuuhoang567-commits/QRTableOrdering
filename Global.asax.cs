using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using QRTableOrdering.App_Start;
using QRTableOrdering.Config;

namespace QRTableOrdering
{
    public class MvcApplication : HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
        }

        protected void Application_EndRequest()
        {
            if(Context==null || Context.Response==null) return;
            if(AppSettings.RequireHttps)
            {
                foreach(string name in Context.Response.Cookies.AllKeys)
                {
                    HttpCookie cookie=Context.Response.Cookies[name];
                    if(cookie!=null){cookie.Secure=true;cookie.HttpOnly=true;}
                }
            }
            Context.Response.Headers["X-Content-Type-Options"]="nosniff";
            Context.Response.Headers["X-Frame-Options"]="SAMEORIGIN";
            Context.Response.Headers["Referrer-Policy"]="strict-origin-when-cross-origin";
        }
    }
}
