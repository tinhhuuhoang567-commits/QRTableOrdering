using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;

namespace QRTableOrdering.DAO
{
    public class AuditDAO
    {
        public IList<AuditEntry> List(DateTime? from,DateTime? to,int take)
        {
            const string sql=@"SELECT TOP(@Take) a.AuditLogID,a.Action,a.EntityName,a.EntityID,a.Details,a.IpAddress,a.CreatedAt,u.UserName
                FROM dbo.AuditLogs a LEFT JOIN dbo.Users u ON u.UserID=a.UserID
                WHERE (@From IS NULL OR a.CreatedAt>=@From) AND (@To IS NULL OR a.CreatedAt<@To)
                ORDER BY a.CreatedAt DESC";
            List<AuditEntry> rows=new List<AuditEntry>();
            using(SqlConnection connection=SqlDatabase.OpenConnection())using(SqlCommand command=new SqlCommand(sql,connection))
            {
                SqlDatabase.AddParameter(command,"@Take",SqlDbType.Int,Math.Max(1,Math.Min(1000,take)));
                SqlDatabase.AddParameter(command,"@From",SqlDbType.DateTime,(object)from??DBNull.Value);
                SqlDatabase.AddParameter(command,"@To",SqlDbType.DateTime,(object)to??DBNull.Value);
                using(SqlDataReader reader=command.ExecuteReader())while(reader.Read())rows.Add(new AuditEntry{AuditLogID=SqlDatabase.Long(reader,"AuditLogID"),UserName=SqlDatabase.Text(reader,"UserName"),Action=SqlDatabase.Text(reader,"Action"),EntityName=SqlDatabase.Text(reader,"EntityName"),EntityID=SqlDatabase.Text(reader,"EntityID"),Details=SqlDatabase.Text(reader,"Details"),IpAddress=SqlDatabase.Text(reader,"IpAddress"),CreatedAt=SqlDatabase.DateTime(reader,"CreatedAt")});
            }
            return rows;
        }
    }
    public class AuditEntry
    {
        public long AuditLogID{get;set;} public string UserName{get;set;} public string Action{get;set;}
        public string EntityName{get;set;} public string EntityID{get;set;} public string Details{get;set;}
        public string IpAddress{get;set;} public DateTime CreatedAt{get;set;}
    }
}
