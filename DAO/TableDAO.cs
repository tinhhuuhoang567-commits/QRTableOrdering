using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using QRTableOrdering.Config;
using QRTableOrdering.Core;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.DAO
{
    public class TableDAO
    {
        public TableDAO()
        {
            EnsureAllActiveTablesHaveQrTokens();
        }

        public void EnsureAllActiveTablesHaveQrTokens()
        {
            try
            {
                using (SqlConnection connection = SqlDatabase.OpenConnection())
                {
                    List<int> missingIds = new List<int>();
                    using (SqlCommand cmd = new SqlCommand("SELECT TableID FROM dbo.DiningTables WHERE IsActive=1 AND (QrToken IS NULL OR QrToken='')", connection))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read()) missingIds.Add(r.GetInt32(0));
                    }

                    foreach (int id in missingIds)
                    {
                        string token = NewUniqueToken("INIT_" + id);
                        using (SqlCommand upd = new SqlCommand("UPDATE dbo.DiningTables SET QrToken=@Token, QrTokenHash=@Hash WHERE TableID=@ID", connection))
                        {
                            SqlDatabase.AddParameter(upd, "@Token", SqlDbType.NVarChar, 100, token);
                            SqlDatabase.AddParameter(upd, "@Hash", SqlDbType.Char, 64, HashToken(token));
                            SqlDatabase.AddParameter(upd, "@ID", SqlDbType.Int, id);
                            upd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch
            {
                // Ignore if column not yet migrated
            }
        }

        public IList<Table> List()
        {
            const string sql = @"SELECT t.TableID,t.TableCode,t.TableName,t.AreaName,t.Status,t.IsOrderingEnabled,t.IsActive,t.QrToken,s.TableSessionID
                FROM dbo.DiningTables t
                LEFT JOIN dbo.TableSessions s ON s.TableID=t.TableID AND s.IsActive=1
                WHERE t.IsActive=1
                ORDER BY COALESCE(t.AreaName, N''), LEN(t.TableName), t.TableName, t.TableID";
            List<Table> result = new List<Table>();
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataReader r = command.ExecuteReader())
            {
                while (r.Read()) result.Add(Map(r));
            }
            return result;
        }

        public Table Get(int id)
        {
            const string sql = @"SELECT t.TableID,t.TableCode,t.TableName,t.AreaName,t.Status,t.IsOrderingEnabled,t.IsActive,t.QrToken,s.TableSessionID
                FROM dbo.DiningTables t
                LEFT JOIN dbo.TableSessions s ON s.TableID=t.TableID AND s.IsActive=1
                WHERE t.TableID=@ID";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, id);
                using (SqlDataReader r = command.ExecuteReader()) return r.Read() ? Map(r) : null;
            }
        }

        public int Create(Table item)
        {
            if (!String.IsNullOrWhiteSpace(item.AreaName) &&
                !String.IsNullOrWhiteSpace(item.TableName) &&
                item.TableName.IndexOf(item.AreaName.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
            {
                item.TableName = item.AreaName.Trim() + " - " + item.TableName.Trim();
            }

            string token = NewUniqueToken(item.TableCode + "_" + item.TableName);
            item.QrToken = token;

            const string sql = @"IF EXISTS (SELECT 1 FROM dbo.DiningTables WHERE TableCode=@Code)
                BEGIN
                    UPDATE dbo.DiningTables
                    SET TableName=@Name, AreaName=@Area, Status=@Status, IsOrderingEnabled=@Ordering, QrToken=@Token, QrTokenHash=@Hash, IsActive=1
                    WHERE TableCode=@Code;
                    SELECT TableID FROM dbo.DiningTables WHERE TableCode=@Code;
                END
                ELSE
                BEGIN
                    INSERT dbo.DiningTables(TableCode,TableName,AreaName,Status,IsOrderingEnabled,QrToken,QrTokenHash,IsActive)
                    VALUES(@Code,@Name,@Area,@Status,@Ordering,@Token,@Hash,1);
                    SELECT CAST(SCOPE_IDENTITY() AS int);
                END";

            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddTableParameters(command, item);
                SqlDatabase.AddParameter(command, "@Token", SqlDbType.NVarChar, 100, token);
                SqlDatabase.AddParameter(command, "@Hash", SqlDbType.Char, 64, HashToken(token));
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        /// <summary>
        /// Khởi tạo hoặc cập nhật hàng loạt ghế cho một Rạp (Mỗi ghế 1 mã QR riêng biệt, hiển thị Rạp X - Ghế Y)
        /// </summary>
        public int GenerateCinemaSeats(string cinemaName, int seatCount, bool syncExactCount)
        {
            cinemaName = (cinemaName ?? String.Empty).Trim();
            if (String.IsNullOrEmpty(cinemaName)) throw new InvalidOperationException("Vui lòng nhập tên Rạp (VD: Rạp 1).");
            if (seatCount < 1 || seatCount > 500) throw new InvalidOperationException("Số lượng ghế mỗi rạp phải từ 1 đến 500 ghế.");

            string hallPrefix = BuildHallCodePrefix(cinemaName);
            int affected = 0;

            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlTransaction tx = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                for (int i = 1; i <= seatCount; i++)
                {
                    string seatCode = hallPrefix + "-G" + i.ToString("D2", CultureInfo.InvariantCulture);
                    if (seatCode.Length > 30) seatCode = seatCode.Substring(0, 30);

                    string fullSeatName = cinemaName + " - Ghế " + i;
                    string altSeatName = cinemaName + " - Ghế " + i.ToString("D2", CultureInfo.InvariantCulture);

                    int? existingId = null;
                    string existingToken = null;

                    using (SqlCommand findCmd = new SqlCommand(@"
                        SELECT TOP 1 TableID, QrToken
                        FROM dbo.DiningTables
                        WHERE TableCode = @Code
                           OR (AreaName = @Area AND (TableName = @FullName OR TableName = @AltName OR TableName = @ShortName))", connection, tx))
                    {
                        SqlDatabase.AddParameter(findCmd, "@Code", SqlDbType.NVarChar, 30, seatCode);
                        SqlDatabase.AddParameter(findCmd, "@Area", SqlDbType.NVarChar, 80, cinemaName);
                        SqlDatabase.AddParameter(findCmd, "@FullName", SqlDbType.NVarChar, 80, fullSeatName);
                        SqlDatabase.AddParameter(findCmd, "@AltName", SqlDbType.NVarChar, 80, altSeatName);
                        SqlDatabase.AddParameter(findCmd, "@ShortName", SqlDbType.NVarChar, 80, "Ghế " + i);

                        using (SqlDataReader r = findCmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                existingId = r.GetInt32(0);
                                existingToken = r.IsDBNull(1) ? null : r.GetString(1);
                            }
                        }
                    }

                    if (existingId.HasValue)
                    {
                        string tokenToUse = String.IsNullOrWhiteSpace(existingToken)
                            ? NewUniqueToken(seatCode + "_" + i)
                            : existingToken;

                        using (SqlCommand updCmd = new SqlCommand(@"
                            UPDATE dbo.DiningTables
                            SET TableCode = @Code,
                                TableName = @FullName,
                                AreaName = @Area,
                                IsActive = 1,
                                IsOrderingEnabled = 1,
                                QrToken = @Token,
                                QrTokenHash = @Hash
                            WHERE TableID = @ID", connection, tx))
                        {
                            SqlDatabase.AddParameter(updCmd, "@Code", SqlDbType.NVarChar, 30, seatCode);
                            SqlDatabase.AddParameter(updCmd, "@FullName", SqlDbType.NVarChar, 80, fullSeatName);
                            SqlDatabase.AddParameter(updCmd, "@Area", SqlDbType.NVarChar, 80, cinemaName);
                            SqlDatabase.AddParameter(updCmd, "@Token", SqlDbType.NVarChar, 100, tokenToUse);
                            SqlDatabase.AddParameter(updCmd, "@Hash", SqlDbType.Char, 64, HashToken(tokenToUse));
                            SqlDatabase.AddParameter(updCmd, "@ID", SqlDbType.Int, existingId.Value);
                            updCmd.ExecuteNonQuery();
                            affected++;
                        }
                    }
                    else
                    {
                        string newToken = NewUniqueToken(seatCode + "_" + i);
                        using (SqlCommand insCmd = new SqlCommand(@"
                            INSERT dbo.DiningTables(TableCode, TableName, AreaName, Status, IsOrderingEnabled, QrToken, QrTokenHash, IsActive)
                            VALUES(@Code, @FullName, @Area, 'Available', 1, @Token, @Hash, 1)", connection, tx))
                        {
                            SqlDatabase.AddParameter(insCmd, "@Code", SqlDbType.NVarChar, 30, seatCode);
                            SqlDatabase.AddParameter(insCmd, "@FullName", SqlDbType.NVarChar, 80, fullSeatName);
                            SqlDatabase.AddParameter(insCmd, "@Area", SqlDbType.NVarChar, 80, cinemaName);
                            SqlDatabase.AddParameter(insCmd, "@Token", SqlDbType.NVarChar, 100, newToken);
                            SqlDatabase.AddParameter(insCmd, "@Hash", SqlDbType.Char, 64, HashToken(newToken));
                            insCmd.ExecuteNonQuery();
                            affected++;
                        }
                    }
                }

                if (syncExactCount)
                {
                    // Ẩn các ghế vượt quá số lượng mới cài đặt của rạp đó (nếu đang không có phiên khách ngồi)
                    using (SqlCommand cleanCmd = new SqlCommand(@"
                        UPDATE t
                        SET t.IsActive = 0
                        FROM dbo.DiningTables t
                        WHERE t.AreaName = @Area
                          AND t.TableCode LIKE @Prefix + '-G%'
                          AND TRY_CAST(SUBSTRING(t.TableCode, LEN(@Prefix) + 3, 10) AS INT) > @MaxSeat
                          AND NOT EXISTS (SELECT 1 FROM dbo.TableSessions s WHERE s.TableID = t.TableID AND s.IsActive = 1)", connection, tx))
                    {
                        SqlDatabase.AddParameter(cleanCmd, "@Area", SqlDbType.NVarChar, 80, cinemaName);
                        SqlDatabase.AddParameter(cleanCmd, "@Prefix", SqlDbType.NVarChar, 20, hallPrefix);
                        SqlDatabase.AddParameter(cleanCmd, "@MaxSeat", SqlDbType.Int, seatCount);
                        cleanCmd.ExecuteNonQuery();
                    }
                }

                tx.Commit();
            }

            return affected;
        }

        public bool Update(Table item)
        {
            const string sql = @"UPDATE dbo.DiningTables SET TableCode=@Code,TableName=@Name,AreaName=@Area,Status=@Status,
                IsOrderingEnabled=@Ordering,IsActive=@Active WHERE TableID=@ID";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AddTableParameters(command, item);
                SqlDatabase.AddParameter(command, "@Active", SqlDbType.Bit, item.IsActive);
                SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, item.TableID);
                return command.ExecuteNonQuery() == 1;
            }
        }

        public bool SoftDelete(int id)
        {
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(@"
                UPDATE dbo.DiningTables SET IsActive=0, IsOrderingEnabled=0
                WHERE TableID=@ID AND NOT EXISTS (SELECT 1 FROM dbo.TableSessions WHERE TableID=@ID AND IsActive=1)", connection))
            {
                SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, id);
                return command.ExecuteNonQuery() == 1;
            }
        }

        public int DeleteCinemaHall(string areaName)
        {
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand(@"
                UPDATE t SET t.IsActive=0, t.IsOrderingEnabled=0
                FROM dbo.DiningTables t
                WHERE t.AreaName=@Area AND t.IsActive=1
                  AND NOT EXISTS (SELECT 1 FROM dbo.TableSessions s WHERE s.TableID=t.TableID AND s.IsActive=1)", connection))
            {
                SqlDatabase.AddParameter(command, "@Area", SqlDbType.NVarChar, 80, areaName ?? String.Empty);
                return command.ExecuteNonQuery();
            }
        }

        public string RegenerateQrToken(int id)
        {
            string token = NewUniqueToken("REGEN_" + id);
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand("UPDATE dbo.DiningTables SET QrToken=@Token, QrTokenHash=@Hash WHERE TableID=@ID AND IsActive=1", connection))
            {
                SqlDatabase.AddParameter(command, "@Token", SqlDbType.NVarChar, 100, token);
                SqlDatabase.AddParameter(command, "@Hash", SqlDbType.Char, 64, HashToken(token));
                SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, id);
                return command.ExecuteNonQuery() == 1 ? token : null;
            }
        }

        /// <summary>
        /// Tạo lại mã QR đồng loạt cho tất cả ghế hoặc theo từng Rạp (Đảm bảo 100% không trùng lặp)
        /// </summary>
        public int RegenerateAllQrTokens(string areaName)
        {
            int updatedCount = 0;
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlTransaction tx = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                List<int> ids = new List<int>();
                string selectSql = String.IsNullOrWhiteSpace(areaName)
                    ? "SELECT TableID FROM dbo.DiningTables WHERE IsActive=1 ORDER BY TableID"
                    : "SELECT TableID FROM dbo.DiningTables WHERE IsActive=1 AND AreaName=@Area ORDER BY TableID";

                using (SqlCommand cmd = new SqlCommand(selectSql, connection, tx))
                {
                    if (!String.IsNullOrWhiteSpace(areaName))
                    {
                        SqlDatabase.AddParameter(cmd, "@Area", SqlDbType.NVarChar, 80, areaName.Trim());
                    }
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read()) ids.Add(r.GetInt32(0));
                    }
                }

                HashSet<string> usedTokens = new HashSet<string>(StringComparer.Ordinal);
                foreach (int id in ids)
                {
                    string token;
                    do
                    {
                        token = NewUniqueToken("BULK_" + id + "_" + updatedCount);
                    } while (!usedTokens.Add(token));

                    using (SqlCommand upd = new SqlCommand("UPDATE dbo.DiningTables SET QrToken=@Token, QrTokenHash=@Hash WHERE TableID=@ID", connection, tx))
                    {
                        SqlDatabase.AddParameter(upd, "@Token", SqlDbType.NVarChar, 100, token);
                        SqlDatabase.AddParameter(upd, "@Hash", SqlDbType.Char, 64, HashToken(token));
                        SqlDatabase.AddParameter(upd, "@ID", SqlDbType.Int, id);
                        updatedCount += upd.ExecuteNonQuery();
                    }
                }

                tx.Commit();
            }
            return updatedCount;
        }

        public bool ValidateQrToken(int id, string token)
        {
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlCommand command = new SqlCommand("SELECT COUNT(1) FROM dbo.DiningTables WHERE TableID=@ID AND QrTokenHash=@Hash AND IsActive=1", connection))
            {
                SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, id);
                SqlDatabase.AddParameter(command, "@Hash", SqlDbType.Char, 64, HashToken(token));
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

        public TableSessionInfo OpenSession(string qrToken)
        {
            if (!AppSettings.OrdersEnabled) return null;
            const string tableSql = @"SELECT TableID,TableName,AreaName,Status,IsOrderingEnabled FROM dbo.DiningTables WITH (UPDLOCK,HOLDLOCK)
                WHERE (QrTokenHash=@Hash OR QrToken=@RawToken) AND IsActive=1";
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlTransaction tx = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                int tableId;
                string tableName, areaName, status;
                bool enabled;
                using (SqlCommand command = new SqlCommand(tableSql, connection, tx))
                {
                    SqlDatabase.AddParameter(command, "@Hash", SqlDbType.Char, 64, HashToken(qrToken));
                    SqlDatabase.AddParameter(command, "@RawToken", SqlDbType.NVarChar, 100, qrToken ?? String.Empty);
                    using (SqlDataReader r = command.ExecuteReader())
                    {
                        if (!r.Read()) { tx.Rollback(); return null; }
                        tableId = SqlDatabase.Integer(r, "TableID");
                        tableName = SqlDatabase.Text(r, "TableName") ?? String.Empty;
                        areaName = SqlDatabase.Text(r, "AreaName") ?? String.Empty;
                        status = SqlDatabase.Text(r, "Status");
                        enabled = SqlDatabase.Boolean(r, "IsOrderingEnabled");
                    }
                }

                if (!enabled || status == "Locked") { tx.Rollback(); return null; }

                string fullDisplayName = FormatCinemaSeatDisplay(areaName, tableName);

                long sessionId;
                object activeSession = null;
                using (SqlCommand command = new SqlCommand("SELECT TableSessionID FROM dbo.TableSessions WITH (UPDLOCK,HOLDLOCK) WHERE TableID=@ID AND IsActive=1", connection, tx))
                {
                    SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, tableId);
                    using (SqlDataReader reader = command.ExecuteReader()) if (reader.Read()) activeSession = reader.GetInt64(0);
                }

                if (activeSession == null)
                {
                    using (SqlCommand command = new SqlCommand("INSERT dbo.TableSessions(TableID) VALUES(@ID); SELECT CAST(SCOPE_IDENTITY() AS bigint)", connection, tx))
                    {
                        SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, tableId);
                        sessionId = Convert.ToInt64(command.ExecuteScalar());
                    }
                }
                else
                {
                    DateTime startedAt;
                    using (SqlCommand command = new SqlCommand("SELECT StartedAt FROM dbo.TableSessions WHERE TableSessionID=@ID", connection, tx))
                    {
                        SqlDatabase.AddParameter(command, "@ID", SqlDbType.BigInt, Convert.ToInt64(activeSession));
                        startedAt = Convert.ToDateTime(command.ExecuteScalar());
                    }
                    if (startedAt < DateTime.UtcNow.AddMinutes(-AppSettings.TableSessionTimeoutMinutes))
                    {
                        using (SqlCommand command = new SqlCommand("UPDATE dbo.TableSessions SET IsActive=0,EndedAt=GETUTCDATE() WHERE TableSessionID=@ID", connection, tx))
                        {
                            SqlDatabase.AddParameter(command, "@ID", SqlDbType.BigInt, Convert.ToInt64(activeSession));
                            command.ExecuteNonQuery();
                        }
                        using (SqlCommand command = new SqlCommand("INSERT dbo.TableSessions(TableID) VALUES(@ID); SELECT CAST(SCOPE_IDENTITY() AS bigint)", connection, tx))
                        {
                            SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, tableId);
                            sessionId = Convert.ToInt64(command.ExecuteScalar());
                        }
                    }
                    else sessionId = Convert.ToInt64(activeSession);
                }

                using (SqlCommand command = new SqlCommand("UPDATE dbo.DiningTables SET Status='Occupied', TableName=@FullName WHERE TableID=@ID", connection, tx))
                {
                    SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, tableId);
                    SqlDatabase.AddParameter(command, "@FullName", SqlDbType.NVarChar, 80, fullDisplayName);
                    command.ExecuteNonQuery();
                }

                tx.Commit();
                return new TableSessionInfo { TableID = tableId, TableName = fullDisplayName, AreaName = areaName, TableSessionID = sessionId };
            }
        }

        public static string FormatCinemaSeatDisplay(string areaName, string tableName)
        {
            areaName = (areaName ?? String.Empty).Trim();
            tableName = (tableName ?? String.Empty).Trim();
            if (String.IsNullOrEmpty(areaName)) return tableName;
            if (String.IsNullOrEmpty(tableName)) return areaName;
            if (tableName.IndexOf(areaName, StringComparison.OrdinalIgnoreCase) >= 0) return tableName;
            return areaName + " - " + tableName;
        }

        public bool CloseSession(int tableId)
        {
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlTransaction tx = connection.BeginTransaction())
            {
                using (SqlCommand check = new SqlCommand(@"SELECT COUNT(1) FROM dbo.TableSessions s JOIN dbo.Orders o ON o.TableSessionID=s.TableSessionID
                    WHERE s.TableID=@ID AND s.IsActive=1 AND o.OrderStatus IN ('PendingPayment','PendingApproval','Approved','Preparing','Ready')", connection, tx))
                {
                    SqlDatabase.AddParameter(check, "@ID", SqlDbType.Int, tableId);
                    if (Convert.ToInt32(check.ExecuteScalar()) > 0) { tx.Rollback(); return false; }
                }
                using (SqlCommand command = new SqlCommand("UPDATE dbo.TableSessions SET IsActive=0,EndedAt=GETUTCDATE() WHERE TableID=@ID AND IsActive=1", connection, tx))
                {
                    SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, tableId);
                    command.ExecuteNonQuery();
                }
                using (SqlCommand command = new SqlCommand("UPDATE dbo.DiningTables SET Status=CASE WHEN Status='Locked' THEN 'Locked' ELSE 'Available' END WHERE TableID=@ID", connection, tx))
                {
                    SqlDatabase.AddParameter(command, "@ID", SqlDbType.Int, tableId);
                    bool changed = command.ExecuteNonQuery() == 1;
                    tx.Commit();
                    return changed;
                }
            }
        }

        public static string HashToken(string token)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(Encoding.UTF8.GetBytes(token ?? String.Empty));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in digest) result.Append(b.ToString("x2"));
                return result.ToString();
            }
        }

        private static string BuildHallCodePrefix(string cinemaName)
        {
            string normalized = cinemaName.Trim().Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (c == 'đ' || c == 'Đ') sb.Append('D');
                else if (Char.IsLetterOrDigit(c)) sb.Append(Char.ToUpperInvariant(c));
            }
            string clean = sb.ToString();
            Match m = Regex.Match(clean, @"^RAP(\d+)$");
            if (m.Success) return "R" + m.Groups[1].Value;
            if (String.IsNullOrEmpty(clean)) return "RAP";
            return clean.Length > 12 ? clean.Substring(0, 12) : clean;
        }

        private static string NewUniqueToken(string extraSeed)
        {
            byte[] randomBytes = new byte[24];
            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
            {
                random.GetBytes(randomBytes);
            }
            string randPart = Convert.ToBase64String(randomBytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            string guidPart = Guid.NewGuid().ToString("N").Substring(0, 8);

            byte[] seedBytes = Encoding.UTF8.GetBytes((extraSeed ?? "") + "_" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
            byte[] seedHash;
            using (SHA256 sha = SHA256.Create())
            {
                seedHash = sha.ComputeHash(seedBytes);
            }
            string prefix = BitConverter.ToString(seedHash, 0, 3).Replace("-", "").ToLowerInvariant();
            return prefix + randPart + guidPart;
        }

        private static void AddTableParameters(SqlCommand c, Table t)
        {
            SqlDatabase.AddParameter(c, "@Code", SqlDbType.NVarChar, 30, t.TableCode);
            SqlDatabase.AddParameter(c, "@Name", SqlDbType.NVarChar, 80, t.TableName);
            SqlDatabase.AddParameter(c, "@Area", SqlDbType.NVarChar, 80, t.AreaName);
            SqlDatabase.AddParameter(c, "@Status", SqlDbType.NVarChar, 20, t.Status);
            SqlDatabase.AddParameter(c, "@Ordering", SqlDbType.Bit, t.IsOrderingEnabled);
        }

        private static Table Map(SqlDataReader r)
        {
            int ix = r.GetOrdinal("TableSessionID");
            string area = SqlDatabase.Text(r, "AreaName");
            string name = SqlDatabase.Text(r, "TableName");
            return new Table
            {
                TableID = SqlDatabase.Integer(r, "TableID"),
                TableCode = SqlDatabase.Text(r, "TableCode"),
                TableName = FormatCinemaSeatDisplay(area, name),
                AreaName = area,
                Status = SqlDatabase.Text(r, "Status"),
                IsOrderingEnabled = SqlDatabase.Boolean(r, "IsOrderingEnabled"),
                IsActive = SqlDatabase.Boolean(r, "IsActive"),
                QrToken = SqlDatabase.Text(r, "QrToken"),
                ActiveSessionID = r.IsDBNull(ix) ? (long?)null : r.GetInt64(ix)
            };
        }
    }

    public class TableSessionInfo
    {
        public int TableID { get; set; }
        public string TableName { get; set; }
        public string AreaName { get; set; }
        public long TableSessionID { get; set; }
    }
}