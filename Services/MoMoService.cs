using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using QRTableOrdering.Config;
using QRTableOrdering.Models.Entities;

namespace QRTableOrdering.Services
{
    public class MoMoService
    {
        public MoMoPaymentResult CreatePayment(Order order)
        {
            MoMoConfig.Validate();
            string requestId=Guid.NewGuid().ToString("N");
            string extraData=String.Empty;
            if(order.TotalAmount!=Decimal.Truncate(order.TotalAmount)) throw new InvalidOperationException("MoMo chỉ nhận số tiền nguyên theo đơn vị VND.");
            string amount=Decimal.ToInt64(order.TotalAmount).ToString(CultureInfo.InvariantCulture);
            string orderInfo="Thanh toan don " + order.OrderCode;
            string signature=Sign("accessKey="+MoMoConfig.AccessKey+"&amount="+amount+"&extraData="+extraData+
                "&ipnUrl="+MoMoConfig.NotifyUrl+"&orderId="+order.OrderCode+"&orderInfo="+orderInfo+
                "&partnerCode="+MoMoConfig.PartnerCode+"&redirectUrl="+MoMoConfig.ReturnUrl+"&requestId="+requestId+
                "&requestType="+MoMoConfig.RequestType);
            Dictionary<string,object> payload=new Dictionary<string,object>();
            payload["partnerCode"]=MoMoConfig.PartnerCode; payload["accessKey"]=MoMoConfig.AccessKey;
            payload["requestId"]=requestId; payload["amount"]=amount; payload["orderId"]=order.OrderCode;
            payload["orderInfo"]=orderInfo; payload["redirectUrl"]=MoMoConfig.ReturnUrl; payload["ipnUrl"]=MoMoConfig.NotifyUrl;
            payload["extraData"]=extraData; payload["requestType"]=MoMoConfig.RequestType;
            payload["lang"]=MoMoConfig.Language; payload["signature"]=signature;
            JavaScriptSerializer serializer=new JavaScriptSerializer();
            byte[] body=Encoding.UTF8.GetBytes(serializer.Serialize(payload));
            // .NET Framework 4.5 does not default to TLS 1.2 on every supported Windows version.
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | (SecurityProtocolType)3072;
            HttpWebRequest request=(HttpWebRequest)WebRequest.Create(MoMoConfig.Endpoint);
            request.Method="POST"; request.ContentType="application/json; charset=utf-8"; request.Timeout=15000; request.ReadWriteTimeout=15000;
            request.ContentLength=body.Length;
            using(Stream stream=request.GetRequestStream()) stream.Write(body,0,body.Length);
            string responseText;
            using(HttpWebResponse response=(HttpWebResponse)request.GetResponse())
            using(StreamReader reader=new StreamReader(response.GetResponseStream())) responseText=reader.ReadToEnd();
            Dictionary<string,object> result=serializer.Deserialize<Dictionary<string,object>>(responseText);
            if(result==null || !result.ContainsKey("resultCode") || Convert.ToInt32(result["resultCode"],CultureInfo.InvariantCulture)!=0)
                throw new InvalidOperationException("MoMo không tạo được yêu cầu thanh toán.");
            string returnedSignature=Read(result,"signature");
            string responseCanonical="accessKey="+MoMoConfig.AccessKey+"&amount="+Read(result,"amount")+"&message="+Read(result,"message")+
                "&orderId="+Read(result,"orderId")+"&orderInfo="+Read(result,"orderInfo")+"&orderType="+Read(result,"orderType")+
                "&partnerCode="+Read(result,"partnerCode")+"&payType="+Read(result,"payType")+"&requestId="+Read(result,"requestId")+
                "&responseTime="+Read(result,"responseTime")+"&resultCode="+Read(result,"resultCode")+"&transId="+Read(result,"transId");
            if(!FixedEquals(returnedSignature,Sign(responseCanonical))) throw new InvalidOperationException("Chữ ký phản hồi MoMo không hợp lệ.");
            if(Read(result,"accessKey")!=MoMoConfig.AccessKey || Read(result,"partnerCode")!=MoMoConfig.PartnerCode || Read(result,"requestId")!=requestId || Read(result,"orderId")!=order.OrderCode || Read(result,"amount")!=amount)
                throw new InvalidOperationException("Thông tin phản hồi MoMo không khớp với yêu cầu.");
            string payUrl=Read(result,"payUrl");
            if(String.IsNullOrWhiteSpace(payUrl) || !payUrl.StartsWith("https://",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("MoMo trả về đường dẫn thanh toán không hợp lệ.");
            return new MoMoPaymentResult{RequestId=requestId,PayUrl=payUrl};
        }

        public bool VerifyCallback(IDictionary<string,string> values)
        {
            MoMoConfig.Validate();
            if(values==null) return false;
            string[] keys={"accessKey","amount","extraData","message","orderId","orderInfo","orderType","partnerCode","payType","requestId","responseTime","resultCode","transId"};
            for(int i=0;i<keys.Length;i++) if(!values.ContainsKey(keys[i])) return false;
            if(values["partnerCode"]!=MoMoConfig.PartnerCode || values["accessKey"]!=MoMoConfig.AccessKey) return false;
            string canonical="accessKey="+MoMoConfig.AccessKey+"&amount="+values["amount"]+"&extraData="+values["extraData"]+
                "&message="+values["message"]+"&orderId="+values["orderId"]+"&orderInfo="+values["orderInfo"]+
                "&orderType="+values["orderType"]+"&partnerCode="+values["partnerCode"]+"&payType="+values["payType"]+
                "&requestId="+values["requestId"]+"&responseTime="+values["responseTime"]+"&resultCode="+values["resultCode"]+
                "&transId="+values["transId"];
            return FixedEquals(values.ContainsKey("signature")?values["signature"]:null,Sign(canonical));
        }

        private static string Sign(string message)
        {
            using(HMACSHA256 hmac=new HMACSHA256(Encoding.UTF8.GetBytes(MoMoConfig.SecretKey)))
            { byte[] hash=hmac.ComputeHash(Encoding.UTF8.GetBytes(message)); StringBuilder text=new StringBuilder(hash.Length*2); foreach(byte b in hash) text.Append(b.ToString("x2")); return text.ToString(); }
        }
        private static bool FixedEquals(string left,string right)
        {
            if(left==null || right==null || left.Length!=right.Length) return false;
            int diff=0; for(int i=0;i<left.Length;i++) diff|=Char.ToLowerInvariant(left[i])^Char.ToLowerInvariant(right[i]); return diff==0;
        }
        private static string Read(IDictionary<string,object> values,string key)
        { object value; return values.TryGetValue(key,out value) && value!=null ? Convert.ToString(value,CultureInfo.InvariantCulture):String.Empty; }
    }

    public class MoMoPaymentResult { public string RequestId { get; set; } public string PayUrl { get; set; } }
}
