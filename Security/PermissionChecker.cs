using System;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Config;
using QRTableOrdering.Core;

namespace QRTableOrdering.Security
{
    public static class PermissionChecker
    {
        public static bool IsSuperAdmin(string userName)
        {
            if(String.IsNullOrWhiteSpace(userName)) return false;
            using(SqlConnection connection=DatabaseConfig.CreateConnection())
            using(SqlCommand command=new SqlCommand(@"SELECT COUNT(1) FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID
                WHERE u.UserName=@UserName AND r.RoleName=N'Super Admin'",connection))
            {SqlDatabase.AddParameter(command,"@UserName",SqlDbType.NVarChar,80,userName);connection.Open();return Convert.ToInt32(command.ExecuteScalar())==1;}
        }

        public static bool HasPermission(string userName, string permissionCode)
        {
            if (String.IsNullOrWhiteSpace(userName) || String.IsNullOrWhiteSpace(permissionCode)) return false;
            const string sql = @"SELECT CASE WHEN r.RoleName=N'Super Admin' OR (u.IsActive=1 AND r.IsActive=1 AND EXISTS(
                SELECT 1 FROM dbo.RolePermissions rp JOIN dbo.Permissions p ON p.PermissionID=rp.PermissionID
                WHERE rp.RoleID=u.RoleID AND p.PermissionCode=@PermissionCode)) THEN 1 ELSE 0 END
                FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID
                WHERE u.UserName=@UserName";
            using (SqlConnection connection = DatabaseConfig.CreateConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@UserName", SqlDbType.NVarChar, 80).Value = userName;
                command.Parameters.Add("@PermissionCode", SqlDbType.NVarChar, 100).Value = permissionCode;
                connection.Open();
                object value = command.ExecuteScalar();
                return value != null && value != DBNull.Value && Convert.ToInt32(value) == 1;
            }
        }
    }
}
