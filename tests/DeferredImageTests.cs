using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace HuanYi {
    internal static class DeferredImageTests {
        static void Pump() {
            var frame=new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,
                new Action(delegate{frame.Continue=false;}));
            Dispatcher.PushFrame(frame);
        }
        static bool Await(Func<bool> done) {
            var t=Stopwatch.StartNew();
            while(!done() && t.ElapsedMilliseconds<6000){Thread.Sleep(3);Pump();}
            return done();
        }
        internal static void Run(Action<bool,string> check){
            const int w=537,h=108;
            const uint dib=8,png=49167;
            var pixels=Enumerable.Repeat((byte)245,w*h*4).ToArray();
            var src=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,pixels,w*4);
            var doc=new MarkupDocument(src);
            byte[] bitmap=null,compressed=null;
            int writes=0;
            Func<uint,byte[],bool> sink=delegate(uint format,byte[] bytes) {
                if(format==dib)bitmap=(byte[])bytes.Clone();
                if(format==png)compressed=(byte[])bytes.Clone();
                writes++;return true;
            };
            var copy=new DeferredImage(sink);
            copy.Set(doc.Snapshot(null,-1),dib,png);
            var arrow=new Mark{Tool=MarkTool.Arrow,A=new Point(12,30),B=new Point(411,58),Weight=4,Color=Colors.Red};
            doc.Add(arrow);
            check(!copy.Render(0) && !copy.Render(17) && writes==0,"unknown format rejected");
            check(copy.Render(dib) && bitmap.SequenceEqual(ImageClipboard.EncodeDib(src)),"immediate paste uses immutable original");
            check(!copy.Render(dib) && copy.Active,"one handoff per format");
            copy.Flush();
            check(!copy.Active && writes==2 && compressed.SequenceEqual(ImageClipboard.EncodePng(src)),"flush pending PNG on exit");
            copy.Set(doc.Snapshot(null,-1),dib,png);
            copy.Clear();copy.Flush();
            check(writes==2,"text copy supersedes previous image");
            var draft=new Mark{Tool=MarkTool.Text,A=new Point(20,30),FontSize=18,Text="Example",Color=Colors.Teal};
            var snap=doc.Snapshot(draft,-1);
            var expected=ImageClipboard.EncodeDib(doc.Render(draft));
            draft.Text="Changed";
            doc.Undo();
            check(ImageClipboard.EncodeDib(snap.Render(null)).SequenceEqual(expected),"typing snapshot isolated from later changes");
            copy.Set(snap,dib,png);
            check(copy.Render(png) && copy.Render(dib) && bitmap.SequenceEqual(expected),"reversed format requests");
            DeferredImage asyncCopy=null;
            int completed=0;
            asyncCopy=new DeferredImage(sink,delegate{completed++;asyncCopy.Flush();});
            int before=writes;
            for(int i=0;i<18;i++)asyncCopy.Set(doc.Snapshot(null,-1),dib,png);
            asyncCopy.Set(snap,dib,png);
            check(Await(()=>!asyncCopy.Active),"background encoding completes");
            check(completed==1 && writes==before+2 && bitmap.SequenceEqual(expected),"fast edits publish only last image");
            before=writes;
            asyncCopy.Set(snap,dib,png);
            asyncCopy.Clear();
            asyncCopy.Set(doc.Snapshot(null,-1),dib,png);
            check(asyncCopy.Render(dib) && bitmap.SequenceEqual(ImageClipboard.EncodeDib(src)),"paste before encoding completes");
            check(Await(()=>!asyncCopy.Active) && writes==before+2,"avoid publishing duplicate formats");
            var failed=new DeferredImage((format,data)=>false);
            failed.Set(snap,dib,0);
            check(!failed.Render(dib) && failed.Active,"retain data for retry");
            failed.Clear();
        }
    }
}
