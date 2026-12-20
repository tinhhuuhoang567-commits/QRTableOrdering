using System.Web.Mvc;
using QRTableOrdering.Security;

namespace QRTableOrdering.App_Start
{
    public static class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new RequireHttpsIfConfiguredAttribute());
            filters.Add(new SecurityZoneFilterAttribute());
        }
    }
}