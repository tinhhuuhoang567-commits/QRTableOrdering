using System;
using System.Collections.Generic;
using QRTableOrdering.DAO;

namespace QRTableOrdering.Services
{
    public class ReportService
    {
        private readonly ReportDAO reports;
        public ReportService() : this(new ReportDAO()) { }
        public ReportService(ReportDAO reports) { this.reports=reports; }
        public SalesSummary Summary(DateTime from,DateTime to) { Validate(from,to); return reports.Summary(from,to); }
        public IList<ReportPoint> RevenueByDay(DateTime from,DateTime to) { Validate(from,to); return reports.RevenueByDay(from,to); }
        public IList<ReportPoint> TopProducts(DateTime from,DateTime to) { Validate(from,to); return reports.RevenueByProduct(from,to,10); }
        private static void Validate(DateTime from,DateTime to) { if(to<=from || (to-from).TotalDays>366) throw new ArgumentException("Khoảng thời gian báo cáo không hợp lệ (tối đa 366 ngày)."); }
    }
}
