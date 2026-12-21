using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Box=System.Drawing.Rectangle;

namespace HuanYi {
    // A mouse-transparent 1:1 crop, always outside the clickable thumbnail.
    internal sealed class CaptureLens : Window {
        readonly int width,height;
        readonly Image image;
        readonly Canvas viewport;
        readonly TranslateTransform offset=new TranslateTransform();
        int visibleWidth,visibleHeight;
        double dpi;
        internal CaptureLens(BitmapSource source) {
            width=source.PixelWidth;height=source.PixelHeight;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            ShowActivated=false;ShowInTaskbar=false;Topmost=true;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Left=Top=-32000;Width=Height=1;
            Focusable=false;IsHitTestVisible=false;
            Background=Popup.ColorOf("#14574F");
            viewport=new Canvas {ClipToBounds=true,SnapsToDevicePixels=true};
            image=new Image {Source=source,Stretch=Stretch.Fill,RenderTransform=offset,SnapsToDevicePixels=true};
            RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
            viewport.Children.Add(image);Content=viewport;
            SourceInitialized+=delegate {
                var handle=new WindowInteropHelper(this).Handle;
                NativeWin.SetWindowLong(handle,-20,NativeWin.GetWindowLong(handle,-20)|0x08000000|0x80|0x20);
            };
            Closed+=delegate{image.Source=null;};
        }
        internal static Box Placement(Box work,Box card,int width,int height,double dpi) {
            int gap=(int)Math.Ceiling(8*dpi);
            int maxWidth=Math.Max(1,Math.Min(work.Width-2*gap,(int)Math.Round(960*dpi)));
            int maxHeight=Math.Max(1,Math.Min(work.Height-2*gap,(int)Math.Round(600*dpi)));
            int leftRoom=card.Left-work.Left-2*gap;
            int topRoom=card.Top-work.Top-2*gap;
            int w=Math.Min(width+2,maxWidth),h=Math.Min(height+2,maxHeight);
            if(Math.Max(leftRoom,topRoom)<8)return Box.Empty;
            if(leftRoom>=w || leftRoom>0 && (double)leftRoom/w>=(double)topRoom/h) {
                w=Math.Min(w,leftRoom);
                return new Box(card.Left-gap-w,Math.Max(work.Top+gap,card.Bottom-gap-h),w,h);
            }
            h=Math.Min(h,topRoom);
            return new Box(Math.Max(work.Left+gap,card.Right-gap-w),card.Top-gap-h,w,h);
        }
        internal void Open(Box work,Box card,double scale) {
            var r=Placement(work,card,width,height,scale);
            if(r.Width<=2 || r.Height<=2)return;
            visibleWidth=r.Width-2;visibleHeight=r.Height-2;dpi=scale;
            viewport.Margin=new Thickness(1/dpi);
            image.Width=width/dpi;image.Height=height/dpi;
            Width=r.Width/dpi;Height=r.Height/dpi;
            Show();
            if(!NativeWin.SetWindowPos(new WindowInteropHelper(this).Handle,new IntPtr(-1),r.X,r.Y,r.Width,r.Height,0x10))
                throw new InvalidOperationException("Cannot show full-size preview");
            UpdateLayout();
        }
        internal static int Origin(double pos,double displayed,int pixels,int visible) {
            if(pixels<=visible || displayed<=0)return 0;
            return Math.Max(0,Math.Min(pixels-visible,(int)Math.Round(pos/displayed*pixels-visible*.5)));
        }
        internal void Follow(Point point,Size size) {
            if(!IsVisible)return;
            offset.X=-Origin(point.X,size.Width,width,visibleWidth)/dpi;
            offset.Y=-Origin(point.Y,size.Height,height,visibleHeight)/dpi;
        }
    }
}
