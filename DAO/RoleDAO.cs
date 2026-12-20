using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.DAO
{
    public class RoleDAO
    {
        public IList<Role> List()
        {
            const string sql = @"SELECT r.RoleID,r.RoleName,r.IsSystem,r.IsActive,p.PermissionCode FROM dbo.Roles r
                LEFT JOIN dbo.RolePermissions rp ON rp.RoleID=r.RoleID LEFT JOIN dbo.Permissions p ON p.PermissionID=rp.PermissionID
                ORDER BY r.RoleID,p.PermissionCode";
            Dictionary<int, Role> roles = new Dictionary<int, Role>();
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    int id = SqlDatabase.Integer(reader, "RoleID");
                    Role role;
                    if (!roles.TryGetValue(id, out role))
                    {
                        role = new Role { RoleID = id, RoleName = SqlDatabase.Text(reader, "RoleName"),
                            IsSystem = SqlDatabase.Boolean(reader, "IsSystem"), IsActive = SqlDatabase.Boolean(reader, "IsActive") };
                        roles.Add(id, role);
                    }
                    string permission = SqlDatabase.Text(reader, "PermissionCode");
                    if (permission != null) role.Permissions.Add(permission);
                }
            }
            IList<Permission> allPermissions = Permissions();
            foreach (Role role in roles.Values)
            {
                if (System.String.Equals(role.RoleName, "Super Admin", System.StringComparison.OrdinalIgnoreCase))
                {
                    role.Permissions.Clear();
                    foreach (Permission p in allPermissions)
                        role.Permissions.Add(p.PermissionCode);
                }
            }
            return new List<Role>(roles.Values);
        }

        public IList<Permission> Permissions()
        {
            List<Permission> values = new List<Permission>();
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand("SELECT PermissionID,PermissionCode,Description FROM dbo.Permissions ORDER BY PermissionCode", connection))
            using (SqlDataReader reader = command.ExecuteReader()) while (reader.Read())
                values.Add(new Permission { PermissionID = SqlDatabase.Integer(reader, "PermissionID"), PermissionCode = SqlDatabase.Text(reader, "PermissionCode"), Description = SqlDatabase.Text(reader, "Description") });
            return values;
        }

        public int Save(Role role)
        {
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                int roleId = role.RoleID;
                using (SqlCommand command = new SqlCommand(roleId == 0
                    ? "INSERT dbo.Roles(RoleName) VALUES(@Name); SELECT CAST(SCOPE_IDENTITY() AS int)"
                    : "UPDATE dbo.Roles SET RoleName=@Name WHERE RoleID=@ID AND IsSystem=0; IF @@ROWCOUNT=1 SELECT @ID ELSE SELECT NULL", connection, transaction))
                {
                    SqlDatabase.AddParameter(command, "@Name", SqlDbType.NVarChar, 80, role.RoleName);
                    SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, roleId);
                    object result = command.ExecuteScalar();
                    if (result == null || result == System.DBNull.Value) throw new System.InvalidOperationException("Không tìm thấy vai trò hoặc không thể sửa vai trò hệ thống.");
                    roleId = System.Convert.ToInt32(result);
                }
                using (SqlCommand command = new SqlCommand("DELETE dbo.RolePermissions WHERE RoleID=@ID", connection, transaction))
                { SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, roleId); command.ExecuteNonQuery(); }
                foreach (string code in role.Permissions)
                {
                    using (SqlCommand command = new SqlCommand(@"INSERT dbo.RolePermissions(RoleID,PermissionID)
                        SELECT @RoleID,PermissionID FROM dbo.Permissions WHERE PermissionCode=@Code", connection, transaction))
                    {
                        SqlDatabase.AddParameter(command, "@RoleID", SqlDbType.Int, roleId);
                        SqlDatabase.AddParameter(command, "@Code", SqlDbType.NVarChar, 100, code);
                        command.ExecuteNonQuery();
                    }
                }
                transaction.Commit(); return roleId;
            }
        }
    }
}
