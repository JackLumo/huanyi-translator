using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using Windows.Storage.Streams;
using AsyncStatus = Windows.Foundation.AsyncStatus;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;

namespace HuanYi {
    // A fallback for nonstandard text controls. Limit the bitmap to a band around
    // the gesture and pass only pixels within a matching selection highlight to OCR.
    internal static class Highlight {
        internal sealed class Sample {
            internal byte[] Mask;
            internal int Width,Height,Scale;
            // Pixels per original pixel for the selection mask and detector crops.
            internal int GlyphScale;
            internal bool Single;
            internal string Read(Func<bool> stale) {
                if(stale())return null;
                if(RuntimeFiles.Ready)try {
                    var value=LocalOcr.Read(this,stale);
                    if(stale() || !String.IsNullOrWhiteSpace(value))return value;
                }catch(OperationCanceledException){return null;}
                 catch(InvalidOperationException){}
                 catch(TypeInitializationException){}
                 catch(System.IO.IOException){}
                if(stale())return null;
                try {return Recognize(Mask,Width,Height);}
                catch {return null;}
            }
        }
        internal static string Read(Gesture g, Func<bool> stale) {
            bool found;
            return Read(g,stale,out found);
        }
        internal static string Read(Gesture g, Func<bool> stale,out bool found) {
            var sample=Capture(g,stale);
            found=sample!=null;
            return found?sample.Read(stale):null;
        }
        internal static Sample Capture(Gesture g, Func<bool> stale) {
            NativeWin.Bounds bounds;
            if(!NativeWin.GetWindowRect(g.Root,out bounds) || !g.Active())return null;
            var band=Band(g,bounds.Rect);
            if(band.Width<6 || band.Height<8 || band.Width>5000 || band.Height>1250 || band.Width*band.Height>2800000)return null;
            if(stale())return null;
            using(var bmp=new Bitmap(band.Width,band.Height,PixelFormat.Format32bppRgb)){
                using(var gr=Graphics.FromImage(bmp)) {
                    gr.CopyFromScreen(band.Location,Point.Empty,band.Size,CopyPixelOperation.SourceCopy);
                }
                if(stale()||!g.Active())return null;
                var a=new Point(g.A.X-band.Left,g.A.Y-band.Top);
                var b=new Point(g.B.X-band.Left,g.B.Y-band.Top);
                return Mask(bmp,a,b,g.Double,stale);
            }
        }
        static Rectangle Band(Gesture g,Rectangle work) {
            work.Intersect(System.Windows.Forms.SystemInformation.VirtualScreen);
            int dy=Math.Abs(g.A.Y-g.B.Y);
            int margin=g.Double?320:(dy<=14?48:work.Width);
            Rectangle r=Rectangle.FromLTRB(Math.Min(g.A.X,g.B.X)-margin,Math.Min(g.A.Y,g.B.Y)-44,
              Math.Max(g.A.X,g.B.X)+margin+1,Math.Max(g.A.Y,g.B.Y)+45);
            r.Intersect(work);
            return r;
        }
        static bool Colored(int color) {
            int r=(color>>16)&255, g=(color>>8)&255, b=color&255;
            int hi=Math.Max(r,Math.Max(g,b)),lo=Math.Min(r,Math.Min(g,b));
            // Include custom yellow, purple and grey web selections. Never
            // treat a nearly white or nearly black page as a selected region.
            return hi-lo>=12 || (hi>=40 && hi<=236);
        }
        static bool Similar(int color, int background) {
            return Math.Abs((color&255)-(background&255))<7 && Math.Abs(((color>>8)&255)-((background>>8)&255))<7 &&
                Math.Abs(((color>>16)&255)-((background>>16)&255))<7;
        }
        static int Gray(int color) {
            return (((color>>16)&255)*3+((color>>8)&255)*6+(color&255))/10;
        }
        struct Span {
            public int left,right;
            public Span(int a,int b){left=a;right=b;}
        }
        static bool Touches(Span[] spans,Point p,int padding) {
            for(int y=Math.Max(0,p.Y-padding);y<Math.Min(spans.Length,p.Y+padding+1);y++){
                if(spans[y].right>spans[y].left && p.X>=spans[y].left-padding && p.X<=spans[y].right+padding)return true;
            }
            return false;
        }
        internal static string FromBitmap(Bitmap bmp,Point a,Point b,bool twice,Func<bool> stale) {
            var sample=Mask(bmp,a,b,twice,stale);
            return sample==null?null:sample.Read(stale);
        }
        internal static Sample Mask(Bitmap bmp,Point a,Point b,bool twice,Func<bool> stale) {
            int w=bmp.Width,h=bmp.Height;
            var data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            var pixels=new int[w*h];
            try {Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{bmp.UnlockBits(data);}
            var colors=new Dictionary<int,int>();
            var candidates=new List<Point>{a,b};
            if(!twice&&Math.Abs(a.Y-b.Y)<=18){
                for(int i=1;i<=3;i++)candidates.Add(new Point((a.X*i+b.X*(4-i))/4,(a.Y*i+b.Y*(4-i))/4));
            }
            foreach(var p in candidates) {
                for(int y=Math.Max(0,p.Y-17);y<=Math.Min(h-1,p.Y+17);y++) {
                    for(int x=Math.Max(0,p.X-21);x<=Math.Min(w-1,p.X+21);x++) {
                        int c=pixels[y*w+x]&0xffffff;
                        if(!Colored(c))continue;
                        int n; colors.TryGetValue(c,out n);colors[c]=n+1;
                    }
                }
            }
            foreach(int bg in colors.Where(v=>v.Value>=35).OrderByDescending(v=>v.Value).Take(6).Select(v=>v.Key)) {
                if(stale())return null;
                int top=h,bot=-1,left=w,right=-1;
                int minX=Math.Min(a.X,b.X),maxX=Math.Max(a.X,b.X);
                int minY=Math.Min(a.Y,b.Y),maxY=Math.Max(a.Y,b.Y);
                bool single=twice || maxY-minY<=14;
                var lines=new Span[h];
                for(int y=Math.Max(0,minY-37);y<Math.Min(h,maxY+38);y++) {
                    int lo=-1,hi=-1,count=0,score=0;
                    for(int x=0;x<=w;x++) {
                        if(x<w && Similar(pixels[y*w+x],bg)) {
                            if(lo<0)lo=x;
                            hi=x;count++;
                        }
                        if(lo>=0 && (x==w || x-hi>24)) {
                            int width=hi-lo+1;
                            int mid=(minX+maxX)/2;
                            bool hit=!single || (mid>=lo-6 && mid<=hi+6);
                            if(!twice && single && (lo<minX-35 || hi>maxX+35))hit=false;
                            if(single && (lo==0 || hi==w-1))hit=false;
                            if(hit && width>=5 && count>=width/4 && count>score) {
                                lines[y]=new Span(lo,hi+1);score=count;
                            }
                            lo=-1;hi=-1;count=0;
                        }
                    }
                    if(score>0) {
                        top=Math.Min(top,y);bot=y;left=Math.Min(left,lines[y].left);right=Math.Max(right,lines[y].right);
                    }
                }
                if(top>=bot || bot-top<6 || right-left<5 || bot-top>maxY-minY+60) continue;
                int padding=twice?9:Math.Max(17,Math.Min(100,(maxX-minX)/3));
                if(!Touches(lines,a,padding) || !Touches(lines,b,padding))continue;
                if(single && (bot-top>54 || (!twice && (right-left < (maxX-minX)*0.38 || right-left>maxX-minX+44))))continue;
                // A slightly diagonal drag on a small single line can have a
                // larger vertical delta than the height of the selection.
                if(!single && bot-top<=36 && maxY-minY<=35 &&
                    left>=minX-36 && right<=maxX+37 && left>0 && right<w &&
                    (bot-top<23 || top>=minY-3 || bot<=maxY+3))single=true;
                if(single && (top<minY-33 || bot>maxY+33))continue;
                if(single && (minY>bot+9 || maxY<top-9))continue;
                // Bound the region to the foreground window. Reject backgrounds
                // extending to both sides of a band, typical of a page or toolbar.
                if(left==0 && right==w)continue;
                int widthOut=right-left+16,heightOut=bot-top+17;
                int scale=Math.Min(3,(int)OcrEngine.MaxImageDimension/Math.Max(widthOut,heightOut));
                if(scale<1)continue;
                int ow=widthOut*scale,oh=heightOut*scale;
                var mask=new byte[ow*oh];
                for(int i=0;i<mask.Length;i++)mask[i]=255;
                int ink=0, area=0,gray=Gray(bg);
                for(int y=top;y<=bot;y++) {
                    int x0=lines[y].left,x1=lines[y].right;
                    // Anti-aliased glyphs can entirely cover the background along a short row.
                    if(single) {
                        x0=left;x1=right;
                    } else if(x1>0 && y>top && y<bot && lines[y-1].right>0 && lines[y+1].right>0) {
                        int x2=Math.Max(lines[y-1].left,lines[y+1].left), x3=Math.Min(lines[y-1].right,lines[y+1].right);
                        if(x3>x2){x0=x1==0?x2:Math.Min(x0,x2);x1=Math.Max(x1,x3);}
                    }
                    for(int x=x0;x<x1;x++) {
                        int pix=pixels[y*w+x];
                        int delta=Math.Abs(Gray(pix)-gray);
                        int colorDelta=Math.Max(Math.Abs((pix&255)-(bg&255)),Math.Max(
                          Math.Abs(((pix>>8)&255)-((bg>>8)&255)),Math.Abs(((pix>>16)&255)-((bg>>16)&255))));
                        delta=Math.Max(delta,colorDelta*2/3);
                        area++;
                        if(delta<14)continue;
                        int contrast=Math.Max(58,Math.Max(gray,255-gray)-12);
                        int v=Math.Max(0,255-(delta-8)*300/contrast);
                        if(v<120)ink++;
                        int i=((y-top+8)*ow+(x-left+8))*scale;
                        for(int j=0;j<scale;j++)for(int k=0;k<scale;k++)mask[i+j*ow+k]=(byte)v;
                    }
                }
                if(ink<7 || ink<area/75 || ink>area*0.56)continue;
                if(stale())return null;
                return new Sample{Mask=mask,Width=ow,Height=oh,GlyphScale=scale,Single=single};
            }
            return null;
        }
        static string Recognize(byte[] mask,int width,int height) {
            var ocr=OcrEngine.TryCreateFromUserProfileLanguages();
            if(ocr==null) {
                var lang=OcrEngine.AvailableRecognizerLanguages.FirstOrDefault();
                if(lang!=null)ocr=OcrEngine.TryCreateFromLanguage(lang);
            }
            if(ocr==null)return null;
            using(var buffer=new DataWriter()) {
                buffer.WriteBytes(mask);
                using(var bitmap=SoftwareBitmap.CreateCopyFromBuffer(buffer.DetachBuffer(),BitmapPixelFormat.Gray8,width,height)) {
                    var operation=ocr.RecognizeAsync(bitmap);
                    for(int i=0;i<350 && operation.Status==AsyncStatus.Started;i++)System.Threading.Thread.Sleep(10);
                    if(operation.Status!=AsyncStatus.Completed) {operation.Cancel();return null;}
                    var result=operation.GetResults();
                    return String.Join("\n",result.Lines.Select(l=>l.Text)).Trim();
                }
            }
        }
    }
}
