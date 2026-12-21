using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace HuanYi {
    internal sealed partial class ScreenshotEditor {
        sealed class Surface:FrameworkElement {
            readonly MarkupDocument document;
            internal Mark Draft;
            internal int Selected=-1,Replace=-1;
            internal double Unit=1;
            internal Surface(MarkupDocument value) {
                document=value;Width=value.Width;Height=value.Height;
                SnapsToDevicePixels=true;
            }
            protected override void OnRender(DrawingContext dc) {
                document.Paint(dc,Draft,Replace,false);
                var mark=Selected<0?null:(Selected==Replace?Draft:document.At(Selected));
                if(mark==null || !mark.Visible)return;
                var teal=Popup.ColorOf("#087968");
                var rim=new Pen(teal,1.6*Unit);
                if(mark.Tool!=MarkTool.Arrow){
                    var box=document.Bounds(mark);
                    box.Inflate(Unit*2,Unit*2);
                    dc.DrawRectangle(null,new Pen(Popup.ColorOf("#C8FFFFFF"),2*Unit),box);
                    var line=new Pen(teal,Unit){DashStyle=new DashStyle(new[]{4.0,3.0},0)};
                    dc.DrawRectangle(null,line,box);
                }
                var handles=document.Handles(mark);
                double radius=4.2*Unit;
                if(handles.Length==4)
                    radius=Math.Min(radius,Math.Min((handles[0]-handles[1]).Length,(handles[0]-handles[3]).Length)*.27);
                foreach(var p in handles)
                    dc.DrawEllipse(Brushes.White,rim,p,radius,radius);
            }
        }

        readonly ScrollViewer viewer=new ScrollViewer {
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,
            CanContentScroll=false,PanningMode=PanningMode.None,Focusable=false
        };
        readonly TextBlock zoomLabel=Popup.Txt("100%",12,Popup.ColorOf("#264556"),FontWeights.SemiBold);
        Button fitButton;
        double zoom=1;
        bool fit=true,panning;
        Point panStart;
        Vector scrollStart;
        readonly DispatcherTimer previewTimer=new DispatcherTimer(DispatcherPriority.Background);

        internal static Size WindowForImage(int w,int h,double dpi,Size work,double insetX,double insetY,double minWidth) {
            double width=Math.Max(1,work.Width-insetX-32),height=Math.Max(1,work.Height-insetY-32);
            double fitted=Math.Min(width/w,height/h);
            // Avoid soft fractional enlargement just to reach a nominal window
            // width. Prefer physical pixels, then whole multiples for small crops.
            double desired=w/dpi>=600?1:Math.Max(1,Math.Round(864*dpi/w));
            double limit=fitted*dpi;
            double scale=Math.Min(limit,desired);
            if(limit<desired && limit>=1 && Math.Floor(limit)*w/dpi>=Math.Max(580,minWidth-insetX))
                scale=Math.Floor(limit);
            return new Size(Math.Max(minWidth,insetX+Math.Ceiling(w*scale-1e-7)/dpi),
                insetY+Math.Ceiling(h*scale-1e-7)/dpi);
        }
        Rect WorkArea() {
            var work=System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle).WorkingArea;
            var dpi=VisualTreeHelper.GetDpi(this);
            return new Rect(work.X/dpi.DpiScaleX,work.Y/dpi.DpiScaleY,work.Width/dpi.DpiScaleX,work.Height/dpi.DpiScaleY);
        }
        void SizeForImage(bool initial) {
            if(!IsLoaded || WindowState!=WindowState.Normal)return;
            var work=WorkArea();
            for(int pass=0;pass<3;pass++){
                UpdateLayout();
                double dpi=VisualTreeHelper.GetDpi(this).DpiScaleX;
                double dx=ActualWidth-viewer.ActualWidth,dy=ActualHeight-viewer.ActualHeight;
                Size target=WindowForImage(document.Width,document.Height,dpi,work.Size,dx,dy,MinWidth);
                bool retainWidth=!initial && viewer.ActualWidth>0;
                if(retainWidth) {
                    target.Width=ActualWidth;
                    target.Height=Math.Min(work.Height-20,dy+Math.Ceiling(viewer.ActualWidth*document.Height/document.Width*dpi)/dpi);
                }
                MinHeight=dy+Math.Min(22,Math.Max(3,target.Height-dy));
                double w=Math.Max(MinWidth,target.Width),h=Math.Max(MinHeight,target.Height);
                if(Math.Abs(w-ActualWidth)<.6/dpi && Math.Abs(h-ActualHeight)<.6/dpi)break;
                double x=Left+(ActualWidth-w)*.5,y=Top+(ActualHeight-h)*.5;
                Width=w;Height=h;
                Left=Math.Max(work.Left,Math.Min(work.Right-w,x));
                Top=Math.Max(work.Top,Math.Min(work.Bottom-h,y));
            }
        }
        void BuildViewport(DockPanel root) {
            previewTimer.Interval=TimeSpan.FromMilliseconds(65);
            previewTimer.Tick+=delegate{UpdatePreview();};
            Closed+=delegate{previewTimer.Stop();previewVersion++;background.Source=null;};
            viewer.Background=Popup.ColorOf("#EDF2F5");
            var field=new Grid();
            field.Children.Add(new Border{Child=layer,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
            viewer.Content=field;root.Children.Add(viewer);
            viewer.SizeChanged+=delegate{Reflow();};
            viewer.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e) {
                e.Handled=true;
                if(drawing || panning || e.Delta==0)return;
                if((Keyboard.Modifiers&ModifierKeys.Control)!=0 && Styled!=null) {
                    ResizeStyle(Math.Sign(e.Delta));return;
                }
                ZoomAt(zoom*Math.Pow(1.25,e.Delta/120.0),e.GetPosition(viewer));
            };
            viewer.PreviewMouseDown+=delegate(object sender,MouseButtonEventArgs e) {
                if(drawing || panning)return;
                if(e.ChangedButton!=MouseButton.Middle &&
                    !(e.ChangedButton==MouseButton.Left && input==null && Keyboard.IsKeyDown(Key.Space)))return;
                if(!viewer.CaptureMouse())return;
                panStart=e.GetPosition(viewer);scrollStart=new Vector(viewer.HorizontalOffset,viewer.VerticalOffset);
                viewer.Cursor=Cursors.Hand;panning=true;e.Handled=true;
            };
            viewer.PreviewMouseMove+=delegate(object sender,MouseEventArgs e) {
                if(!panning)return;
                Vector delta=panStart-e.GetPosition(viewer);
                viewer.ScrollToHorizontalOffset(scrollStart.X+delta.X);
                viewer.ScrollToVerticalOffset(scrollStart.Y+delta.Y);e.Handled=true;
            };
            viewer.PreviewMouseUp+=delegate(object sender,MouseButtonEventArgs e) {
                if(panning){StopPan();e.Handled=true;}
            };
            viewer.LostMouseCapture+=delegate{if(panning)StopPan();};
            viewer.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                if(!layer.IsMouseOver && !panning && !drawing){CommitText();Select(-1);}
            };
        }
        FrameworkElement ZoomControls() {
            var panel=new StackPanel{Orientation=Orientation.Horizontal};
            panel.Children.Add(Symbol("M 3,9 L 15,9","缩小预览  Ctrl + −",delegate{ZoomBy(.8);}));
            var reset=Chip(zoomLabel,"按原始像素查看  Ctrl + 1",delegate{ZoomBy(1/zoom);});
            reset.Width=52;reset.Padding=new Thickness(2);
            panel.Children.Add(reset);
            panel.Children.Add(Symbol("M 3,9 L 15,9 M 9,3 L 9,15","放大预览  Ctrl + +",delegate{ZoomBy(1.25);}));
            fitButton=Symbol("M 2,7 L 2,2 7,2 M 11,2 L 16,2 16,7 M 16,11 L 16,16 11,16 M 7,16 L 2,16 2,11",
                "等比铺满编辑区  Ctrl + 0",Fit);
            fitButton.Margin=new Thickness(5,1,1,1);panel.Children.Add(fitButton);
            return panel;
        }
        void StopPan(){
            if(!panning)return;
            panning=false;viewer.Cursor=null;
            if(viewer.IsMouseCaptured)viewer.ReleaseMouseCapture();
            UpdateCursor(null);
        }
        void Fit(){fit=true;SizeForImage(false);Reflow();}
        void ZoomBy(double factor){ZoomAt(zoom*factor,new Point(viewer.ViewportWidth/2,viewer.ViewportHeight/2));}
        void ZoomAt(double target,Point screen) {
            if(panning || drawing)return;
            var anchor=viewer.TranslatePoint(screen,layer);
            fit=false;zoom=Math.Max(.025,Math.Min(Math.Max(16,viewer.ActualWidth*VisualTreeHelper.GetDpi(this).DpiScaleX/document.Width*2),target));
            if(Math.Abs(zoom-1)<.015)zoom=1;
            Reflow();viewer.UpdateLayout();
            Vector delta=layer.TranslatePoint(anchor,viewer)-screen;
            viewer.ScrollToHorizontalOffset(viewer.HorizontalOffset+delta.X);
            viewer.ScrollToVerticalOffset(viewer.VerticalOffset+delta.Y);
        }
        int previewVersion;
        void UpdatePreview(){
            previewTimer.Stop();
            if(zoom<=1 || closed)return;
            int ticket=++previewVersion;
            int w=(int)Math.Round(document.Width*zoom),h=(int)Math.Round(document.Height*zoom);
            System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                BitmapSource image=null;
                try{
                    if(System.Threading.Volatile.Read(ref previewVersion)!=ticket)return;
                    image=MarkupPreview.Enlarge(document.Original,w,h);
                }catch{return;}
                if(image==null || Dispatcher.HasShutdownStarted || System.Threading.Volatile.Read(ref previewVersion)!=ticket)return;
                Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{
                    if(closed || previewVersion!=ticket)return;
                    background.Source=image;
                    RenderOptions.SetBitmapScalingMode(background,BitmapScalingMode.NearestNeighbor);
                }));
            });
        }
        void Reflow(){
            if(viewer.ActualHeight<1 || viewer.ActualWidth<1)return;
            double dpi=VisualTreeHelper.GetDpi(this).DpiScaleX;
            viewer.VerticalScrollBarVisibility=viewer.HorizontalScrollBarVisibility=fit?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;
            if(fit) {
                zoom=Math.Min(viewer.ActualWidth*dpi/document.Width,viewer.ActualHeight*dpi/document.Height);
                double nearest=Math.Round(zoom);
                if(nearest>=1 && Math.Abs(nearest-zoom)*Math.Max(document.Width,document.Height)<.5)zoom=nearest;
            }
            double scale=zoom/dpi;
            surface.Unit=1/scale;
            layer.LayoutTransform=new ScaleTransform(scale,scale);
            previewTimer.Stop();
            previewVersion++;
            var preview=background.Source as BitmapSource;
            if(preview!=null && (preview.PixelWidth!=Math.Round(document.Width*zoom) ||
                preview.PixelHeight!=Math.Round(document.Height*zoom)))background.Source=document.Original;
            bool wholePixels=zoom>=1 && Math.Abs(zoom-Math.Round(zoom))<.000001;
            if(background.Source==document.Original && zoom>1 && !wholePixels &&
                document.Width*zoom*document.Height*zoom<=1600000)previewTimer.Start();
            RenderOptions.SetBitmapScalingMode(background,background.Source!=document.Original || wholePixels?
                BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality);
            zoomLabel.Text=(zoom*100).ToString(zoom<.1?"0.#":"0",CultureInfo.InvariantCulture)+"%";
            zoomLabel.FontSize=zoomLabel.Text.Length>5?10:12;
            fitButton.Background=fit?soft:Brushes.Transparent;
            Title=String.Format("截图标注   ·   {0} × {1} px   ·   划词翻译",document.Width,document.Height);
            if(input!=null)PositionInput();
            surface.InvalidateVisual();
        }
    }
}
