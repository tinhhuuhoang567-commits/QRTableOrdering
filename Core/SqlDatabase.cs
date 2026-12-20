using System;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Config;

namespace QRTableOrdering.Core
{
    public static class SqlDatabase
    {
        public static SqlConnection OpenConnection()
        {
            SqlConnection connection = DatabaseConfig.CreateConnection();
            connection.Open();
            return connection;
        }

        public static SqlParameter AddParameter(SqlCommand command, string name, SqlDbType type, object value)
        {
            SqlParameter parameter = command.Parameters.Add(name, type);
            parameter.Value = value ?? DBNull.Value;
            return parameter;
        }

        public static SqlParameter AddParameter(SqlCommand command, string name, SqlDbType type, int size, object value)
        {
            SqlParameter parameter = command.Parameters.Add(name, type, size);
            parameter.Value = value ?? DBNull.Value;
            return parameter;
        }

        public static object DbValue(object value) { return value ?? DBNull.Value; }
        public static string Text(SqlDataReader reader, string name)
        {
            int index = reader.GetOrdinal(name);
            return reader.IsDBNull(index) ? null : reader.GetString(index);
        }
        public static int Integer(SqlDataReader reader, string name) { return reader.GetInt32(reader.GetOrdinal(name)); }
        public static long Long(SqlDataReader reader, string name) { return reader.GetInt64(reader.GetOrdinal(name)); }
        public static decimal Decimal(SqlDataReader reader, string name) { return reader.GetDecimal(reader.GetOrdinal(name)); }
        public static bool Boolean(SqlDataReader reader, string name) { return reader.GetBoolean(reader.GetOrdinal(name)); }
        public static DateTime DateTime(SqlDataReader reader, string name) { return reader.GetDateTime(reader.GetOrdinal(name)); }
        public static DateTime? NullableDateTime(SqlDataReader reader, string name)
        {
            int index = reader.GetOrdinal(name);
            return reader.IsDBNull(index) ? (DateTime?)null : reader.GetDateTime(index);
        }
    }
}
