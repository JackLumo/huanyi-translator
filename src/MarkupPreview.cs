using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HuanYi {
    // Preview only. A bounded cubic filter keeps small lettering legible at
    // fractional zoom and avoids bright or dark halos around hard UI edges.
    internal static class MarkupPreview {
        struct Tap {
            internal int Left,A,B,Right;
            internal double L,U,V,R;
        }
        static Tap[] Weights(int from,int to,int stride) {
            var table=new Tap[to];
            for(int i=0;i<to;i++){
                double x=(i+.5)*from/to-.5;
                int k=(int)Math.Floor(x);
                double t=x-k;
                t-=.35*t*(1-t)*(1-2*t);
                double s=1-t;
                const double sharp=.75;
                table[i]=new Tap{
                    Left=stride*Math.Max(0,k-1),A=stride*Math.Max(0,k),
                    B=stride*Math.Min(from-1,k+1),Right=stride*Math.Min(from-1,k+2),
                    L=-sharp*t*s*s,U=1-t*t*(3-2*t)+sharp*t*t*s,
                    V=t*t*(3-2*t)+sharp*t*s*s,R=-sharp*t*t*s
                };
            }
            return table;
        }
        static void Pixel(byte[] src,int offset,Tap tap,byte[] dest,int index) {
            for(int channel=0;channel<3;channel++){
                int pos=offset+channel;
                int a=src[pos+tap.A],b=src[pos+tap.B];
                double value=src[pos+tap.Left]*tap.L+a*tap.U+b*tap.V+src[pos+tap.Right]*tap.R;
                dest[index+channel]=(byte)Math.Max(Math.Min(a,b),Math.Min(Math.Max(a,b),(int)(value+.5)));
            }
            dest[index+3]=255;
        }
        internal static BitmapSource Enlarge(BitmapSource source,int width,int height) {
            int w=source.PixelWidth,h=source.PixelHeight;
            if(width<w || height<h || width==w && height==h || (long)width*height>1600000)return null;
            if(source.Format!=PixelFormats.Bgr32)source=new FormatConvertedBitmap(source,PixelFormats.Bgr32,null,0);
            var raw=new byte[w*h*4];
            var lines=new byte[width*h*4];
            var scaled=new byte[width*height*4];
            try {
                source.CopyPixels(raw,w*4,0);
                var cols=Weights(w,width,4);
                var rows=Weights(h,height,width*4);
                for(int y=0;y<h;y++)
                    for(int x=0;x<width;x++)Pixel(raw,y*w*4,cols[x],lines,(y*width+x)*4);
                for(int y=0;y<height;y++)
                    for(int x=0;x<width;x++)Pixel(lines,x*4,rows[y],scaled,(y*width+x)*4);
                var preview=BitmapSource.Create(width,height,96,96,PixelFormats.Bgr32,null,scaled,width*4);
                preview.Freeze();return preview;
            }finally{
                Array.Clear(raw,0,raw.Length);Array.Clear(lines,0,lines.Length);Array.Clear(scaled,0,scaled.Length);
            }
        }
    }
}
