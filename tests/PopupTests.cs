using System;
using System.ComponentModel;

namespace HuanYi {
    internal static class PopupTests {
        sealed class Probe : Popup {
            internal Probe():base(new Preferences()){}
            internal bool WouldClose(){
                var args=new CancelEventArgs();
                OnClosing(args);
                return !args.Cancel;
            }
        }
        internal static void Run(Action<bool,string> check){
            // Check the native close path without displaying a real window.
            var window=new Probe();
            Action hide=window.Clear;
            window.Dismiss+=hide;
            check(!window.WouldClose(),"dismiss leaves the shared popup reusable");
            check(!window.WouldClose(),"repeated dismiss is safe");
            window.Dismiss-=hide;
            check(window.WouldClose(),"explicit app quit can release the popup");
            window.Close();
        }
    }
}
