using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.DAO
{
    public class BannerDAO
    {
        public IList<Banner> List(bool activeOnly)
        {
            string sql="SELECT BannerID,Title,ImagePath,LinkUrl,Content,DisplayOrder,StartsAt,EndsAt,IsActive FROM dbo.Banners WHERE IsDeleted=0 "+
                (activeOnly?"AND IsActive=1 AND (StartsAt IS NULL OR StartsAt<=GETUTCDATE()) AND (EndsAt IS NULL OR EndsAt>=GETUTCDATE()) ":String.Empty)+"ORDER BY DisplayOrder,BannerID DESC";
            List<Banner> result=new List<Banner>();using(SqlConnection c=SqlDatabase.OpenConnection())using(SqlCommand q=new SqlCommand(sql,c))using(SqlDataReader r=q.ExecuteReader())while(r.Read())result.Add(Map(r));return result;
        }
        public int Save(Banner item)
        {
            string sql=item.BannerID==0?"INSERT dbo.Banners(Title,ImagePath,LinkUrl,Content,DisplayOrder,StartsAt,EndsAt,IsActive) VALUES(@Title,@Image,@Link,@Content,@Order,@Start,@End,@Active); SELECT CAST(SCOPE_IDENTITY() AS int)"
                :"UPDATE dbo.Banners SET Title=@Title,ImagePath=@Image,LinkUrl=@Link,Content=@Content,DisplayOrder=@Order,StartsAt=@Start,EndsAt=@End,IsActive=@Active WHERE BannerID=@ID AND IsDeleted=0; IF @@ROWCOUNT=1 SELECT @ID ELSE SELECT NULL";
            using(SqlConnection c=SqlDatabase.OpenConnection())using(SqlCommand q=new SqlCommand(sql,c))
            {SqlDatabase.AddParameter(q,"@Title",SqlDbType.NVarChar,160,item.Title);SqlDatabase.AddParameter(q,"@Image",SqlDbType.NVarChar,500,item.ImagePath);SqlDatabase.AddParameter(q,"@Link",SqlDbType.NVarChar,500,item.LinkUrl);SqlDatabase.AddParameter(q,"@Content",SqlDbType.NVarChar,2000,item.Content);SqlDatabase.AddParameter(q,"@Order",SqlDbType.Int,item.DisplayOrder);SqlDatabase.AddParameter(q,"@Start",SqlDbType.DateTime,(object)item.StartsAt??DBNull.Value);SqlDatabase.AddParameter(q,"@End",SqlDbType.DateTime,(object)item.EndsAt??DBNull.Value);SqlDatabase.AddParameter(q,"@Active",SqlDbType.Bit,item.IsActive);SqlDatabase.AddParameter(q,"@ID",SqlDbType.Int,item.BannerID);object value=q.ExecuteScalar();return value==null||value==DBNull.Value?0:Convert.ToInt32(value);}
        }
        public bool Delete(int id){using(SqlConnection c=SqlDatabase.OpenConnection())using(SqlCommand q=new SqlCommand("UPDATE dbo.Banners SET IsDeleted=1,IsActive=0 WHERE BannerID=@ID AND IsDeleted=0",c)){SqlDatabase.AddParameter(q,"@ID",SqlDbType.Int,id);return q.ExecuteNonQuery()==1;}}
        private static Banner Map(SqlDataReader r){return new Banner{BannerID=SqlDatabase.Integer(r,"BannerID"),Title=SqlDatabase.Text(r,"Title"),ImagePath=SqlDatabase.Text(r,"ImagePath"),LinkUrl=SqlDatabase.Text(r,"LinkUrl"),Content=SqlDatabase.Text(r,"Content"),DisplayOrder=SqlDatabase.Integer(r,"DisplayOrder"),StartsAt=SqlDatabase.NullableDateTime(r,"StartsAt"),EndsAt=SqlDatabase.NullableDateTime(r,"EndsAt"),IsActive=SqlDatabase.Boolean(r,"IsActive")};}
    }
}
