using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace HuanYi {
    // DB probability map for text on uneven backgrounds, buttons and tables.
    // Locations in the model output are mapped back to the original mask.
    internal sealed class TextDetector : IDisposable {
        readonly OcrSession session=new OcrSession(Path.Combine(RuntimeFiles.DirectoryPath,"ocr-layout.onnx"));
        public void Dispose(){session.Dispose();}

        internal static bool Needed(Highlight.Sample image,List<Rectangle> rows) {
            int scale=image.Scale;
            if(scale<1)return false;
            if(rows.Count==0 || rows.Count>24 || image.Height>280*scale+40)return true;
            foreach(var row in rows) {
                if(row.Height>27*scale && !image.Single || row.Width>row.Height*52)return true;
                int gap=0,solid=0;
                for(int x=row.X;x<row.Right;x++) {
                    int ink=0;
                    for(int y=row.Top;y<row.Bottom;y++)if(image.Mask[y*image.Width+x]<165)ink++;
                    if(ink==0)gap++;else gap=0;
                    if(ink>=row.Height*.96)solid++;else solid=0;
                    if(gap>row.Height*3 || solid>row.Height*.85)return true;
                }
            }
            return false;
        }
        internal List<Rectangle> Detect(Highlight.Sample image,Func<bool> stop){
            int width=image.Width,height=image.Height;
            double k=Math.Min(1.0,1536.0/Math.Max(width,height));
            int w=Math.Max(32,32*(int)Math.Round(width*k/32)),h=Math.Max(32,32*(int)Math.Round(height*k/32));
            int size=w*h;
            float[] tensor=new float[3*size];
            for(int y=0;y<h;y++){
                if(stop())throw new OperationCanceledException();
                double top=(y+.5)*height/h-.5;
                int y0=Math.Max(0,(int)top),y1=Math.Min(y0+1,height-1);
                double dy=Math.Max(0,top-y0);
                for(int x=0;x<w;x++){
                    double left=(x+.5)*width/w-.5;
                    int x0=Math.Max(0,(int)left),x1=Math.Min(x0+1,width-1);
                    double dx=Math.Max(0,left-x0);
                    double a=image.Mask[y0*width+x0]*(1-dx)+image.Mask[y0*width+x1]*dx;
                    double b=image.Mask[y1*width+x0]*(1-dx)+image.Mask[y1*width+x1]*dx;
                    float pixel=(float)((a*(1-dy)+b*dy)/255.0);
                    int i=y*w+x;
                    tensor[i]=(pixel-.485f)/.229f;
                    tensor[i+size]=(pixel-.456f)/.224f;
                    tensor[i+2*size]=(pixel-.406f)/.225f;
                }
            }
            var map=new float[size];
            session.Evaluate(tensor,w,h,delegate(IntPtr pixels,int count){
                if(count!=size)throw new InvalidDataException("OCR layout tensor shape");
                Marshal.Copy(pixels,map,0,count);
            });
            var boxes=new List<Rectangle>();
            var queue=new int[size];
            for(int start=0;start<size;start++){
                if(map[start]<.20f)continue;
                if(stop())throw new OperationCanceledException();
                int head=0,tail=1,x0=w,y0=h,x1=0,y1=0;
                double sum=map[start];
                queue[0]=start;map[start]=0;
                while(head<tail){
                    int i=queue[head++],x=i%w,y=i/w;
                    x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x+1);y1=Math.Max(y1,y+1);
                    for(int ny=Math.Max(0,y-1);ny<=Math.Min(h-1,y+1);ny++)
                    for(int nx=Math.Max(0,x-1);nx<=Math.Min(w-1,x+1);nx++){
                        int pos=ny*w+nx;
                        if(map[pos]<.20f)continue;
                        sum+=map[pos];map[pos]=0;queue[tail++]=pos;
                    }
                }
                int bw=x1-x0,bh=y1-y0;
                if(tail<12 || sum<.45*tail || bw<3 || bh<3)continue;
                double expand=.70*bw*bh/(bw+bh);
                var box=Rectangle.FromLTRB(Math.Max(0,(int)((x0-expand)*width/w)),Math.Max(0,(int)((y0-expand)*height/h)),
                    Math.Min(width,(int)Math.Ceiling((x1+expand)*width/w)),Math.Min(height,(int)Math.Ceiling((y1+expand)*height/h)));
                if(box.Height>=7 && box.Width>=4)boxes.Add(box);
                if(boxes.Count>320)return new List<Rectangle>();
            }
            return boxes;
        }
        internal static List<List<Rectangle>> Order(List<Rectangle> boxes) {
            var rows=new List<List<Rectangle>>();
            foreach(var box in boxes.OrderBy(r=>r.Top+r.Height/2)) {
                var row=rows.LastOrDefault();
                if(row==null || Math.Abs(row[0].Top+row[0].Height*.5-box.Top-box.Height*.5)>
                    Math.Max(box.Height,row[0].Height)*.38) {
                    row=new List<Rectangle>();rows.Add(row);
                }
                row.Add(box);
            }
            foreach(var row in rows)row.Sort((a,b)=>a.Left.CompareTo(b.Left));
            return rows;
        }
        // A light label on a dark button needs the opposite polarity from
        // the surrounding page. Estimate its own background and contrast.
        internal static Highlight.Sample Crop(Highlight.Sample image,Rectangle box,out Rectangle content) {
            content=Rectangle.Empty;
            int w=box.Width,h=box.Height;
            var counts=new int[256];
            for(int y=box.Top;y<box.Bottom;y++)for(int x=box.Left;x<box.Right;x++)counts[image.Mask[y*image.Width+x]]++;
            int bg=Array.IndexOf(counts,counts.Max()),limit=Math.Max(2,w*h/140);
            bool invert=counts.Take(bg).Sum()<counts.Skip(bg+1).Sum() && bg<125;
            int contrast=255,total=0;
            for(;contrast>10;contrast--){
                int v=invert?bg+contrast:bg-contrast;
                if(v>=0 && v<=255)total+=counts[v];
                if(total>=limit)break;
            }
            if(contrast<18)return null;
            var local=new Highlight.Sample{Width=w,Height=h,Mask=new byte[w*h],GlyphScale=image.Scale,Single=true};
            for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                int delta=bg-image.Mask[(y+box.Top)*image.Width+x+box.Left];
                if(invert)delta=-delta;
                local.Mask[y*w+x]=(byte)(255-Math.Min(255,Math.Max(0,delta*255/contrast)));
            }
            var rows=OcrLayout.Split(local);
            if(rows.Count>0)content=rows.OrderBy(r=>Math.Abs(r.Y+.5*r.Height-h*.5)).First();
            if(content.IsEmpty || content.Height<h*.26){
                Array.Clear(local.Mask,0,local.Mask.Length);return null;
            }
            return local;
        }
    }
}
