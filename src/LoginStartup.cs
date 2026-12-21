using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace HuanYi {
    // A visible per-user shortcut. Only a user action writes to the Startup
    // folder. Never replace or remove a shortcut belonging to another program.
    internal sealed class LoginStartup {
        internal const string Argument="--startup";
        readonly string target,folder;
        internal LoginStartup():this(Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            Assembly.GetExecutingAssembly().Location){}
        internal LoginStartup(string directory,string exe){
            folder=directory;target=Path.GetFullPath(exe);
        }
        internal bool Enabled {get{return Access(null);}}
        internal bool Set(bool enabled){return Access(enabled);}
        static void Release(object value){
            if(value!=null && Marshal.IsComObject(value))Marshal.FinalReleaseComObject(value);
        }
        bool Access(bool? update) {
            if(String.IsNullOrEmpty(folder) || !Directory.Exists(folder))return false;
            object shell=null,shortcut=null;
            string temp=null;
            try {
                string file=Path.Combine(folder,"划词翻译.lnk");
                bool exists=File.Exists(file);
                if(!exists && update!=true)return update==false;
                if(exists && (File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
                if(exists) {
                    shortcut=((dynamic)shell).CreateShortcut(file);
                    string path=((dynamic)shortcut).TargetPath;
                    string args=((dynamic)shortcut).Arguments;
                    if(!String.Equals(target,path,StringComparison.OrdinalIgnoreCase) ||
                        !String.IsNullOrEmpty(args) && args!=Argument)return false;
                    if(update==false)File.Delete(file);
                    return true;
                }
                if(!File.Exists(target))return false;
                temp=Path.Combine(folder,"HuanYi-"+Guid.NewGuid().ToString("N")+".lnk");
                shortcut=((dynamic)shell).CreateShortcut(temp);
                dynamic link=shortcut;
                link.TargetPath=target;
                link.WorkingDirectory=Path.GetDirectoryName(target);
                link.Arguments=Argument;
                link.IconLocation=target+",0";
                link.Description="登录 Windows 后启动本机离线划词翻译";
                link.Save();
                File.Move(temp,file);
                temp=null;
                return true;
            } catch(Exception) {
                return false;
            } finally {
                Release(shortcut);Release(shell);
                if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
