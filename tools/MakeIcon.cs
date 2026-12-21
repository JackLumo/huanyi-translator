using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Collections.Generic;
public class MakeIcon {
    static byte[] Render(int size) {
        using(var bitmap=new Bitmap(size,size,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(bitmap)) {
            g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(size/128f,size/128f);
            var r=new GraphicsPath(); r.AddArc(4,4,52,52,180,90);r.AddArc(72,4,52,52,270,90);
            r.AddArc(72,68,52,52,0,90);r.AddLine(61,120,42,126);r.AddLine(42,126,41,120);r.AddArc(4,68,52,52,90,90);r.CloseFigure();
            using(var brush=new LinearGradientBrush(new Rectangle(0,0,128,128),Color.FromArgb(15,164,133),Color.FromArgb(0,101,89),55f))g.FillPath(brush,r);
            using(var letter=new GraphicsPath())using(var ff=new FontFamily("Microsoft YaHei UI")) {
                letter.AddString("译",ff,1,93f,new PointF(0,0),StringFormat.GenericTypographic);
                var rect=letter.GetBounds();var transform=new Matrix();
                transform.Translate(64-(rect.Left+rect.Width/2),62-(rect.Top+rect.Height/2));letter.Transform(transform);
                g.FillPath(Brushes.White,letter);
            }
            using(var ms=new MemoryStream()){bitmap.Save(ms,ImageFormat.Png);return ms.ToArray();}
        }
    }
    static void Main() {
        var sizes=new[]{16,20,24,32,40,48,64,96,128,256};
        var images=new List<byte[]>();
        using(var b=new BinaryWriter(File.Create("App.ico"))) {
            b.Write((ushort)0);b.Write((ushort)1);b.Write((ushort)sizes.Length);
            int offset=6+16*sizes.Length;
            foreach(var size in sizes){
                byte[] image=Render(size);images.Add(image);
                b.Write((byte)size);b.Write((byte)size);b.Write((ushort)0);
                b.Write((ushort)1);b.Write((ushort)32);b.Write(image.Length);b.Write(offset);offset+=image.Length;
            }
            foreach(var image in images)b.Write(image);
        }
    }
}
