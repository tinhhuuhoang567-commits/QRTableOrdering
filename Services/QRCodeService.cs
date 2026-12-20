using System.Drawing;
using System.IO;
using ZXing;
using ZXing.Common;

namespace QRTableOrdering.Services
{
    public class QRCodeService
    {
        public byte[] GeneratePng(string content,int width,int height)
        {
            if(string.IsNullOrWhiteSpace(content)) throw new System.ArgumentException("QR content is required.","content");
            width=width<128?256:(width>1200?1200:width); height=height<128?256:(height>1200?1200:height);
            BarcodeWriter writer=new BarcodeWriter { Format=BarcodeFormat.QR_CODE, Options=new EncodingOptions { Width=width,Height=height,Margin=2 } };
            using(Bitmap image=writer.Write(content)) using(MemoryStream stream=new MemoryStream()) { image.Save(stream,System.Drawing.Imaging.ImageFormat.Png); return stream.ToArray(); }
        }
    }
}
