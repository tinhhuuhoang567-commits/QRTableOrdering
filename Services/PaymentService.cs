using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;
using QRTableOrdering.DAO;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.Services
{
    public class PaymentService
    {
        private readonly OrderDAO orders;
        private readonly PaymentDAO paymentRecords;
        private readonly MoMoService momo;
        public PaymentService() : this(new OrderDAO(),new PaymentDAO(),new MoMoService()) { }
        public PaymentService(OrderDAO orders,PaymentDAO paymentRecords,MoMoService momo) { this.orders=orders;this.paymentRecords=paymentRecords;this.momo=momo; }

        public MoMoPaymentResult Start(Order order)
        {
            MoMoPaymentResult result=momo.CreatePayment(order);
            orders.AddPaymentRequest(order.OrderID,result.RequestId,result.PayUrl);
            return result;
        }

        public PaymentCallbackResult ProcessCallback(string json)
        {
            JavaScriptSerializer serializer=new JavaScriptSerializer();
            Dictionary<string,object> raw=serializer.Deserialize<Dictionary<string,object>>(json??String.Empty);
            if(raw==null) throw new InvalidOperationException("Callback thanh toán rỗng.");
            Dictionary<string,string> values=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(KeyValuePair<string,object> pair in raw) values[pair.Key]=Convert.ToString(pair.Value,CultureInfo.InvariantCulture)??String.Empty;
            if(!momo.VerifyCallback(values)) throw new InvalidOperationException("Chữ ký callback MoMo không hợp lệ.");
            decimal amount;
            if(!Decimal.TryParse(values["amount"],NumberStyles.None,CultureInfo.InvariantCulture,out amount)) throw new InvalidOperationException("Số tiền callback không hợp lệ.");
            bool success=values["resultCode"]=="0";
            bool newlyPaid;
            Order order=orders.CompletePayment(values["requestId"],values["orderId"],values["transId"],amount,success,out newlyPaid);
            return new PaymentCallbackResult{Order=order,NewlyPaid=newlyPaid};
        }

        public PaymentCallbackResult SimulateSuccess(long orderId)
        {
            bool newlyPaid;
            Order order = orders.SimulateSuccessPayment(orderId, out newlyPaid);
            return new PaymentCallbackResult { Order = order, NewlyPaid = newlyPaid };
        }

        public bool RequestRefund(long orderId,string note) { return paymentRecords.RequestRefund(orderId,note); }
        public bool ConfirmRefund(long orderId,string reference,string note) { return paymentRecords.ConfirmRefund(orderId,reference,note); }
    }

    public class PaymentCallbackResult { public Order Order{get;set;} public bool NewlyPaid{get;set;} }
}
