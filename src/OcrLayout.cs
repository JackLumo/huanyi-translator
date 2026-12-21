using System;
using System.Collections.Generic;
using System.Drawing;

namespace HuanYi {
    internal static class OcrLayout {
        static bool Overlap(Rectangle a,Rectangle b) {
            return Math.Min(a.Right,b.Right)>Math.Max(a.Left,b.Left);
        }
        // Projection is inexpensive for clean text. Merge detached accents,
        // not adjacent baselines. Large panels are handled by the detector.
        internal static List<Rectangle> Split(Highlight.Sample sample) {
            int w=sample.Width,h=sample.Height;
            byte[] data=sample.Mask;
            var rows=new List<Rectangle>();
            int first=-1,end=-1,left=w,right=-1;
            for(int y=0;y<=h;y++){
                if(y<h) {
                    int lo=w,hi=-1,count=0;
                    for(int x=0;x<w;x++)if(data[y*w+x]<165){lo=Math.Min(lo,x);hi=x;count++;}
                    if(count>0 && count<Math.Max(8,(sample.Scale>0?w-40:w)*.92)){
                        if(first==-1)first=y;
                        end=y;left=Math.Min(left,lo);right=Math.Max(right,hi);
                    }
                }
                if(first==-1 || y<h && y-end<Math.Max(3,Math.Min(7,(end-first+1)/5)))continue;
                if(right-left>=2)rows.Add(Rectangle.FromLTRB(left,first,right+1,end+1));
                first=end=-1;left=w;right=-1;
            }
            if(sample.Scale>0 && rows.Count>=3){
                Rectangle a=rows[0],b=rows[rows.Count-1];
                // A rounded window border may project as two long, thin
                // lines around a well-separated paragraph.
                if(a.Width>=(w-40)*.92 && b.Width>=(w-40)*.92 &&
                    Math.Max(a.Height,b.Height)<=sample.Scale*6 &&
                    a.Top<=20+sample.Scale*3 && b.Bottom>=h-20-sample.Scale*3 &&
                    Math.Abs(a.Width-b.Width)<sample.Scale*4){
                    rows.RemoveAt(rows.Count-1);rows.RemoveAt(0);
                }
            }
            for(int i=1;i<rows.Count;i++) {
                Rectangle a=rows[i-1],b=rows[i];
                int gap=b.Top-a.Bottom,thick=Math.Max(a.Height,b.Height);
                if(!Overlap(a,b) || gap>Math.Max(4,thick*.26))continue;
                bool small=Math.Min(a.Height,b.Height)<thick*.71;
                if(!small && !(sample.Single && rows.Count==2 && gap<5 && a.Height+b.Height<68))continue;
                rows[i-1]=Rectangle.Union(a,b);rows.RemoveAt(i--);
            }
            rows.RemoveAll(box=>box.Height<6 || box.Width<3);
            return rows;
        }
        internal static Rectangle Bounds(Highlight.Sample image,Rectangle area) {
            int x0=area.Right,y0=area.Bottom,x1=area.Left-1,y1=area.Top-1;
            for(int y=area.Top;y<area.Bottom;y++)for(int x=area.Left;x<area.Right;x++) {
                if(image.Mask[y*image.Width+x]>=180)continue;
                x0=Math.Min(x0,x);x1=Math.Max(x1,x);
                y0=Math.Min(y0,y);y1=Math.Max(y1,y);
            }
            return x1<x0?Rectangle.Empty:Rectangle.FromLTRB(x0,y0,x1+1,y1+1);
        }
    }
}
