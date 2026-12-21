using System;
using System.Threading;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

namespace HuanYi {
    // Only the owner dispatcher publishes clipboard data. A worker prepares
    // the latest immutable revision. A new copy discards previous work.
    internal sealed class DeferredImage {
        static readonly Lazy<Dispatcher> encoder=new Lazy<Dispatcher>(CreateEncoder);
        static Dispatcher CreateEncoder() {
            Dispatcher loop=null;
            using(var ready=new ManualResetEvent(false)){
                var thread=new Thread(new ThreadStart(delegate{
                    loop=Dispatcher.CurrentDispatcher;
                    ready.Set();
                    Dispatcher.Run();
                })){IsBackground=true,Name="Image encoding",Priority=ThreadPriority.BelowNormal};
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();ready.WaitOne();
            }
            return loop;
        }
        readonly Func<uint,byte[],bool> publish;
        readonly Dispatcher dispatcher=Dispatcher.CurrentDispatcher;
        readonly Action prepared;
        MarkupDocument source;
        BitmapSource image;
        uint dib,png;
        volatile int generation;
        bool busy;
        internal bool Active {get{return source!=null;}}
        internal DeferredImage(Func<uint,byte[],bool> writer,Action ready=null){publish=writer;prepared=ready;}
        internal void Clear(){
            generation++;source=null;image=null;dib=png=0;
        }
        internal void Set(MarkupDocument snapshot,uint bitmap,uint encoded) {
            Clear();source=snapshot;dib=bitmap;png=encoded;
            if(prepared!=null)Start();
        }
        void Start() {
            if(busy || !Active || dispatcher.HasShutdownStarted)return;
            var snapshot=source;
            int token=generation;
            busy=true;
            encoder.Value.BeginInvoke(DispatcherPriority.Background,new Action(delegate{
                BitmapSource rendered=null;
                byte[] pixels=null,encoded=null;
                try {
                    if(token==generation)rendered=snapshot.Render(null);
                    if(token==generation)pixels=ImageClipboard.EncodeDib(rendered);
                    if(token==generation)encoded=ImageClipboard.EncodePng(rendered);
                }catch(Exception){}
                if(dispatcher.HasShutdownStarted){Erase(pixels);Erase(encoded);return;}
                dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate {
                    try {
                        if(token==generation && Active){
                            image=rendered;
                            cachedDib=pixels;cachedPng=encoded;
                            prepared();
                        }
                    }finally{
                        cachedDib=cachedPng=null;
                        Erase(pixels);Erase(encoded);busy=false;
                        if(token!=generation && Active)Start();
                    }
                }));
            }));
        }
        static void Erase(byte[] bytes){if(bytes!=null)Array.Clear(bytes,0,bytes.Length);}
        byte[] cachedDib,cachedPng;
        internal bool Render(uint format) {
            if(!Active || format==0 || format!=dib && format!=png)return false;
            byte[] bytes=null;
            int token=generation;
            try{
                // Pasting before encoding finishes must return this revision,
                // never a partial result or the previous image.
                if(image==null)image=source.Snapshot(null,-1).Render(null);
                bool bitmap=format==dib;
                bytes=bitmap?(cachedDib??ImageClipboard.EncodeDib(image)):(cachedPng??ImageClipboard.EncodePng(image));
                if(token!=generation || !publish(format,bytes))return false;
                if(bitmap)dib=0;else png=0;
                if(dib==0 && png==0)Clear();
                return true;
            }catch(Exception){return false;}
            finally{Erase(bytes);}
        }
        internal void Flush(){
            if(dib!=0)Render(dib);
            if(png!=0)Render(png);
        }
    }
}
