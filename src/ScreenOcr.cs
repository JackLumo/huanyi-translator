using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

namespace HuanYi {
    internal static class ScreenOcr {
        [DllImport("dwmapi.dll")]
        static extern int DwmFlush();

        internal static string Validate(Rectangle box) {
            if(box.Width<8 || box.Height<7)return "框选范围太小，请重新框选完整的文字。";
            if(box.Width>7680 || box.Height>4320 || (long)box.Width*box.Height>16777216)
                return "框选范围过大，请分几次框选。";
            return null;
        }
        internal static Bitmap Capture(Rectangle area) {
            if(Validate(area)!=null)throw new ArgumentOutOfRangeException("area");
            DwmFlush();
            Bitmap bmp=new Bitmap(area.Width,area.Height,PixelFormat.Format32bppRgb);
            try {
                using(var g=Graphics.FromImage(bmp)) {
                    g.CopyFromScreen(area.Location,Point.Empty,area.Size,CopyPixelOperation.SourceCopy);
                }
                return bmp;
            }catch{bmp.Dispose();throw;}
        }
        // OCR sees grayscale pixels inside the chosen rectangle. Normalize the
        // dominant background, including dark mode, and add a quiet border.
        internal static Highlight.Sample Normalize(Bitmap bmp,Func<bool> stop) {
            int w=bmp.Width,h=bmp.Height;
            if(stop() || Validate(new Rectangle(0,0,w,h))!=null)return null;
            int[] hist=new int[256],line=new int[w];
            byte[] gray=new byte[w*h];
            var locked=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            try {
                for(int y=0;y<h;y++) {
                    if(stop())return null;
                    Marshal.Copy(IntPtr.Add(locked.Scan0,y*locked.Stride),line,0,w);
                    for(int x=0;x<w;x++) {
                        int c=line[x];
                        byte v=(byte)((77*((c>>16)&255)+150*((c>>8)&255)+29*(c&255))>>8);
                        gray[y*w+x]=v;
                        hist[v]++;
                    }
                }
            }finally{
                bmp.UnlockBits(locked);
                Array.Clear(line,0,line.Length);
            }
            int low=0,high=255,discard=Math.Max(1,w*h/5000);
            for(int n=0;low<255 && (n+=hist[low])<=discard;low++){}
            for(int n=0;high>0 && (n+=hist[high])<=discard;high--){}
            if(high-low<18)return null;
            int bg=Array.IndexOf(hist,hist.Max());
            bool invert=bg<(low+high)/2;
            int factor=Math.Max(1,Math.Min(3,3900/Math.Max(w,h)));
            if(h>500)factor=1;
            else if(h>150)factor=Math.Min(2,factor);
            int padding=20;
            int width=w*factor+padding*2,height=h*factor+padding*2;
            var mask=new byte[width*height];
            for(int i=0;i<mask.Length;i++)mask[i]=255;
            int first=h,last=-1,count=0;
            for(int y=0;y<h;y++){
                if(stop())return null;
                int offset=(padding+y*factor)*width+padding;
                for(int x=0;x<w;x++) {
                    int index=y*w+x;
                    int c=gray[index];
                    int contrast=invert?c-low:high-c;
                    byte value=(byte)(255-Math.Min(255,Math.Max(0,(contrast*274)/(high-low)-9)));
                    if(value<150){count++;first=Math.Min(first,y);last=y;}
                    for(int i=0;i<factor;i++)mask[offset+x*factor+i]=value;
                }
                for(int k=1;k<factor;k++)Buffer.BlockCopy(mask,offset,mask,offset+width*k,w*factor);
            }
            Array.Clear(gray,0,gray.Length);
            if(last-first<3 || count<8 || count>w*h*.96)return null;
            return new Highlight.Sample{Mask=mask,Width=width,Height=height,Scale=factor,Single=last-first+1<=26};
        }

        internal static string Read(Bitmap image,Func<bool> stop) {
            var sample=Normalize(image,stop);
            if(sample==null)return null;
            try {
                if(stop())return null;
                var result=sample.Read(stop);
                return stop() || String.IsNullOrWhiteSpace(result) || !result.Any(Char.IsLetterOrDigit)?null:result.Trim();
            } finally {Array.Clear(sample.Mask,0,sample.Mask.Length);}
        }
    }
}
