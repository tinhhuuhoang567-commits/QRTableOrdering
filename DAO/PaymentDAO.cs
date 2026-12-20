using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Core;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.DAO
{
    public class PaymentDAO
    {
        public bool RequestRefund(long orderId,string note)
        {
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlTransaction tx=connection.BeginTransaction(IsolationLevel.Serializable))
            {
                using(SqlCommand command=new SqlCommand("UPDATE dbo.Orders SET PaymentStatus='RefundPending',UpdatedAt=GETUTCDATE() WHERE OrderID=@ID AND PaymentStatus='Paid' AND OrderStatus IN ('Rejected','Cancelled')",connection,tx))
                { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,orderId); if(command.ExecuteNonQuery()!=1) return false; }
                using(SqlCommand command=new SqlCommand(@"UPDATE dbo.Payments SET Status='RefundPending',RefundNote=@Note,UpdatedAt=GETUTCDATE()
                    WHERE PaymentID=(SELECT TOP 1 PaymentID FROM dbo.Payments WHERE OrderID=@ID AND Status='Succeeded' ORDER BY PaymentID DESC)",connection,tx))
                { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,orderId);SqlDatabase.AddParameter(command,"@Note",SqlDbType.NVarChar,500,note);if(command.ExecuteNonQuery()!=1)throw new System.InvalidOperationException("Không tìm thấy giao dịch đã thanh toán để hoàn tiền."); }
                tx.Commit(); return true;
            }
        }

        public bool ConfirmRefund(long orderId,string refundTransactionId,string note)
        {
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlTransaction tx=connection.BeginTransaction(IsolationLevel.Serializable))
            {
                using(SqlCommand command=new SqlCommand("UPDATE dbo.Payments SET Status='Refunded',RefundTransactionId=@Reference,RefundNote=@Note,UpdatedAt=GETUTCDATE() WHERE PaymentID=(SELECT TOP 1 PaymentID FROM dbo.Payments WHERE OrderID=@ID AND Status='RefundPending' ORDER BY PaymentID DESC)",connection,tx))
                { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,orderId);SqlDatabase.AddParameter(command,"@Reference",SqlDbType.NVarChar,100,refundTransactionId);SqlDatabase.AddParameter(command,"@Note",SqlDbType.NVarChar,500,note);if(command.ExecuteNonQuery()!=1)return false; }
                using(SqlCommand command=new SqlCommand("UPDATE dbo.Orders SET PaymentStatus='Refunded',UpdatedAt=GETUTCDATE() WHERE OrderID=@ID AND PaymentStatus='RefundPending'",connection,tx))
                { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,orderId);command.ExecuteNonQuery(); }
                tx.Commit();return true;
            }
        }

        public IList<Payment> ForOrder(long orderId)
        {
            List<Payment> result=new List<Payment>();
            const string sql="SELECT PaymentID,OrderID,Provider,RequestId,TransactionId,Amount,Status,PayUrl,CreatedAt FROM dbo.Payments WHERE OrderID=@ID ORDER BY PaymentID DESC";
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,orderId); using(SqlDataReader r=command.ExecuteReader()) while(r.Read()) result.Add(new Payment{PaymentID=SqlDatabase.Long(r,"PaymentID"),OrderID=SqlDatabase.Long(r,"OrderID"),Provider=SqlDatabase.Text(r,"Provider"),RequestId=SqlDatabase.Text(r,"RequestId"),TransactionId=SqlDatabase.Text(r,"TransactionId"),Amount=SqlDatabase.Decimal(r,"Amount"),Status=SqlDatabase.Text(r,"Status"),PayUrl=SqlDatabase.Text(r,"PayUrl"),CreatedAt=SqlDatabase.DateTime(r,"CreatedAt")}); }
            return result;
        }
    }
}
