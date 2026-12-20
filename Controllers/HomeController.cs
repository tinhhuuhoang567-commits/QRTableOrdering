using System.Web.Mvc;
using QRTableOrdering.Config;
using QRTableOrdering.Models;
using QRTableOrdering.Services;

namespace QRTableOrdering.Controllers
{
    public class HomeController : BaseController
    {
        public ActionResult Index()
        {
            return View(new HomeViewModel {
                StoreName=AppSettings.ApplicationName,
                Banners=new BannerService().List(true),
                Products=new ProductService().List(true),
                Articles=new ArticleService().List(true)
            });
        }
    }
}
