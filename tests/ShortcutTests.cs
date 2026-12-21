using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HuanYi {
    internal static class ShortcutTests {
        internal static void Run(Action<bool,string> check) {
            var defaults=ShortcutFile.Defaults();
            check(String.Join("|",defaults.Select(k=>k.ToString()))=="Alt + A|Alt + Q|Alt + Z","default shortcuts");
            CaptureShortcut candidate;
            foreach(var invalid in new[]{"A","Shift+A","Ctrl+Alt","Ctrl+Ctrl+A","Alt+F4","Alt+F12","Alt+","Alt+Q+Z","Ctrl+汉","Win+A"}) {
                check(!CaptureShortcut.TryParse(invalid,out candidate),"reject invalid shortcut "+invalid);
            }
            check(CaptureShortcut.TryParse(" ctrl+ALT + shift+f11 ",out candidate) &&
                candidate.ToString()=="Ctrl + Alt + Shift + F11","modifier order and casing");
            var keys=CaptureShortcut.Keys().ToArray();
            check(keys.Length==47 && keys.Distinct().Count()==47,"unambiguous main keys");
            check(keys.All(k=>{
                CaptureShortcut decoded;
                var encoded=new CaptureShortcut(6,k);
                return CaptureShortcut.TryParse(encoded.ToString(),out decoded) && decoded.Equals(encoded);
            }),"modifier and key round trip");
            string dir=Path.Combine(Path.GetTempPath(),"HuanYi-keys-"+Guid.NewGuid().ToString("N"));
            string path=Path.Combine(dir,"快捷键.ini");
            var file=new ShortcutFile(dir);
            var registrations=new Dictionary<int,CaptureShortcut>();
            bool writable=true,occupied=true;
            var testKey=new CaptureShortcut(6,'8');
            Func<int,CaptureShortcut,bool> reserve=(id,key)=>{
                if(occupied && key.Equals(testKey) || registrations.ContainsValue(key))return false;
                registrations.Add(id,key);return true;
            };
            Action<int> release=id=>{if(!registrations.Remove(id))throw new InvalidOperationException("unknown registration");};
            var mode=CaptureMode.Ocr;
            try {
                check(!file.Save(defaults),"unwritable location");
                Directory.CreateDirectory(dir);
                check(file.Load().SequenceEqual(defaults),"no file uses defaults");
                using(var hotkeys=new CaptureKeys(file.Load(),reserve,release,values=>writable && file.Save(values))) {
                    check(registrations.Count==3,"register defaults");
                    check(hotkeys.Change(mode,defaults[2])!=null && hotkeys.Get(mode).Equals(defaults[1]),"internal conflict");
                    check(hotkeys.Change(mode,testKey)!=null && registrations.ContainsValue(defaults[1]),"external conflict keeps old key");
                    check(!File.Exists(path),"conflict does not persist");
                    occupied=false;writable=false;
                    check(hotkeys.Change(mode,testKey)!=null && registrations.Count==3 &&
                        !registrations.ContainsValue(testKey) && registrations.ContainsValue(defaults[1]),"failed save rolls back");
                    writable=true;
                    check(hotkeys.Change(mode,testKey)==null && !registrations.ContainsValue(defaults[1]) &&
                        registrations.ContainsValue(testKey) && hotkeys.Available(mode),"rebind releases old reservation");
                    check(hotkeys.Change(mode,testKey)==null && registrations.Count==3,"idempotent rebind");
                    check(hotkeys.Change(mode,default(CaptureShortcut))!=null,"invalid key rejected");
                }
                check(registrations.Count==0,"shutdown releases all keys");
                occupied=true;
                using(var restarted=new CaptureKeys(file.Load(),reserve,release,file.Save)) {
                    check(restarted.Get(mode).Equals(testKey) && !restarted.Available(mode),"restart retains occupied custom shortcut");
                    check(restarted.Change(mode,testKey)!=null,"saving the same occupied chord is not a success");
                    occupied=false;restarted.Retry();
                    check(restarted.Available(mode) && registrations.ContainsValue(testKey),"retry freed custom chord");
                    check(restarted.Change(mode,defaults[1])==null && file.Load().SequenceEqual(defaults),"restore default and replace file");
                    for(int n=0;n<20;n++) {
                        if(restarted.Change(mode,n%2==0?testKey:defaults[1])!=null)throw new InvalidOperationException("rebind");
                    }
                    check(registrations.Count==3 && file.Load().SequenceEqual(defaults),"repeated edits release temporary ids");
                }
                File.WriteAllText(path,"Screenshot=Alt+Q\nOcr=Alt+Q\nTranslate=Ctrl+Shift+P");
                check(file.Load().SequenceEqual(defaults),"duplicate settings recover");
                File.WriteAllText(path,new string('x',513));
                check(file.Load().SequenceEqual(defaults),"oversized settings recover");
                var trial=new Trial();
                trial.SetKeys(defaults,m=>m!=mode);
                bool changed=false;
                trial.ChangeKey=(m,key)=>{changed=m==mode && key.Equals(testKey);return "occupied";};
                trial.BeginEdit(mode);trial.PreviewShortcut(defaults[0]);trial.SaveKey();
                check(!changed && trial.Editing,"dialog rejects duplicate");
                trial.PreviewShortcut(testKey);trial.SaveKey();
                check(changed && trial.Editing,"dialog stays open on failure");
                trial.ChangeKey=(m,key)=>null;
                trial.SaveKey();check(!trial.Editing,"dialog closes after success");
                trial.BeginEdit(mode);trial.EndEdit();check(!trial.Editing,"cancel editing");
                trial.Close();
            } finally {
                if(File.Exists(path))File.Delete(path);
                if(Directory.Exists(dir))Directory.Delete(dir,false);
            }
        }
    }
}
