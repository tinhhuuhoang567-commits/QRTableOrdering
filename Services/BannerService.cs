using System;
using System.Collections.Generic;
using QRTableOrdering.DAO;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.Services
{
    public class BannerService
    {
        private readonly BannerDAO banners;
        public BannerService() : this(new BannerDAO()) { }
        public BannerService(BannerDAO banners) { this.banners=banners; }
        public IList<Banner> List(bool activeOnly) { return banners.List(activeOnly); }
        public int Save(Banner banner)
        {
            if(banner.StartsAt.HasValue && banner.EndsAt.HasValue && banner.EndsAt<=banner.StartsAt) throw new InvalidOperationException("Thời điểm kết thúc phải sau thời điểm bắt đầu.");
            if(!String.IsNullOrWhiteSpace(banner.LinkUrl))
            { Uri uri; if(!Uri.TryCreate(banner.LinkUrl,UriKind.Absolute,out uri) || (uri.Scheme!="http" && uri.Scheme!="https")) throw new InvalidOperationException("Liên kết banner chỉ được dùng HTTP hoặc HTTPS."); }
            return banners.Save(banner);
        }
        public bool Delete(int id) { return banners.Delete(id); }
    }
}
