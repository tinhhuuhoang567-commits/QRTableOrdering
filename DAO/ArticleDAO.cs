using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.DAO
{
    public class ArticleDAO
    {
        public IList<Article> List(bool publishedOnly)
        {
            const string baseSql="SELECT ArticleID,Title,Slug,Summary,Content,ImagePath,Status,PublishedAt,CreatedAt FROM dbo.Articles WHERE IsDeleted=0 ";
            string sql=baseSql+(publishedOnly?"AND Status='Published' AND (PublishedAt IS NULL OR PublishedAt<=GETUTCDATE()) ":String.Empty)+"ORDER BY COALESCE(PublishedAt,CreatedAt) DESC";
            List<Article> values=new List<Article>();
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection)) using(SqlDataReader r=command.ExecuteReader()) while(r.Read()) values.Add(Map(r));
            return values;
        }
        public Article Get(string slug)
        {
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand("SELECT ArticleID,Title,Slug,Summary,Content,ImagePath,Status,PublishedAt,CreatedAt FROM dbo.Articles WHERE Slug=@Slug AND IsDeleted=0 AND Status='Published'",connection))
            { SqlDatabase.AddParameter(command,"@Slug",SqlDbType.NVarChar,220,slug);using(SqlDataReader r=command.ExecuteReader()) return r.Read()?Map(r):null; }
        }
        public Article GetById(int id)
        {
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand("SELECT ArticleID,Title,Slug,Summary,Content,ImagePath,Status,PublishedAt,CreatedAt FROM dbo.Articles WHERE ArticleID=@ID AND IsDeleted=0",connection))
            { SqlDatabase.AddParameter(command,"@ID",SqlDbType.Int,id);using(SqlDataReader r=command.ExecuteReader()) return r.Read()?Map(r):null; }
        }
        public int Save(Article item,int? userId)
        {
            string sql=item.ArticleID==0
                ? @"INSERT dbo.Articles(Title,Slug,Summary,Content,ImagePath,Status,PublishedAt,CreatedBy) VALUES(@Title,@Slug,@Summary,@Content,@Image,@Status,@Published,@User); SELECT CAST(SCOPE_IDENTITY() AS int)"
                : @"UPDATE dbo.Articles SET Title=@Title,Slug=@Slug,Summary=@Summary,Content=@Content,ImagePath=@Image,Status=@Status,PublishedAt=@Published,UpdatedAt=GETUTCDATE() WHERE ArticleID=@ID AND IsDeleted=0; IF @@ROWCOUNT=1 SELECT @ID ELSE SELECT NULL";
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            {
                SqlDatabase.AddParameter(command,"@Title",SqlDbType.NVarChar,200,item.Title);SqlDatabase.AddParameter(command,"@Slug",SqlDbType.NVarChar,220,item.Slug);
                SqlDatabase.AddParameter(command,"@Summary",SqlDbType.NVarChar,500,item.Summary);SqlDatabase.AddParameter(command,"@Content",SqlDbType.NVarChar,-1,item.Content);
                SqlDatabase.AddParameter(command,"@Image",SqlDbType.NVarChar,500,item.ImagePath);SqlDatabase.AddParameter(command,"@Status",SqlDbType.NVarChar,20,item.Status);
                SqlDatabase.AddParameter(command,"@Published",SqlDbType.DateTime,item.Status=="Published"?(object)(item.PublishedAt??DateTime.UtcNow):null);
                SqlDatabase.AddParameter(command,"@User",SqlDbType.Int,(object)userId??DBNull.Value);SqlDatabase.AddParameter(command,"@ID",SqlDbType.Int,item.ArticleID);
                object value=command.ExecuteScalar(); return value==null||value==DBNull.Value?0:Convert.ToInt32(value);
            }
        }
        public bool Delete(int id)
        { using(SqlConnection c=SqlDatabase.OpenConnection()) using(SqlCommand q=new SqlCommand("UPDATE dbo.Articles SET IsDeleted=1,UpdatedAt=GETUTCDATE() WHERE ArticleID=@ID AND IsDeleted=0",c)){SqlDatabase.AddParameter(q,"@ID",SqlDbType.Int,id);return q.ExecuteNonQuery()==1;} }
        private static Article Map(SqlDataReader r){return new Article{ArticleID=SqlDatabase.Integer(r,"ArticleID"),Title=SqlDatabase.Text(r,"Title"),Slug=SqlDatabase.Text(r,"Slug"),Summary=SqlDatabase.Text(r,"Summary"),Content=SqlDatabase.Text(r,"Content"),ImagePath=SqlDatabase.Text(r,"ImagePath"),Status=SqlDatabase.Text(r,"Status"),PublishedAt=SqlDatabase.NullableDateTime(r,"PublishedAt"),CreatedAt=SqlDatabase.DateTime(r,"CreatedAt")};}
    }
}
