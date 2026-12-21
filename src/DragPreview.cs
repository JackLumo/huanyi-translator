using System;
using System.Drawing;
using System.Threading;

namespace HuanYi {
    // Keep only the latest selection for this press. Never copy, log or save it.
    // A web popover can detach between mouse-up and the first UIA response.
    internal sealed class DragPreview : IDisposable {
        readonly Gesture initial;
        readonly Func<bool> stale;
        Timer timer;
        int busy,reading;
        int repeated;
        Point last;
        volatile bool finished,blocked;
        bool consumed,releaseSaved;
        readonly object gate=new object();
        Highlight.Sample latest;
        string selected;
        Point pixelsAt,textAt;
        int serial;
        internal DragPreview(Gesture first,Func<bool> cancelled) {
            initial=first;stale=cancelled;
            timer=new Timer(Sample,null,24,22);
        }
        internal static bool Matches(Point at,Point end) {
            return Math.Abs(at.X-end.X)<=5 && Math.Abs(at.Y-end.Y)<=5;
        }
        void Sample(object ignored) {
            if(finished || blocked || stale() || Interlocked.Exchange(ref busy,1)!=0)return;
            try {
                Point p;
                if(!initial.Active() || !NativeWin.GetCursorPos(out p) ||
                   (NativeWin.GetAsyncKeyState(1)&0x8000)==0)return;
                if(Math.Abs(initial.A.X-p.X)<4 && Math.Abs(initial.A.Y-p.Y)<4)return;
                if(p==last){if(++repeated>2)return;}else repeated=0;
                last=p;
                var g=new Gesture{A=initial.A,B=p,Root=initial.Root,Parent=initial.Parent,Version=initial.Version};
                if(NativeWin.Root(NativeWin.WindowFromPoint(g.A))!=g.Root ||
                   NativeWin.Root(NativeWin.WindowFromPoint(p))!=g.Root)return;
                int stamp=repeated==0?Interlocked.Increment(ref serial):Volatile.Read(ref serial);
                if(repeated==1 && Interlocked.CompareExchange(ref reading,1,0)==0) {
                    ThreadPool.QueueUserWorkItem(delegate{
                        try {
                            if(finished || stale() || !g.Active())return;
                            var range=new BrowserText(g,()=>stale()||blocked||stamp!=Volatile.Read(ref serial));
                            string value=range.Read();
                            lock(gate) {
                                if(range.Blocked){blocked=true;selected=null;latest=null;return;}
                                if(!stale() && !blocked && !consumed && !String.IsNullOrWhiteSpace(value) &&
                                    stamp==serial && g.Active()) {selected=value;textAt=p;}
                            }
                        }catch{}finally{Interlocked.Exchange(ref reading,0);}
                    });
                }
                GetPixels(g,false);
            }catch{}finally{Interlocked.Exchange(ref busy,0);}
        }
        void GetPixels(Gesture g,bool release) {
            if(stale()||blocked||!g.Active())return;
            var hwnd=NativeWin.WindowFromPoint(g.A);
            if(NativeWin.Root(hwnd)!=g.Root || NativeWin.PrivateEdit(hwnd) ||
               NativeWin.PrivateEdit(NativeWin.WindowFromPoint(g.B)))return;
            var focus=new NativeWin.GuiInfo();
            focus.size=System.Runtime.InteropServices.Marshal.SizeOf(focus);
            NativeWin.GetGUIThreadInfo(0,ref focus);
            if(NativeWin.PrivateEdit(focus.focus))return;
            var sample=Highlight.Capture(g,()=>stale()||blocked);
            if(sample==null || stale() || !g.Active())return;
            Keep(g.B,sample,release);
        }
        void Keep(Point at,Highlight.Sample sample,bool release) {
            lock(gate) {
                if(consumed || blocked || stale() || (releaseSaved && !release))return;
                // Prefer an exact final frame over an earlier partial drag.
                if(release && latest!=null && pixelsAt==at && latest.Width==sample.Width && latest.Height==sample.Height)return;
                latest=sample;pixelsAt=at;releaseSaved=release;
            }
        }
        internal string RangeAt(Gesture g,out bool secret) {
            lock(gate) {
                secret=blocked;
                return !consumed && !secret && !stale() && g.Version==initial.Version &&
                    g.A==initial.A && g.B==textAt?selected:null;
            }
        }
        // A second attempt just after release covers very short drags. The
        // screen band is disposed immediately, only the high-contrast mask survives.
        internal void OnRelease(Gesture g) {
            try {GetPixels(g,true);}catch{}
        }
        internal bool TryGet(Gesture g,out string text,out Highlight.Sample sample,out bool secret) {
            lock(gate) {
                secret=blocked;
                bool invalid=secret || consumed || stale() || g.Version!=initial.Version || g.A!=initial.A;
                text=invalid || !Matches(textAt,g.B)?null:selected;
                sample=invalid || !Matches(pixelsAt,g.B)?null:latest;
                consumed=true;
                selected=null;latest=null;
                return text!=null||sample!=null;
            }
        }
        internal void Stop() {
            finished=true;
            var current=Interlocked.Exchange(ref timer,null);
            if(current!=null)current.Dispose();
        }
        public void Dispose() {
            Stop();
            lock(gate){blocked=true;latest=null;selected=null;}
        }
    }
}
