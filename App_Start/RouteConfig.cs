using System.Web.Mvc;
using System.Web.Routing;

namespace QRTableOrdering.App_Start
{
    public static class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            // Route quét QR của khách
            routes.MapRoute("QrTable", "q/{token}", new { controller = "Table", action = "OpenQr" });

            // Route bài viết
            routes.MapRoute("ArticleBySlug", "bai-viet/{slug}", new { controller = "Article", action = "Details" });

            // Route bảo mật đường dẫn động /s-{secToken}/{controller}/{action}/{id} dành cho Admin/Tài khoản đăng nhập
            routes.MapRoute(
                name: "AdminDynamicToken",
                url: "s-{secToken}/{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                constraints: new { secToken = @"^[a-zA-Z0-9]{12,40}$" }
            );

            // Route mặc định
            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }
}