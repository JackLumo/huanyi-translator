using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Box=System.Drawing.Rectangle;

namespace HuanYi {
    internal static class CaptureTests {
        const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
        static object Call(ScreenshotEditor editor,string method,params object[] args) {
            return typeof(ScreenshotEditor).GetMethod(method,Flags).Invoke(editor,args);
        }
        static T Field<T>(ScreenshotEditor editor,string field) {
            return (T)typeof(ScreenshotEditor).GetField(field,Flags).GetValue(editor);
        }
        static MarkupDocument Mock(byte secret) {
            const int w=137,h=51;
            var pixels=new byte[w*h*4];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                int offset=(y*w+x)*4;
                bool covered=x>=10 && x<90 && y>=5 && y<38;
                pixels[offset]=(byte)(covered?secret:x);
                pixels[offset+1]=(byte)(covered?255-secret:y);
                pixels[offset+2]=(byte)(covered?secret:112);
                pixels[offset+3]=255;
            }
            return new MarkupDocument(BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4));
        }
        static byte[] Pixels(MarkupDocument model) {return ImageClipboard.EncodeDib(model.Render(null));}
        static byte[] OcrPixels(MarkupDocument model) {
            using(var source=model.CopyOriginal())return ImageClipboard.EncodeDib(MarkupDocument.FromBitmap(source));
        }
        static Mark Mask() {
            return new Mark {Tool=MarkTool.Mosaic,A=new Point(89.1,37.9),B=new Point(10.8,5.1)};
        }
        internal static void Run(Action<bool,string> check) {
            var a=Mock(17);var b=Mock(214);
            var original=Pixels(a);
            check(!original.SequenceEqual(Pixels(b)),"different private regions");
            check(!a.Add(new Mark{Tool=MarkTool.Mosaic,A=new Point(3,4),B=new Point(3,6)}),"empty mask rejected");
            a.Add(Mask());b.Add(Mask());
            var masked=Pixels(a);
            check(masked.SequenceEqual(Pixels(b)) && !masked.SequenceEqual(original),"DIB independent of hidden pixels");
            check(OcrPixels(a).SequenceEqual(OcrPixels(b)) && OcrPixels(a).SequenceEqual(masked),"OCR only sees flattened pixels");
            var png=ImageClipboard.EncodePng(a.Render(null));
            check(png.SequenceEqual(ImageClipboard.EncodePng(b.Render(null))),"PNG independent of hidden pixels");
            using(var file=new MemoryStream(png)) {
                var decoder=new PngBitmapDecoder(file,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                check(decoder.Frames.Count==1 && decoder.Frames[0].Thumbnail==null,"no hidden frame or thumbnail");
                var decoded=new FormatConvertedBitmap(decoder.Frames[0],PixelFormats.Bgra32,null,0);
                var pixels=new byte[137*51*4];decoded.CopyPixels(pixels,137*4,0);
                bool opaque=true;
                for(int y=5;y<38;y++)for(int x=10;x<90;x++)opaque&=pixels[(y*137+x)*4+3]==255;
                check(opaque,"fully opaque including fractional edges");
                check(ImageClipboard.EncodeDib(decoded).SequenceEqual(masked),"same saved PNG and clipboard bitmap");
            }
            check(a.Hit(new Point(35,31),0)==0 && a.Handles(a.At(0)).Length==4,"mask hit and resize handles");
            var larger=a.Adjust(a.At(0),2,new Point(140,55),false);
            check(larger.B==new Point(137,51) && a.Replace(0,larger),"mask clipped to image bounds");
            check(a.Undo() && Pixels(a).SequenceEqual(masked),"resize undo");
            check(a.Undo() && !a.HasMosaic && Pixels(a).SequenceEqual(original) && a.Redo(),"mask undo and redo");
            var full=new Mark {Tool=MarkTool.Mosaic,A=new Point(-1,-1),B=new Point(140,51)};
            var small=new Mark {Tool=MarkTool.Mosaic,A=new Point(136.9,50.9),B=new Point(137,51)};
            var c=Mock(223);
            check(c.Add(small) && Mosaic.Bounds(small,137,51)==new Int32Rect(136,50,1,1),"one-pixel corner");
            c.Add(full);a.Add(full);
            a.Add(new Mark{Tool=MarkTool.Text,A=new Point(15,8),Text="Example",Color=Colors.Red,FontSize=19});
            check(Pixels(c).SequenceEqual(Pixels(a)),"masks stay above later labels");
            var screen=new Box(-1920,0,1920,1040);
            check(CapturePreview.Corner(screen,294,212,8)==new System.Drawing.Point(-302,820),"preview inside negative monitor");
            check(CapturePreview.Corner(new Box(6,7,190,100),280,210,9)==new System.Drawing.Point(6,7),"small monitor");
            var card=new Box(-377,747,354,275);
            var lens=CaptureLens.Placement(screen,card,783,412,1);
            check(screen.Contains(lens) && !lens.IntersectsWith(card) && lens.Width==785 && lens.Height==414,"1:1 preview on negative monitor");
            var narrow=new Box(0,0,600,880);
            var bottom=new Box(238,625,354,245);
            var above=CaptureLens.Placement(narrow,bottom,783,412,1);
            check(narrow.Contains(above) && !above.IntersectsWith(bottom) && above.Bottom<bottom.Top,"lens fits portrait screen");
            check(CaptureLens.Origin(0,300,1440,820)==0 && CaptureLens.Origin(300,300,1440,820)==620 &&
                CaptureLens.Origin(150,300,1440,820)==310,"pixel-aligned pointer crop");
            int writes=0,opened=0;
            bool allow=true;
            byte[] last=null;
            Func<MarkupDocument,bool> copy=s=>{
                if(!allow)return false;
                writes++;last=Pixels(s);return true;
            };
            var preview=new CapturePreview(Mock(17),false,screen,copy,ok=>{if(ok)opened++;});
            preview.Prepare();preview.Prepare();
            check(writes==1 && opened==0 && last.SequenceEqual(original) && !preview.ShowActivated,"preview copies once without opening editor");
            preview.OpenEditor();preview.OpenEditor();check(opened==1,"click opens editor once");
            var protectedPreview=new CapturePreview(Mock(17),true,screen,copy,ok=>{if(!ok)opened++;});
            protectedPreview.Prepare();protectedPreview.Dismiss();
            check(writes==1 && opened==1,"private preview has no clipboard effect");
            var plain=new ScreenshotEditor(Mock(17),copy,alreadyCopied:true);
            check(plain.CopyAndClose() && writes==2 && last.SequenceEqual(original),"Esc re-copies plain image");
            var protectedDoc=Mock(17);
            var guarded=new ScreenshotEditor(protectedDoc,copy,privateCapture:true);
            Call(guarded,"CopyNow",false);Call(guarded,"ToggleExtraction");
            check(!guarded.CopyAndClose() && writes==2 && guarded.NeedsConfirmation,"private unmarked export blocked");
            protectedDoc.Add(Mask());Call(guarded,"Changed");
            check(writes==2,"private edits only copy on explicit action");
            Call(guarded,"Undo");
            check(!guarded.TryFinish() && writes==2,"undo cannot copy original");
            Call(guarded,"Redo");
            check(guarded.CopyAndClose() && writes==3 && last.SequenceEqual(masked),"private Esc copies masked image");
            var textDoc=Mock(17);
            int texts=0;
            var text=new ScreenshotEditor(textDoc,copy,s=>{texts++;return true;});
            Call(text,"PickTool",MarkTool.Text);Call(text,"BeginText",new Point(7,5));
            Field<TextBox>(text,"input").Text="sample";
            check(text.CopyAndClose() && textDoc.At(0).Text=="sample" && last.SequenceEqual(Pixels(textDoc)),"Esc commits active text");
            var ocrDoc=Mock(17);
            var editor=new ScreenshotEditor(ocrDoc,copy,s=>{texts++;return true;});
            Call(editor,"SetResult","dummy text","");Call(editor,"CopyResult");
            check(texts==1 && editor.CopyAndClose() && last.SequenceEqual(original),"Esc overrides a prior OCR copy");
            var working=Mock(17);
            var drawing=new ScreenshotEditor(working,copy);
            Call(drawing,"PickTool",MarkTool.Mosaic);
            Call(drawing,"StartDraft",Mask().A,-1);Call(drawing,"MoveDraft",Mask().B);
            check(drawing.CopyAndClose() && last.SequenceEqual(masked),"Esc completes live redaction");
            var busy=new ScreenshotEditor(Mock(17),copy);
            allow=false;check(!busy.CopyAndClose(),"busy clipboard leaves editor open");
            allow=true;check(busy.CopyAndClose() && last.SequenceEqual(original),"retry copy after busy clipboard");
        }
    }
}
