using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;

namespace QRTableOrdering.DAO
{
    public class ReportDAO
    {
        public SalesSummary Summary(DateTime from,DateTime to)
        {
            const string sql=@"SELECT COUNT(*) OrderCount,
                SUM(CASE WHEN OrderStatus='Completed' THEN 1 ELSE 0 END) CompletedCount,
                SUM(CASE WHEN OrderStatus IN ('PendingApproval','Approved','Preparing','Ready') THEN 1 ELSE 0 END) InProgressCount,
                SUM(CASE WHEN OrderStatus IN ('Rejected','Cancelled') THEN 1 ELSE 0 END) CancelledCount,
                SUM(CASE WHEN PaymentStatus IN ('Paid','RefundPending') THEN TotalAmount ELSE 0 END) CollectedRevenue
                FROM dbo.Orders WHERE CreatedAt>=@From AND CreatedAt<@To";
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            { SqlDatabase.AddParameter(command,"@From",SqlDbType.DateTime,from); SqlDatabase.AddParameter(command,"@To",SqlDbType.DateTime,to); using(SqlDataReader r=command.ExecuteReader()) { r.Read(); return new SalesSummary{OrderCount=r.IsDBNull(0)?0:r.GetInt32(0),CompletedCount=r.IsDBNull(1)?0:r.GetInt32(1),InProgressCount=r.IsDBNull(2)?0:r.GetInt32(2),CancelledCount=r.IsDBNull(3)?0:r.GetInt32(3),CollectedRevenue=r.IsDBNull(4)?0m:r.GetDecimal(4)}; } }
        }

        public IList<ReportPoint> RevenueByDay(DateTime from,DateTime to)
        {
            List<ReportPoint> result=new List<ReportPoint>();
            const string sql=@"SELECT CONVERT(date,CreatedAt) ReportDate,SUM(CASE WHEN PaymentStatus IN ('Paid','RefundPending') THEN TotalAmount ELSE 0 END) Revenue,COUNT(*) OrderCount
                FROM dbo.Orders WHERE CreatedAt>=@From AND CreatedAt<@To GROUP BY CONVERT(date,CreatedAt) ORDER BY ReportDate";
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            { SqlDatabase.AddParameter(command,"@From",SqlDbType.DateTime,from);SqlDatabase.AddParameter(command,"@To",SqlDbType.DateTime,to);using(SqlDataReader r=command.ExecuteReader()) while(r.Read()) result.Add(new ReportPoint{Label=r.GetDateTime(0).ToString("yyyy-MM-dd"),Revenue=r.GetDecimal(1),Count=r.GetInt32(2)}); }
            return result;
        }

        public IList<ReportPoint> RevenueByProduct(DateTime from,DateTime to,int take)
        {
            List<ReportPoint> result=new List<ReportPoint>();
            const string sql=@"SELECT TOP(@Take) i.ProductName,SUM(i.UnitPrice*i.Quantity) Revenue,SUM(i.Quantity) ItemCount
                FROM dbo.OrderItems i JOIN dbo.Orders o ON o.OrderID=i.OrderID WHERE o.PaymentStatus IN ('Paid','RefundPending') AND o.CreatedAt>=@From AND o.CreatedAt<@To
                GROUP BY i.ProductName ORDER BY SUM(i.UnitPrice*i.Quantity) DESC";
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            { SqlDatabase.AddParameter(command,"@Take",SqlDbType.Int,take);SqlDatabase.AddParameter(command,"@From",SqlDbType.DateTime,from);SqlDatabase.AddParameter(command,"@To",SqlDbType.DateTime,to);using(SqlDataReader r=command.ExecuteReader()) while(r.Read()) result.Add(new ReportPoint{Label=r.GetString(0),Revenue=r.GetDecimal(1),Count=r.GetInt32(2)}); }
            return result;
        }
    }
    public class SalesSummary { public int OrderCount{get;set;} public int CompletedCount{get;set;} public int InProgressCount{get;set;} public int CancelledCount{get;set;} public decimal CollectedRevenue{get;set;} }
    public class ReportPoint { public string Label{get;set;} public decimal Revenue{get;set;} public int Count{get;set;} }
}
