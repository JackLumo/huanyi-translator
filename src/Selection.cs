using System;
using System.Threading;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Automation.Text;

namespace HuanYi {
    internal static class NativeWin {
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr w, uint kind);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,StringBuilder s,int length);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] internal static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")] internal static extern int SetWindowLong(IntPtr hwnd,int index,int value);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd,out Bounds r);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd,IntPtr place,int x,int y,int w,int h,uint flags);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point pt);
        [DllImport("user32.dll")] internal static extern bool GetGUIThreadInfo(uint id,ref GuiInfo info);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
        [StructLayout(LayoutKind.Sequential)]
        struct CursorInfo {public int size,flags;public IntPtr cursor;public Point location;}
        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadCursor(IntPtr module,IntPtr resource);
        internal static bool TextCursor() {
            var c=new CursorInfo();c.size=Marshal.SizeOf(c);
            return GetCursorInfo(ref c) && c.cursor==LoadCursor(IntPtr.Zero,new IntPtr(32513));
        }
        [StructLayout(LayoutKind.Sequential)] internal struct Bounds {
            public int left,top,right,bottom;
            public Rectangle Rect { get {return Rectangle.FromLTRB(left,top,right,bottom);} }
        }
        [StructLayout(LayoutKind.Sequential)] internal struct GuiInfo {
            public int size,flags; public IntPtr active,focus,capture,menu,move,caret; public Bounds rc;
        }
        internal static IntPtr Root(IntPtr w) {return GetAncestor(w,2);}
        internal static IntPtr Owner(IntPtr w) {
            var owner=GetAncestor(w,3);
            return owner!=w && Related(w,owner)?owner:IntPtr.Zero;
        }
        // A browser may present a tooltip in an owned, non-activating HWND.
        // Allow only the original foreground window or a still-related owner.
        internal static bool Related(IntPtr a,IntPtr b) {
            if(a==IntPtr.Zero||b==IntPtr.Zero)return false;
            if(a==b)return true;
            int x,y;
            GetWindowThreadProcessId(a,out x);GetWindowThreadProcessId(b,out y);
            if(x<=0 || x!=y)return false;
            IntPtr owner=GetAncestor(a,3);
            return owner!=IntPtr.Zero && owner==GetAncestor(b,3);
        }
        [ThreadStatic] static int cachedPid;
        [ThreadStatic] static uint cachedAt;
        [ThreadStatic] static bool cachedBrowser;
        internal static bool WebWindow(IntPtr window) {
            string c=ClassOf(window);
            if(c.StartsWith("Chrome_WidgetWin",StringComparison.OrdinalIgnoreCase)||
                c.StartsWith("MozillaWindow",StringComparison.OrdinalIgnoreCase)||
                c.StartsWith("Internet Explorer",StringComparison.OrdinalIgnoreCase)||
                c.StartsWith("CefBrowser",StringComparison.OrdinalIgnoreCase)||
                c=="IEFrame" || c=="ApplicationFrameWindow" || c=="OperaWindowClass" ||
                c.StartsWith("Qt",StringComparison.OrdinalIgnoreCase) && c.Contains("Window"))return true;
            // Some profile containers use a custom window class. Match the
            // owning application only, never browser titles, tabs or command lines.
            try {
                int pid;
                GetWindowThreadProcessId(window,out pid);
                uint now=(uint)Environment.TickCount;
                if(pid>0 && pid==cachedPid && unchecked(now-cachedAt)<2500)return cachedBrowser;
                if(pid>0)using(var app=Process.GetProcessById(pid)) {
                    string name=app.ProcessName.ToLowerInvariant();
                    cachedPid=pid;cachedAt=now;
                    cachedBrowser=name=="sunbrowser" || name=="ego" || name=="chrome" || name=="adspower global" ||
                        name=="flowerbrowser" || name=="firefox" || name=="msedge";
                    return cachedBrowser;
                }
            }catch{}
            return false;
        }
        internal static string ClassOf(IntPtr w) {
            var b=new StringBuilder(180); GetClassName(w,b,b.Capacity);return b.ToString();
        }
        internal static bool PrivateEdit(IntPtr hwnd) {
            if (hwnd==IntPtr.Zero)return false;
            var name=ClassOf(hwnd).ToLowerInvariant();
            return name.Contains("password") || ((name=="edit" || name.Contains("richedit") || name.Contains(".edit."))
              && (GetWindowLong(hwnd,-16)&0x20)!=0);
        }
    }

    internal sealed class Gesture {
        internal Point A,B;
        internal IntPtr Root,Parent;
        internal DragPreview Preview;
        internal bool Double;
        internal bool TextCursor;
        internal int Version;
        internal bool Active() {
            IntPtr fg=NativeWin.GetForegroundWindow();
            return fg!=IntPtr.Zero && (fg==Root || fg==Parent) && !NativeWin.IsIconic(fg);
        }
        internal bool Over(System.Windows.Rect r) {
            if (r.IsEmpty||r.Width<=0||r.Height<=0) return false;
            r.Inflate(21,15);
            if(r.Contains(A.X,A.Y)||r.Contains(B.X,B.Y) || r.Contains((A.X+B.X)/2,(A.Y+B.Y)/2))return true;
            if(Double)return false;
            // Endpoints can be in the whitespace on either side of a line.
            if(Math.Abs(A.Y-B.Y)<25)
                return r.Top<=Math.Max(A.Y,B.Y) && r.Bottom>=Math.Min(A.Y,B.Y) &&
                    r.Left<=Math.Max(A.X,B.X) && r.Right>=Math.Min(A.X,B.X);
            return r.Top<=Math.Max(A.Y,B.Y) && r.Bottom>=Math.Min(A.Y,B.Y);
        }
    }

    internal class Pick {
        internal string Text;
        internal bool Image;
        internal bool Long;
        internal bool Chinese;
        internal const int Limit=4000;
        internal static bool Foreign(string text) {
            if(String.IsNullOrWhiteSpace(text))return false;
            foreach(char ch in text) {
                if(!char.IsLetter(ch))continue;
                if(!Han(ch))return true;
            }
            return false;
        }
        internal static bool Han(char ch) {
            return (ch>=0x3400 && ch<=0x9fff)||(ch>=0xf900 && ch<=0xfaff)||ch=='〇'||ch=='々';
        }
        internal static Pick Prepare(string raw,bool image) {
            if(String.IsNullOrWhiteSpace(raw))return null;
            if(raw.Length>Limit)return new Pick {Long=true};
            var builder=new StringBuilder(raw.Length);
            foreach(char c in raw.Replace("\r\n","\n").Replace('\r','\n')) {
                if(c=='\t')builder.Append(' ');
                else if(c=='\n' || (!char.IsControl(c) && c!='\ufffc' && c!='\u200b' && c!='\ufeff' && c!='\u00ad'))builder.Append(c);
            }
            var t=builder.ToString().Trim();
            // A speck or an overlaid line can look like a single Latin stroke.
            // Do not suppress words based on their percentage of the selection.
            if(image) {
                int han=0,other=0;
                char only='\0';
                foreach(char c in t)if(Han(c))han++;else if(Char.IsLetter(c)){other++;only=c;}
                if(han>=8 && other==1 && only<128 && only!='I' &&
                   !System.Text.RegularExpressions.Regex.IsMatch(t,@"\d\s*[a-zA-Z]"))
                    return new Pick{Text=t,Image=image,Chinese=true};
            }
            if(!Foreign(t)) {
                foreach(char c in t)if(Han(c))return new Pick{Text=t,Image=image,Chinese=true};
                return null;
            }
            return new Pick {Text=t, Image=image};
        }
    }

    // Never issue a copy command. Ask text providers only for their non-empty selected ranges.
    internal sealed class Selection {
        bool blocked;
        internal string Status="没有读到选区";
        internal bool Web,PossibleText;
        readonly Gesture drag;
        readonly Func<bool> stale;
        readonly HashSet<string> examined=new HashSet<string>();
        internal Selection(Gesture g,Func<bool> cancelled) {drag=g;stale=cancelled;}
        internal Pick Read(bool useOCR) {
            var watch=Stopwatch.StartNew();
            Web=drag.Preview!=null||NativeWin.WebWindow(drag.Root);
            if(stale()||!drag.Active())return null;
            if(useOCR && drag.Preview!=null) {
                bool secret;
                string captured=drag.Preview.RangeAt(drag,out secret);
                if(secret){Status="已跳过受保护的输入框或控件";return null;}
                if(!String.IsNullOrWhiteSpace(captured)) {
                    var value=Pick.Prepare(captured,false);
                    Status=value==null?"已跳过中文、数字或空白":"已读取拖选时的网页原文";
                    return value;
                }
            }
            // Renderers can expose an empty range until the following paint or
            // until their accessibility provider has been activated.
            int[] retry=Web?new int[]{0,48,150}:new int[]{0,75};
            foreach(int offset in retry) {
                if(Gone())break;
                while(watch.ElapsedMilliseconds<offset) {
                    if(stale()||!drag.Active())return null;
                    Thread.Sleep(7);
                }
                if(stale() || !drag.Active() || watch.ElapsedMilliseconds>1000)break;
                examined.Clear();
                string text=Direct();
                if(blocked){Status="已跳过受保护的输入框或控件";return null;}
                if(stale()||!drag.Active())return null;
                if(!String.IsNullOrWhiteSpace(text)) {
                    var pick=Pick.Prepare(text,false);
                    if(pick==null)Status="已跳过中文、数字或空白";
                    return pick;
                }
            }
            if(stale()||blocked||!drag.Active())return null;
            if(Web && !Gone()) {
                var ranges=new WebRanges(drag,stale);
                string text=ranges.Read();
                if(ranges.Blocked){Status="已跳过受保护的输入框或控件";return null;}
                if(stale() || !drag.Active())return null;
                if(!String.IsNullOrWhiteSpace(text)) {
                    var picked=Pick.Prepare(text,false);
                    Status=picked==null?"已跳过中文、数字或空白":"已直接读取网页选区（IA2）";
                    return picked;
                }
            }
            string cls=NativeWin.ClassOf(drag.Root);
            if(!useOCR || cls=="CabinetWClass" || cls=="ConsoleWindowClass" || cls=="CASCADIA_HOSTING_WINDOW_CLASS")return null;
            if(drag.Preview!=null) {
                string value;
                Highlight.Sample sample;
                bool secret;
                bool saved=drag.Preview.TryGet(drag,out value,out sample,out secret);
                if(secret){Status="已跳过受保护的输入框或控件";return null;}
                if(saved && drag.Active() && !stale()) {
                    bool image=String.IsNullOrWhiteSpace(value);
                    try {
                        if(image && sample!=null)value=sample.Read(stale);
                        if(stale() || !drag.Active())return null;
                        if(!String.IsNullOrWhiteSpace(value)) {
                            var p=Pick.Prepare(value,image);
                            if(p!=null){Status=image?"已在本机识别松手时的高亮":"已读取拖选时的网页原文";return p;}
                            if(!image){Status="已跳过中文、数字或空白";return null;}
                        }
                        if(sample!=null)Status="已找到高亮，未能识别外语";
                    } catch {}
                }
            }
            if(Gone())return null;
            try {
                bool highlight;
                string recovered=Highlight.Read(drag,stale,out highlight);
                if(stale() || !drag.Active())return null;
                if(highlight)Status="已找到高亮，未能识别外语";
                var pick=Pick.Prepare(recovered,true);
                if(pick!=null)Status="已在本机识别高亮";
                return pick;
            } catch {Status="未能读取高亮";return null;}
        }
        bool Gone() {
            return drag.Parent!=IntPtr.Zero && NativeWin.GetForegroundWindow()==drag.Parent &&
                NativeWin.Root(NativeWin.WindowFromPoint(drag.A))!=drag.Root &&
                NativeWin.Root(NativeWin.WindowFromPoint(drag.B))!=drag.Root;
        }
        string Direct() {
            if(stale()||!drag.Active())return null;
            IntPtr a=NativeWin.WindowFromPoint(drag.A), b=NativeWin.WindowFromPoint(drag.B);
            if(NativeWin.Root(a)!=drag.Root && NativeWin.Root(b)!=drag.Root){blocked=!Gone();return null;}
            string cls=NativeWin.ClassOf(drag.Root);
            if(cls=="Progman" || cls=="WorkerW" || cls=="Shell_TrayWnd" || cls=="#32768" ||
               cls=="Shell_SecondaryTrayWnd" || cls=="Credential Dialog Xaml Host"){blocked=true;return null;}
            var info=new NativeWin.GuiInfo();
            info.size=Marshal.SizeOf(info);
            NativeWin.GetGUIThreadInfo(0,ref info);
            if (NativeWin.PrivateEdit(info.focus)||NativeWin.PrivateEdit(a)||NativeWin.PrivateEdit(b)){blocked=true;return null;}
            if(Web) {
                try {
                    var browser=new BrowserText(drag,stale);
                    string found=browser.Read();
                    if(browser.Blocked){blocked=true;return null;}
                    PossibleText|=browser.TextControl;
                    if(!String.IsNullOrWhiteSpace(found)){Status="已直接读取网页选区";return found;}
                }catch{}
            }
            if(stale()||!drag.Active())return null;
            AutomationElement focus=null, first=null;
            try { focus=AutomationElement.FocusedElement; } catch {}
            if(IsSecret(focus)){blocked=true;return null;}
            try { first=AutomationElement.FromPoint(new System.Windows.Point(drag.A.X,drag.A.Y)); }catch {}
            if(IsSecret(first)){blocked=true;return null;}
            string text=Search(first,false);
            if(!blocked && text==null && !stale())text=Search(focus,true);
            if(!blocked && text==null && !stale() && !drag.Double) {
                try {
                    var last=AutomationElement.FromPoint(new System.Windows.Point(drag.B.X,drag.B.Y));
                    text=Search(last,false);
                } catch {}
            }
            if(blocked||stale()||!drag.Active())return null;
            if(text!=null)Status="已直接读取文字选区";
            return text;
        }
        static bool IsSecret(AutomationElement e) {
            if(e==null)return false;
            try {return e.Current.IsPassword;} catch {return false;}
        }
        string Search(AutomationElement node,bool fromFocus) {
            for(int depth=0;node!=null && depth<(Web?40:20) && !stale();depth++) {
                bool stop=false;
                try {
                    if(IsSecret(node)){blocked=true;return null;}
                    var hwnd=(IntPtr)node.Current.NativeWindowHandle;
                    if(hwnd!=IntPtr.Zero) {
                        if(NativeWin.PrivateEdit(hwnd)){blocked=true;return null;}
                        if(NativeWin.Root(hwnd)!=drag.Root)return null;
                        stop=hwnd==drag.Root;
                    }
                    var type=node.Current.ControlType;
                    if(type==ControlType.Edit||type==ControlType.Text||type==ControlType.Document)PossibleText=true;
                    if(type==ControlType.TitleBar || type==ControlType.ScrollBar || type==ControlType.MenuBar ||
                       type==ControlType.Thumb || type==ControlType.Header || type==ControlType.Slider) {
                        if(!fromFocus)blocked=true;
                        return null;
                    }
                    string key=null;
                    try {key=String.Join(",",node.GetRuntimeId());}catch{}
                    if(String.IsNullOrEmpty(key)||examined.Add(key)) {
                        object obj;
                        if(node.TryGetCurrentPattern(TextPattern.Pattern,out obj)) {
                            TextPattern tp=(TextPattern)obj;
                            string value=ReadRanges(tp,node,fromFocus);
                            if(value!=null) return value;
                        }
                    } else if(depth>0)break;
                } catch {}
                if(stop)break;
                try {node=TreeWalker.RawViewWalker.GetParent(node);} catch {break;}
            }
            return null;
        }
        string ReadRanges(TextPattern tp,AutomationElement node,bool fromFocus) {
            var ranges=tp.GetSelection();
            if(ranges==null||ranges.Length==0)return null;
            var result=new StringBuilder();
            bool near=false,anyRect=false;
            foreach(var r in ranges) {
                if(stale())return null;
                string t=r.GetText(Pick.Limit+1);
                if(String.IsNullOrWhiteSpace(t))continue;
                try {
                    foreach(var rect in r.GetBoundingRectangles()) {
                        if(rect.IsEmpty||rect.Width<=0||rect.Height<=0)continue;
                        anyRect=true;
                        if(drag.Over(rect)){near=true;break;}
                    }
                }catch {}
                if(result.Length>0)result.Append('\n');
                result.Append(t);
                if(result.Length>Pick.Limit)break;
            }
            if(result.Length==0 || (anyRect&&!near))return null;
            if(!anyRect && fromFocus && !drag.Over(node.Current.BoundingRectangle))return null;
            return result.ToString();
        }
    }
}
