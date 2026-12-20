using System;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Config;

namespace QRTableOrdering.Security
{
    public static class AuditLogger
    {
        public static void Write(int? userId, string action, string entityName, string entityId, string details, string ipAddress)
        {
            const string sql = @"INSERT dbo.AuditLogs(UserID,Action,EntityName,EntityID,Details,IpAddress)
                VALUES(@UserID,@Action,@EntityName,@EntityID,@Details,@IpAddress)";
            using (SqlConnection connection = DatabaseConfig.CreateConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@UserID", SqlDbType.Int).Value = (object)userId ?? DBNull.Value;
                command.Parameters.Add("@Action", SqlDbType.NVarChar, 100).Value = action ?? String.Empty;
                command.Parameters.Add("@EntityName", SqlDbType.NVarChar, 80).Value = (object)entityName ?? DBNull.Value;
                command.Parameters.Add("@EntityID", SqlDbType.NVarChar, 80).Value = (object)entityId ?? DBNull.Value;
                command.Parameters.Add("@Details", SqlDbType.NVarChar, 1000).Value = (object)details ?? DBNull.Value;
                command.Parameters.Add("@IpAddress", SqlDbType.NVarChar, 45).Value = (object)ipAddress ?? DBNull.Value;
                connection.Open(); command.ExecuteNonQuery();
            }
        }
    }
}
