using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Box=System.Drawing.Rectangle;
using Pixel=System.Drawing.Point;

namespace HuanYi {
    // One non-activating preview on the monitor containing the capture.
    // A private capture never supplies pixels to the thumbnail or clipboard.
    internal sealed class CapturePreview : Window {
        [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
        readonly MarkupDocument document;
        readonly bool guarded;
        readonly Box work;
        readonly Func<MarkupDocument,bool> write;
        readonly Action<bool> edit;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly DispatcherTimer hover=new DispatcherTimer(DispatcherPriority.Background);
        CaptureLens lens;
        readonly TextBlock message;
        readonly Border shell;
        readonly Image thumb;
        readonly Brush teal=Popup.ColorOf("#087968"),ink=Popup.ColorOf("#173647");
        bool copied,ended;
        int retries;
        uint clipboardSequence;
        DateTime expires;

        internal CapturePreview(MarkupDocument model,bool privateCapture,Box screen,
            Func<MarkupDocument,bool> clipboard,Action<bool> onOpen) {
            document=model;guarded=privateCapture;work=screen;write=clipboard;edit=onOpen;
            Title=guarded?"隐私截图":"截图预览";
            ShowActivated=false;ShowInTaskbar=false;Topmost=true;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            SizeToContent=SizeToContent.Height;Width=privateCapture?294:354;AllowsTransparency=true;
            Background=Brushes.Transparent;FontFamily=MarkupDocument.TextFace;
            UseLayoutRounding=true;SnapsToDevicePixels=true;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Left=Top=-32000;
            var stack=new StackPanel();
            shell=new Border {Child=stack,Cursor=Cursors.Hand,Background=Brushes.White,
                BorderBrush=Popup.ColorOf("#C4DCD8"),BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(14),Margin=new Thickness(10),Padding=new Thickness(12,9,12,11)};
            var card=new Grid();
            // Apply the shadow to a separate silhouette so the image and
            // text are rasterized once at the monitor's actual pixel density.
            card.Children.Add(new Border{Margin=new Thickness(10),CornerRadius=new CornerRadius(14),
                Background=Brushes.White,IsHitTestVisible=false,Effect=new DropShadowEffect {
                    Color=Color.FromRgb(12,42,54),BlurRadius=16,Opacity=.22,ShadowDepth=3,Direction=270}});
            card.Children.Add(shell);Content=card;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            var row=new DockPanel {Margin=new Thickness(0,0,0,8)};
            var close=new Border {Width=25,Height=25,CornerRadius=new CornerRadius(7),
                Background=Popup.ColorOf("#EFF4F5"),ToolTip=guarded?"放弃隐私截图，不复制":"关闭预览，保留已复制的图片"};
            var x=Popup.Txt("×",18,ink,FontWeights.Medium);
            x.HorizontalAlignment=HorizontalAlignment.Center;close.Child=x;
            close.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;Dismiss();};
            DockPanel.SetDock(close,Dock.Right);row.Children.Add(close);
            var dims=Popup.Txt(model.Width+" × "+model.Height,11.5,Popup.ColorOf("#57717B"),FontWeights.Normal);
            dims.Margin=new Thickness(0,0,10,0);
            DockPanel.SetDock(dims,Dock.Right);row.Children.Add(dims);
            message=Popup.Txt(guarded?"隐私截图 · 未复制":"截图预览",13,teal,FontWeights.SemiBold);
            row.Children.Add(message);stack.Children.Add(row);
            if(guarded) {
                var note=Popup.Txt("先打码，再复制",18,ink,FontWeights.SemiBold);
                note.HorizontalAlignment=HorizontalAlignment.Center;
                stack.Children.Add(new Border {Child=note,Height=70,CornerRadius=new CornerRadius(9),Background=Popup.ColorOf("#E7F6F1")});
            }else {
                thumb=new Image {Source=model.Original,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,
                    Width=306,Height=Math.Max(40,Math.Min(184,Math.Ceiling(306.0*model.Height/model.Width))),
                    SnapsToDevicePixels=true};
                RenderOptions.SetBitmapScalingMode(thumb,BitmapScalingMode.HighQuality);
                hover.Interval=TimeSpan.FromMilliseconds(320);
                hover.Tick+=ShowLens;
                thumb.MouseEnter+=delegate{hover.Stop();hover.Start();};
                thumb.MouseMove+=delegate{if(lens!=null)lens.Follow(Mouse.GetPosition(thumb),thumb.RenderSize);};
                thumb.MouseLeave+=delegate{HideLens();};
                stack.Children.Add(new Border {Child=thumb,BorderThickness=new Thickness(1),BorderBrush=Popup.ColorOf("#E1EBED"),
                    Background=Popup.ColorOf("#F4F8F9"),ClipToBounds=true});
            }
            var label=Popup.Txt(guarded?"点击打开马赛克  →":"悬停看原图  ·  点击标注、打码或识别文字  →",13,teal,FontWeights.SemiBold);
            label.Margin=new Thickness(1,10,0,0);
            stack.Children.Add(label);
            shell.MouseEnter+=delegate{shell.BorderBrush=teal;};
            shell.MouseLeave+=delegate{shell.BorderBrush=Popup.ColorOf("#C4DCD8");Restart();};
            shell.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;OpenEditor();};
            shell.MouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;Dismiss();};
            SourceInitialized+=delegate {
                var handle=new WindowInteropHelper(this).Handle;
                NativeWin.SetWindowLong(handle,-20,NativeWin.GetWindowLong(handle,-20)|0x08000000|0x80);
            };
            timer.Interval=TimeSpan.FromMilliseconds(160);
            timer.Tick+=Tick;
            Closed+=delegate{
                ended=true;timer.Stop();timer.Tick-=Tick;HideLens();hover.Tick-=ShowLens;
                if(thumb!=null)thumb.Source=null;
            };
        }
        void ShowLens(object sender,EventArgs e) {
            hover.Stop();
            if(ended || guarded || thumb==null || !thumb.IsMouseOver || lens!=null)return;
            try {
                NativeWin.Bounds r;
                if(!NativeWin.GetWindowRect(new WindowInteropHelper(this).Handle,out r))return;
                lens=new CaptureLens(document.Original);
                lens.Open(work,r.Rect,VisualTreeHelper.GetDpi(this).DpiScaleX);
                lens.Follow(Mouse.GetPosition(thumb),thumb.RenderSize);
            }catch{HideLens();}
        }
        void HideLens() {
            hover.Stop();
            if(lens==null)return;
            var window=lens;lens=null;window.Close();
        }
        internal static Pixel Corner(Box area,int width,int height,int gap) {
            return new Pixel(Math.Max(area.Left,area.Right-width-gap),Math.Max(area.Top,area.Bottom-height-gap));
        }
        void Position() {
            IntPtr handle=new WindowInteropHelper(this).Handle;
            for(int i=0;i<2;i++) {
                UpdateLayout();
                NativeWin.Bounds rect;
                if(!NativeWin.GetWindowRect(handle,out rect))throw new InvalidOperationException("Missing preview bounds");
                var dpi=VisualTreeHelper.GetDpi(this);
                var point=Corner(work,rect.Rect.Width,rect.Rect.Height,(int)Math.Ceiling(6*dpi.DpiScaleX));
                if(!NativeWin.SetWindowPos(handle,new IntPtr(-1),point.X,point.Y,0,0,0x11))
                    throw new InvalidOperationException("Cannot position preview");
            }
        }
        internal void Open() {
            Prepare();
            Show();Position();Restart();timer.Start();
        }
        internal void Prepare() {
            if(guarded || copied || ended)return;
            try{copied=write(document.Snapshot(null,-1));}catch{copied=false;}
            clipboardSequence=GetClipboardSequenceNumber();
            retries++;
            message.Text=copied?"已复制图片":retries<4?"正在复制…":"未复制 · 点图重试";
            message.Foreground=copied?teal:Popup.ColorOf("#AD4A12");
        }
        void Restart(){expires=DateTime.UtcNow.AddSeconds(guarded?45:12);}
        void Tick(object sender,EventArgs args) {
            if(ended)return;
            if(!guarded && !copied && retries<4) {
                if(GetClipboardSequenceNumber()==clipboardSequence)Prepare();
                else {retries=4;message.Text="未复制 · 点图重试";}
            }
            if(!IsMouseOver && DateTime.UtcNow>=expires)Dismiss();
        }
        internal void Dismiss(){if(!ended)Close();}
        internal void OpenEditor() {
            if(ended)return;
            Dismiss();
            edit(copied);
        }
    }
}
