using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HuanYi {
    // A decorative tile independent of the source. Even a single covered pixel
    // is replaced, never averaged with its neighbours.
    internal static class Mosaic {
        const int Side=8;
        static readonly uint[] colors={0xFF253845,0xFF435865,0xFF344A57,0xFF536975};
        static readonly int[] tile={0,1,2,0, 2,3,0,1, 1,0,2,3, 2,3,1,0};
        static readonly Brush pattern=CreatePattern();

        static uint Pixel(int x,int y){return colors[tile[(y&3)*4+(x&3)]];}
        static Brush CreatePattern() {
            var group=new DrawingGroup();
            int size=4*Side;
            using(var dc=group.Open()) {
                dc.DrawRectangle(Popup.ColorOf("#253845"),null,new Rect(0,0,size,size));
                for(int y=0;y<4;y++)for(int x=0;x<4;x++) {
                    uint rgb=Pixel(x,y);
                    var brush=new SolidColorBrush(Color.FromRgb((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb));
                    dc.DrawRectangle(brush,null,new Rect(x*Side,y*Side,Side,Side));
                }
            }
            var pattern=new DrawingBrush(group) {TileMode=TileMode.Tile,
                ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,size,size)};
            pattern.Freeze();
            return pattern;
        }
        internal static Int32Rect Bounds(Mark mark,int width,int height) {
            var box=new Rect(mark.A,mark.B);
            int x=(int)Math.Floor(Math.Max(0,Math.Min(width,box.Left)));
            int y=(int)Math.Floor(Math.Max(0,Math.Min(height,box.Top)));
            int right=(int)Math.Ceiling(Math.Max(0,Math.Min(width,box.Right)));
            int bottom=(int)Math.Ceiling(Math.Max(0,Math.Min(height,box.Bottom)));
            return new Int32Rect(x,y,right-x,bottom-y);
        }
        internal static void Draw(DrawingContext dc,Mark mark,int width,int height) {
            var r=Bounds(mark,width,height);
            if(r.Width<1 || r.Height<1)return;
            var box=new Rect(r.X,r.Y,r.Width,r.Height);
            dc.DrawRectangle(Brushes.Black,null,box);
            dc.DrawRectangle(pattern,null,box);
        }
        // The preview may be scaled or antialiased. Overwrite each covered
        // physical pixel, including alpha, before PNG, DIB or OCR can read it.
        internal static unsafe BitmapSource Flatten(BitmapSource image,IList<Mark> marks) {
            WriteableBitmap result=null;
            foreach(var mark in marks) {
                if(mark.Tool!=MarkTool.Mosaic || !mark.Visible)continue;
                var r=Bounds(mark,image.PixelWidth,image.PixelHeight);
                if(r.Width<1 || r.Height<1)continue;
                if(result==null) {
                    if(image.Format!=PixelFormats.Pbgra32 && image.Format!=PixelFormats.Bgra32 &&
                        image.Format!=PixelFormats.Bgr32)
                        image=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
                    result=new WriteableBitmap(image);
                }
                result.Lock();
                try {
                    for(int y=r.Y;y<r.Y+r.Height;y++) {
                        uint* row=(uint*)((byte*)result.BackBuffer+y*result.BackBufferStride);
                        for(int x=r.X;x<r.X+r.Width;x++)row[x]=Pixel(x/Side,y/Side);
                    }
                    result.AddDirtyRect(r);
                }finally{result.Unlock();}
            }
            if(result==null)return image;
            result.Freeze();
            return result;
        }
    }
}
