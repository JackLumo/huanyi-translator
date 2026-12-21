using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace HuanYi {
    // At most two status lines. Never write error messages, stack traces,
    // program titles, paths, selections, screenshots or model input.
    internal sealed class RunState {
        internal enum Status { Running, UserExit, SessionEnd, StartupFailure, UiFailure, BackgroundFailure, Closed }
        readonly string path;
        readonly object gate=new object();
        string previous;
        bool ended;
        internal RunState(string folder) {
            path=Path.Combine(folder,"运行状态.ini");
        }
        static bool Valid(string row) {
            int pos=row.IndexOf(' ');
            DateTime value;
            return pos==20 && DateTime.TryParseExact(row.Substring(0,pos),"yyyy-MM-ddTHH:mm:ssZ",
                CultureInfo.InvariantCulture,DateTimeStyles.None,out value) &&
                Array.IndexOf(Enum.GetNames(typeof(Status)),row.Substring(pos+1))>=0;
        }
        internal void Record(Status status) {
            lock(gate){
                if(ended)return;
                try {
                    if(File.Exists(path)){
                        var info=new FileInfo(path);
                        if((info.Attributes&FileAttributes.ReparsePoint)!=0 || info.Length>160)return;
                        if(previous==null){
                            string[] lines=File.ReadAllLines(path,Encoding.ASCII);
                            if(lines.Length>2 || Array.Exists(lines,line=>!Valid(line)))return;
                            if(lines.Length>0)previous=lines[lines.Length-1]+"\n";
                        }
                    }
                    if(previous==null)previous="";
                    string row=DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ",CultureInfo.InvariantCulture)+" "+status;
                    File.WriteAllText(path,previous+row+"\n",Encoding.ASCII);
                    ended=status!=Status.Running;
                }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
            }
        }
    }
}
