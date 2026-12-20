using System.Collections.Generic;
using QRTableOrdering.Config;
using QRTableOrdering.DAO;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.Services
{
    public class TableService
    {
        private readonly TableDAO tables;
        public TableService() : this(new TableDAO()) { }
        public TableService(TableDAO tables) { this.tables = tables; }
        public IList<Table> List() { return tables.List(); }
        public Table Get(int id) { return tables.Get(id); }
        public int Create(Table table) { return tables.Create(table); }
        public int GenerateCinemaSeats(string cinemaName, int seatCount, bool syncExactCount)
        {
            return tables.GenerateCinemaSeats(cinemaName, seatCount, syncExactCount);
        }
        public bool Update(Table table) { return tables.Update(table); }
        public bool SoftDelete(int id) { return tables.SoftDelete(id); }
        public int DeleteCinemaHall(string areaName) { return tables.DeleteCinemaHall(areaName); }
        public string RegenerateQr(int id) { return tables.RegenerateQrToken(id); }
        public int RegenerateAllQr(string areaName) { return tables.RegenerateAllQrTokens(areaName); }
        public bool ValidateQrToken(int id, string token) { return tables.ValidateQrToken(id, token); }
        public string QrUrl(string token) { return AppSettings.QrPublicBaseUrl + "/q/" + System.Web.HttpUtility.UrlEncode(token ?? string.Empty); }
        public TableSessionInfo OpenSession(string token) { return tables.OpenSession(token); }
        public bool CloseSession(int tableId) { return tables.CloseSession(tableId); }
    }
}