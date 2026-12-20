using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.DAO
{
    public class UserDAO
    {
        public User FindByUserName(string userName)
        {
            const string sql = @"SELECT u.UserID,u.UserName,u.DisplayName,u.PasswordHash,u.Email,u.Phone,u.RoleID,
                r.RoleName,u.IsActive,u.FailedLoginCount,u.LockedUntil,u.CreatedAt
                FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID WHERE u.UserName=@UserName";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                SqlDatabase.AddParameter(command, "@UserName", SqlDbType.NVarChar, 80, userName);
                using (SqlDataReader reader = command.ExecuteReader()) return reader.Read() ? Map(reader) : null;
            }
        }

        public IList<User> List()
        {
            const string sql = @"SELECT u.UserID,u.UserName,u.DisplayName,u.Email,u.Phone,u.RoleID,r.RoleName,
                u.IsActive,u.FailedLoginCount,u.LockedUntil,u.CreatedAt FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID ORDER BY u.UserID DESC";
            List<User> result = new List<User>();
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader reader = command.ExecuteReader()) while (reader.Read()) result.Add(Map(reader));
            return result;
        }

        public int Create(User user)
        {
            const string sql = @"INSERT dbo.Users(UserName,DisplayName,PasswordHash,Email,Phone,RoleID)
                VALUES(@UserName,@DisplayName,@PasswordHash,@Email,@Phone,@RoleID); SELECT CAST(SCOPE_IDENTITY() AS int)";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddUserParameters(command, user, true);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public bool Update(User user)
        {
            const string sql = @"UPDATE u SET u.DisplayName=@DisplayName,u.Email=@Email,u.Phone=@Phone,
                u.RoleID=CASE WHEN r.RoleName=N'Super Admin' THEN u.RoleID ELSE @RoleID END,
                u.IsActive=CASE WHEN r.RoleName=N'Super Admin' THEN 1 ELSE @IsActive END,
                u.FailedLoginCount=CASE WHEN @IsActive=1 OR r.RoleName=N'Super Admin' THEN 0 ELSE u.FailedLoginCount END,
                u.LockedUntil=CASE WHEN @IsActive=1 OR r.RoleName=N'Super Admin' THEN NULL ELSE u.LockedUntil END,
                u.UpdatedAt=GETUTCDATE()
                FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID
                WHERE u.UserID=@UserID";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddUserParameters(command, user, false);
                SqlDatabase.AddParameter(command, "@IsActive", SqlDbType.Bit, user.IsActive);
                SqlDatabase.AddParameter(command, "@UserID", SqlDbType.Int, user.UserID);
                return command.ExecuteNonQuery() == 1;
            }
        }

        public bool Disable(int userId)
        {
            const string sql = @"UPDATE u SET u.IsActive=0,u.UpdatedAt=GETUTCDATE()
                FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID=u.RoleID
                WHERE u.UserID=@ID AND r.RoleName<>N'Super Admin'";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, userId);
                return command.ExecuteNonQuery() == 1;
            }
        }

        public bool Enable(int userId)
        {
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand("UPDATE dbo.Users SET IsActive=1,FailedLoginCount=0,LockedUntil=NULL,UpdatedAt=GETUTCDATE() WHERE UserID=@ID", connection))
            {
                SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, userId);
                return command.ExecuteNonQuery() == 1;
            }
        }

        public void RecordFailedLogin(int userId, int maxAttempts, int lockoutMinutes)
        {
            const string sql = @"UPDATE dbo.Users SET FailedLoginCount=FailedLoginCount+1,
                LockedUntil=CASE WHEN FailedLoginCount+1>=@MaxAttempts THEN DATEADD(minute,@LockoutMinutes,GETUTCDATE()) ELSE LockedUntil END
                WHERE UserID=@UserID";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                SqlDatabase.AddParameter(command, "@MaxAttempts", SqlDbType.Int, maxAttempts);
                SqlDatabase.AddParameter(command, "@LockoutMinutes", SqlDbType.Int, lockoutMinutes);
                SqlDatabase.AddParameter(command, "@UserID", SqlDbType.Int, userId);
                command.ExecuteNonQuery();
            }
        }

        public void ResetLoginFailures(int userId)
        {
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand("UPDATE dbo.Users SET FailedLoginCount=0,LockedUntil=NULL WHERE UserID=@ID", connection))
            {
                SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, userId); command.ExecuteNonQuery();
            }
        }

        private static void AddUserParameters(SqlCommand command, User user, bool includePassword)
        {
            SqlDatabase.AddParameter(command, "@UserName", SqlDbType.NVarChar, 80, user.UserName);
            SqlDatabase.AddParameter(command, "@DisplayName", SqlDbType.NVarChar, 120, user.DisplayName);
            SqlDatabase.AddParameter(command, "@Email", SqlDbType.NVarChar, 254, user.Email);
            SqlDatabase.AddParameter(command, "@Phone", SqlDbType.NVarChar, 20, user.Phone);
            SqlDatabase.AddParameter(command, "@RoleID", SqlDbType.Int, user.RoleID);
            if (includePassword) SqlDatabase.AddParameter(command, "@PasswordHash", SqlDbType.NVarChar, 300, user.PasswordHash);
        }

        private static User Map(SqlDataReader reader)
        {
            return new User
            {
                UserID = SqlDatabase.Integer(reader, "UserID"), UserName = SqlDatabase.Text(reader, "UserName"),
                DisplayName = SqlDatabase.Text(reader, "DisplayName"), PasswordHash = HasColumn(reader, "PasswordHash") ? SqlDatabase.Text(reader, "PasswordHash") : null,
                Email = SqlDatabase.Text(reader, "Email"), Phone = SqlDatabase.Text(reader, "Phone"), RoleID = SqlDatabase.Integer(reader, "RoleID"),
                RoleName = SqlDatabase.Text(reader, "RoleName"), IsActive = SqlDatabase.Boolean(reader, "IsActive"),
                FailedLoginCount = SqlDatabase.Integer(reader, "FailedLoginCount"), LockedUntil = SqlDatabase.NullableDateTime(reader, "LockedUntil"),
                CreatedAt = SqlDatabase.DateTime(reader, "CreatedAt")
            };
        }

        private static bool HasColumn(SqlDataReader reader, string name)
        {
            for (int i = 0; i < reader.FieldCount; i++) if (String.Equals(reader.GetName(i), name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
