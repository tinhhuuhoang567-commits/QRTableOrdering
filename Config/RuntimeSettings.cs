using System;
using System.Collections.Generic;
using System.Configuration;
using QRTableOrdering.DAO;

namespace QRTableOrdering.Config
{
    public static class RuntimeSettings
    {
        private static readonly object Gate=new object();
        private static IDictionary<string,string> cached=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        private static DateTime lastLoad=DateTime.MinValue;

        public static string Get(string key,string fallback)
        {
            EnsureLoaded(); string value;
            if(cached.TryGetValue(key,out value) && !String.IsNullOrWhiteSpace(value)) return value.Trim();
            value=ConfigurationManager.AppSettings[key]; return String.IsNullOrWhiteSpace(value)?fallback:value.Trim();
        }
        public static void Save(string key,string value,int? userId)
        { new SettingsDAO().Save(key,value,userId); lock(Gate){lastLoad=DateTime.MinValue;} }

        private static void EnsureLoaded()
        {
            if(DateTime.UtcNow-lastLoad<TimeSpan.FromMinutes(1)) return;
            lock(Gate)
            {
                if(DateTime.UtcNow-lastLoad<TimeSpan.FromMinutes(1)) return;
                try { cached=new SettingsDAO().ReadAll(); }
                catch(Exception exception) { System.Diagnostics.Trace.TraceWarning("Unable to read runtime settings: {0}",exception.Message); cached=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); }
                lastLoad=DateTime.UtcNow;
            }
        }
    }
}
