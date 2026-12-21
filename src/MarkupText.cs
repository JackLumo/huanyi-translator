using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HuanYi {
    internal sealed partial class ScreenshotEditor {
        Border grip,resizeGrip;
        void BeginText(Point p) {
            p.X=Math.Max(0,Math.Min(p.X,document.Width-fontSize*1.8));
            p.Y=Math.Max(0,Math.Min(p.Y,document.Height-fontSize*1.5));
            StartText(new Mark{Tool=MarkTool.Text,A=p,B=p,Color=color,FontSize=fontSize,Text=""},-1);
        }
        void EditText(int index) {
            var mark=document.At(index);
            if(mark==null || mark.Tool!=MarkTool.Text)return;
            StartText(mark.Clone(),index);
        }
        void StartText(Mark mark,int index) {
            typing=mark;editing=index;surface.Replace=index;
            var edit=new TextBox {
                FontFamily=MarkupDocument.TextFace,FontSize=mark.FontSize,FontWeight=FontWeights.SemiBold,
                Foreground=new SolidColorBrush(mark.Color),CaretBrush=accent,
                BorderBrush=accent,BorderThickness=new Thickness(1),Padding=new Thickness(0),
                MaxLength=1600,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Cursor=Cursors.IBeam,
                Text=mark.Text??""
            };
            input=edit;
            var dots=ToolIcon("M 4,6 L 4.4,6 M 9,6 L 9.4,6 M 14,6 L 14.4,6 M 4,12 L 4.4,12 M 9,12 L 9.4,12 M 14,12 L 14.4,12",Brushes.White,false);
            grip=new Border{Child=new Viewbox{Child=dots},Background=accent,CornerRadius=new CornerRadius(4),
                Cursor=Cursors.SizeAll,ToolTip="拖动文字，工具栏 + / − 调整字号"};
            resizeGrip=new Border{Child=new Viewbox{Child=ToolIcon("M 4,13 L 13,4 M 9,14 L 14,9",Brushes.White,false)},
                Background=accent,CornerRadius=new CornerRadius(4),Cursor=Cursors.SizeNWSE,ToolTip="拖动调整文字大小"};
            AttachGrip(grip,false);AttachGrip(resizeGrip,true);
            layer.Children.Add(edit);layer.Children.Add(grip);layer.Children.Add(resizeGrip);
            edit.TextChanged+=delegate {
                if(edit!=input)return;
                typing.Text=edit.Text;
                typing=document.SizedText(typing,typing.FontSize);
                PositionInput();RefreshHistory();ScheduleCopy();
            };
            edit.SizeChanged+=delegate{if(edit==input)PositionInput();};
            PositionInput();Select(index);
            edit.Focus();Keyboard.Focus(edit);edit.CaretIndex=edit.Text.Length;
        }
        void AttachGrip(Border knob,bool sizing) {
            Point origin=new Point();Mark before=null;
            knob.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){
                e.Handled=true;
                if(!knob.CaptureMouse())return;
                origin=e.GetPosition(layer);before=typing.Clone();
            };
            knob.MouseMove+=delegate(object s,MouseEventArgs e){
                if(input==null || !knob.IsMouseCaptured || before==null)return;
                Vector delta=e.GetPosition(layer)-origin;
                if(sizing) {
                    var bounds=document.Bounds(before);
                    var diagonal=new Vector(Math.Max(24*surface.Unit,bounds.Width),Math.Max(10*surface.Unit,bounds.Height));
                    double scale=1+Vector.Multiply(diagonal,delta)/diagonal.LengthSquared;
                    typing=document.SizedText(before,before.FontSize*scale);
                    input.FontSize=fontSize=typing.FontSize;UpdateStyles();
                }else typing=document.Moved(before,delta);
                PositionInput();ScheduleCopy();e.Handled=true;
            };
            knob.MouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs e){
                if(knob.IsMouseCaptured && input!=null){knob.ReleaseMouseCapture();input.Focus();CopyNow(false);e.Handled=true;}
            };
        }
        void PositionInput(){
            var p=typing.A;
            input.Background=typing.Color.R+typing.Color.G+typing.Color.B>650?Popup.ColorOf("#EA263543"):Popup.ColorOf("#EDFCFFFE");
            double room=Math.Max(1,document.Width-p.X+6);
            input.MinWidth=Math.Min(90*surface.Unit,room);input.MaxWidth=room;
            input.MaxHeight=Math.Max(1,document.Height-p.Y+3);
            Canvas.SetLeft(input,p.X-3);Canvas.SetTop(input,p.Y-1);
            double w=Math.Min(document.Width,28*surface.Unit),h=Math.Min(document.Height,18*surface.Unit);
            grip.Width=w;grip.Height=h;
            double x=p.X,y=p.Y-h;
            if(y<0){
                if(p.X>=w){x=p.X-w;y=p.Y;}
                else y=Math.Min(document.Height-h,document.Bounds(typing).Bottom+2*surface.Unit);
            }
            Canvas.SetLeft(grip,Math.Max(0,Math.Min(document.Width-w,x)));
            Canvas.SetTop(grip,Math.Max(0,Math.Min(document.Height-h,y)));
            resizeGrip.Width=h;resizeGrip.Height=h;
            Canvas.SetLeft(resizeGrip,Math.Max(0,Math.Min(document.Width-h,p.X+input.ActualWidth-5)));
            Canvas.SetTop(resizeGrip,Math.Max(0,Math.Min(document.Height-h,p.Y+input.ActualHeight-3)));
        }
        void CommitText() {
            if(input==null)return;
            var edit=input;input=null;
            var mark=typing;typing=null;
            int index=editing;editing=-1;surface.Replace=-1;
            if(grip.IsMouseCaptured)grip.ReleaseMouseCapture();
            if(resizeGrip.IsMouseCaptured)resizeGrip.ReleaseMouseCapture();
            layer.Children.Remove(grip);layer.Children.Remove(resizeGrip);grip=resizeGrip=null;
            layer.Children.Remove(edit);
            bool changed=index>=0?(mark.Visible?document.Replace(index,mark):document.Remove(index)):document.Add(mark);
            Select(!mark.Visible?-1:index>=0?index:document.Count-1);
            if(changed)Changed();
            else if(dirty)CopyNow(false);
            if(IsActive)layer.Focus();
        }
    }
}
