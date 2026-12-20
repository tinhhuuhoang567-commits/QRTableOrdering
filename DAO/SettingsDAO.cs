using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;

namespace QRTableOrdering.DAO
{
    public class SettingsDAO
    {
        public IDictionary<string,string> ReadAll()
        {
            Dictionary<string,string> result=new Dictionary<string,string>(System.StringComparer.OrdinalIgnoreCase);
            using(SqlConnection connection=SqlDatabase.OpenConnection())using(SqlCommand command=new SqlCommand("SELECT SettingKey,SettingValue FROM dbo.SystemSettings",connection))using(SqlDataReader reader=command.ExecuteReader())
                while(reader.Read()) result[reader.GetString(0)]=reader.GetString(1);
            return result;
        }
        public void Save(string key,string value,int? userId)
        {
            const string sql=@"IF EXISTS(SELECT 1 FROM dbo.SystemSettings WHERE SettingKey=@Key)
                UPDATE dbo.SystemSettings SET SettingValue=@Value,UpdatedBy=@User,UpdatedAt=GETUTCDATE() WHERE SettingKey=@Key
                ELSE INSERT dbo.SystemSettings(SettingKey,SettingValue,UpdatedBy) VALUES(@Key,@Value,@User)";
            using(SqlConnection connection=SqlDatabase.OpenConnection())using(SqlCommand command=new SqlCommand(sql,connection))
            {SqlDatabase.AddParameter(command,"@Key",SqlDbType.NVarChar,100,key);SqlDatabase.AddParameter(command,"@Value",SqlDbType.NVarChar,500,value);SqlDatabase.AddParameter(command,"@User",SqlDbType.Int,(object)userId??System.DBNull.Value);command.ExecuteNonQuery();}
        }
    }
}
