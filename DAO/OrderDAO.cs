using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QRTableOrdering.Config;
using QRTableOrdering.Core;
using QRTableOrdering.Models;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Services;

namespace QRTableOrdering.DAO
{
    public class OrderDAO
    {
        public Order CreatePending(long tableSessionId, string customerName, string customerPhone, IList<OrderLineRequest> items)
        {
            if(!AppSettings.OrdersEnabled) throw new InvalidOperationException("Hiện hệ thống đang tạm dừng nhận đơn.");
            if(items==null || items.Count==0) throw new InvalidOperationException("Giỏ hàng đang trống.");
            decimal maximumOrderAmount=AppSettings.MaximumOrderAmount;
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlTransaction tx=connection.BeginTransaction(IsolationLevel.Serializable))
            {
                int tableId;
                using(SqlCommand command=new SqlCommand(@"SELECT s.TableID FROM dbo.TableSessions s WITH (UPDLOCK,HOLDLOCK)
                    JOIN dbo.DiningTables t ON t.TableID=s.TableID WHERE s.TableSessionID=@Session AND s.IsActive=1 AND s.StartedAt>=DATEADD(minute,-@Timeout,GETUTCDATE()) AND t.IsActive=1 AND t.IsOrderingEnabled=1 AND t.Status<>'Locked'",connection,tx))
                { SqlDatabase.AddParameter(command,"@Session",SqlDbType.BigInt,tableSessionId);SqlDatabase.AddParameter(command,"@Timeout",SqlDbType.Int,AppSettings.TableSessionTimeoutMinutes); object id=command.ExecuteScalar(); if(id==null) throw new InvalidOperationException("Phiên bàn đã kết thúc hoặc hết thời gian nhận đơn."); tableId=Convert.ToInt32(id); }
                Dictionary<int,int> quantities=new Dictionary<int,int>();
                foreach(OrderLineRequest line in CartService.Normalize(items)) quantities[line.ProductID]=line.Quantity;
                List<OrderDetail> details=new List<OrderDetail>(); decimal total=0m;
                foreach(KeyValuePair<int,int> line in quantities)
                {
                    using(SqlCommand command=new SqlCommand("SELECT ProductName,Price FROM dbo.Products WITH (UPDLOCK,HOLDLOCK) WHERE ProductID=@ID AND IsDeleted=0 AND IsAvailable=1",connection,tx))
                    {
                        SqlDatabase.AddParameter(command,"@ID",SqlDbType.Int,line.Key);
                        using(SqlDataReader reader=command.ExecuteReader())
                        { if(!reader.Read()) throw new InvalidOperationException("Một món trong giỏ đã hết hoặc không còn kinh doanh.");
                          decimal price=SqlDatabase.Decimal(reader,"Price"); string name=SqlDatabase.Text(reader,"ProductName");
                          details.Add(new OrderDetail{ProductID=line.Key,ProductName=name,UnitPrice=price,Quantity=line.Value}); total=checked(total+price*line.Value); }
                    }
                }
                if(total<=0 || total>maximumOrderAmount) throw new InvalidOperationException("Tổng đơn vượt giới hạn cho phép.");
                string orderCode="QT"+DateTime.UtcNow.ToString("yyMMddHHmmss")+Guid.NewGuid().ToString("N").Substring(0,6).ToUpperInvariant();
                long orderId;
                using(SqlCommand command=new SqlCommand(@"INSERT dbo.Orders(OrderCode,TableID,TableSessionID,CustomerName,CustomerPhone,PaymentStatus,OrderStatus,TotalAmount)
                    VALUES(@Code,@Table,@Session,@Name,@Phone,'Pending','PendingPayment',@Total); SELECT CAST(SCOPE_IDENTITY() AS bigint)",connection,tx))
                {
                    SqlDatabase.AddParameter(command,"@Code",SqlDbType.NVarChar,30,orderCode); SqlDatabase.AddParameter(command,"@Table",SqlDbType.Int,tableId);
                    SqlDatabase.AddParameter(command,"@Session",SqlDbType.BigInt,tableSessionId); SqlDatabase.AddParameter(command,"@Name",SqlDbType.NVarChar,120,customerName);
                    SqlDatabase.AddParameter(command,"@Phone",SqlDbType.NVarChar,20,customerPhone);
                    SqlParameter totalParameter=SqlDatabase.AddParameter(command,"@Total",SqlDbType.Decimal,total); totalParameter.Precision=18; totalParameter.Scale=2;
                    orderId=Convert.ToInt64(command.ExecuteScalar());
                }
                foreach(OrderDetail detail in details)
                using(SqlCommand command=new SqlCommand(@"INSERT dbo.OrderItems(OrderID,ProductID,ProductName,UnitPrice,Quantity) VALUES(@Order,@Product,@Name,@Price,@Quantity)",connection,tx))
                {
                    SqlDatabase.AddParameter(command,"@Order",SqlDbType.BigInt,orderId); SqlDatabase.AddParameter(command,"@Product",SqlDbType.Int,detail.ProductID);
                    SqlDatabase.AddParameter(command,"@Name",SqlDbType.NVarChar,160,detail.ProductName);
                    SqlParameter p=SqlDatabase.AddParameter(command,"@Price",SqlDbType.Decimal,detail.UnitPrice); p.Precision=18;p.Scale=2;
                    SqlDatabase.AddParameter(command,"@Quantity",SqlDbType.Int,detail.Quantity); command.ExecuteNonQuery();
                }
                tx.Commit();
                return new Order{OrderID=orderId,OrderCode=orderCode,TableID=tableId,TableSessionID=tableSessionId,CustomerName=customerName,CustomerPhone=customerPhone,TotalAmount=total,OrderStatus="PendingPayment",PaymentStatus="Pending",Items=details};
            }
        }

        public void AddPaymentRequest(long orderId,string requestId,string payUrl)
        {
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlTransaction tx=connection.BeginTransaction(IsolationLevel.Serializable))
            {
                using(SqlCommand command=new SqlCommand(@"INSERT dbo.Payments(OrderID,RequestId,Amount,Status,PayUrl)
                    SELECT o.OrderID,@Request,o.TotalAmount,'Pending',@Url FROM dbo.Orders o WITH (UPDLOCK,HOLDLOCK)
                    WHERE o.OrderID=@Order AND o.OrderStatus='PendingPayment' AND o.PaymentStatus IN ('Pending','Failed')
                    AND NOT EXISTS(SELECT 1 FROM dbo.Payments p WITH (UPDLOCK,HOLDLOCK) WHERE p.OrderID=o.OrderID AND p.Status IN ('Pending','Created'))",connection,tx))
                { SqlDatabase.AddParameter(command,"@Order",SqlDbType.BigInt,orderId);SqlDatabase.AddParameter(command,"@Request",SqlDbType.NVarChar,100,requestId);SqlDatabase.AddParameter(command,"@Url",SqlDbType.NVarChar,1000,payUrl);if(command.ExecuteNonQuery()!=1)throw new InvalidOperationException("Đơn không thể bắt đầu giao dịch mới hoặc đã có giao dịch đang chờ."); }
                using(SqlCommand command=new SqlCommand("UPDATE dbo.Orders SET PaymentStatus='Pending',UpdatedAt=GETUTCDATE() WHERE OrderID=@ID",connection,tx))
                {SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,orderId);command.ExecuteNonQuery();}
                tx.Commit();
            }
        }

        public Order CompletePayment(string requestId,string orderCode,string transactionId,decimal amount,bool success,out bool newlyPaid)
        {
            newlyPaid=false;
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlTransaction tx=connection.BeginTransaction(IsolationLevel.Serializable))
            {
                long orderId; decimal expected; string paymentStatus,orderStatus;
                using(SqlCommand command=new SqlCommand(@"SELECT p.OrderID,p.Amount,p.Status,o.OrderStatus FROM dbo.Payments p WITH (UPDLOCK,HOLDLOCK)
                    JOIN dbo.Orders o ON o.OrderID=p.OrderID WHERE p.RequestId=@Request AND o.OrderCode=@OrderCode",connection,tx))
                { SqlDatabase.AddParameter(command,"@Request",SqlDbType.NVarChar,100,requestId); SqlDatabase.AddParameter(command,"@OrderCode",SqlDbType.NVarChar,30,orderCode); using(SqlDataReader r=command.ExecuteReader()) { if(!r.Read()) throw new InvalidOperationException("Không tìm thấy giao dịch thanh toán tương ứng."); orderId=SqlDatabase.Long(r,"OrderID");expected=SqlDatabase.Decimal(r,"Amount");paymentStatus=SqlDatabase.Text(r,"Status");orderStatus=SqlDatabase.Text(r,"OrderStatus"); } }
                if(expected!=amount) throw new InvalidOperationException("Số tiền callback không trùng khớp.");
                if(paymentStatus!="Pending" && paymentStatus!="Created") { tx.Commit(); return Get(orderId); }
                using(SqlCommand command=new SqlCommand(@"UPDATE dbo.Payments SET TransactionId=@Transaction,Status=@Status,UpdatedAt=GETUTCDATE()
                    WHERE RequestId=@Request AND Status IN ('Pending','Created')",connection,tx))
                { SqlDatabase.AddParameter(command,"@Transaction",SqlDbType.NVarChar,100,transactionId); SqlDatabase.AddParameter(command,"@Status",SqlDbType.NVarChar,24,success?"Succeeded":"Failed"); SqlDatabase.AddParameter(command,"@Request",SqlDbType.NVarChar,100,requestId); command.ExecuteNonQuery(); }
                if(success && orderStatus=="PendingPayment")
                {
                    using(SqlCommand command=new SqlCommand(@"UPDATE dbo.Orders SET PaymentStatus='Paid',OrderStatus='PendingApproval',UpdatedAt=GETUTCDATE()
                        WHERE OrderID=@ID AND PaymentStatus='Pending' AND OrderStatus='PendingPayment'",connection,tx))
                    { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,orderId); newlyPaid=command.ExecuteNonQuery()==1; }
                }
                else if(!success)
                {
                    using(SqlCommand command=new SqlCommand("UPDATE dbo.Orders SET PaymentStatus='Failed',UpdatedAt=GETUTCDATE() WHERE OrderID=@ID AND PaymentStatus='Pending' AND NOT EXISTS(SELECT 1 FROM dbo.Payments WHERE OrderID=@ID AND Status='Succeeded')",connection,tx))
                    { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,orderId); command.ExecuteNonQuery(); }
                }
                tx.Commit(); return Get(orderId);
            }
        }

        public Order SimulateSuccessPayment(long orderId, out bool newlyPaid)
        {
            newlyPaid = false;
            using (SqlConnection connection = SqlDatabase.OpenConnection())
            using (SqlTransaction tx = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                string requestId = "SIM" + Guid.NewGuid().ToString("N").Substring(0, 20).ToUpperInvariant();
                string transId = "MOMO_TEST_" + DateTime.UtcNow.ToString("yyMMddHHmmss");
                using (SqlCommand command = new SqlCommand(@"
                    IF NOT EXISTS (SELECT 1 FROM dbo.Payments WHERE OrderID=@ID AND Status='Succeeded')
                    BEGIN
                        INSERT dbo.Payments(OrderID, Provider, RequestId, TransactionId, Amount, Status, PayUrl)
                        SELECT o.OrderID, 'MoMo', @Request, @Trans, o.TotalAmount, 'Succeeded', '/Payment/SimulateSuccess/' + CAST(o.OrderID AS nvarchar(20))
                        FROM dbo.Orders o WHERE o.OrderID=@ID;
                    END", connection, tx))
                {
                    SqlDatabase.AddParameter(command, "@ID", SqlDbType.BigInt, orderId);
                    SqlDatabase.AddParameter(command, "@Request", SqlDbType.NVarChar, 100, requestId);
                    SqlDatabase.AddParameter(command, "@Trans", SqlDbType.NVarChar, 100, transId);
                    command.ExecuteNonQuery();
                }

                using (SqlCommand command = new SqlCommand(@"
                    UPDATE dbo.Orders
                    SET PaymentStatus='Paid', OrderStatus='PendingApproval', UpdatedAt=GETUTCDATE()
                    WHERE OrderID=@ID AND OrderStatus='PendingPayment'", connection, tx))
                {
                    SqlDatabase.AddParameter(command, "@ID", SqlDbType.BigInt, orderId);
                    newlyPaid = command.ExecuteNonQuery() == 1;
                }

                if (newlyPaid)
                {
                    using (SqlCommand command = new SqlCommand(@"
                        INSERT dbo.OrderStatusHistory(OrderID, OldStatus, NewStatus, ChangedBy, Note)
                        VALUES(@ID, 'PendingPayment', 'PendingApproval', NULL, N'Thanh toán MoMo (Chế độ Test/Demo)')", connection, tx))
                    {
                        SqlDatabase.AddParameter(command, "@ID", SqlDbType.BigInt, orderId);
                        command.ExecuteNonQuery();
                    }
                }

                tx.Commit();
            }
            return Get(orderId);
        }

        public IList<Order> List(string status,int take)
        {
            List<Order> result=new List<Order>();
            const string sql=@"SELECT TOP (@Take) o.OrderID,o.OrderCode,o.TableID,o.TableSessionID,t.TableName,o.CustomerName,o.CustomerPhone,o.PaymentStatus,o.OrderStatus,o.TotalAmount,o.RejectReason,o.CreatedAt
                FROM dbo.Orders o JOIN dbo.DiningTables t ON t.TableID=o.TableID WHERE (@Status IS NULL OR o.OrderStatus=@Status) ORDER BY o.CreatedAt DESC";
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            { SqlDatabase.AddParameter(command,"@Take",SqlDbType.Int,Math.Max(1,Math.Min(take,500))); SqlDatabase.AddParameter(command,"@Status",SqlDbType.NVarChar,24,status); using(SqlDataReader r=command.ExecuteReader()) while(r.Read()) result.Add(Map(r)); }
            return result;
        }

        public Order Get(long id)
        {
            const string sql=@"SELECT o.OrderID,o.OrderCode,o.TableID,o.TableSessionID,t.TableName,o.CustomerName,o.CustomerPhone,o.PaymentStatus,o.OrderStatus,o.TotalAmount,o.RejectReason,o.CreatedAt
                FROM dbo.Orders o JOIN dbo.DiningTables t ON t.TableID=o.TableID WHERE o.OrderID=@ID";
            Order order;
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,id); using(SqlDataReader r=command.ExecuteReader()) { if(!r.Read()) return null; order=Map(r); } }
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand("SELECT OrderItemID,OrderID,ProductID,ProductName,UnitPrice,Quantity FROM dbo.OrderItems WHERE OrderID=@ID",connection))
            { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,id); using(SqlDataReader r=command.ExecuteReader()) while(r.Read()) order.Items.Add(new OrderDetail{OrderItemID=SqlDatabase.Long(r,"OrderItemID"),OrderID=SqlDatabase.Long(r,"OrderID"),ProductID=SqlDatabase.Integer(r,"ProductID"),ProductName=SqlDatabase.Text(r,"ProductName"),UnitPrice=SqlDatabase.Decimal(r,"UnitPrice"),Quantity=SqlDatabase.Integer(r,"Quantity")}); }
            return order;
        }

        public Order GetByCode(string code)
        {
            const string sql="SELECT OrderID FROM dbo.Orders WHERE OrderCode=@Code";
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlCommand command=new SqlCommand(sql,connection))
            { SqlDatabase.AddParameter(command,"@Code",SqlDbType.NVarChar,30,code);object id=command.ExecuteScalar();return id==null?null:Get(Convert.ToInt64(id)); }
        }

        public IList<OrderStatusChange> History(long id)
        {
            List<OrderStatusChange> result=new List<OrderStatusChange>();
            const string sql=@"SELECT h.OldStatus,h.NewStatus,h.Note,h.CreatedAt,COALESCE(u.DisplayName,N'Hệ thống') ChangedBy
                FROM dbo.OrderStatusHistory h LEFT JOIN dbo.Users u ON u.UserID=h.ChangedBy WHERE h.OrderID=@ID ORDER BY h.CreatedAt";
            using(SqlConnection connection=SqlDatabase.OpenConnection())using(SqlCommand command=new SqlCommand(sql,connection))
            {SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,id);using(SqlDataReader r=command.ExecuteReader())while(r.Read())result.Add(new OrderStatusChange{OldStatus=SqlDatabase.Text(r,"OldStatus"),NewStatus=SqlDatabase.Text(r,"NewStatus"),Note=SqlDatabase.Text(r,"Note"),ChangedBy=SqlDatabase.Text(r,"ChangedBy"),CreatedAt=SqlDatabase.DateTime(r,"CreatedAt")});}
            return result;
        }

        public bool ChangeStatus(long id,string newStatus,int? userId,string note)
        {
            using(SqlConnection connection=SqlDatabase.OpenConnection()) using(SqlTransaction tx=connection.BeginTransaction())
            {
                string oldStatus;
                using(SqlCommand command=new SqlCommand("SELECT OrderStatus FROM dbo.Orders WITH (UPDLOCK) WHERE OrderID=@ID",connection,tx))
                { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,id); object value=command.ExecuteScalar(); if(value==null) return false; oldStatus=Convert.ToString(value); }
                if(!CanTransition(oldStatus,newStatus)) throw new InvalidOperationException("Chuyển trạng thái đơn hàng không hợp lệ.");
                using(SqlCommand command=new SqlCommand("UPDATE dbo.Orders SET OrderStatus=@New,RejectReason=@Note,UpdatedAt=GETUTCDATE() WHERE OrderID=@ID",connection,tx))
                { SqlDatabase.AddParameter(command,"@New",SqlDbType.NVarChar,24,newStatus); SqlDatabase.AddParameter(command,"@Note",SqlDbType.NVarChar,500,(newStatus=="Rejected"||newStatus=="Cancelled")?note:null); SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,id); command.ExecuteNonQuery(); }
                using(SqlCommand command=new SqlCommand("INSERT dbo.OrderStatusHistory(OrderID,OldStatus,NewStatus,ChangedBy,Note) VALUES(@ID,@Old,@New,@User,@Note)",connection,tx))
                { SqlDatabase.AddParameter(command,"@ID",SqlDbType.BigInt,id); SqlDatabase.AddParameter(command,"@Old",SqlDbType.NVarChar,24,oldStatus); SqlDatabase.AddParameter(command,"@New",SqlDbType.NVarChar,24,newStatus); SqlDatabase.AddParameter(command,"@User",SqlDbType.Int,(object)userId??DBNull.Value); SqlDatabase.AddParameter(command,"@Note",SqlDbType.NVarChar,500,note); command.ExecuteNonQuery(); }
                tx.Commit(); return true;
            }
        }

        private static bool CanTransition(string current,string next)
        {
            if(current=="PendingApproval") return next=="Approved"||next=="Rejected"||next=="Cancelled";
            if(current=="Approved") return next=="Preparing"||next=="Cancelled";
            if(current=="Preparing") return next=="Ready";
            if(current=="Ready") return next=="Completed";
            return false;
        }
        private static Order Map(SqlDataReader r)
        { return new Order{OrderID=SqlDatabase.Long(r,"OrderID"),OrderCode=SqlDatabase.Text(r,"OrderCode"),TableID=SqlDatabase.Integer(r,"TableID"),TableSessionID=SqlDatabase.Long(r,"TableSessionID"),TableName=SqlDatabase.Text(r,"TableName"),CustomerName=SqlDatabase.Text(r,"CustomerName"),CustomerPhone=SqlDatabase.Text(r,"CustomerPhone"),PaymentStatus=SqlDatabase.Text(r,"PaymentStatus"),OrderStatus=SqlDatabase.Text(r,"OrderStatus"),TotalAmount=SqlDatabase.Decimal(r,"TotalAmount"),RejectReason=SqlDatabase.Text(r,"RejectReason"),CreatedAt=SqlDatabase.DateTime(r,"CreatedAt")}; }
    }

    public class OrderStatusChange { public string OldStatus{get;set;} public string NewStatus{get;set;} public string Note{get;set;} public string ChangedBy{get;set;} public DateTime CreatedAt{get;set;} }
}

