using System.Web.Mvc;

namespace QRTableOrdering.Security
{
    public sealed class RequirePermissionAttribute : AuthorizeAttribute
    {
        public string Permission { get; private set; }
        public RequirePermissionAttribute(string permission) { Permission = permission; }

        protected override bool AuthorizeCore(System.Web.HttpContextBase httpContext)
        {
            if (httpContext == null || !httpContext.User.Identity.IsAuthenticated) return false;
            return PermissionChecker.HasPermission(httpContext.User.Identity.Name, Permission);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (!filterContext.HttpContext.User.Identity.IsAuthenticated)
                base.HandleUnauthorizedRequest(filterContext);
            else
            {
                filterContext.Result = new HttpStatusCodeResult(403, "Bạn không có quyền thực hiện thao tác này.");
            }
        }
    }
}
