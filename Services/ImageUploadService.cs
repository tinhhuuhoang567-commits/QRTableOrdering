using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Web;
using QRTableOrdering.Config;

namespace QRTableOrdering.Services
{
    public class ImageUploadService
    {
        public string Save(HttpPostedFileBase file,string applicationPath)
        {
            if(file==null || file.ContentLength<=0 || file.ContentLength>AppSettings.MaximumImageUploadBytes)
                throw new InvalidOperationException("Ảnh không được vượt quá giới hạn dung lượng.");
            string root=applicationPath;
            if(String.IsNullOrWhiteSpace(root)) throw new InvalidOperationException("Không xác định được thư mục lưu ảnh.");
            using(Stream input=file.InputStream)
            using(Image source=Image.FromStream(input,false,true))
            {
                if(source.Width<1 || source.Height<1 || source.Width>5000 || source.Height>5000 || (long)source.Width*source.Height>16000000)
                    throw new InvalidOperationException("Kích thước ảnh không hợp lệ.");
                bool isPng=source.RawFormat.Guid==ImageFormat.Png.Guid;
                bool isJpeg=source.RawFormat.Guid==ImageFormat.Jpeg.Guid;
                if(!isPng && !isJpeg) throw new InvalidOperationException("Chỉ chấp nhận ảnh PNG hoặc JPEG.");
                Directory.CreateDirectory(root);
                string name=Guid.NewGuid().ToString("N")+".png";
                string fullPath=Path.Combine(root,name);
                using(Bitmap clean=new Bitmap(source.Width,source.Height))
                using(Graphics graphics=Graphics.FromImage(clean))
                { graphics.Clear(Color.Transparent); graphics.DrawImage(source,0,0,source.Width,source.Height); clean.Save(fullPath,ImageFormat.Png); }
                return VirtualPathUtility.ToAbsolute(AppSettings.UploadFolder.TrimEnd('/')+"/images/"+name);
            }
        }
    }
}
