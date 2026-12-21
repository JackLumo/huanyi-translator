using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;
using Point=System.Windows.Point;
using Colors=System.Windows.Media.Colors;

namespace HuanYi {
    internal static class MarkupTests {
        static byte[] Pixels(MarkupDocument doc) {return ImageClipboard.EncodeDib(doc.Render(null));}
        internal static void Run(Action<bool,string> check) {
            check(CaptureCommand.Key(CaptureMode.Screenshot)=='A',"screenshot key");
            check(CaptureCommand.Key(CaptureMode.Ocr)=='Q',"OCR key");
            check(CaptureCommand.Key(CaptureMode.Translate)=='Z',"translation key");
            check(CaptureCommand.All.Select(CaptureCommand.Key).Distinct().Count()==3,"distinct shortcuts");
            MarkupDocument doc;
            using(var image=new Bitmap(303,161,PixelFormat.Format32bppRgb)) {
                using(var g=Graphics.FromImage(image)){g.Clear(Color.White);}
                image.SetPixel(0,0,Color.Blue);
                image.SetPixel(0,160,Color.Red);
                doc=new MarkupDocument(MarkupDocument.FromBitmap(image));
            }
            var original=Pixels(doc);
            int stride=(303*3+3)&~3;
            check(BitConverter.ToInt32(original,0)==40 && BitConverter.ToInt32(original,4)==303 &&
                BitConverter.ToInt32(original,8)==161 && BitConverter.ToInt16(original,14)==24,"DIB header");
            check(original.Length==40+stride*161,"DIB row padding");
            check(original[40]==0 && original[42]==255 && original[40+160*stride]==255,"DIB orientation and BGR");
            check(doc.Render(null)==doc.Original && !doc.Undo() && !doc.Redo(),"plain screenshot");
            check(!doc.Add(new Mark{Tool=MarkTool.Arrow,A=new Point(2,2),B=new Point(2,2)}),"zero arrow");
            check(!doc.Add(new Mark{Tool=MarkTool.Text,Text=" \t"}),"empty label");
            check(doc.Clamp(new Point(-99,888))==new Point(0,161),"image boundary");
            check(doc.Square(new Point(100,90),new Point(20,150))==new Point(40,150),"reverse square");
            check(doc.Add(new Mark{Tool=MarkTool.Arrow,A=new Point(4,4),B=new Point(85,85),Color=Colors.Red,Weight=4}),"arrow");
            var arrow=Pixels(doc);
            check(!original.SequenceEqual(arrow),"arrow pixels");
            check(arrow[40+stride*(160-24)+3*24]<25 && arrow[40+stride*(160-24)+3*24+2]==255,"red line");
            check(doc.Add(new Mark{Tool=MarkTool.Rectangle,A=new Point(270,112),B=new Point(98,14),Color=Colors.Blue,Weight=3}),"reverse rectangle");
            var box=Pixels(doc);
            check(!arrow.SequenceEqual(box) && box[40+stride*(160-50)+3*98+2]<20,"rectangle pixels");
            var label=new Mark{Tool=MarkTool.Text,A=new Point(110,20),Text="确认\nHello 123",FontSize=21,Color=Colors.Black};
            check(!ImageClipboard.EncodeDib(doc.Render(label)).SequenceEqual(box),"live text");
            check(doc.Add(label),"multiline text");
            var complete=Pixels(doc);
            check(!complete.SequenceEqual(box),"text pixels");
            check(doc.Undo() && Pixels(doc).SequenceEqual(box),"undo text");
            check(doc.Redo() && Pixels(doc).SequenceEqual(complete),"redo text");
            check(doc.Undo() && doc.Undo() && doc.Undo() && Pixels(doc).SequenceEqual(original),"all undone");
            check(doc.Add(label) && !doc.HasRedo && !doc.Redo(),"undo branch");
            using(var png=new MemoryStream(ImageClipboard.EncodePng(doc.Render(null)))) {
                var decoder=new PngBitmapDecoder(png,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                var image=decoder.Frames[0];
                check(image.PixelWidth==303 && image.PixelHeight==161,"saved PNG dimensions");
                check(ImageClipboard.EncodeDib(image).SequenceEqual(Pixels(doc)),"PNG matches clipboard");
            }
            CheckEdits(doc,check);
            CheckPixels(check);
        }
        static void CheckEdits(MarkupDocument doc,Action<bool,string> check) {
            var label=doc.At(0);
            var box=doc.Bounds(label);
            check(doc.Hit(box.TopLeft+new System.Windows.Vector(3,3),2)==0,"pick label");
            check(doc.Handles(label).Length==4,"label handles");
            var moved=doc.Moved(label,new System.Windows.Vector(-300,-200));
            check(moved.A==new Point(0,0) && label.A.X==110,"bounded move leaves source unchanged");
            var right=doc.Moved(label,new System.Windows.Vector(400,200));
            var edge=doc.Bounds(right);
            check(Math.Abs(edge.Right-doc.Width)<.01 && Math.Abs(edge.Bottom-doc.Height)<.01,"move to far edges");
            check(doc.Replace(0,moved) && !doc.Replace(0,moved),"move recorded only once");
            check(doc.Undo() && doc.At(0).A==label.A && doc.Redo() && doc.At(0).A==moved.A,"undo redo move");
            var larger=doc.Adjust(moved,2,new Point(box.Width*1.5,box.Height*1.5),false);
            check(larger.FontSize>label.FontSize && larger.A==new Point(),"bottom right grows text");
            var smaller=doc.Adjust(label,0,box.TopLeft+(box.BottomRight-box.TopLeft)*.4,false);
            check(smaller.FontSize<label.FontSize && (doc.Bounds(smaller).BottomRight-box.BottomRight).Length<.1,"top left preserves anchor");
            var restyled=doc.SizedText(right,27);
            check(restyled.FontSize==27 && doc.Bounds(restyled).Bottom<=doc.Height+.01 &&
                doc.Bounds(restyled).Right<=doc.Width+.01,"larger type at image edge");
            check(doc.SizedText(label,-12).FontSize==6 && doc.SizedText(label,700).FontSize==256,"text limits");
            var changed=label.Clone();changed.Text="Revised";changed.Color=Colors.Orange;
            var revision=ImageClipboard.EncodeDib(doc.Render(changed,0));
            check(doc.Replace(0,changed) && doc.Count==1 && revision.SequenceEqual(Pixels(doc)),"inline edit replaces text");
            changed.Text="mutated";
            check(doc.At(0).Text=="Revised","committed text immutable to caller");
            check(doc.Remove(0) && doc.Count==0 && doc.Undo() && doc.At(0).Text=="Revised","restore deleted text");
            var rect=new Mark{Tool=MarkTool.Rectangle,A=new Point(25,21),B=new Point(232,141),Color=Colors.Orange,Weight=4};
            check(doc.Add(rect) && doc.Hit(new Point(25,78),3)==1 && doc.Hit(new Point(177,102),3)==-1,"rectangle outline hit");
            var resized=doc.Adjust(rect,1,new Point(202,50),true);
            check(resized.A==new Point(25,141) && Math.Abs(resized.A.X-resized.B.X)==Math.Abs(resized.A.Y-resized.B.Y),"square resize");
            var line=new Mark{Tool=MarkTool.Arrow,A=new Point(25,40),B=new Point(195,40),Color=Colors.Red,Weight=5};
            check(doc.Add(line) && doc.Handles(line).Length==2 && doc.Hit(new Point(190,40),1)==2,"arrow handles and hit test");
            var pivot=doc.Adjust(line,1,new Point(84,101),true);
            check(pivot.A==line.A && Math.Abs((pivot.B-pivot.A).X-(pivot.B-pivot.A).Y)<.01,"diagonal snap");
            var vertical=doc.Adjust(line,0,new Point(180,152),true);
            check(vertical.B==line.B && Math.Abs(vertical.A.X-vertical.B.X)<.01,"change tail and snap");
            var bound=doc.SnapDirection(new Point(200,138),new Point(380,162));
            check(bound.X<=doc.Width && bound.Y<=doc.Height && Math.Abs(bound.Y-138)<.01,"snap inside image");
        }
        static void CheckPixels(Action<bool,string> check){
            const int w=503,h=277;
            var pixels=new byte[w*h*4];
            for(int i=0;i<w*h;i++){
                pixels[4*i]=pixels[4*i+1]=pixels[4*i+2]=(byte)((i%2)*255);
                pixels[4*i+3]=255;
            }
            var image=BitmapSource.Create(w,h,144,144,System.Windows.Media.PixelFormats.Bgr32,null,pixels,w*4);
            var doc=new MarkupDocument(image);
            var clean=Pixels(doc);
            doc.Add(new Mark{Tool=MarkTool.Arrow,A=new Point(121,70),B=new Point(239,136),Weight=4,Color=Colors.Blue});
            var result=doc.Render(null);
            var annotated=ImageClipboard.EncodeDib(result);
            int stride=(w*3+3)&~3;
            bool equal=true;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                if(x>=95 && x<=260 && y>=45 && y<=160)continue;
                int offset=40+(h-1-y)*stride+x*3;
                for(int ch=0;ch<3;ch++)if(clean[offset+ch]!=annotated[offset+ch])equal=false;
            }
            check(equal && !clean.SequenceEqual(annotated),"unchanged single-pixel detail outside annotation");
            check(result.PixelWidth==w && result.PixelHeight==h,"native pixels despite nonstandard DPI");
            using(var stream=new MemoryStream(ImageClipboard.EncodePng(result))) {
                var decoded=new PngBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                check(ImageClipboard.EncodeDib(decoded.Frames[0]).SequenceEqual(annotated),"1px checkerboard PNG and DIB are identical");
            }
        }
    }
}
