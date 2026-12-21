using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using Accessibility;

namespace HuanYi {
    // IAccessible2's IAccessibleText exposes offsets relative to one accessible
    // object. Only ask for the specified offsets, never the object value or name.
    internal sealed class WebRanges {
        [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Service {
            [PreserveSig] int QueryService(ref Guid service, ref Guid iid, out IntPtr result);
        }
        [ComImport, Guid("24FD2FFB-3AAD-4A08-8335-A3AD89C0FB4B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface TextRanges {
            // Unused slots precede the read-only methods in AccessibleText.idl.
            void Reserved0(); void Reserved1(); void Reserved2();
            [PreserveSig] int Extents(int offset,int coord,out int x,out int y,out int width,out int height);
            [PreserveSig] int Selections(out int count);
            void Reserved5();
            [PreserveSig] int Range(int index,out int start,out int end);
            [PreserveSig] int Text(int start,int end,[MarshalAs(UnmanagedType.BStr)]out string result);
        }
        [DllImport("oleacc.dll")]
        static extern int AccessibleObjectFromPoint(Point point,[MarshalAs(UnmanagedType.Interface)]out IAccessible obj,
                                                    [MarshalAs(UnmanagedType.Struct)]out object child);
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr window);
        readonly Gesture gesture;
        readonly Func<bool> stale;
        readonly Stopwatch clock=Stopwatch.StartNew();
        internal bool Blocked;
        internal WebRanges(Gesture g,Func<bool> stop){gesture=g;stale=stop;}
        bool Stop() {return Blocked || stale() || !gesture.Active() || clock.ElapsedMilliseconds>240;}
        static TextRanges Provider(IAccessible obj) {
            var direct=obj as TextRanges;
            if(direct!=null)return direct;
            var service=obj as Service;
            if(service==null)return null;
            var sid=typeof(IAccessible).GUID;
            var id=typeof(TextRanges).GUID;
            IntPtr p;
            if(service.QueryService(ref sid,ref id,out p)!=0 || p==IntPtr.Zero)return null;
            try {return Marshal.GetObjectForIUnknown(p) as TextRanges;}
            finally {Marshal.Release(p);}
        }
        bool Protected(IAccessible node,int child) {
            var state=node.get_accState(child);
            if(state==null)return true;
            if((Convert.ToInt32(state)&0x20000000)!=0)Blocked=true;
            return Blocked;
        }
        static Rectangle Character(TextRanges tp,int index) {
            int x,y,w,h;
            if(tp.Extents(index,0,out x,out y,out w,out h)!=0 || w<=0 || h<=0)return Rectangle.Empty;
            return new Rectangle(x,y,w,h);
        }
        internal static bool Near(Gesture g,Rectangle first,Rectangle last) {
            if(first.IsEmpty||last.IsEmpty)return false;
            first.Inflate(26,16);last.Inflate(26,16);
            if(g.Double)return Rectangle.Union(first,last).Contains(g.A);
            return (first.Contains(g.A)&&last.Contains(g.B)) || (first.Contains(g.B)&&last.Contains(g.A));
        }
        string Visit(Point pt) {
            if(Stop()||NativeWin.Root(NativeWin.WindowFromPoint(pt))!=gesture.Root)return null;
            IAccessible node;
            object child;
            if(AccessibleObjectFromPoint(pt,out node,out child)!=0||node==null)return null;
            if(child is int && (int)child!=0) {
                if(Protected(node,(int)child))return null;
                node=node.get_accChild(child) as IAccessible;
            }
            for(int depth=0;node!=null && depth<8 && !Stop();depth++) {
                if(Protected(node,0))return null;
                var tp=Provider(node);
                int count,a,b;
                if(tp!=null && tp.Selections(out count)==0 && count==1 &&
                    tp.Range(0,out a,out b)==0 && a>=0 && b>=0 && a!=b && !Stop()) {
                    int lo=Math.Min(a,b), hi=Math.Max(a,b);
                    // Do not report only the first span of a cross-node selection.
                    if(Near(gesture,Character(tp,lo),Character(tp,hi-1)) && !Stop()) {
                        string s;
                        int len=Math.Min(hi-lo,Pick.Limit+1);
                        if(tp.Text(lo,lo+len,out s)==0 && !String.IsNullOrWhiteSpace(s)
                            && s.Length==len && s.IndexOf('\ufffc')<0 && !Stop())return s;
                    }
                }
                node=node.accParent as IAccessible;
            }
            return null;
        }
        internal string Read() {
            if(Stop() || IsHungAppWindow(gesture.Root))return null;
            Point[] points=gesture.Double?new[]{gesture.A}:
                new[]{gesture.A,gesture.B,new Point((gesture.A.X+gesture.B.X)/2,(gesture.A.Y+gesture.B.Y)/2)};
            foreach(var pt in points) {
                if(Stop())break;
                try {string s=Visit(pt); if(s!=null)return s;}catch{}
            }
            return null;
        }
    }
}
