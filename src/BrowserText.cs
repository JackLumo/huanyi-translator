using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;
using System.Drawing;
using System.Runtime.InteropServices;
using NativeAutomation;

namespace HuanYi {
    // Read the Windows native text provider on the MTA worker. In particular this
    // works when Chromium exposes a document but its Text nodes don't support
    // the older managed TextPattern. Do not read Value, Name or DocumentRange.
    internal sealed class BrowserText {
        const int TextPattern=10014;
        const int Edit=50004, Document=50030, Text=50020;
        [ThreadStatic] static IUIAutomation2 instance;
        static IUIAutomation2 Client {
            get {
                if(instance==null) {
                    var c=(IUIAutomation2)new CUIAutomation8();
                    c.ConnectionTimeout=325;
                    c.TransactionTimeout=300;
                    c.AutoSetFocus=0;
                    instance=c;
                }
                return instance;
            }
        }
        readonly Gesture gesture;
        readonly Func<bool> cancelled;
        readonly HashSet<string> seen=new HashSet<string>();
        readonly Stopwatch timer=Stopwatch.StartNew();
        internal bool Blocked;
        internal bool TextControl;
        internal BrowserText(Gesture g,Func<bool> stop){gesture=g;cancelled=stop;}
        bool Stop(){return Blocked||cancelled()||!gesture.Active() || timer.ElapsedMilliseconds>500;}
        static IUIAutomationElement Hit(Point point) {
            return Client.ElementFromPoint(new tagPOINT {x=point.X,y=point.Y});
        }
        bool Secret(IUIAutomationElement e) {
            try {if(e!=null && e.CurrentIsPassword!=0)Blocked=true;}catch{}
            return Blocked;
        }
        internal string Read() {
            if(Stop())return null;
            IUIAutomationElement focus=null, a=null, b=null;
            try {focus=Client.GetFocusedElement();}catch{}
            if(Secret(focus)||Stop())return null;
            try {a=Hit(gesture.A);}catch{}
            if(Secret(a)||Stop())return null;
            if(!gesture.Double) {
                try {b=Hit(gesture.B);}catch{}
                if(Secret(b)||Stop())return null;
            }
            string text=null;
            // Editable controls and the focused document need only one provider call.
            try {if(focus!=null && (focus.CurrentControlType==Edit||focus.CurrentControlType==Document))
                text=Visit(focus,true,true);}catch{}
            if(text==null&&!Stop())text=Visit(a,false,false);
            if(text==null&&!Stop())text=Visit(b,false,false);
            if(text==null&&!Stop())text=Visit(focus,true,false);
            if(text==null&&!Stop()&&!gesture.Double) {
                try {
                    text=Visit(Hit(new Point((gesture.A.X+gesture.B.X)/2,(gesture.A.Y+gesture.B.Y)/2)),false,false);
                }catch{}
            }
            return text;
        }
        string Visit(IUIAutomationElement el,bool fromFocus,bool one) {
            for(int d=0;el!=null && d<(one?1:45) && !Stop();d++) {
                bool end=false;
                try {
                    if(Secret(el))return null;
                    var hwnd=el.CurrentNativeWindowHandle;
                    if(hwnd!=IntPtr.Zero) {
                        if(NativeWin.PrivateEdit(hwnd)){Blocked=true;return null;}
                        if(NativeWin.Root(hwnd)!=gesture.Root)return null;
                        end=(hwnd==gesture.Root);
                    }
                    int type=el.CurrentControlType;
                    if(type==50037 || type==50014 || type==50015 || type==50027 || type==50010 || type==50009) {
                        if(!fromFocus && d==0)Blocked=true;
                        return null;
                    }
                    if(type==Text || type==Edit || type==Document)TextControl=true;
                    bool duplicate=false;
                    try {
                        var id=el.GetRuntimeId();
                        if(id!=null&&id.Length>0)duplicate=!seen.Add(String.Join(",",id));
                    }catch{}
                    if(!duplicate) {
                        var tp=el.GetCurrentPattern(TextPattern) as IUIAutomationTextPattern;
                        if(tp!=null) {
                            var value=Selected(tp,el,fromFocus);
                            if(value!=null)return value;
                        }
                    }else if(d>0)break;
                }catch{}
                if(end || one)break;
                try {el=Client.RawViewWalker.GetParentElement(el);}catch{break;}
            }
            return null;
        }
        string Selected(IUIAutomationTextPattern tp,IUIAutomationElement e,bool fromFocus) {
            var ranges=tp.GetSelection();
            if(ranges==null)return null;
            int n=Math.Min(ranges.Length,64);
            if(n<=0)return null;
            StringBuilder s=new StringBuilder();
            bool any=false,near=false;
            for(int i=0;i<n && !Stop();i++) {
                var t=ranges.GetElement(i);
                if(t==null)continue;
                string value=t.GetText(Pick.Limit+1);
                if(String.IsNullOrWhiteSpace(value))continue;
                try {
                    var rects=t.GetBoundingRectangles();
                    for(int j=0;rects!=null && j+3<rects.Length;j+=4) {
                        if(rects[j+2]<1||rects[j+3]<1)continue;
                        any=true;
                        if(gesture.Over(new System.Windows.Rect(rects[j],rects[j+1],rects[j+2],rects[j+3]))) {near=true;break;}
                    }
                }catch{}
                if(s.Length>0)s.Append('\n');s.Append(value);
                if(s.Length>Pick.Limit)break;
            }
            if(s.Length==0 || (any&&!near) || Stop())return null;
            if(!any&&fromFocus) {
                var r=e.CurrentBoundingRectangle;
                if(!gesture.Over(new System.Windows.Rect(r.left,r.top,Math.Max(0,r.right-r.left),Math.Max(0,r.bottom-r.top))))return null;
            }
            return s.ToString();
        }
    }
}
