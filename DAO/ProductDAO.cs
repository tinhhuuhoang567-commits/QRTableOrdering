using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.DAO
{
    public class ProductDAO
    {
        public IList<Category> Categories(bool activeOnly)
        {
            List<Category> result = new List<Category>();
            string sql = "SELECT CategoryID,CategoryName,DisplayOrder,IsActive FROM dbo.Categories " + (activeOnly ? "WHERE IsActive=1 " : String.Empty) + "ORDER BY DisplayOrder,CategoryName";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader()) while (reader.Read())
                result.Add(new Category { CategoryID=SqlDatabase.Integer(reader,"CategoryID"), CategoryName=SqlDatabase.Text(reader,"CategoryName"), DisplayOrder=SqlDatabase.Integer(reader,"DisplayOrder"), IsActive=SqlDatabase.Boolean(reader,"IsActive") });
            return result;
        }

        public IList<Product> List(bool availableOnly)
        {
            string sql = @"SELECT p.ProductID,p.ProductCode,p.ProductName,p.CategoryID,c.CategoryName,p.Description,p.Price,p.ImagePath,p.IsAvailable,p.DisplayOrder
                FROM dbo.Products p JOIN dbo.Categories c ON c.CategoryID=p.CategoryID WHERE p.IsDeleted=0 AND c.IsActive=1 " +
                (availableOnly ? "AND p.IsAvailable=1 " : String.Empty) + "ORDER BY c.DisplayOrder,p.DisplayOrder,p.ProductName";
            List<Product> result = new List<Product>();
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader()) while (reader.Read()) result.Add(Map(reader));
            return result;
        }

        public Product Get(int id)
        {
            const string sql = @"SELECT p.ProductID,p.ProductCode,p.ProductName,p.CategoryID,c.CategoryName,p.Description,p.Price,p.ImagePath,p.IsAvailable,p.DisplayOrder
                FROM dbo.Products p JOIN dbo.Categories c ON c.CategoryID=p.CategoryID WHERE p.ProductID=@ID AND p.IsDeleted=0";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                SqlDatabase.AddParameter(command,"@ID",SqlDbType.Int,id);
                using (SqlDataReader reader=command.ExecuteReader()) return reader.Read()?Map(reader):null;
            }
        }

        public int Save(Product item)
        {
            string sql = item.ProductID == 0
                ? @"IF EXISTS (SELECT 1 FROM dbo.Products WHERE ProductCode=@Code AND IsDeleted=1)
                BEGIN
                    UPDATE dbo.Products SET ProductName=@Name,CategoryID=@Category,Description=@Description,Price=@Price,
                        ImagePath=@Image,IsAvailable=@Available,DisplayOrder=@Order,IsDeleted=0,UpdatedAt=GETUTCDATE()
                    WHERE ProductCode=@Code AND IsDeleted=1;
                    SELECT ProductID FROM dbo.Products WHERE ProductCode=@Code;
                END
                ELSE
                BEGIN
                    INSERT dbo.Products(ProductCode,ProductName,CategoryID,Description,Price,ImagePath,IsAvailable,DisplayOrder)
                    VALUES(@Code,@Name,@Category,@Description,@Price,@Image,@Available,@Order);
                    SELECT CAST(SCOPE_IDENTITY() AS int);
                END"
                : @"UPDATE dbo.Products SET ProductCode=@Code,ProductName=@Name,CategoryID=@Category,Description=@Description,Price=@Price,
                    ImagePath=@Image,IsAvailable=@Available,DisplayOrder=@Order,UpdatedAt=GETUTCDATE() WHERE ProductID=@ID AND IsDeleted=0; IF @@ROWCOUNT=1 SELECT @ID ELSE SELECT NULL";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                SqlDatabase.AddParameter(command,"@Code",SqlDbType.NVarChar,40,item.ProductCode);
                SqlDatabase.AddParameter(command,"@Name",SqlDbType.NVarChar,160,item.ProductName);
                SqlDatabase.AddParameter(command,"@Category",SqlDbType.Int,item.CategoryID);
                SqlDatabase.AddParameter(command,"@Description",SqlDbType.NVarChar,1000,item.Description);
                SqlDatabase.AddParameter(command,"@Price",SqlDbType.Decimal,item.Price).Precision=18;
                command.Parameters["@Price"].Scale=2;
                SqlDatabase.AddParameter(command,"@Image",SqlDbType.NVarChar,500,item.ImagePath);
                SqlDatabase.AddParameter(command,"@Available",SqlDbType.Bit,item.IsAvailable);
                SqlDatabase.AddParameter(command,"@Order",SqlDbType.Int,item.DisplayOrder);
                SqlDatabase.AddParameter(command,"@ID",SqlDbType.Int,item.ProductID);
                object value=command.ExecuteScalar();
                if(value==null || value==DBNull.Value) return 0;
                return Convert.ToInt32(value);
            }
        }

        public bool Delete(int id)
        {
            using (SqlConnection connection=SqlDatabase.OpenConnection())
            using (SqlCommand command=new SqlCommand("UPDATE dbo.Products SET IsDeleted=1,IsAvailable=0,UpdatedAt=GETUTCDATE() WHERE ProductID=@ID AND IsDeleted=0",connection))
            { SqlDatabase.AddParameter(command,"@ID",SqlDbType.Int,id); return command.ExecuteNonQuery()==1; }
        }

        public bool SetCategory(Category category)
        {
            string sql=category.CategoryID==0 ? "INSERT dbo.Categories(CategoryName,DisplayOrder,IsActive) VALUES(@Name,@Order,@Active)" : "UPDATE dbo.Categories SET CategoryName=@Name,DisplayOrder=@Order,IsActive=@Active WHERE CategoryID=@ID";
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            { SqlDatabase.AddParameter(command,"@Name",SqlDbType.NVarChar,100,category.CategoryName); SqlDatabase.AddParameter(command,"@Order",SqlDbType.Int,category.DisplayOrder); SqlDatabase.AddParameter(command,"@Active",SqlDbType.Bit,category.IsActive); SqlDatabase.AddParameter(command,"@ID",SqlDbType.Int,category.CategoryID); return command.ExecuteNonQuery()==1; }
        }

        private static Product Map(SqlDataReader r)
        { return new Product { ProductID=SqlDatabase.Integer(r,"ProductID"), ProductCode=SqlDatabase.Text(r,"ProductCode"), ProductName=SqlDatabase.Text(r,"ProductName"), CategoryID=SqlDatabase.Integer(r,"CategoryID"), CategoryName=SqlDatabase.Text(r,"CategoryName"), Description=SqlDatabase.Text(r,"Description"), Price=SqlDatabase.Decimal(r,"Price"), ImagePath=SqlDatabase.Text(r,"ImagePath"), IsAvailable=SqlDatabase.Boolean(r,"IsAvailable"), DisplayOrder=SqlDatabase.Integer(r,"DisplayOrder") }; }
    }
}

