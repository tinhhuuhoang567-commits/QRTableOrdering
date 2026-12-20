using System.Web.Mvc;

namespace QRTableOrdering.Security
{
    public sealed class SuperAdminOnlyAttribute : AuthorizeAttribute
    {
        protected override bool AuthorizeCore(System.Web.HttpContextBase context)
        { return context!=null && context.User.Identity.IsAuthenticated && PermissionChecker.IsSuperAdmin(context.User.Identity.Name); }
        protected override void HandleUnauthorizedRequest(AuthorizationContext context)
        { context.Result=context.HttpContext.User.Identity.IsAuthenticated ? (ActionResult)new HttpStatusCodeResult(403) : new HttpUnauthorizedResult(); }
    }
}
