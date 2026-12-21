using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Point=System.Drawing.Point;

[assembly: System.Reflection.AssemblyTitle("划词翻译")]
[assembly: System.Reflection.AssemblyDescription("本机离线划词翻译")]
[assembly: System.Reflection.AssemblyVersion("1.9.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace HuanYi {
    // Hook runs on a separate message pump and forwards only mouse button events.
    internal sealed class Buttons : IDisposable {
        [StructLayout(LayoutKind.Sequential)]
        struct MouseData {public Point pt; public uint data,flags,time; public UIntPtr extra;}
        delegate IntPtr Callback(int code,IntPtr wp,IntPtr lp);
        [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int id,Callback fn,IntPtr module,uint thread);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr wp,IntPtr lp);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        Callback handler;
        IntPtr hook;
        Dispatcher pump;
        Thread thread;
        bool held;
        uint changed;
        readonly Dispatcher uiThread;
        readonly Action<int,Point,uint> received;
        // Input hooks can be delayed or silently removed by Windows. Reconcile
        // left-button transitions on the same message pump, without reading keys.
        void Send(int msg,Point point,uint time) {
            if(msg==0x201 || msg==0x202) {
                bool down=msg==0x201;
                if(held==down)return;
                held=down;changed=(uint)Environment.TickCount;
            }
            if(!uiThread.HasShutdownStarted)
                uiThread.BeginInvoke(DispatcherPriority.Input,new Action(delegate{received(msg,point,time);}));
        }
        void CheckButton(object sender,EventArgs args) {
            uint now=(uint)Environment.TickCount;
            if(unchecked(now-changed)<28)return;
            bool pressed=(NativeWin.GetAsyncKeyState(1)&0x8000)!=0;
            if(pressed==held)return;
            Point cursor;
            if(NativeWin.GetCursorPos(out cursor))Send(pressed?0x201:0x202,cursor,now);
        }
        internal Buttons(Dispatcher ui,Action<int,Point,uint> call) {
            uiThread=ui;received=call;
            var ready=new ManualResetEvent(false);
            handler=delegate(int code,IntPtr wp,IntPtr lp) {
                int msg=(int)wp;
                if(code>=0 && (msg==0x201 || msg==0x202 || msg==0x204 || msg==0x207)) {
                    try {
                        MouseData data=(MouseData)Marshal.PtrToStructure(lp,typeof(MouseData));
                        Send(msg,data.pt,data.time);
                    } catch{}
                }
                return CallNextHookEx(IntPtr.Zero,code,wp,lp);
            };
            thread=new Thread(new ThreadStart(delegate{
                pump=Dispatcher.CurrentDispatcher;
                hook=SetWindowsHookEx(14,handler,GetModuleHandle(null),0);
                var sample=new DispatcherTimer(DispatcherPriority.Background,pump);
                sample.Interval=TimeSpan.FromMilliseconds(24);
                sample.Tick+=CheckButton;
                sample.Start();
                ready.Set();
                try { Dispatcher.Run(); }
                finally { sample.Stop();if(hook!=IntPtr.Zero)UnhookWindowsHookEx(hook); }
            }));
            thread.Name="Mouse buttons";thread.IsBackground=true;thread.SetApartmentState(ApartmentState.STA);
            thread.Start(); ready.WaitOne();ready.Dispose();
        }
        public void Dispose() {
            if(pump!=null && !pump.HasShutdownStarted)pump.BeginInvokeShutdown(DispatcherPriority.Send);
            thread.Join(500);
        }
    }

    internal sealed class Worker : IDisposable {
        readonly AutoResetEvent wake=new AutoResetEvent(false);
        readonly object gate=new object();
        readonly Thread thread;
        internal volatile bool Ready, Failed;
        volatile bool exit, unload;
        class Job {
            internal string input;
            internal Func<bool> stale;
            internal Action<string,bool> output;
            internal Action<MixedText> details;
        }
        Job latest;
        internal Worker() {
            thread=new Thread(Loop){IsBackground=true,Name="Offline translation",Priority=ThreadPriority.BelowNormal};
            thread.Start();
        }
        internal void Queue(string input,Func<bool> stale,Action<string,bool> output,Action<MixedText> details=null) {
            lock(gate)latest=new Job {input=input,stale=stale,output=output,details=details};
            wake.Set();
        }
        internal void Release() {lock(gate){latest=null;unload=true;}wake.Set();}
        void Loop() {
            Translator engine=null;
            try {
                string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"离线组件");
                try { Translator.Setup(dir); }
                catch { Failed=true; }
                bool first=true;
                while(!exit) {
                    bool timedOut=!first && !wake.WaitOne(180000);
                    bool prewarm=first;
                    first=false;
                    Job job;
                    bool free;
                    lock(gate) {job=latest;latest=null;free=unload;unload=false;}
                    if((free||timedOut) && engine!=null) {
                        Ready=false;engine.Dispose();engine=null;
                    }
                    if(exit)break;
                    if((job==null && (!prewarm||free)) || (job!=null && job.stale())) continue;
                    try {
                        if(Failed)throw new InvalidOperationException();
                        if(engine==null)engine=new Translator();
                        if(job==null) {
                            engine.Translate("Good morning.",()=>exit||unload,null);
                            Ready=true;
                            continue;
                        }
                        if(job.stale())continue;
                        MixedText mixed=null;
                        string answer=engine.TranslateDetailed(job.input,()=>exit||job.stale(),delegate(string partial) {
                            if(!job.stale() && !String.IsNullOrWhiteSpace(partial))job.output(partial,false);
                        },value=>mixed=value);
                        Ready=true;
                        if(!job.stale()) {
                            if(String.IsNullOrWhiteSpace(answer))answer="未能识别这段文字，请换一段试试。";
                            else if(mixed==null && String.Equals(answer.Trim(),job.input.Trim(),StringComparison.OrdinalIgnoreCase))
                                answer="未找到合适的中文译文，可能是人名、缩写或无意义的字符。";
                            job.output(answer,true);
                            if(mixed!=null && job.details!=null && !job.stale())job.details(mixed);
                        }
                    } catch(OperationCanceledException) {} catch {
                        Ready=false;
                        if(engine!=null){engine.Dispose();engine=null;}
                        if(job!=null && !job.stale())job.output("离线引擎暂时不可用。"+RuntimeFiles.Problem,true);
                    }
                }
            } finally { if(engine!=null)engine.Dispose(); }
        }
        public void Dispose(){exit=true;wake.Set();thread.Join(1600);}
    }

    internal sealed class App : Application {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int RegisterApplicationRestart(string arguments,uint flags);
        [DllImport("kernel32.dll",ExactSpelling=true)]
        static extern int UnregisterApplicationRestart();
        readonly LoginStartup login=new LoginStartup();
        readonly DispatcherTimer health=new DispatcherTimer(DispatcherPriority.ApplicationIdle);
        Forms.ToolStripMenuItem automatic;
        bool canRecover;
        Preferences prefs;
        Popup popup;
        Forms.NotifyIcon tray;
        Forms.ToolStripMenuItem pause,ocr,diagnostic;
        Forms.ContextMenuStrip menu;
        Trial trial;
        Worker worker;
        Buttons buttons;
        readonly ShortcutFile shortcuts=new ShortcutFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"离线组件"));
        CaptureKeys captureKeys;
        RegionPicker picker;
        ScreenshotEditor editor;
        CapturePreview capturePreview;
        ImageClipboard imageClipboard;
        readonly Forms.ToolStripItem[] actions=new Forms.ToolStripItem[3];
        uint ignoreButtonsThrough;
        bool suppressRelease;
        int regionReads;
        Gesture lastExtraction;
        volatile int version;
        volatile bool quitting;
        bool paused,picking,twice;
        Point down,last;
        uint lastTime;
        IntPtr origin,active;
        IntPtr parent,activeParent;
        DragPreview preview;
        bool startedOnText;
        long hintExpires;
        long lastDownTick;
        int reads;
        readonly Icon icon=Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        readonly EventWaitHandle recall;
        RegisteredWaitHandle waiter;
        static readonly RunState state=new RunState(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"离线组件"));
        bool started;
        RunState.Status exitStatus=RunState.Status.Closed;

        [STAThread] public static void Main(string[] args) {
            bool created;
            using(var one=new Mutex(true,@"Local\OfflineSelection.HuanYi.a1492870",out created))
            using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\OfflineSelection.HuanYi.a1492870.show")) {
                if(!created){
                    if(args.Length==0 || args[0]=="--try")show.Set();
                    return;
                }
                state.Record(RunState.Status.Running);
                AppDomain.CurrentDomain.UnhandledException+=delegate{
                    state.Record(RunState.Status.BackgroundFailure);
                };
                App app=null;
                try {app=new App(show);app.Run();}
                catch {
                    bool ready=app!=null && app.started;
                    state.Record(ready?RunState.Status.UiFailure:RunState.Status.StartupFailure);
                    MessageBox.Show(ready?"划词翻译遇到意外错误，请重新打开程序。":
                        "启动失败。请将划词翻译和离线组件放在同一文件夹内，再重新打开。",
                        "划词翻译",MessageBoxButton.OK,MessageBoxImage.Warning);
                }
                finally {one.ReleaseMutex();}
            }
        }
        internal App(EventWaitHandle evt) {recall=evt;ShutdownMode=ShutdownMode.OnExplicitShutdown;}
        protected override void OnStartup(StartupEventArgs e) {
            base.OnStartup(e);
            prefs=new Preferences();popup=new Popup(prefs);popup.Dismiss+=Cancel;
            popup.TranslateExtraction+=TranslateExtraction;
            worker=new Worker();
            menu=new Forms.ContextMenuStrip();
            menu.Font=new Font("Microsoft YaHei UI",9.5f);
            menu.ShowImageMargin=true;
            var title=new Forms.ToolStripMenuItem("划词翻译   ·   本机离线");
            title.Enabled=false; menu.Items.Add(title);
            diagnostic=new Forms.ToolStripMenuItem("等待划选文字"){Enabled=false};
            menu.Items.Add(diagnostic);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("试一试和使用说明",null,delegate{ShowTrial();});
            foreach(var mode in CaptureCommand.All) {
                var action=mode;
                actions[(int)mode]=menu.Items.Add(CaptureCommand.Title(mode),null,delegate{FromMenu(action);});
            }
            RefreshKeys();
            menu.Opening+=delegate{RefreshKeys();automatic.Checked=login.Enabled;};
            pause=new Forms.ToolStripMenuItem("暂停划词翻译",null,delegate { Toggle(); });
            menu.Items.Add(pause);
            menu.Items.Add("让浮窗重新跟随鼠标",null,delegate{popup.ResetPosition();});
            ocr=new Forms.ToolStripMenuItem("取词失败时本机识别高亮文字");
            ocr.Checked=prefs.OCR;ocr.CheckOnClick=true;
            ocr.Click+=delegate {prefs.OCR=ocr.Checked;prefs.Save();};
            menu.Items.Add(ocr);
            automatic=new Forms.ToolStripMenuItem("登录时自动启动");
            automatic.Click+=delegate {
                bool enable=!automatic.Checked;
                bool ok=login.Set(enable);
                automatic.Checked=login.Enabled;
                if(!ok || automatic.Checked!=enable)
                    MessageBox.Show("未能修改登录启动项。请检查 Windows 启动文件夹中是否已有其他版本的同名快捷方式。",
                        "划词翻译",MessageBoxButton.OK,MessageBoxImage.Information);
            };
            menu.Items.Add(automatic);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出",null,delegate{
                exitStatus=RunState.Status.UserExit;
                quitting=true;popup.Dismiss-=Cancel;Shutdown();
            });
            tray=new Forms.NotifyIcon{Text="划词翻译 · 本机离线 | 单击试译，右击设置",Icon=icon,ContextMenuStrip=menu,Visible=true};
            tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs args){if(args.Button==Forms.MouseButtons.Left)ShowTrial();};
            var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(80)};
            timer.Tick+=delegate{
                if(capturePreview!=null && (NativeWin.GetAsyncKeyState(27)&0x8000)!=0)ClosePreview();
                if(popup.IsVisible && ((NativeWin.GetAsyncKeyState(27)&0x8000)!=0 ||
                    (hintExpires!=0 && Stopwatch.GetTimestamp()>=hintExpires) ||
                    (active!=IntPtr.Zero && !StillHere())))Cancel();
            };timer.Start();
            buttons=new Buttons(Dispatcher,MouseButton);
            waiter=ThreadPool.RegisterWaitForSingleObject(recall,delegate{Post(ShowTrial);},null,-1,false);
            // Let Windows offer recovery after an application fault. Starting
            // at login is governed separately by the user's Startup shortcut.
            canRecover=RegisterApplicationRestart("--recover",8)==0;
            SystemEvents.PowerModeChanged+=PowerChanged;
            SystemEvents.SessionSwitch+=SessionChanged;
            health.Interval=TimeSpan.FromSeconds(15);
            health.Tick+=delegate {
                if(!quitting && (captureKeys==null || !Available(CaptureMode.Screenshot) ||
                    !Available(CaptureMode.Ocr) || !Available(CaptureMode.Translate)))RefreshKeys();
            };
            health.Start();
            started=true;
            if(e.Args.Length>0 && e.Args[0]=="--try")ShowTrial();
        }
        void PowerChanged(object sender,PowerModeChangedEventArgs e) {
            if(e.Mode==PowerModes.Resume)Post(ResumeDesktop);
        }
        void SessionChanged(object sender,SessionSwitchEventArgs e) {
            if(e.Reason==SessionSwitchReason.SessionLock)Post(ClosePreview);
            if(e.Reason==SessionSwitchReason.SessionUnlock || e.Reason==SessionSwitchReason.ConsoleConnect ||
                e.Reason==SessionSwitchReason.RemoteConnect)Post(ResumeDesktop);
        }
        void ResumeDesktop() {
            if(quitting)return;
            ClosePreview();
            Cancel();
            if(captureKeys!=null)captureKeys.Dispose();
            captureKeys=null;
            RefreshKeys();
            tray.Visible=false;
            tray.Visible=true;
        }
        void ShowTrial() {
            if(quitting)return;
            if(trial==null) {
                trial=new Trial();
                trial.Closed+=delegate{trial=null;};
                trial.Toggle+=Toggle;
                trial.ChangeKey=ChangeKey;
                trial.Capture+=delegate(CaptureMode command) {trial.EndEdit();trial.Hide();FromMenu(command);};
            }
            RefreshKeys();
            trial.SetState(paused);
            if(!trial.IsVisible)trial.Show();
            trial.WindowState=WindowState.Normal;trial.Activate();
        }
        void Toggle() {
            paused=!paused;Cancel();
            if(paused)ClosePreview();
            diagnostic.Text=paused?"已暂停":"等待划选文字";
            pause.Text=paused?"恢复划词翻译":"暂停划词翻译";
            tray.Text=paused?"划词翻译已暂停 | 右击恢复":"划词翻译 · 本机离线 | 单击试译，右击设置";
            if(trial!=null)trial.SetState(paused);
            if(paused)worker.Release();
        }
        void Cancel() {
            version++;picking=false;active=IntPtr.Zero;hintExpires=0;popup.Clear();
            lastExtraction=null;
            if(picker!=null){picker.Dispose();picker=null;}
            activeParent=IntPtr.Zero;
            if(preview!=null){preview.Dispose();preview=null;}
        }
        bool StillHere() {
            IntPtr now=NativeWin.GetForegroundWindow();
            return now==active || (activeParent!=IntPtr.Zero && now==activeParent) || NativeWin.Related(active,now);
        }
        void MouseButton(int msg,Point p,uint time) {
            if(quitting||paused||picker!=null)return;
            if((capturePreview!=null && capturePreview.IsMouseOver) ||
                (editor!=null && (editor.IsMouseOver || editor.IsEditing)) ||
                (trial!=null && trial.Editing && trial.IsMouseOver)) {
                picking=false;
                if(preview!=null){preview.Dispose();preview=null;}
                return;
            }
            if(suppressRelease) {
                if(unchecked((int)(time-ignoreButtonsThrough))<=0)return;
                suppressRelease=false;
            }
            if(msg!=0x202) {
                if(popup.Contains(p)){picking=false;return;}
                Cancel();
                if(msg!=0x201 || menu.Visible)return;
                down=p;origin=NativeWin.Root(NativeWin.WindowFromPoint(p));
                if(origin==IntPtr.Zero)return;
                IntPtr front=NativeWin.GetForegroundWindow();
                parent=front!=origin && NativeWin.Related(front,origin)?front:NativeWin.Owner(origin);
                startedOnText=NativeWin.TextCursor();
                twice=(unchecked(time-lastTime)<=(uint)Forms.SystemInformation.DoubleClickTime &&
                    Math.Abs(last.X-p.X)<=Forms.SystemInformation.DoubleClickSize.Width &&
                    Math.Abs(last.Y-p.Y)<=Forms.SystemInformation.DoubleClickSize.Height);
                last=p;lastTime=time;
                lastDownTick=Stopwatch.GetTimestamp();
                picking=true;
                if(prefs.OCR && NativeWin.WebWindow(origin)) {
                    Gesture initial=new Gesture{A=p,Root=origin,Parent=parent,Version=version};
                    preview=new DragPreview(initial,()=>Stale(initial));
                }
                return;
            }
            if(!picking)return;
            picking=false;
            DragPreview held=preview;preview=null;
            if(held!=null)held.Stop();
            bool moved=Math.Abs(p.X-down.X)>=3 || Math.Abs(p.Y-down.Y)>=4;
            if((!moved && !twice) || (Stopwatch.GetTimestamp()-lastDownTick)>Stopwatch.Frequency*90L) {
                if(held!=null)held.Dispose();
                return;
            }
            if(moved)lastTime=0;
            var foreground=NativeWin.GetForegroundWindow();
            if(parent==IntPtr.Zero && origin!=foreground && NativeWin.Related(origin,foreground))parent=foreground;
            if(foreground!=IntPtr.Zero && foreground!=origin && foreground!=parent && NativeWin.Related(origin,foreground) && NativeWin.WebWindow(foreground) &&
                NativeWin.Root(NativeWin.WindowFromPoint(p))==foreground && NativeWin.Root(NativeWin.WindowFromPoint(down))==foreground)
                origin=foreground;
            Gesture g=new Gesture { A=down,B=p,Root=origin,Parent=parent,Preview=held,Double=!moved && twice,Version=version,TextCursor=startedOnText||NativeWin.TextCursor() };
            bool useOCR=prefs.OCR;
            diagnostic.Text="已松开鼠标，正在读取选区";
            if(Interlocked.Increment(ref reads)>4){Interlocked.Decrement(ref reads);if(held!=null)held.Dispose();diagnostic.Text="当前窗口响应慢，请重新划选";return;}
            ThreadPool.QueueUserWorkItem(delegate{
                try {
                    if(useOCR && held!=null)held.OnRelease(g);
                    if(held==null || g.Double)Thread.Sleep(40);
                    if(Stale(g))return;
                    if(!g.Active()){
                        Thread.Sleep(80);
                        if(Stale(g))return;
                        if(!g.Active()){Post(delegate{if(!Stale(g))diagnostic.Text="划选时窗口已切换";});return;}
                    }
                    var probe=new Selection(g,()=>Stale(g));
                    var selection=probe.Read(useOCR);
                    if(!Stale(g))Post(delegate {
                        if(Stale(g))return;
                        diagnostic.Text=probe.Status;
                        if(selection!=null)Begin(g,selection);
                        else if(probe.Web && g.Active() && (probe.Status=="没有读到选区" || probe.Status=="未能读取高亮" ||
                                probe.Status=="已找到高亮，未能识别外语" && g.TextCursor) &&
                                (g.TextCursor||probe.PossibleText && !g.Double && Math.Abs(g.A.X-g.B.X)>20 && Math.Abs(g.A.Y-g.B.Y)<32)) {
                            active=g.Root;activeParent=g.Parent;
                            hintExpires=Stopwatch.GetTimestamp()+3*Stopwatch.Frequency;
                            popup.Begin(g.B,false,"正在检查选区…","自动识别");
                            popup.Update(useOCR?(probe.Status=="已找到高亮，未能识别外语"?"选区已找到，文字没识别清楚。请放大网页后再划选。":"浏览器没有返回文字。请从文字内拖选，或双击一个外语单词。"):"未读到选区。可在托盘菜单开启高亮文字识别。",false,true);
                        }
                    });
                }catch{Post(delegate{if(!Stale(g))diagnostic.Text="未能读取选区";});} finally {
                    if(held!=null)held.Dispose();
                    g.Preview=null;Interlocked.Decrement(ref reads);
                }
            });
        }
        bool Available(CaptureMode mode){return captureKeys!=null && captureKeys.Available(mode);}
        string ChangeKey(CaptureMode mode,CaptureShortcut value) {
            if(captureKeys==null)RefreshKeys();
            if(captureKeys==null)return "暂时无法启用快捷键。仍可点击卡片标题启动。";
            string error=captureKeys.Change(mode,value);
            RefreshKeys();
            return error;
        }
        void Hotkey(CaptureMode mode) {
            if(trial!=null && trial.IsActive && trial.Editing) {
                trial.PreviewShortcut(captureKeys.Get(mode));
                return;
            }
            StartRegion(mode);
        }
        void RefreshKeys() {
            if(captureKeys==null) {
                try{captureKeys=new CaptureKeys(Hotkey,shortcuts);}
                catch(System.ComponentModel.Win32Exception){}
                catch(InvalidOperationException){}
            }else captureKeys.Retry();
            CaptureShortcut[] current=captureKeys!=null?Array.ConvertAll(CaptureCommand.All,captureKeys.Get):shortcuts.Load();
            foreach(var mode in CaptureCommand.All) {
                actions[(int)mode].Text=CaptureCommand.Title(mode)+"     "+current[(int)mode]+
                    (Available(mode)?"":"  ·  快捷键被占用");
            }
            if(trial!=null)trial.SetKeys(current,Available);
        }
        void FromMenu(CaptureMode command) {
            int request=version;
            var delay=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(150)};
            delay.Tick+=delegate {
                delay.Stop();
                if(request==version && !quitting)StartRegion(command);
            };
            delay.Start();
        }
        void StartRegion(CaptureMode command) {
            if(quitting)return;
            ClosePreview();
            if(editor!=null && (editor.NeedsConfirmation || !editor.TryFinish())){editor.Activate();return;}
            bool wasOpen=picker!=null;
            Cancel();
            lastTime=0;
            if(wasOpen)return;
            if(paused) {
                tray.ShowBalloonTip(2200,"划词翻译已暂停","请在托盘菜单中恢复后再截图。",Forms.ToolTipIcon.Info);
                return;
            }
            if(menu.Visible){menu.Close();FromMenu(command);return;}
            diagnostic.Text=CaptureCommand.Title(command)+"  ·  正在框选";
            try {
                picker=new RegionPicker(command,area=>FinishRegion(area,command));
                picker.Open();
            }catch{
                Cancel();
                diagnostic.Text="无法打开框选窗口";
                tray.ShowBalloonTip(2200,"无法框选","请在普通桌面上重试。",Forms.ToolTipIcon.Info);
            }
        }
        void RegionError(Point p,CaptureMode command,string reason) {
            diagnostic.Text="截图未完成";
            popup.Begin(p,false,reason,CaptureCommand.Title(command),null,true);
            popup.Update(reason,false,true);
            hintExpires=Stopwatch.GetTimestamp()+5*Stopwatch.Frequency;
        }
        void FinishRegion(Rectangle area,CaptureMode command) {
            bool translate=command==CaptureMode.Translate;
            bool guarded=picker!=null && picker.PrivateCapture;
            picker=null;
            picking=false;
            suppressRelease=true;
            ignoreButtonsThrough=unchecked((uint)Environment.TickCount+60);
            if(area.IsEmpty || area.Width<2 || area.Height<2) {
                diagnostic.Text="已取消截图";return;
            }
            var point=new Point(area.Right,area.Bottom);
            string reason=ScreenOcr.Validate(area);
            if(reason!=null){RegionError(point,command,reason);return;}
            if(Interlocked.CompareExchange(ref regionReads,0,0)>=2){
                RegionError(point,command,"上一张截图正在结束，请稍后再试。");return;
            }
            var gesture=new Gesture{Root=NativeWin.GetForegroundWindow(),A=area.Location,B=point,Version=version};
            Interlocked.Increment(ref regionReads);
            ThreadPool.QueueUserWorkItem(delegate {
                Bitmap frame=null;
                try {
                    if(Stale(gesture) || !gesture.Active())return;
                    frame=ScreenOcr.Capture(area);
                    if(Stale(gesture) || !gesture.Active())return;
                    if(command==CaptureMode.Screenshot) {
                        var source=MarkupDocument.FromBitmap(frame);
                        Post(delegate {
                            if(!Stale(gesture) && gesture.Active())ShowCapturePreview(new MarkupDocument(source),point,guarded);
                        });
                        return;
                    }
                    Post(delegate {
                        if(Stale(gesture) || !gesture.Active())return;
                        active=gesture.Root;
                        diagnostic.Text="正在本机识别截图";
                        popup.Begin(point,false,"正在识别框选的文字…",translate?"截图翻译":"截图 OCR",null,true);
                    });
                    for(int i=0;i<300 && !RuntimeFiles.Ready && !worker.Failed && !Stale(gesture);i++)Thread.Sleep(50);
                    if(Stale(gesture) || !gesture.Active())return;
                    string result=ScreenOcr.Read(frame,()=>Stale(gesture));
                    Post(delegate {
                        if(Stale(gesture) || !gesture.Active())return;
                        if(String.IsNullOrWhiteSpace(result)){
                            RegionError(point,command,worker.Failed?RuntimeFiles.Problem:"没识别到清晰文字，请缩小框选范围或放大原图。");return;
                        }
                        diagnostic.Text=translate?"已识别截图，正在翻译":"已识别框选文字";
                        lastExtraction=gesture;
                        if(translate)TranslateExtraction(result);
                        else popup.ShowExtraction(point,result);
                    });
                }catch(Exception) {
                    Post(delegate{
                        if(!Stale(gesture) && gesture.Active())RegionError(point,command,"无法读取框选内容，请检查选区或重试。");
                    });
                }finally{
                    if(frame!=null)frame.Dispose();
                    Interlocked.Decrement(ref regionReads);
                }
            });
        }
        void ClosePreview() {
            if(capturePreview!=null)capturePreview.Dismiss();
        }
        void ShowCapturePreview(MarkupDocument document,Point point,bool guarded) {
            try {
                ClosePreview();
                if(imageClipboard==null)imageClipboard=new ImageClipboard();
                var area=Forms.Screen.FromPoint(new Point(point.X-1,point.Y-1)).WorkingArea;
                var window=new CapturePreview(document,guarded,area,imageClipboard.Put,delegate(bool copied){
                    if(quitting || paused || editor!=null)return;
                    Cancel();
                    OpenEditor(document,point,guarded,copied);
                });
                capturePreview=window;
                window.Closed+=delegate {
                    if(capturePreview==window)capturePreview=null;
                    picking=false;
                    if(!quitting)diagnostic.Text="等待划选文字";
                };
                window.Open();
                diagnostic.Text=guarded?"隐私截图  ·  等待打码":"截图预览  ·  点击可编辑";
            }catch{
                ClosePreview();
                RegionError(point,CaptureMode.Screenshot,"无法显示截图预览，请缩小选区后重试。");
            }
        }
        void OpenEditor(MarkupDocument document,Point point,bool guarded,bool copied) {
            try {
                if(imageClipboard==null)imageClipboard=new ImageClipboard();
                var window=new ScreenshotEditor(document,imageClipboard.Put,privateCapture:guarded,alreadyCopied:copied);
                editor=window;
                window.Closed+=delegate {
                    if(editor==window)editor=null;
                    picking=false;
                    suppressRelease=true;
                    ignoreButtonsThrough=unchecked((uint)Environment.TickCount+80);
                    if(!quitting)diagnostic.Text="等待划选文字";
                };
                window.Show();
                window.Activate();
                diagnostic.Text="截图标注中";
            }catch{
                if(editor!=null){editor.Close();editor=null;}
                RegionError(point,CaptureMode.Screenshot,"无法打开截图标注，请缩小截图范围后重试。");
            }
        }
        void TranslateExtraction(string result) {
            Gesture g=lastExtraction;
            if(g==null || Stale(g) || !g.Active())return;
            var pick=Pick.Prepare(result,true);
            if(pick==null || pick.Chinese && Languages.ChineseName(pick.Text)=="简体中文") {
                popup.ShowExtraction(g.B,result);
                popup.ExtractionNotice(pick==null?"识别到数字或符号，无需翻译。":"已是简体中文。");
                return;
            }
            lastExtraction=null;
            Begin(g,pick);
        }
        bool Stale(Gesture g){return quitting||version!=g.Version;}
        void Post(Action a) {
            if(!quitting && !Dispatcher.HasShutdownStarted)
                Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{if(!quitting)a();}));
        }
        void Begin(Gesture g,Pick picked) {
            if(Stale(g) || !g.Active())return;
            active=g.Root;activeParent=g.Parent;
            hintExpires=0;
            string language=Languages.Name(picked.Text);
            if(picked.Chinese){
                string simplified=Languages.Simplify(picked.Text);
                bool same=Languages.ChineseName(picked.Text)=="简体中文";
                popup.Begin(g.B,picked.Image,same?"已是简体中文":simplified,same?"简体中文":"繁体中文",picked.Text);
                popup.Update(same?"已是简体中文":simplified,false,same);
                return;
            }
            popup.Begin(g.B,picked.Image,worker.Ready?"正在翻译…":"正在加载离线模型…",language,picked.Text);
            if(picked.Long){popup.Update("选中文字超过 4,000 个字符，请分成几段再划选。",false,true);return;}
            worker.Queue(picked.Text,()=>Stale(g),delegate(string value,bool done) {
                Post(delegate {
                    if(!Stale(g) && g.Active())popup.Update(value,!done,false);
                });
            },delegate(MixedText mixed) {
                Post(delegate {
                    if(!Stale(g) && g.Active())popup.ShowChanges(mixed);
                });
            });
        }
        protected override void OnSessionEnding(SessionEndingCancelEventArgs e) {
            base.OnSessionEnding(e);
            if(!e.Cancel)exitStatus=RunState.Status.SessionEnd;
        }
        protected override void OnExit(ExitEventArgs e) {
            quitting=true;
            health.Stop();
            SystemEvents.PowerModeChanged-=PowerChanged;
            SystemEvents.SessionSwitch-=SessionChanged;
            if(canRecover)UnregisterApplicationRestart();
            ClosePreview();
            if(editor!=null)editor.Close();
            if(imageClipboard!=null)imageClipboard.Dispose();
            if(picker!=null)picker.Dispose();
            if(captureKeys!=null)captureKeys.Dispose();
            if(preview!=null)preview.Dispose();
            if(waiter!=null)waiter.Unregister(null);
            if(buttons!=null)buttons.Dispose();
            if(tray!=null){tray.Visible=false;tray.Dispose();}
            if(menu!=null)menu.Dispose();
            if(icon!=null)icon.Dispose();
            if(worker!=null)worker.Dispose();
            state.Record(exitStatus);
            base.OnExit(e);
        }
    }
}
