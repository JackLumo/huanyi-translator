using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("划词翻译 · 便携启动器")]
[assembly: AssemblyVersion("1.9.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace HuanYi {
    // A self-contained offline distribution. Payload entries are raw bytes in
    // manifest order. The only program ever started is the verified HuanYi.exe.
    internal static class Launcher {
        sealed class Entry {
            internal string Name,Hash;
            internal long Length;
        }
        static readonly Assembly Self=Assembly.GetExecutingAssembly();
        static List<Entry> Manifest() {
            var entries=new List<Entry>();
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using(var reader=new StreamReader(Self.GetManifestResourceStream("Payload"),Encoding.UTF8)) {
                string line;
                while((line=reader.ReadLine())!=null) {
                    string[] f=line.Split('\t');
                    if(f.Length!=3 || f[0].Length!=64 || !names.Add(f[2]) ||
                        Path.IsPathRooted(f[2]) || f[2].IndexOfAny(new[]{'\\',':'})>=0)throw new InvalidDataException();
                    foreach(string part in f[2].Split('/'))
                        if(part=="" || part=="." || part==".." || part.EndsWith(".") || part.EndsWith(" "))
                            throw new InvalidDataException();
                    long length=long.Parse(f[1],CultureInfo.InvariantCulture);
                    if(length<=0)throw new InvalidDataException();
                    entries.Add(new Entry{Hash=f[0],Length=length,Name=f[2]});
                }
            }
            if(!names.Contains("HuanYi.exe"))throw new InvalidDataException();
            return entries;
        }
        static string Hex(byte[] bytes){return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();}
        static void EnsureFolder(string path) {
            var info=Directory.CreateDirectory(path);
            if((info.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
        }
        static void Unpack(List<Entry> entries,string stage) {
            long total=0;
            foreach(var entry in entries)total=checked(total+entry.Length);
            using(var src=File.OpenRead(Self.Location)) {
                if(total>=src.Length)throw new InvalidDataException();
                src.Seek(-total,SeekOrigin.End);
                byte[] buf=new byte[1024*1024];
                foreach(var entry in entries) {
                    Stream output=Stream.Null;
                    if(stage!=null) {
                        string file=Path.Combine(stage,entry.Name.Replace('/',Path.DirectorySeparatorChar));
                        EnsureFolder(Path.GetDirectoryName(file));
                        output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                    }
                    using(output)
                    using(var hash=SHA256.Create()) {
                        long left=entry.Length;
                        while(left>0) {
                            int n=src.Read(buf,0,(int)Math.Min(left,buf.Length));
                            if(n<=0)throw new EndOfStreamException();
                            hash.TransformBlock(buf,0,n,null,0);
                            output.Write(buf,0,n);
                            left-=n;
                        }
                        hash.TransformFinalBlock(buf,0,0);
                        if(Hex(hash.Hash)!=entry.Hash)throw new InvalidDataException();
                    }
                }
            }
        }
        static void Install(List<Entry> entries,string target,bool interactive) {
            string root=Path.GetDirectoryName(target);
            EnsureFolder(root);
            string stage=Path.Combine(root,".unpack-"+Guid.NewGuid().ToString("N"));
            EnsureFolder(stage);
            Form progress=null;
            try {
                if(interactive) {
                    progress=new Form {Text="划词翻译",StartPosition=FormStartPosition.CenterScreen,
                        FormBorderStyle=FormBorderStyle.FixedDialog,ControlBox=false,Width=380,Height=104};
                    progress.Controls.Add(new Label {Text="正在本机校验并解压离线组件，首次启动需要一些时间。",
                        Dock=DockStyle.Fill,TextAlign=System.Drawing.ContentAlignment.MiddleCenter});
                    progress.Controls.Add(new ProgressBar{Dock=DockStyle.Bottom,Style=ProgressBarStyle.Marquee,Height=5});
                    Exception error=null;
                    using(var worker=new System.ComponentModel.BackgroundWorker()) {
                        worker.DoWork+=delegate{Unpack(entries,stage);};
                        worker.RunWorkerCompleted+=(sender,e)=>{error=e.Error;progress.Close();};
                        progress.Shown+=delegate{worker.RunWorkerAsync();};
                        progress.ShowDialog();
                    }
                    if(error!=null)throw new InvalidDataException("Unpack failed",error);
                }
                else Unpack(entries,stage);
                Directory.Move(stage,target);
            } finally {
                if(progress!=null)progress.Dispose();
                // Only remove files this unpack attempt created in its random
                // staging folder. Never recursively remove a user directory.
                if(Directory.Exists(stage))try {
                    foreach(var entry in entries) {
                        string path=Path.Combine(stage,entry.Name);
                        if(File.Exists(path))File.Delete(path);
                    }
                    foreach(var dir in Directory.GetDirectories(stage))Directory.Delete(dir,false);
                    Directory.Delete(stage,false);
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
        static void Start(List<Entry> entries,string folder) {
            EnsureFolder(folder);
            EnsureFolder(Path.Combine(folder,"离线组件"));
            var app=entries.Find(item=>item.Name=="HuanYi.exe");
            string path=Path.Combine(folder,app.Name);
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0 ||
                Directory.GetFiles(folder,"*.dll").Length!=0 || File.Exists(path+".config"))throw new IOException();
            using(var file=File.OpenRead(path))
            using(var sha=SHA256.Create()) {
                if(file.Length!=app.Length || Hex(sha.ComputeHash(file))!=app.Hash)throw new InvalidDataException();
                using(Process.Start(new ProcessStartInfo(path){WorkingDirectory=folder,UseShellExecute=false})){}
            }
        }
        [STAThread] static int Main(string[] args) {
            try {
                var entries=Manifest();
                if(args.Length==1 && args[0]=="--verify"){Unpack(entries,null);return 0;}
                if(args.Length==2 && args[0]=="--extract-only") {
                    string target=Path.GetFullPath(args[1]);
                    if(Directory.Exists(target) || File.Exists(target))return 3;
                    Install(entries,target,false);
                    return 0;
                }
                if(args.Length!=0)return 2;
                var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if(String.IsNullOrEmpty(local))throw new IOException();
                string root=Path.Combine(local,"HuanYi");
                string folder=Path.Combine(root,Self.GetName().Version.ToString(3));
                EnsureFolder(root);
                if(!Directory.Exists(folder))Install(entries,folder,true);
                Start(entries,folder);
                return 0;
            }catch {
                if(args.Length==0)MessageBox.Show("离线程序启动失败。请核对 SHA-256 和磁盘空间。已有目录不会被覆盖，可将完整 ZIP 解压到新文件夹后运行。",
                    "划词翻译",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return 1;
            }
        }
    }
}
