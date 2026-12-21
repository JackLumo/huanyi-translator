using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace HuanYi {
    // The application loads only the tested CPU backends from the component folder.
    internal static class RuntimeFiles {
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
        static extern int GetPackagesByPackageFamily(string family, ref int count,
            [Out] IntPtr[] names, ref int characters, IntPtr buffer);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
        static extern int GetPackagePathByFullName(string fullName, ref int length, StringBuilder path);

        static bool HasRuntime(string folder) {
            foreach(string file in new[]{"msvcp140.dll","msvcp140_1.dll","vcruntime140.dll","vcruntime140_1.dll"})
                if(!File.Exists(Path.Combine(folder,file)))return false;
            return true;
        }

        // Windows also supplies the desktop CRT as a signed framework package.
        // Resolve it through the package manager, never by searching PATH.
        static bool UseDesktopRuntime() {
            if(HasRuntime(Environment.SystemDirectory))return true;
            const string family="Microsoft.VCLibs.140.00.UWPDesktop_8wekyb3d8bbwe";
            int count=0,chars=0;
            if(GetPackagesByPackageFamily(family,ref count,null,ref chars,IntPtr.Zero)!=122 ||
               count<1 || count>128 || chars<1 || chars>65536)return false;
            var names=new IntPtr[count];
            var memory=Marshal.AllocHGlobal(2*chars);
            try {
                if(GetPackagesByPackageFamily(family,ref count,names,ref chars,memory)!=0)return false;
                for(int i=0;i<count;i++) {
                    string name=Marshal.PtrToStringUni(names[i]);
                    if(name==null || !name.EndsWith("_x64__8wekyb3d8bbwe",StringComparison.OrdinalIgnoreCase))continue;
                    int len=0;
                    if(GetPackagePathByFullName(name,ref len,null)!=122 || len<=0 || len>32768)continue;
                    var path=new StringBuilder(len);
                    if(GetPackagePathByFullName(name,ref len,path)!=0)continue;
                    string dir=path.ToString();
                    if(HasRuntime(dir) && NativeModel.AddDllDirectory(dir)!=IntPtr.Zero)return true;
                }
            } finally {Marshal.FreeHGlobal(memory);}
            return false;
        }

        static readonly object gate=new object();
        static volatile bool ready;
        internal static bool Ready {get{return ready;}}
        internal static string DirectoryPath {get;private set;}
        internal static string Problem="请检查离线组件是否完整。";
        internal static void Prepare(string dir) {
            lock(gate) {
                if(ready)return;
                var known=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using(var list=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("RuntimeHashes")))
                using(var sha=SHA256.Create()) {
                    string line;
                    while((line=list.ReadLine())!=null) {
                        if(line.Length==0)continue;
                        string file=line.Substring(66);
                        known.Add(file);
                        string path=Path.Combine(dir,file);
                        if(!File.Exists(path) || (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                            throw new FileNotFoundException("Missing runtime component",file);
                        using(var stream=File.OpenRead(path)) {
                            string digest=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
                            if(!String.Equals(digest,line.Substring(0,64),StringComparison.OrdinalIgnoreCase))
                                throw new InvalidDataException("Runtime integrity check failed");
                        }
                    }
                }
                foreach(string file in Directory.EnumerateFiles(dir,"*.dll")) {
                    if(!known.Contains(Path.GetFileName(file))) {
                        Problem="组件目录含有未知的动态库，请解压到新的空文件夹。";
                        throw new InvalidDataException("Unknown runtime library");
                    }
                }
                if(!NativeModel.SetDefaultDllDirectories(0x800|0x400) || NativeModel.AddDllDirectory(dir)==IntPtr.Zero)
                    throw new DllNotFoundException();
                if(!UseDesktopRuntime()) {
                    Problem="需要 Microsoft Visual C++ 2015–2022 或更新的 x64 运行库。";
                    throw new DllNotFoundException();
                }
                DirectoryPath=Path.GetFullPath(dir);
                Environment.CurrentDirectory=DirectoryPath;
                ready=true;
            }
        }
    }
}
