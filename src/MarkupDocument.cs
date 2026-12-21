using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Gdi=System.Drawing;
using Imaging=System.Drawing.Imaging;

namespace HuanYi {
    internal enum MarkTool { Arrow, Rectangle, Text, Select, Mosaic }

    internal sealed class Mark {
        internal MarkTool Tool;
        internal Point A,B;
        internal Color Color;
        internal double Weight,FontSize;
        internal string Text;
        internal Mark Clone(){return (Mark)MemberwiseClone();}
        internal bool Visible {
            get {
                if(Tool==MarkTool.Text)return !String.IsNullOrWhiteSpace(Text);
                if(Tool==MarkTool.Mosaic)return A.X!=B.X && A.Y!=B.Y;
                if(Tool==MarkTool.Rectangle)return Math.Abs(B.X-A.X)>1 && Math.Abs(B.Y-A.Y)>1;
                return (B-A).Length>=3;
            }
        }
    }

    // Coordinates are always in original capture pixels, independent of the
    // preview scale, monitor DPI and window size.
    internal sealed class MarkupDocument {
        internal readonly BitmapSource Original;
        internal int Width {get{return Original.PixelWidth;}}
        internal int Height {get{return Original.PixelHeight;}}
        readonly List<Mark> marks=new List<Mark>();
        sealed class Change {
            internal int Index;
            internal Mark Before,After;
        }
        readonly Stack<Change> undo=new Stack<Change>(),redo=new Stack<Change>();
        internal bool HasUndo {get{return undo.Count!=0;}}
        internal bool HasRedo {get{return redo.Count!=0;}}
        internal int Count {get{return marks.Count;}}
        internal bool HasMosaic {get{return marks.Exists(m=>m.Tool==MarkTool.Mosaic);}}
        internal Mark At(int i){return i<0 || i>=Count?null:marks[i];}
        internal static readonly FontFamily TextFace=new FontFamily("Microsoft YaHei UI, Segoe UI, Malgun Gothic, Yu Gothic UI");
        internal MarkupDocument(BitmapSource source) {
            if(source==null || source.PixelWidth<1 || source.PixelHeight<1)throw new ArgumentException("source");
            Original=source;
            if(!source.IsFrozen)source.Freeze();
        }
        // Keep a clipboard revision independent of subsequent undo, text
        // changes and dragging. All revisions share the same frozen bitmap.
        internal MarkupDocument Snapshot(Mark draft,int replace) {
            var copy=new MarkupDocument(Original);
            for(int i=0;i<Count;i++){
                var mark=i==replace?draft:marks[i];
                if(mark!=null && mark.Visible)copy.marks.Add(mark.Clone());
            }
            if(replace<0 && draft!=null && draft.Visible)copy.marks.Add(draft.Clone());
            return copy;
        }
        internal static BitmapSource FromBitmap(Gdi.Bitmap bitmap) {
            int w=bitmap.Width,h=bitmap.Height;
            int stride=checked(w*4);
            var data=bitmap.LockBits(new Gdi.Rectangle(0,0,w,h),Imaging.ImageLockMode.ReadOnly,Imaging.PixelFormat.Format32bppRgb);
            try {
                BitmapSource source;
                if(data.Stride==stride)
                    source=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,data.Scan0,checked(stride*h),stride);
                else{
                    byte[] pixels=new byte[checked(stride*h)];
                    try {
                        for(int y=0;y<h;y++)Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),pixels,y*stride,stride);
                        source=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,pixels,stride);
                    }finally{Array.Clear(pixels,0,pixels.Length);}
                }
                source.Freeze();
                return source;
            }finally{bitmap.UnlockBits(data);}
        }
        internal Point Clamp(Point p) {
            return new Point(Math.Max(0,Math.Min(Width,p.X)),Math.Max(0,Math.Min(Height,p.Y)));
        }
        // OCR uses the original without labels and arrows, with all masks applied.
        internal Gdi.Bitmap CopyOriginal() {
            var result=new Gdi.Bitmap(Width,Height,Imaging.PixelFormat.Format32bppRgb);
            try {
                var data=result.LockBits(new Gdi.Rectangle(0,0,Width,Height),Imaging.ImageLockMode.WriteOnly,
                    Imaging.PixelFormat.Format32bppRgb);
                try {
                    BitmapSource source=Mosaic.Flatten(Original,marks);
                    if(source.Format!=PixelFormats.Bgr32)
                        source=new FormatConvertedBitmap(source,PixelFormats.Bgr32,null,0);
                    source.CopyPixels(Int32Rect.Empty,data.Scan0,checked(data.Stride*Height),data.Stride);
                }finally{result.UnlockBits(data);}
                return result;
            }catch{result.Dispose();throw;}
        }
        internal Point Square(Point start,Point end) {
            var delta=Clamp(end)-start;
            double side=Math.Min(Math.Abs(delta.X),Math.Abs(delta.Y));
            return new Point(start.X+Math.Sign(delta.X)*side,start.Y+Math.Sign(delta.Y)*side);
        }
        internal Point SnapDirection(Point start,Point end) {
            var delta=Clamp(end)-start;
            if(delta.Length<1)return start;
            double angle=Math.Round(Math.Atan2(delta.Y,delta.X)*4/Math.PI)*Math.PI/4;
            var unit=new Vector(Math.Cos(angle),Math.Sin(angle));
            double length=delta.Length;
            if(Math.Abs(unit.X)>1e-6)length=Math.Min(length,(unit.X>0?Width-start.X:-start.X)/unit.X);
            if(Math.Abs(unit.Y)>1e-6)length=Math.Min(length,(unit.Y>0?Height-start.Y:-start.Y)/unit.Y);
            return Clamp(start+unit*length);
        }
        void Apply(int index,Mark oldValue,Mark newValue) {
            if(oldValue==null)marks.Insert(index,newValue);
            else if(newValue==null)marks.RemoveAt(index);
            else marks[index]=newValue;
        }
        bool Modify(int index,Mark before,Mark after) {
            Apply(index,before,after);
            undo.Push(new Change{Index=index,Before=before,After=after});redo.Clear();
            return true;
        }
        internal bool Add(Mark mark) {
            if(mark==null || !mark.Visible || mark.Tool==MarkTool.Select)return false;
            return Modify(Count,null,mark.Clone());
        }
        internal bool Replace(int index,Mark mark) {
            var old=At(index);
            if(old==null || mark==null || !mark.Visible)return false;
            if(old.Tool==mark.Tool && old.A==mark.A && old.B==mark.B && old.Color==mark.Color &&
                old.Weight==mark.Weight && old.FontSize==mark.FontSize && old.Text==mark.Text)return false;
            return Modify(index,old,mark.Clone());
        }
        internal bool Remove(int index) {
            return At(index)!=null && Modify(index,marks[index],null);
        }
        internal bool Undo() {
            if(!HasUndo)return false;
            var c=undo.Pop();
            Apply(c.Index,c.After,c.Before);redo.Push(c);
            return true;
        }
        internal bool Redo() {
            if(!HasRedo)return false;
            var c=redo.Pop();
            Apply(c.Index,c.Before,c.After);undo.Push(c);
            return true;
        }
        static readonly Typeface face=new Typeface(TextFace,FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
        FormattedText Label(Mark mark,Brush ink) {
            var text=new FormattedText(mark.Text??"",CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,face,
                mark.FontSize,ink,1.0);
            text.MaxTextWidth=Width;text.Trimming=TextTrimming.None;
            return text;
        }
        sealed class Caption {
            internal string Text;
            internal double FontSize;
            internal Size Size;
            internal Geometry Geometry;
        }
        readonly List<Caption> captions=new List<Caption>();
        Caption MeasureCaption(Mark mark) {
            for(int i=captions.Count-1;i>=0;i--){
                var item=captions[i];
                if(item.Text==mark.Text && item.FontSize==mark.FontSize)return item;
            }
            var t=Label(mark,Brushes.Black);
            var entry=new Caption {Text=mark.Text,FontSize=mark.FontSize,
                Size=new Size(Math.Max(2,t.WidthIncludingTrailingWhitespace),Math.Max(2,t.Height))};
            if(captions.Count>=24)captions.RemoveAt(0);
            captions.Add(entry);return entry;
        }
        internal Rect Bounds(Mark mark) {
            if(mark.Tool!=MarkTool.Text)return new Rect(mark.A,mark.B);
            return new Rect(mark.A,MeasureCaption(mark).Size);
        }
        internal Mark SizedText(Mark mark,double size) {
            var copy=mark.Clone();
            copy.FontSize=Math.Max(6,Math.Min(256,Math.Round(size)));
            copy.A=Clamp(copy.A);
            var r=Bounds(copy);
            copy.A=new Point(Math.Max(0,Math.Min(copy.A.X,Width-r.Width)),
                Math.Max(0,Math.Min(copy.A.Y,Height-r.Height)));
            copy.B=copy.A;
            return copy;
        }
        internal Mark Moved(Mark mark,Vector delta) {
            var bounds=Bounds(mark);
            delta.X=Math.Max(-bounds.Left,Math.Min(delta.X,Math.Max(0,Width-bounds.Right)));
            delta.Y=Math.Max(-bounds.Top,Math.Min(delta.Y,Math.Max(0,Height-bounds.Bottom)));
            Mark copy=mark.Clone();copy.A+=delta;copy.B+=delta;
            return copy;
        }
        internal int Hit(Point p,double tolerance) {
            for(int i=Count-1;i>=0;i--) {
                var mark=marks[i];
                double radius=mark.Weight/2+tolerance;
                var box=Bounds(mark);
                if(mark.Tool==MarkTool.Text || mark.Tool==MarkTool.Mosaic){box.Inflate(tolerance,tolerance);if(box.Contains(p))return i;}
                else if(mark.Tool==MarkTool.Rectangle) {
                    var inside=box;box.Inflate(radius,radius);
                    inside.Inflate(-radius,-radius);
                    if(box.Contains(p) && !inside.Contains(p))return i;
                }else {
                    Vector path=mark.B-mark.A;
                    double t=Math.Max(0,Math.Min(1,Vector.Multiply(p-mark.A,path)/path.LengthSquared));
                    if((p-(mark.A+path*t)).Length<=radius || Arrow(mark).FillContains(p))return i;
                }
            }
            return -1;
        }
        internal Point[] Handles(Mark mark) {
            if(mark==null)return new Point[0];
            if(mark.Tool==MarkTool.Arrow)return new[]{mark.A,mark.B};
            var rect=Bounds(mark);
            return new[]{rect.TopLeft,rect.TopRight,rect.BottomRight,rect.BottomLeft};
        }
        internal Mark Adjust(Mark original,int handle,Point end,bool constrain) {
            var changed=original.Clone();end=Clamp(end);
            if(original.Tool==MarkTool.Arrow){
                if(handle==0)changed.A=constrain?SnapDirection(original.B,end):end;
                else changed.B=constrain?SnapDirection(original.A,end):end;
            }else if(original.Tool==MarkTool.Rectangle || original.Tool==MarkTool.Mosaic){
                changed.A=Handles(original)[(handle+2)%4];
                changed.B=constrain?Square(changed.A,end):end;
            }else if(original.Tool==MarkTool.Text) {
                var points=Handles(original);
                Point pivot=points[(handle+2)%4];
                Vector initial=points[handle]-pivot,now=end-pivot;
                double ratio=Math.Max(.05,Vector.Multiply(initial,now)/initial.LengthSquared);
                bool left=handle==0||handle==3,top=handle<2;
                double roomX=left?pivot.X:Width-pivot.X,roomY=top?pivot.Y:Height-pivot.Y;
                ratio=Math.Min(ratio,Math.Min(roomX/Math.Max(1,Math.Abs(initial.X)),roomY/Math.Max(1,Math.Abs(initial.Y))));
                changed.FontSize=Math.Max(6,Math.Min(256,Math.Round(original.FontSize*ratio)));
                changed.A=new Point(0,0);
                Rect box=Bounds(changed);
                changed.A=Clamp(new Point(left?pivot.X-box.Width:pivot.X,top?pivot.Y-box.Height:pivot.Y));
                return SizedText(changed,changed.FontSize);
            }
            return changed;
        }
        // One closed silhouette keeps the tip and shaft joined at every angle.
        static Geometry Arrow(Mark mark) {
            var line=mark.B-mark.A;
            double len=line.Length;
            if(len<1)return Geometry.Empty;
            Vector v=line/len,normal=new Vector(-v.Y,v.X);
            double w=Math.Max(1,Math.Min(mark.Weight,len*.12));
            double head=Math.Min(len*.53,Math.Max(w*4.8,Math.Min(len*.24,w*7.8)));
            double wing=head*.45;
            double tail=Math.Min(w*.22,wing*.22),neck=Math.Min(w*.86,wing*.44);
            Point basePoint=mark.B-v*head,shoulder=basePoint+v*(head*.23);
            var shape=new StreamGeometry();
            using(var g=shape.Open()) {
                g.BeginFigure(mark.A+normal*tail,true,true);
                g.LineTo(shoulder+normal*neck,true,false);
                g.LineTo(basePoint+normal*wing,true,false);
                g.LineTo(mark.B,true,false);
                g.LineTo(basePoint-normal*wing,true,false);
                g.LineTo(shoulder-normal*neck,true,false);
                g.LineTo(mark.A-normal*tail,true,false);
            }
            shape.Freeze();return shape;
        }
        static Brush Contrast(Color color) {
            return new SolidColorBrush(color.R+color.G+color.B>650?
                Color.FromArgb(180,14,26,34):Color.FromArgb(210,255,255,255));
        }
        static Pen Stroke(Brush ink,double thickness) {
            return new Pen(ink,thickness){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        }
        void DrawMark(DrawingContext dc,Mark mark) {
            if(!mark.Visible)return;
            if(mark.Tool==MarkTool.Mosaic){Mosaic.Draw(dc,mark,Width,Height);return;}
            var ink=new SolidColorBrush(mark.Color);
            double weight=mark.Weight;
            if(mark.Tool==MarkTool.Rectangle) {
                var r=new Rect(mark.A,mark.B);
                r.X=Math.Round(r.X*2)/2;r.Y=Math.Round(r.Y*2)/2;
                dc.DrawRectangle(null,Stroke(Contrast(mark.Color),weight+2),r);
                dc.DrawRectangle(null,Stroke(ink,weight),r);
                return;
            }
            if(mark.Tool==MarkTool.Text) {
                var cached=MeasureCaption(mark);
                if(cached.Geometry==null){
                    cached.Geometry=Label(mark,ink).BuildGeometry(new Point());
                    if(cached.Geometry.CanFreeze)cached.Geometry.Freeze();
                }
                var glyphs=cached.Geometry;
                dc.PushTransform(new TranslateTransform(mark.A.X,mark.A.Y));
                dc.DrawGeometry(null,Stroke(Contrast(mark.Color),Math.Max(1.5,mark.FontSize*.12)),glyphs);
                dc.DrawGeometry(ink,null,glyphs);
                dc.Pop();
                return;
            }
            var arrow=Arrow(mark);
            dc.DrawGeometry(null,Stroke(Contrast(mark.Color),Math.Min(3,1.6+weight*.15)),arrow);
            dc.DrawGeometry(ink,null,arrow);
        }
        internal void Paint(DrawingContext dc,Mark draft,int replace=-1,bool includeImage=true) {
            var area=new Rect(0,0,Width,Height);
            dc.PushClip(new RectangleGeometry(area));
            if(includeImage)dc.DrawImage(Original,area);
            // Paint the opaque masks last, even when later shapes overlap.
            for(int pass=0;pass<2;pass++) {
                for(int i=0;i<Count;i++) {
                    var mark=i==replace?draft:marks[i];
                    if(mark!=null && (mark.Tool==MarkTool.Mosaic)==(pass==1))DrawMark(dc,mark);
                }
                if(draft!=null && replace<0 && (draft.Tool==MarkTool.Mosaic)==(pass==1))DrawMark(dc,draft);
            }
            dc.Pop();
        }
        internal BitmapSource Render(Mark draft,int replace=-1) {
            if(Count==0 && (draft==null || !draft.Visible))return Original;
            if(draft!=null || replace>=0)return Snapshot(draft,replace).Render(null);
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.NearestNeighbor);
            using(var dc=visual.RenderOpen())Paint(dc,draft,replace);
            var result=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
            result.Render(visual);result.Freeze();
            return Mosaic.Flatten(result,marks);
        }
    }
}
