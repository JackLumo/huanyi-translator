using System;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HuanYi {
    // Exercise editor commands on an STA without a window on the desktop.
    // Both clipboard writers are in-memory test doubles.
    internal static class EditorTests {
        const BindingFlags Members=BindingFlags.Instance|BindingFlags.NonPublic;
        static object Call(ScreenshotEditor window,string action,params object[] args) {
            return typeof(ScreenshotEditor).GetMethod(action,Members).Invoke(window,args);
        }
        static T Field<T>(ScreenshotEditor window,string name) {
            return (T)typeof(ScreenshotEditor).GetField(name,Members).GetValue(window);
        }
        internal static void Run(Action<bool,string> check) {
            const int w=365,h=53;
            foreach(double dpi in new[]{1,1.25,1.5,2}) {
                Size win=ScreenshotEditor.WindowForImage(w,h,dpi,new Size(1366,768),16,151,342);
                double factor=(win.Width-16)/w;
                check(factor>1 && Math.Abs(win.Height-151-h*factor)<1.01/dpi,"fill short capture at "+dpi);
                var medium=ScreenshotEditor.WindowForImage(811,402,dpi,new Size(1366,768),16,151,342);
                double scale=(medium.Width-16)*dpi/811;
                check(Math.Abs(scale-Math.Round(scale))<.00001 && Math.Abs((medium.Height-151)*dpi-402*scale)<.001,
                    "whole pixel preview "+dpi);
                var large=ScreenshotEditor.WindowForImage(3840,2160,dpi,new Size(1366,768),16,151,342);
                check(large.Height<=737 && large.Width<=1335,"large inside work area at "+dpi);
            }
            var natural=ScreenshotEditor.WindowForImage(811,402,1,new Size(1920,1040),16,151,342);
            check(natural==new Size(827,553),"near 100% stays 100%");
            var data=new byte[w*h*4];
            for(int i=0;i<data.Length;i+=4){data[i]=(byte)(i%237);data[i+2]=230;}
            var src=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,data,w*4);
            var doc=new MarkupDocument(src);
            var expected=ImageClipboard.EncodeDib(src);
            var preview=MarkupPreview.Enlarge(src,864,125);
            check(preview.PixelWidth==864 && preview.PixelHeight==125,"preview pixels");
            check(MarkupPreview.Enlarge(src,3840,2160)==null,"bounded preview allocation");
            check(doc.Original==src && ImageClipboard.EncodeDib(doc.Render(null)).SequenceEqual(expected),"preview is non-destructive");
            int images=0,texts=0;
            string copied=null;
            byte[] last=null;
            var editor=new ScreenshotEditor(doc,snapshot=>{
                last=ImageClipboard.EncodeDib(snapshot.Render(null));images++;return true;
            },text=>{copied=text;texts++;return true;});
            Call(editor,"CopyNow",false);
            check(images==1 && last.SequenceEqual(expected),"auto-copy without edits");
            Call(editor,"PickTool",MarkTool.Text);
            Call(editor,"BeginText",new Point(20,7));
            Field<TextBox>(editor,"input").Text="Open today";
            Call(editor,"ResizeStyle",-1);
            Call(editor,"CommitText");
            check(doc.Count==1 && doc.At(0).FontSize==22 && images==2 && !last.SequenceEqual(expected),"label updates clipboard");
            using(var original=doc.CopyOriginal())
                check(ImageClipboard.EncodeDib(MarkupDocument.FromBitmap(original)).SequenceEqual(expected),"OCR excludes labels");
            Call(editor,"StartDraft",new Point(48,14),-1);
            Call(editor,"MoveDraft",new Point(68,17));
            Call(editor,"FinishDraft");
            check(doc.At(0).A==new Point(40,10) && images==3,"move and recopy");
            var corner=doc.Handles(doc.At(0))[2];
            Call(editor,"StartDraft",corner,2);
            Call(editor,"MoveDraft",corner+new Vector(20,4));
            Call(editor,"FinishDraft");
            check(doc.At(0).FontSize>22 && images==4,"resize and recopy");
            Call(editor,"EditText",0);
            Field<TextBox>(editor,"input").Text="Closed";
            Call(editor,"CommitText");
            check(doc.Count==1 && doc.At(0).Text=="Closed" && images==5,"replace existing text");
            Call(editor,"SetResult","","No text");
            Call(editor,"CopyResult");
            check(texts==0 && images==5,"empty result leaves clipboard intact");
            Call(editor,"SetResult","Library hours","");
            check(texts==0 && images==5,"OCR requires explicit copy");
            Call(editor,"CopyResult");
            check(copied=="Library hours" && texts==1,"copy recognized text");
            var box=Field<TextBox>(editor,"resultText");
            box.Select(8,5);
            Call(editor,"CopyResult");
            check(copied=="hours" && texts==2,"copy selected text only");
            Call(editor,"Undo");
            check(images==6 && doc.At(0).Text=="Open today","edit restores image after text copy");
            Call(editor,"BeginText",new Point(215,9));
            Field<TextBox>(editor,"input").Text="Note";
            Call(editor,"CopyResult");
            check(doc.Count==2 && images==7 && texts==3,"finish typing before copying OCR text");
            check(editor.TryFinish() && texts==3 && images==7 && box.Text.Length==0,"closing preserves last copy and clears text");
        }
    }
}
