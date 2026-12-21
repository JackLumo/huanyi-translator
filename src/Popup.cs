using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Collections.Generic;
using System.Windows.Interop;
using System.Windows.Input;
using Forms=System.Windows.Forms;
using P=System.Drawing.Point;
using R=System.Drawing.Rectangle;

namespace HuanYi {
    internal class Preferences {
        string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"离线组件","位置与选项.ini");
        internal P? Location;
        internal bool OCR=true;
        internal Preferences() {
            try {
                string[] parts=File.ReadAllText(file).Split(',');
                OCR=parts[0]!="0";
                if(parts.Length==3)Location=new P(int.Parse(parts[1]),int.Parse(parts[2]));
            }catch{}
        }
        internal void Save() {
            try { File.WriteAllText(file,(OCR?"1":"0")+(Location.HasValue?","+Location.Value.X+","+Location.Value.Y:"")); } catch {}
        }
    }
    internal class Popup : Window {
        readonly Preferences pref;
        readonly TextBlock content, status, source, action, recognized, notice;
        readonly ScrollViewer originalScroll;
        readonly TextBlock pairs;
        readonly ScrollViewer pairsScroll;
        readonly Border pairsPanel;
        readonly ScrollViewer scroll;
        readonly Border bar, close, reset, progress, originalPanel, toggle;
        readonly System.Windows.Shapes.Path pin,caret;
        readonly Border card;
        readonly Border ocrActions;
        readonly TextBlock copyLabel;
        string extracted;
        internal event Action<string> TranslateExtraction;
        IntPtr handle;
        P near, dragOrigin, windowOrigin;
        bool dragging;
        internal event Action Dismiss;
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e) {
            base.OnClosing(e);
            if(Dismiss==null || Dispatcher.HasShutdownStarted)return;
            // This window is shared by all selections. A native Close would
            // invalidate it permanently. Defer Hide until WPF finishes Closing.
            e.Cancel=true;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Send,new Action(delegate{
                if(Dismiss!=null && IsVisible)Dismiss();
            }));
        }
        static readonly Dictionary<string,SolidColorBrush> palette=new Dictionary<string,SolidColorBrush>();
        static readonly Brush Ink=ColorOf("#172E3A"), Teal=ColorOf("#08786C"), Muted=ColorOf("#526973"), Light=ColorOf("#EBF7F5");
        internal static Brush ColorOf(string s) {
            lock(palette){
                SolidColorBrush b;
                if(!palette.TryGetValue(s,out b)){
                    b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));b.Freeze();
                    palette.Add(s,b);
                }
                return b;
            }
        }
        internal static TextBlock Txt(string text,double size,Brush color,FontWeight weight) {
            return new TextBlock {Text=text,FontSize=size,Foreground=color,FontWeight=weight,VerticalAlignment=VerticalAlignment.Center};
        }
        internal static LinearGradientBrush Header() {
            return new LinearGradientBrush(Color.FromRgb(22,57,74),Color.FromRgb(9,112,104),4);
        }
        static System.Windows.Shapes.Path Line(string points,Brush color,double stroke) {
            return new System.Windows.Shapes.Path{Data=Geometry.Parse(points),Stroke=color,StrokeThickness=stroke,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                StrokeLineJoin=PenLineJoin.Round,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        }
        static Border Button(System.Windows.Shapes.Path t,string tip) {
            var b=new Border {Child=t,Width=30,Height=30,CornerRadius=new CornerRadius(8),ToolTip=tip,
                Cursor=Cursors.Hand,Background=Brushes.Transparent,VerticalAlignment=VerticalAlignment.Center};
            b.MouseEnter+=delegate{b.Background=ColorOf("#26FFFFFF");};
            b.MouseLeave+=delegate{b.Background=Brushes.Transparent;};
            return b;
        }
        internal Popup(Preferences p) {
            pref=p;
            Title="划词翻译";WindowStyle=WindowStyle.None;AllowsTransparency=true;
            Background=Brushes.Transparent;ShowActivated=false;ShowInTaskbar=false;
            Topmost=true;ResizeMode=ResizeMode.NoResize;SizeToContent=SizeToContent.Height;
            Width=396;Left=-7500;Top=-7500;WindowStartupLocation=WindowStartupLocation.Manual;
            UseLayoutRounding=true;SnapsToDevicePixels=true;
            FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI, Malgun Gothic");
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            card=new Border {Width=372,Background=Brushes.White,BorderThickness=new Thickness(0),
                CornerRadius=new CornerRadius(16),Margin=new Thickness(12,11,12,17),
                Effect=new DropShadowEffect {BlurRadius=18,ShadowDepth=4,Direction=270,Opacity=0.23,
                    Color=Color.FromRgb(28,47,54)}};
            Content=card;
            var col=new StackPanel();
            card.Child=col;
            var top=new DockPanel {LastChildFill=true};
            bar=new Border {Background=Header(),CornerRadius=new CornerRadius(16,16,0,0),
                Padding=new Thickness(16,10,9,10),Cursor=Cursors.SizeAll,Child=top};
            col.Children.Add(bar);
            var icon=new Border {Width=28,Height=28,CornerRadius=new CornerRadius(9),
                Background=ColorOf("#CBF7E7"),Margin=new Thickness(0,0,11,0)};
            var mark=Txt("译",16,ColorOf("#0E564F"),FontWeights.Bold);mark.HorizontalAlignment=HorizontalAlignment.Center;
            icon.Child=mark;DockPanel.SetDock(icon,Dock.Left);top.Children.Add(icon);
            close=Button(Line("M 1,1 L 12,12 M 12,1 L 1,12",Brushes.White,1.6),"关闭译文（Esc）");
            DockPanel.SetDock(close,Dock.Right);top.Children.Add(close);
            pin=Line("M 3,1 H 13 L 11.5,3 V 7 L 14,10 V 11 H 2 V 10 L 4.5,7 V 3 Z M 8,11 V 16",ColorOf("#D2F9F0"),1.4);
            reset=Button(pin,"固定在当前位置");
            DockPanel.SetDock(reset,Dock.Right);top.Children.Add(reset);
            source=Txt("正在识别语种",14,Brushes.White,FontWeights.SemiBold);
            source.TextWrapping=TextWrapping.Wrap;source.LineHeight=22;
            source.ToolTip="拖动标题栏可固定位置";
            source.Margin=new Thickness(0,0,5,0);
            top.Children.Add(source);
            progress=new Border{Height=2,Background=ColorOf("#73C4AC"),HorizontalAlignment=HorizontalAlignment.Left,
              Width=80,Visibility=Visibility.Collapsed};
            col.Children.Add(progress);
            pairs=Txt("",15,Ink,FontWeights.Normal);
            pairs.TextWrapping=TextWrapping.Wrap;
            pairs.LineHeight=24;
            pairsScroll=new ScrollViewer{Content=pairs,Focusable=false,MaxHeight=74,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            pairsPanel=new Border {Child=pairsScroll,CornerRadius=new CornerRadius(9),Background=Light,
                Padding=new Thickness(12,8,10,8),Margin=new Thickness(18,13,18,0),Visibility=Visibility.Collapsed};
            col.Children.Add(pairsPanel);
            recognized=Txt("",13.5,Muted,FontWeights.Normal);
            recognized.TextWrapping=TextWrapping.Wrap;
            recognized.LineHeight=21;
            originalScroll=new ScrollViewer {Content=recognized,Focusable=false,
                Visibility=Visibility.Collapsed,MaxHeight=72,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            originalPanel=new Border {Child=originalScroll,CornerRadius=new CornerRadius(9),Background=ColorOf("#F0F5F7"),
                Padding=new Thickness(12,8,10,8),Margin=new Thickness(18,0,18,12),Visibility=Visibility.Collapsed};
            content=Txt("",18,Ink,FontWeights.Normal);
            content.TextWrapping=TextWrapping.Wrap;content.MaxWidth=337;
            content.LineHeight=28;content.Padding=new Thickness(0,0,4,0);
            scroll=new ScrollViewer { MaxHeight=245,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=content,Focusable=false,
                Margin=new Thickness(19,15,14,14)};
            col.Children.Add(scroll);
            col.Children.Add(originalPanel);
            notice=Txt("",12,ColorOf("#925318"),FontWeights.Normal);
            notice.Margin=new Thickness(17,0,14,9);
            notice.Visibility=Visibility.Collapsed;
            notice.TextWrapping=TextWrapping.Wrap;notice.LineHeight=19;
            col.Children.Add(notice);
            var options=new DockPanel();
            copyLabel=Txt("复制文字",13,Teal,FontWeights.SemiBold);
            var copy=new Border{Child=copyLabel,Background=Light,CornerRadius=new CornerRadius(7),
                Padding=new Thickness(13,7,13,7),Cursor=Cursors.Hand,
                ToolTip="仅在点击时写入本机剪贴板。其他程序可能读取剪贴板内容。"};
            copy.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
                e.Handled=true;
                copyLabel.Text=CopyExtraction(extracted)?"已复制":"复制失败";
            };
            DockPanel.SetDock(copy,Dock.Left);
            options.Children.Add(copy);
            var translate=new Border{Child=Txt("翻译为中文  →",13,Brushes.White,FontWeights.SemiBold),
                Background=Teal,HorizontalAlignment=HorizontalAlignment.Right,CornerRadius=new CornerRadius(7),
                Padding=new Thickness(13,7,13,7),Cursor=Cursors.Hand};
            translate.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
                e.Handled=true;
                if(TranslateExtraction!=null && !String.IsNullOrEmpty(extracted))TranslateExtraction(extracted);
            };
            options.Children.Add(translate);
            ocrActions=new Border{Child=options,Margin=new Thickness(18,0,18,13),Visibility=Visibility.Collapsed};
            col.Children.Add(ocrActions);
            var bottom=new DockPanel();
            var shield=Line("M 7,1 L 13,3 V 7 Q 13,11 7,14 Q 1,11 1,7 V 3 Z M 4,7 L 6,9 L 10,5",Teal,1.35);
            shield.Margin=new Thickness(0,0,6,0);bottom.Children.Add(shield);
            status=Txt("本机离线",12,Muted,FontWeights.Normal); bottom.Children.Add(status);
            var labelPanel=new StackPanel{Orientation=Orientation.Horizontal};
            action=Txt("查看原文",12,Teal,FontWeights.SemiBold);
            labelPanel.Children.Add(action);
            caret=Line("M 1,1 L 5,5 L 9,1",Teal,1.35);caret.Margin=new Thickness(6,0,0,0);
            labelPanel.Children.Add(caret);
            toggle=new Border{Child=labelPanel,Background=Brushes.Transparent,Padding=new Thickness(8,5,8,5),
                HorizontalAlignment=HorizontalAlignment.Right,CornerRadius=new CornerRadius(7),Cursor=Cursors.Hand};
            toggle.MouseEnter+=delegate{toggle.Background=Light;};
            toggle.MouseLeave+=delegate{toggle.Background=Brushes.Transparent;};
            toggle.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e) {
                if(recognized.Text.Length==0)return;
                e.Handled=true;
                ShowOriginal(originalScroll.Visibility!=Visibility.Visible);
            };
            bottom.Children.Add(toggle);
            col.Children.Add(new Border{Child=bottom,Margin=new Thickness(18,0,12,0),Padding=new Thickness(0,6,0,8),
                BorderBrush=ColorOf("#E6EEF1"),BorderThickness=new Thickness(0,1,0,0)});
            close.MouseLeftButtonDown+=delegate(object s, MouseButtonEventArgs e){ e.Handled=true;if(Dismiss!=null)Dismiss(); };
            reset.MouseLeftButtonDown+=delegate(object s, MouseButtonEventArgs e){
                e.Handled=true;
                if(pref.Location.HasValue){ResetPosition();return;}
                NativeWin.Bounds rect;
                if(NativeWin.GetWindowRect(handle,out rect)){pref.Location=rect.Rect.Location;pref.Save();Hint();}
            };
            bar.MouseLeftButtonDown+=StartMove;
            bar.MouseMove+=Drag;
            bar.MouseLeftButtonUp+=EndMove;
            bar.LostMouseCapture+=delegate{dragging=false;};
            SourceInitialized+=delegate {
                handle=new WindowInteropHelper(this).Handle;
                NativeWin.SetWindowLong(handle,-20,NativeWin.GetWindowLong(handle,-20)|0x08000000|0x80);
                HwndSource.FromHwnd(handle).AddHook(WindowMessage);
            };
            SizeChanged+=delegate {if(IsVisible && !dragging)Position();};
        }
        IntPtr WindowMessage(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
            if(msg==0x21){handled=true;return new IntPtr(3);}
            return IntPtr.Zero;
        }
        void StartMove(object sender,MouseButtonEventArgs e) {
            NativeWin.Bounds rect;
            if(!NativeWin.GetWindowRect(handle,out rect)||!NativeWin.GetCursorPos(out dragOrigin))return;
            windowOrigin=rect.Rect.Location;
            dragging=bar.CaptureMouse();e.Handled=true;
        }
        void Drag(object sender,MouseEventArgs e) {
            if(!dragging || e.LeftButton!=MouseButtonState.Pressed)return;
            P now;
            if(!NativeWin.GetCursorPos(out now))return;
            var next=new P(windowOrigin.X+now.X-dragOrigin.X,windowOrigin.Y+now.Y-dragOrigin.Y);
            Move(next,Forms.Screen.FromPoint(now).WorkingArea);
        }
        void EndMove(object sender,MouseButtonEventArgs e) {
            if(!dragging)return;
            dragging=false;bar.ReleaseMouseCapture();
            NativeWin.Bounds rect;
            if(NativeWin.GetWindowRect(handle,out rect) && rect.Rect.Location!=windowOrigin) {
                pref.Location=rect.Rect.Location;
                pref.Save();Hint();Position();
            }
            e.Handled=true;
        }
        internal void ResetPosition() {
            pref.Location=null;pref.Save();Hint();
            if(IsVisible)Position();
        }
        internal void Hint() {
            reset.ToolTip=pref.Location.HasValue?"取消固定，跟随鼠标":"固定在当前位置";
            pin.Fill=pref.Location.HasValue?ColorOf("#C4F5E5"):Brushes.Transparent;
            pin.LayoutTransform=new RotateTransform(pref.Location.HasValue?0:35);
        }
        void Position() {
            if(handle==IntPtr.Zero)return;
            P target=pref.Location??new P(near.X+9,near.Y+13);
            R area=Forms.Screen.FromPoint(pref.Location??near).WorkingArea;
            NativeWin.Bounds rect;
            if(!NativeWin.GetWindowRect(handle,out rect))return;
            if(!pref.Location.HasValue) {
                if(target.Y+rect.Rect.Height>area.Bottom)target.Y=near.Y-rect.Rect.Height-6;
                if(target.X+rect.Rect.Width>area.Right)target.X=near.X-rect.Rect.Width+8;
            }
            Move(target,area);
        }
        void Move(P target,R area) {
            NativeWin.Bounds rect;
            if(!NativeWin.GetWindowRect(handle,out rect))return;
            int x=Math.Max(area.Left,Math.Min(area.Right-rect.Rect.Width,target.X));
            int y=Math.Max(area.Top,Math.Min(area.Bottom-rect.Rect.Height,target.Y));
            if(x!=rect.left||y!=rect.top)NativeWin.SetWindowPos(handle,new IntPtr(-1),x,y,0,0,0x0011);
        }
        internal bool Contains(P point) {
            if(!IsVisible)return false;
            NativeWin.Bounds b;
            if(!NativeWin.GetWindowRect(handle,out b))return false;
            var rect=b.Rect;rect.Inflate(-8,-8);
            return rect.Contains(point) || dragging;
        }
        bool fromImage;
        void ShowOriginal(bool visible) {
            bool hasText=recognized.Text.Length>0;
            originalPanel.Visibility=originalScroll.Visibility=hasText && visible?Visibility.Visible:Visibility.Collapsed;
            originalScroll.ScrollToHome();
            toggle.Visibility=hasText?Visibility.Visible:Visibility.Hidden;
            action.Text=visible?"收起原文":"查看原文";
            caret.LayoutTransform=new RotateTransform(visible?180:0);
            status.Text=fromImage?"本机离线  ·  高亮识别":"本机离线";
        }
        internal void Begin(P point,bool image,string label,string language,string original=null,bool capture=false) {
            near=point;
            ResetChanges();
            Hint();
            source.Text=capture || language=="简体中文"?language:language+"   →   简体中文";
            source.FontSize=source.Text.Length>21?12.5:14;
            fromImage=image;
            recognized.Text=original??"";
            ShowOriginal(image);
            scroll.ScrollToHome();
            Update(label,true,true);
            if(!IsVisible)Show();
            UpdateLayout();Position();
        }
        internal static bool CopyExtraction(string text) {
            if(String.IsNullOrWhiteSpace(text))return false;
            try {
                var data=new Windows.ApplicationModel.DataTransfer.DataPackage();
                data.SetText(text);
                var options=new Windows.ApplicationModel.DataTransfer.ClipboardContentOptions {
                    IsAllowedInHistory=false, IsRoamable=false
                };
                return Windows.ApplicationModel.DataTransfer.Clipboard.SetContentWithOptions(data,options);
            }catch{return false;}
        }
        internal void ShowExtraction(P point,string text) {
            string language=Languages.Name(text);
            Begin(point,false,text,language=="语种未确定"?"截图 OCR":"截图 OCR   ·   "+language,null,true);
            SetExtraction(text);
        }
        internal void SetExtraction(string text) {
            Update(text,false,false);
            status.Text="本机离线  ·  请核对识别结果";
            copyLabel.Text="复制文字";
            extracted=text;
            ocrActions.Visibility=Visibility.Visible;
        }
        internal void ExtractionNotice(string message) {
            notice.Text=message;
            notice.Visibility=Visibility.Visible;
        }
        internal void Update(string t,bool busy,bool placeholder) {
            string reason=busy||placeholder?null:UiText.CheckTranslation(recognized.Text,t);
            notice.Text=reason??"";
            if(reason==null && fromImage && recognized.Text.Length>0)status.Text="本机离线  ·  请核对识别原文";
            notice.Visibility=notice.Text.Length>0?Visibility.Visible:Visibility.Collapsed;
            if(reason!=null)ShowOriginal(true);
            content.Text=t;
            content.Foreground=placeholder?Muted:Ink;
            content.FontSize=placeholder?14:18;
            progress.Visibility=busy?Visibility.Visible:Visibility.Collapsed;
            if(busy&&!progress.HasAnimatedProperties) {
                var animation=new System.Windows.Media.Animation.DoubleAnimation(36,310,TimeSpan.FromMilliseconds(870)) {
                    AutoReverse=true,RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever};
                progress.BeginAnimation(FrameworkElement.WidthProperty,animation);
            } else if(!busy)progress.BeginAnimation(FrameworkElement.WidthProperty,null);
        }
        void ResetChanges() {
            extracted=null;
            ocrActions.Visibility=Visibility.Collapsed;
            pairs.Inlines.Clear();
            pairsPanel.Visibility=Visibility.Collapsed;
            scroll.MaxHeight=245;
            content.Inlines.Clear();
        }
        internal void ShowChanges(MixedText mixed) {
            if(mixed==null || mixed.Value!=content.Text)return;
            if(mixed.Unresolved && notice.Text.Length==0) {
                notice.Text="不确定的词或缩写已保留原文。";
                notice.Visibility=Visibility.Visible;
            }
            if(mixed.Changes.Count==0)return;
            var shown=new HashSet<string>(StringComparer.Ordinal);
            int next=0;
            content.Inlines.Clear();
            foreach(var c in mixed.Changes) {
                if(c.Offset<next || c.Offset+c.Chinese.Length>mixed.Value.Length ||
                   String.CompareOrdinal(mixed.Value,c.Offset,c.Chinese,0,c.Chinese.Length)!=0)continue;
                if(c.Offset>next)content.Inlines.Add(new Run(mixed.Value.Substring(next,c.Offset-next)));
                content.Inlines.Add(new Run(c.Chinese){Foreground=Teal,FontWeight=FontWeights.SemiBold});
                next=c.Offset+c.Chinese.Length;
                if(!shown.Add(c.Source))continue;
                if(shown.Count>1)pairs.Inlines.Add(new LineBreak());
                pairs.Inlines.Add(new Run(c.Source){Foreground=Muted});
                pairs.Inlines.Add(new Run("  →  "){Foreground=Teal});
                pairs.Inlines.Add(new Run(c.Chinese){Foreground=Teal,FontWeight=FontWeights.SemiBold});
            }
            if(next<mixed.Value.Length)content.Inlines.Add(new Run(mixed.Value.Substring(next)));
            if(shown.Count==0)return;
            pairsPanel.Visibility=Visibility.Visible;
            pairsScroll.ScrollToHome();
            scroll.MaxHeight=182;
            scroll.ScrollToHome();
        }
        internal void Clear() {
            if(IsVisible)Hide();
            ResetChanges();
            content.Text="";
            recognized.Text="";
            notice.Text="";
            notice.Visibility=Visibility.Collapsed;
            originalPanel.Visibility=originalScroll.Visibility=Visibility.Collapsed;
            progress.BeginAnimation(FrameworkElement.WidthProperty,null);
        }
    }
}
