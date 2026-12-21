using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;
using System.Windows.Threading;

namespace HuanYi {
    internal struct CaptureShortcut : IEquatable<CaptureShortcut> {
        internal const int Alt=1, Ctrl=2, Shift=4;
        internal readonly int Modifiers, Key;
        internal CaptureShortcut(int modifiers,int key) { Modifiers=modifiers; Key=key; }
        internal static CaptureShortcut Default(CaptureMode mode) {
            return new CaptureShortcut(Alt,CaptureCommand.Key(mode));
        }
        internal static IEnumerable<int> Keys() {
            for(int k='A';k<='Z';k++)yield return k;
            for(int k='0';k<='9';k++)yield return k;
            // F12 is reserved for the Windows debugger.
            for(int k=0x70;k<=0x7A;k++)yield return k;
        }
        internal static string Name(int key) {
            if(key>=0x70 && key<=0x7A)return "F"+(key-0x6F);
            if((key>='A' && key<='Z') || (key>='0' && key<='9'))return ((char)key).ToString();
            return "";
        }
        internal string Problem {
            get {
                if((Modifiers&~7)!=0 || (Modifiers&(Alt|Ctrl))==0)return "请至少选中 Alt 或 Ctrl，避免影响日常打字。";
                if(Name(Key)=="")return "请选择字母、数字或 F1 到 F11。";
                if(Modifiers==Alt && Key==0x73)return "Alt + F4 用于关闭窗口，请换一个组合。";
                return null;
            }
        }
        public override string ToString() {
            return ((Modifiers&Ctrl)!=0?"Ctrl + ":"")+((Modifiers&Alt)!=0?"Alt + ":"")+
                ((Modifiers&Shift)!=0?"Shift + ":"")+Name(Key);
        }
        public bool Equals(CaptureShortcut other){return Key==other.Key && Modifiers==other.Modifiers;}
        public override bool Equals(object other){return other is CaptureShortcut && Equals((CaptureShortcut)other);}
        public override int GetHashCode(){return (Modifiers<<16)|Key;}
        internal static bool TryParse(string text,out CaptureShortcut value) {
            value=default(CaptureShortcut);
            string[] parts=text.Split('+');
            if(parts.Length<2 || parts.Length>4)return false;
            int modifiers=0;
            for(int i=0;i<parts.Length-1;i++) {
                string part=parts[i].Trim().ToUpperInvariant();
                int bit=part=="ALT"?Alt:part=="CTRL"?Ctrl:part=="SHIFT"?Shift:0;
                if(bit==0 || (modifiers&bit)!=0)return false;
                modifiers|=bit;
            }
            string keyName=parts[parts.Length-1].Trim().ToUpperInvariant();
            foreach(int key in Keys())if(Name(key)==keyName) {
                value=new CaptureShortcut(modifiers,key);
                return value.Problem==null;
            }
            return false;
        }
    }

    internal sealed class ShortcutFile {
        readonly string path;
        internal ShortcutFile(string folder) {path=Path.Combine(folder,"快捷键.ini");}
        internal static CaptureShortcut[] Defaults() {
            return Array.ConvertAll(CaptureCommand.All,CaptureShortcut.Default);
        }
        internal CaptureShortcut[] Load() {
            try {
                var file=new FileInfo(path);
                if(!file.Exists || file.Length>512)return Defaults();
                var lines=File.ReadAllLines(path,Encoding.UTF8);
                if(lines.Length!=CaptureCommand.All.Length)return Defaults();
                var values=Defaults();
                var unique=new HashSet<CaptureShortcut>();
                foreach(var mode in CaptureCommand.All) {
                    string prefix=mode+"=";
                    string line=lines[(int)mode];
                    CaptureShortcut key;
                    if(!line.StartsWith(prefix,StringComparison.Ordinal) ||
                        !CaptureShortcut.TryParse(line.Substring(prefix.Length),out key) || !unique.Add(key))
                        return Defaults();
                    values[(int)mode]=key;
                }
                return values;
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return Defaults();
        }
        internal bool Save(CaptureShortcut[] values) {
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                var lines=Array.ConvertAll(CaptureCommand.All,m=>m+"="+values[(int)m].ToString());
                File.WriteAllLines(temp,lines,new UTF8Encoding(false));
                if(File.Exists(path))File.Replace(temp,path,null);
                else File.Move(temp,path);
                return true;
            }catch(IOException){}catch(UnauthorizedAccessException){}
            finally {
                try{if(File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
            return false;
        }
    }

    // Reserve a different id while the previous shortcut is still active.
    // An occupied combination or a failed write must leave the old key usable.
    internal sealed class CaptureKeys : IDisposable {
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr window,int id);
        readonly HwndSource host;
        readonly Action<CaptureMode> start;
        readonly int[] ids=new int[CaptureCommand.All.Length];
        readonly Func<int,CaptureShortcut,bool> acquire;
        readonly Action<int> release;
        readonly Func<CaptureShortcut[],bool> save;
        CaptureShortcut[] current;
        bool disposed;
        internal CaptureShortcut Get(CaptureMode mode){return current[(int)mode];}
        internal bool Available(CaptureMode mode){return ids[(int)mode]!=0;}
        internal CaptureKeys(Action<CaptureMode> callback,ShortcutFile file) {
            start=callback;
            current=file.Load();
            save=file.Save;
            var args=new HwndSourceParameters("HuanYi.ScreenCommands");
            args.ParentWindow=new IntPtr(-3);
            args.WindowStyle=0;
            args.Width=args.Height=0;
            host=new HwndSource(args);
            host.AddHook(Message);
            const uint noRepeat=0x4000;
            acquire=(id,key)=>RegisterHotKey(host.Handle,id,noRepeat|(uint)key.Modifiers,(uint)key.Key);
            release=id=>UnregisterHotKey(host.Handle,id);
            Retry();
        }
        internal CaptureKeys(CaptureShortcut[] initial,Func<int,CaptureShortcut,bool> acquire,
            Action<int> release,Func<CaptureShortcut[],bool> save) {
            this.acquire=acquire;this.release=release;this.save=save;
            current=(CaptureShortcut[])initial.Clone();
            Retry();
        }
        internal void Retry() {
            if(disposed)return;
            foreach(var mode in CaptureCommand.All) {
                int i=(int)mode;
                if(ids[i]==0 && acquire(i+1,current[i]))ids[i]=i+1;
            }
        }
        internal string Change(CaptureMode mode,CaptureShortcut candidate) {
            if(disposed)return "快捷键服务暂不可用，请稍后重试。";
            if(candidate.Problem!=null)return candidate.Problem;
            foreach(var other in CaptureCommand.All) {
                if(mode!=other && Get(other).Equals(candidate))
                    return "「"+CaptureCommand.Title(other)+"」正在使用这个组合，请换一个。";
            }
            int i=(int)mode, old=ids[i];
            if(current[i].Equals(candidate) && old!=0)return null;
            int next=old==i+1?i+1+ids.Length:i+1;
            if(!acquire(next,candidate))return "该组合已被其他程序占用或被系统保留，请换一个。";
            var proposed=(CaptureShortcut[])current.Clone();
            proposed[i]=candidate;
            if(!current[i].Equals(candidate) && !save(proposed)) {
                release(next);
                return "未能保存，原设置已保留。请检查离线组件目录的写入权限。";
            }
            current=proposed;
            ids[i]=next;
            if(old!=0)release(old);
            return null;
        }
        IntPtr Message(IntPtr window,int message,IntPtr id,IntPtr data,ref bool handled) {
            if(message!=0x312 || disposed)return IntPtr.Zero;
            int token=unchecked((int)id.ToInt64());
            int i=Array.IndexOf(ids,token);
            if(token==0 || i<0)return IntPtr.Zero;
            handled=true;
            var key=current[i];
            int packed=unchecked((int)data.ToInt64());
            if(((packed>>16)&0xFFFF)!=key.Key || (packed&15)!=key.Modifiers)return IntPtr.Zero;
            host.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate {
                if(!disposed && ids[i]==token && current[i].Equals(key))start((CaptureMode)i);
            }));
            return IntPtr.Zero;
        }
        public void Dispose() {
            if(disposed)return;
            disposed=true;
            for(int i=0;i<ids.Length;i++) {
                if(ids[i]!=0)release(ids[i]);
                ids[i]=0;
            }
            if(host!=null){host.RemoveHook(Message);host.Dispose();}
        }
    }
}
