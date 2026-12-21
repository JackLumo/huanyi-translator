using System;
using System.IO;
using System.Reflection;

namespace HuanYi {
    internal static class StartupTests {
        // Exercise the shell link format in an isolated directory. These
        // checks never write a real startup item or run a shortcut.
        internal static void Run(Action<bool,string> check) {
            string dir=Path.Combine(Path.GetTempPath(),"HuanYi startup "+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string link=Path.Combine(dir,"划词翻译.lnk");
            string status=Path.Combine(dir,"运行状态.ini");
            try {
                string exe=Assembly.GetExecutingAssembly().Location;
                var current=new LoginStartup(dir,exe);
                var other=new LoginStartup(dir,Path.Combine(dir,"Other.exe"));
                check(!current.Enabled && !File.Exists(link),"no implicit startup");
                check(current.Set(false) && !File.Exists(link),"no-op disable");
                check(!other.Set(true) && !File.Exists(link),"missing executable");
                check(current.Set(true) && current.Enabled,"enable at login");
                check(current.Set(true) && Directory.GetFiles(dir).Length==1,"one shortcut");
                check(!other.Enabled && !other.Set(false) && current.Enabled,"leave unrelated shortcut intact");
                check(!other.Set(true) && current.Enabled,"refuse shortcut replacement");
                check(current.Set(false) && !current.Enabled && !File.Exists(link),"disable at login");
                var first=new RunState(dir);
                first.Record(RunState.Status.Running);
                first.Record(RunState.Status.UserExit);
                first.Record(RunState.Status.Closed);
                string[] rows=File.ReadAllLines(status);
                check(rows.Length==1 && rows[0].EndsWith(" UserExit"),"explicit quit");
                var second=new RunState(dir);
                second.Record(RunState.Status.Running);
                var third=new RunState(dir);
                third.Record(RunState.Status.Running);
                third.Record(RunState.Status.UiFailure);
                rows=File.ReadAllLines(status);
                check(rows.Length==2 && rows[0].EndsWith(" Running") && rows[1].EndsWith(" UiFailure"),
                    "preserve unfinished session without arbitrary user data");
                var fourth=new RunState(dir);
                fourth.Record(RunState.Status.Running);
                fourth.Record(RunState.Status.SessionEnd);
                rows=File.ReadAllLines(status);
                check(rows.Length==2 && rows[0].EndsWith(" UiFailure") && rows[1].EndsWith(" SessionEnd"),
                    "bounded local exit state");
                File.WriteAllText(status,"unrelated");
                new RunState(dir).Record(RunState.Status.Running);
                check(File.ReadAllText(status)=="unrelated","skip unrelated files");
            }finally{
                if(File.Exists(link))File.Delete(link);
                if(File.Exists(status))File.Delete(status);
                Directory.Delete(dir,false);
            }
        }
    }
}
