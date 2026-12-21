using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace HuanYi {
    internal sealed partial class Trial : Window {
        internal event Action Toggle;
        internal event Action<CaptureMode> Capture;
        readonly Brush dark=Popup.ColorOf("#163336"), teal=Popup.ColorOf("#087864"), gray=Popup.ColorOf("#4F686B");
        readonly TextBlock status,button;
        readonly Border pill;
        readonly Brush background=Popup.ColorOf("#F3F8F7");
        static readonly string[] samples={"Hello, how are you today?","도서관은 월요일에 문을 닫습니다.","订单已提交，当前状态显示为 Pending","今日はいい天気ですね。","Merci pour votre aide !","¿Dónde está la estación de tren?"};
        internal readonly TextBox[] examples=new TextBox[samples.Length];
        static readonly string[] names={"英语","韩语","混合","日语","法语","西语"};
        internal Trial() {
            Title="划词翻译";
            FontFamily=new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            ResizeMode=ResizeMode.CanMinimize;SizeToContent=SizeToContent.Height;Width=504;
            Background=background;UseLayoutRounding=true;SnapsToDevicePixels=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            var panel=new StackPanel {Margin=new Thickness(21,20,21,18)};
            Content=new ScrollViewer {Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=Math.Max(280,SystemParameters.WorkArea.Height-52)};
            var head=new StackPanel();
            panel.Children.Add(new Border{Background=Popup.Header(),CornerRadius=new CornerRadius(16),
                Padding=new Thickness(19,16,18,16),Margin=new Thickness(0,0,0,14),Child=head});
            var row=new DockPanel();head.Children.Add(row);
            var state=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            status=Popup.Txt("",12,teal,FontWeights.Medium);
            state.Children.Add(status);
            button=Popup.Txt("",12,teal,FontWeights.SemiBold);
            button.Margin=new Thickness(10,0,0,0);
            state.Children.Add(button);
            pill=new Border{Child=state,Background=Popup.ColorOf("#DDF3EB"),CornerRadius=new CornerRadius(18),
                Padding=new Thickness(12,7,12,7),Cursor=Cursors.Hand,VerticalAlignment=VerticalAlignment.Center};
            pill.MouseLeftButtonUp+=delegate{if(Toggle!=null)Toggle();};
            DockPanel.SetDock(pill,Dock.Right);row.Children.Add(pill);
            row.Children.Add(Popup.Txt("划词翻译",23,Brushes.White,FontWeights.Bold));
            help=Popup.Txt("拖选下面任意一句，松开鼠标查看语种和中文译文。",13,Popup.ColorOf("#D8F5EC"),FontWeights.Normal);
            help.Margin=new Thickness(0,9,0,0);head.Children.Add(help);
            var list=new StackPanel();
            var middle=new Grid();
            panel.Children.Add(middle);
            examplesPanel=new Border{Background=Brushes.White,BorderThickness=new Thickness(1),
                BorderBrush=Popup.ColorOf("#D9E7E3"),CornerRadius=new CornerRadius(13),Child=list,Padding=new Thickness(17,3,17,3)};
            middle.Children.Add(examplesPanel);
            middle.Children.Add(MakeEditor());
            for(int i=0;i<samples.Length;i++){
                if(i>0)list.Children.Add(new Border{Height=1,Background=Popup.ColorOf("#E6EEEB")});
                var item=new DockPanel {Margin=new Thickness(0,11,0,11)};
                var lang=Popup.Txt(names[i],12,teal,FontWeights.SemiBold);
                lang.HorizontalAlignment=HorizontalAlignment.Center;
                item.Children.Add(new Border{Child=lang,Width=43,Height=24,VerticalAlignment=VerticalAlignment.Center,
                    CornerRadius=new CornerRadius(7),Background=Popup.ColorOf("#E6F6F2"),Margin=new Thickness(0,0,12,0)});
                examples[i]=new TextBox{Text=samples[i],FontFamily=new FontFamily("Segoe UI, Malgun Gothic, Yu Gothic UI, Microsoft YaHei UI"),
                    IsReadOnly=true,Focusable=true,Background=Brushes.White,BorderThickness=new Thickness(0),
                    FontSize=17,Foreground=dark,CaretBrush=Brushes.Transparent,VerticalAlignment=VerticalAlignment.Center,
                    Padding=new Thickness(0,2,0,2),SelectionBrush=Popup.ColorOf("#137AC0"),
                    SelectionOpacity=0.48};
                item.Children.Add(examples[i]);list.Children.Add(item);
            }
            var captureRow=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=3,Margin=new Thickness(-4,13,-4,0)};
            foreach(var mode in CaptureCommand.All)captureRow.Children.Add(CaptureButton(mode));
            panel.Children.Add(captureRow);
            tips=Popup.Txt(DefaultTips,13,gray,FontWeights.Normal);
            tips.TextWrapping=TextWrapping.Wrap;tips.LineHeight=22;tips.Margin=new Thickness(0,17,0,9);
            panel.Children.Add(tips);
            var note=Popup.Txt("数据只在本机处理，不上传。框选截图时按住 Shift 可先打码再复制。",12,teal,FontWeights.Normal);
            note.TextWrapping=TextWrapping.Wrap;panel.Children.Add(note);
            SetState(false);
            PreviewKeyDown+=HandleKey;
        }
        internal void SetState(bool pause) {
            status.Text=pause?"已暂停":"离线运行中";
            button.Text=pause?"恢复":"暂停";
            pill.Background=Popup.ColorOf(pause?"#F9EACD":"#DDF3EB");
        }
    }
}
