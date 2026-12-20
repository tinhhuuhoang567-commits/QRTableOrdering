using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace QRTableOrdering.Config
{
    /// <summary>
    /// Quản lý kết nối MS SQL Server và cung cấp các phương thức khởi tạo kết nối an toàn
    /// </summary>
    public static class DatabaseConfig
    {
        private const string DefaultConnectionName = "QRTableOrderingConnection";

        /// <summary>
        /// Lấy chuỗi kết nối từ thẻ <connectionStrings> trong Web.config
        /// </summary>
        public static string ConnectionString
        {
            get
            {
                var connStrSettings = ConfigurationManager.ConnectionStrings[DefaultConnectionName];
                if (connStrSettings == null || string.IsNullOrWhiteSpace(connStrSettings.ConnectionString))
                {
                    throw new ConfigurationErrorsException(
                        string.Format("Không tìm thấy cấu hình chuỗi kết nối '{0}' trong file Web.config.", DefaultConnectionName));
                }
                return connStrSettings.ConnectionString;
            }
        }

        /// <summary>
        /// Tạo mới một đối tượng SqlConnection (Chưa mở kết nối - dùng cho khối lệnh using)
        /// </summary>
        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        public static SqlConnection CreateConnection() { return GetConnection(); }

        /// <summary>
        /// Tạo mới và mở sẵn kết nối SqlConnection đến SQL Server
        /// </summary>
        public static SqlConnection GetOpenConnection()
        {
            SqlConnection connection = new SqlConnection(ConnectionString);
            if (connection.State != ConnectionState.Open)
            {
                connection.Open();
            }
            return connection;
        }

        /// <summary>
        /// Kiểm tra trạng thái kết nối tới SQL Server (Dùng khi khởi động hệ thống hoặc trang Health Check)
        /// </summary>
        public static bool TestConnection(out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                using (SqlConnection conn = GetOpenConnection())
                {
                    using (SqlCommand cmd = new SqlCommand("SELECT 1", conn))
                    {
                        cmd.ExecuteScalar();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}
