using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Pixel = System.Drawing.Point;
using Box = System.Drawing.Rectangle;

namespace HuanYi {
    internal enum CaptureMode { Screenshot, Ocr, Translate }

    internal static class CaptureCommand {
        internal static readonly CaptureMode[] All={CaptureMode.Screenshot,CaptureMode.Ocr,CaptureMode.Translate};
        internal static char Key(CaptureMode mode) {
            switch(mode) {
                case CaptureMode.Screenshot:return 'A';
                case CaptureMode.Ocr:return 'Q';
                case CaptureMode.Translate:return 'Z';
                default:throw new ArgumentOutOfRangeException("mode");
            }
        }
        internal static string Title(CaptureMode mode) {
            return mode==CaptureMode.Screenshot?"截图标注":mode==CaptureMode.Ocr?"截图 OCR":"截图翻译";
        }
        internal static string Shortcut(CaptureMode mode){return "Alt + "+Key(mode);}
    }

    internal sealed class CaptureKeys : IDisposable {
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr window,int id);
        readonly HwndSource host;
        readonly Action<CaptureMode> start;
        readonly HashSet<CaptureMode> registered=new HashSet<CaptureMode>();
        internal bool Available(CaptureMode mode){return registered.Contains(mode);}

        internal CaptureKeys(Action<CaptureMode> callback) {
            start=callback;
            var args=new HwndSourceParameters("HuanYi.ScreenCommands");
            args.ParentWindow=new IntPtr(-3);
            args.WindowStyle=0;
            args.Width=args.Height=0;
            host=new HwndSource(args);
            host.AddHook(Message);
            Retry();
        }
        internal void Retry() {
            const uint altNoRepeat=0x4001;
            foreach(CaptureMode mode in CaptureCommand.All) {
                if(!Available(mode) && RegisterHotKey(host.Handle,(int)mode+1,altNoRepeat,CaptureCommand.Key(mode)))
                    registered.Add(mode);
            }
        }

        IntPtr Message(IntPtr window,int message,IntPtr id,IntPtr data,ref bool handled) {
            if(message==0x312) {
                var mode=(CaptureMode)(id.ToInt32()-1);
                if(!Available(mode))return IntPtr.Zero;
                handled=true;
                host.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>start(mode)));
            }
            return IntPtr.Zero;
        }

        public void Dispose() {
            foreach(var mode in registered)UnregisterHotKey(host.Handle,(int)mode+1);
            registered.Clear();
            host.RemoveHook(Message);
            host.Dispose();
        }
    }

    // Each monitor gets a translucent, non-activating input surface. There is
    // no full-desktop snapshot. The user chooses the rectangle before capture.
    internal sealed class RegionPicker : IDisposable {
        readonly List<Shade> views=new List<Shade>();
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Input);
        readonly Action<Box> complete;
        readonly IntPtr foreground;
        Pixel start,last;
        bool pressed,ended;
        DateTime deadline;

        internal RegionPicker(CaptureMode command,Action<Box> complete) {
            this.complete=complete;
            mode=command;
            foreground=NativeWin.GetForegroundWindow();
        }
        internal static Box Between(Pixel a,Pixel b) {
            return Box.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
        }
        internal void Open() {
            deadline=DateTime.UtcNow.AddMinutes(2);
            foreach(var screen in Forms.Screen.AllScreens) {
                var view=new Shade(this,screen.Bounds,mode);
                views.Add(view);
                view.Open();
            }
            timer.Interval=TimeSpan.FromMilliseconds(20);
            timer.Tick+=Check;
            timer.Start();
        }
        void Check(object sender,EventArgs args) {
            if(ended)return;
            if((NativeWin.GetAsyncKeyState(27)&0x8000)!=0 || DateTime.UtcNow>=deadline ||
                foreground!=IntPtr.Zero && NativeWin.GetForegroundWindow()!=foreground) {
                End(Box.Empty);return;
            }
            if(pressed) {
                Pixel p;
                if(!NativeWin.GetCursorPos(out p)){End(Box.Empty);return;}
                if((NativeWin.GetAsyncKeyState(1)&0x8000)==0){End(Between(start,p));return;}
                if(p!=last)Move(p);
            }
        }
        void Drag(){
            if(ended || !pressed)return;
            Pixel p;
            if(NativeWin.GetCursorPos(out p) && p!=last)Move(p);
        }
        void Down(Shade shade) {
            if(ended || pressed || !NativeWin.GetCursorPos(out start))return;
            pressed=true;
            if(!shade.CaptureMouse()){End(Box.Empty);return;}
            Move(start);
        }
        void Move(Pixel p) {
            last=p;
            var box=Between(start,p);
            foreach(var view in views)view.DrawBox(box,p,mode);
        }
        void Up() {
            if(!pressed || ended)return;
            Pixel p;
            End(NativeWin.GetCursorPos(out p)?Between(start,p):Box.Empty);
        }
        void End(Box area) {
            if(ended)return;
            Dispose();
            complete(area);
        }
        public void Dispose() {
            if(ended)return;
            ended=true;
            pressed=false;
            timer.Stop();
            timer.Tick-=Check;
            foreach(var view in views) {
                if(view.IsMouseCaptured)view.ReleaseMouseCapture();
                view.Close();
            }
            views.Clear();
        }

        readonly CaptureMode mode;
        // Four rectangles avoid recomputing a full-screen geometry exclusion
        // and relaying out the border on each mouse move.
        sealed class SelectionMask:FrameworkElement {
            readonly Brush dim=Popup.ColorOf("#6020313A");
            readonly Pen edge=new Pen(Popup.ColorOf("#44E4C0"),2);
            Rect selection=Rect.Empty;
            internal SelectionMask(){IsHitTestVisible=false;edge.Freeze();}
            internal void Change(Rect value){
                if(selection==value)return;
                selection=value;InvalidateVisual();
            }
            protected override void OnRender(DrawingContext dc) {
                var r=selection;
                double w=ActualWidth,h=ActualHeight;
                if(r.IsEmpty){dc.DrawRectangle(dim,null,new Rect(0,0,w,h));return;}
                if(r.Y>0)dc.DrawRectangle(dim,null,new Rect(0,0,w,r.Y));
                if(r.Bottom<h)dc.DrawRectangle(dim,null,new Rect(0,r.Bottom,w,h-r.Bottom));
                if(r.X>0)dc.DrawRectangle(dim,null,new Rect(0,r.Y,r.X,r.Height));
                if(r.Right<w)dc.DrawRectangle(dim,null,new Rect(r.Right,r.Y,w-r.Right,r.Height));
                dc.DrawRectangle(null,edge,r);
            }
        }
        sealed class Shade : Window {
            readonly Canvas canvas=new Canvas();
            readonly SelectionMask mask=new SelectionMask();
            readonly TranslateTransform labelPosition=new TranslateTransform();
            readonly Border banner;
            readonly TextBlock hint;
            readonly Box bounds;
            readonly RegionPicker owner;
            readonly string instruction;

            internal Shade(RegionPicker owner,Box screen,CaptureMode command) {
                this.owner=owner;
                bounds=screen;
                Title=CaptureCommand.Title(command);
                instruction=Title+(command==CaptureMode.Screenshot?"    拖动框选区域，松开后标注":"    拖动框选文字")+"    ·    Esc 或右键取消";
                WindowStyle=WindowStyle.None;
                ResizeMode=ResizeMode.NoResize;
                ShowActivated=false;
                ShowInTaskbar=false;
                Topmost=true;
                AllowsTransparency=true;
                Background=Popup.ColorOf("#01000000");
                WindowStartupLocation=WindowStartupLocation.Manual;
                Left=-32000;Top=-32000;Width=1;Height=1;
                Cursor=Cursors.Cross;
                FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI");
                canvas.ClipToBounds=true;
                Content=canvas;
                canvas.Children.Add(mask);
                hint=Popup.Txt(instruction,14,Brushes.White,FontWeights.Medium);
                banner=new Border{Background=Popup.Header(),Padding=new Thickness(18,10,18,10),
                    CornerRadius=new CornerRadius(10),Child=hint,IsHitTestVisible=false,RenderTransform=labelPosition};
                canvas.Children.Add(banner);
                SourceInitialized+=delegate {
                    var handle=new WindowInteropHelper(this).Handle;
                    NativeWin.SetWindowLong(handle,-20,NativeWin.GetWindowLong(handle,-20)|0x08000000|0x80);
                    HwndSource.FromHwnd(handle).AddHook(WindowMessage);
                };
                SizeChanged+=delegate {
                    mask.Width=ActualWidth;mask.Height=ActualHeight;
                    if(owner.pressed)DrawBox(Between(owner.start,owner.last),owner.last,command);
                    else Reset();
                };
                MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){e.Handled=true;owner.Down(this);};
                MouseMove+=delegate{if(IsMouseCaptured)owner.Drag();};
                MouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs e){e.Handled=true;owner.Up();};
                MouseRightButtonDown+=delegate(object s,MouseButtonEventArgs e){e.Handled=true;owner.End(Box.Empty);};
            }
            static IntPtr WindowMessage(IntPtr handle,int message,IntPtr w,IntPtr l,ref bool handled) {
                if(message==0x21){handled=true;return new IntPtr(3);}
                return IntPtr.Zero;
            }
            internal void Open() {
                Show();
                var handle=new WindowInteropHelper(this).Handle;
                if(!NativeWin.SetWindowPos(handle,new IntPtr(-1),bounds.X,bounds.Y,bounds.Width,bounds.Height,0x50))
                    throw new InvalidOperationException("Region overlay failed");
                UpdateLayout();
                Reset();
            }
            void Reset() {
                mask.Width=ActualWidth;mask.Height=ActualHeight;mask.Change(Rect.Empty);
                banner.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
                labelPosition.X=Math.Max(0,(ActualWidth-banner.DesiredSize.Width)/2);
                labelPosition.Y=Math.Min(38,ActualHeight/6);
            }
            internal void DrawBox(Box box,Pixel p,CaptureMode command) {
                var inside=Box.Intersect(bounds,box);
                double dx=ActualWidth/bounds.Width,dy=ActualHeight/bounds.Height;
                if(inside.Width>0 && inside.Height>0) {
                    var selected=new Rect((inside.X-bounds.X)*dx,(inside.Y-bounds.Y)*dy,inside.Width*dx,inside.Height*dy);
                    mask.Change(selected);
                }else mask.Change(Rect.Empty);
                banner.Visibility=bounds.Contains(p)?Visibility.Visible:Visibility.Hidden;
                if(!bounds.Contains(p))return;
                string text=CaptureCommand.Title(command)+"    "+box.Width+" × "+box.Height+"    ·    松开确认";
                if(hint.Text!=text)hint.Text=text;
                double x=(p.X-bounds.X)*dx,y=(p.Y-bounds.Y)*dy;
                double w=banner.DesiredSize.Width,h=banner.DesiredSize.Height;
                labelPosition.X=Math.Max(0,Math.Min(ActualWidth-w-6,x+14));
                labelPosition.Y=y+h+22<ActualHeight?y+14:Math.Max(0,y-h-14);
            }
        }
    }
}
