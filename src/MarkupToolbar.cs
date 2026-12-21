using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HuanYi {
    internal sealed partial class ScreenshotEditor {
        readonly Dictionary<MarkTool,Button> tools=new Dictionary<MarkTool,Button>();
        readonly List<Button> colors=new List<Button>();
        Button undo,redo,delete,less,more;
        TextBlock sizeLabel;
        readonly Brush accent=Popup.ColorOf("#087968"),ink=Popup.ColorOf("#193345"),muted=Popup.ColorOf("#476070");
        readonly Brush soft=Popup.ColorOf("#E3F5EF"),border=Popup.ColorOf("#DBE5E9");
        static readonly string[] Swatches={"#EB3544","#F79521","#13A570","#2876EA","#223243","#FFFFFF"};
        static readonly string[] SwatchNames={"红色","橙色","绿色","蓝色","深灰","白色"};

        void BuildToolbar(DockPanel root) {
            var groups=new WrapPanel();
            var bar=new StackPanel{Orientation=Orientation.Horizontal};
            groups.Children.Add(bar);
            var host=new Border{Child=groups,Padding=new Thickness(11,9,11,9),Background=Brushes.White,
                BorderBrush=border,BorderThickness=new Thickness(0,0,0,1)};
            DockPanel.SetDock(host,Dock.Top);root.Children.Add(host);
            AddTool(bar,MarkTool.Select,"选择","M 2,1 L 15.6,9 9.5,10.5 6,16 Z","V");
            AddTool(bar,MarkTool.Arrow,"箭头","M 1,17 L 10,5.7 5,5 17,1 13.3,13 12,8 Z","A");
            AddTool(bar,MarkTool.Rectangle,"矩形","M 1,2 L 17,2 17,15 1,15 Z","R");
            AddTool(bar,MarkTool.Text,"文字","M 2,5 L 2,1 16,1 16,5 M 9,1 L 9,16 M 5,16 L 13,16","T");
            AddTool(bar,MarkTool.Mosaic,"马赛克","M 1,1 L 17,1 17,17 1,17 Z M 6.4,1 V 17 M 11.6,1 V 17 M 1,6.4 H 17 M 1,11.6 H 17","M");
            tools[MarkTool.Mosaic].ToolTip="马赛克  M  ·  拖动遮盖，导出时完全替换覆盖区域";
            bar=new StackPanel{Orientation=Orientation.Horizontal};
            groups.Children.Add(bar);Divider(bar);
            for(int i=0;i<Swatches.Length;i++) {
                var dot=new System.Windows.Shapes.Ellipse{Width=17,Height=17,Fill=Popup.ColorOf(Swatches[i]),
                    Stroke=Popup.ColorOf(i==5?"#96A8B2":"#15000000"),StrokeThickness=1};
                int index=i;
                var button=Chip(dot,SwatchNames[i],delegate{ChooseColor(index);});
                button.Width=28;button.Height=28;button.Padding=new Thickness(1);
                colors.Add(button);bar.Children.Add(button);
            }
            bar=new StackPanel{Orientation=Orientation.Horizontal};
            groups.Children.Add(bar);Divider(bar);
            var size=new StackPanel{Orientation=Orientation.Horizontal};
            less=Symbol("M 3,9 L 15,9","缩小字号或减细线条  [",delegate{ResizeStyle(-1);});
            more=Symbol("M 3,9 L 15,9 M 9,3 L 9,15","放大字号或加粗线条  ]",delegate{ResizeStyle(1);});
            less.Height=more.Height=27;less.Width=more.Width=26;
            size.Children.Add(less);
            sizeLabel=Popup.Txt("",12,ink,FontWeights.SemiBold);
            sizeLabel.Width=57;sizeLabel.TextAlignment=TextAlignment.Center;
            size.Children.Add(sizeLabel);size.Children.Add(more);
            bar.Children.Add(new Border{Child=size,CornerRadius=new CornerRadius(8),Background=Popup.ColorOf("#F2F6F8"),
                VerticalAlignment=VerticalAlignment.Center});
            bar=new StackPanel{Orientation=Orientation.Horizontal};
            groups.Children.Add(bar);Divider(bar);
            undo=Symbol("M 7,3 L 1,8 7,13 M 2,8 L 11,8 Q 17,8 17,15","撤销  Ctrl + Z",Undo);
            redo=Symbol("M 11,3 L 17,8 11,13 M 16,8 L 7,8 Q 1,8 1,15","重做  Ctrl + Y",Redo);
            delete=Symbol("M 2,4 L 16,4 M 7,2 L 11,2 M 4,5 L 5,16 13,16 14,5 M 8,8 L 8,13 M 10,8 L 10,13","删除选中标注  Delete",Delete);
            bar.Children.Add(undo);bar.Children.Add(redo);bar.Children.Add(delete);
            AddExtractionButton(bar);
            host.SizeChanged+=delegate{
                double width=host.ActualWidth;
                bool tight=width<809,medium=width<965;
                foreach(var pair in tools) {
                    var button=pair.Value;
                    bool show=width>=757 || pair.Key==MarkTool.Mosaic && width>=669 ||
                        pair.Key==MarkTool.Text && width>=706 || pair.Key==MarkTool.Arrow && width>=733;
                    ((StackPanel)button.Content).Children[1].Visibility=show?Visibility.Visible:Visibility.Collapsed;
                    double padding=tight?2:medium?4:9;
                    button.Padding=new Thickness(padding,4,padding,4);
                }
                foreach(var b in colors)b.Width=medium?22:28;
                undo.Width=redo.Width=delete.Width=tight?22:medium?24:31;
                sizeLabel.Width=medium?45:57;
                less.Width=more.Width=tight?22:26;
                scan.Padding=new Thickness(tight?5:9,4,tight?5:9,4);
                double gap=tight?2:medium?4:8;
                foreach(StackPanel section in groups.Children){
                    var line=section.Children[0] as Border;
                    if(line!=null)line.Margin=new Thickness(gap,0,gap,0);
                }
            };
        }
        void BuildFooter(DockPanel root) {
            var footer=new DockPanel();
            var frame=new Border{Child=footer,Background=Brushes.White,BorderBrush=border,
                BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(13,10,13,10)};
            DockPanel.SetDock(frame,Dock.Bottom);root.Children.Add(frame);
            var done=Chip(IconText("完成","M 2,9 L 7,14 16,4",Brushes.White,false),"完成并保留最后一次复制的内容  Enter  ·  复制图片并关闭  Esc",delegate{TryFinish();});
            done.Background=accent;done.MinWidth=86;
            DockPanel.SetDock(done,Dock.Right);footer.Children.Add(done);
            var save=Chip(IconText("保存","M 9,1 L 9,12 M 4,7 L 9,12 14,7 M 1,12 L 1,17 17,17 17,12",ink,false),"保存原尺寸 PNG  Ctrl + S",Save);
            save.BorderBrush=border;save.MinWidth=76;save.Margin=new Thickness(4,0,8,0);
            DockPanel.SetDock(save,Dock.Right);footer.Children.Add(save);
            var copyLabel=new StackPanel{Orientation=Orientation.Horizontal};
            copyLabel.Children.Add(ToolIcon("M 6,5 L 15,5 15,16 6,16 Z M 3,12 L 2,12 2,1 11,1 11,2",accent,false));
            status.Text="自动复制";status.Margin=new Thickness(6,0,0,0);copyLabel.Children.Add(status);
            var copy=Chip(copyLabel,"复制当前图片  Ctrl + C  ·  复制图片并关闭  Esc",delegate{CommitText();CopyNow(true);});
            copy.Background=soft;copy.Margin=new Thickness(2,0,4,0);
            DockPanel.SetDock(copy,Dock.Right);footer.Children.Add(copy);
            var zoom=ZoomControls();
            DockPanel.SetDock(zoom,Dock.Left);footer.Children.Add(zoom);
            frame.SizeChanged+=delegate{
                bool narrow=frame.ActualWidth<470;
                done.MinWidth=narrow?58:86;save.MinWidth=narrow?54:76;
                zoom.Visibility=narrow?Visibility.Collapsed:Visibility.Visible;
                hint.Visibility=frame.ActualWidth<610?Visibility.Collapsed:Visibility.Visible;
            };
            hint.TextTrimming=TextTrimming.CharacterEllipsis;hint.TextAlignment=TextAlignment.Center;
            hint.Margin=new Thickness(9,0,9,0);footer.Children.Add(hint);
        }
        Button Chip(object label,string tip,Action click) {
            var button=new Button{Content=label,ToolTip=tip,Padding=new Thickness(9,4,9,4),
                FontSize=13,FontWeight=FontWeights.Medium,Height=34,MinWidth=22,Cursor=Cursors.Hand,
                Background=Brushes.Transparent,Foreground=ink,Margin=new Thickness(1),BorderBrush=Brushes.Transparent,
                BorderThickness=new Thickness(1),VerticalAlignment=VerticalAlignment.Center,Focusable=false};
            System.Windows.Automation.AutomationProperties.SetName(button,tip);
            var template=new ControlTemplate(typeof(Button));
            var shell=new FrameworkElementFactory(typeof(Border));
            shell.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
            shell.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            shell.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
            shell.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(Control.BorderThicknessProperty));
            shell.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
            var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            shell.AppendChild(presenter);template.VisualTree=shell;
            var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};
            hover.Setters.Add(new Setter(Control.BorderBrushProperty,Popup.ColorOf("#84B9B3")));template.Triggers.Add(hover);
            var press=new Trigger{Property=Button.IsPressedProperty,Value=true};
            press.Setters.Add(new Setter(UIElement.OpacityProperty,.64));template.Triggers.Add(press);
            var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.29));template.Triggers.Add(disabled);
            button.Template=template;button.Click+=delegate{click();};
            return button;
        }
        void Divider(Panel parent) {
            parent.Children.Add(new Border{Width=1,Height=21,Margin=new Thickness(8,0,8,0),Background=border,VerticalAlignment=VerticalAlignment.Center});
        }
        static FrameworkElement ToolIcon(string path,Brush brush,bool filled) {
            var box=new Grid{Width=18,Height=18};
            box.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Stroke=brush,StrokeThickness=filled?.7:1.7,
                Fill=filled?brush:null,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
            return box;
        }
        Button Symbol(string path,string tip,Action click) {
            var button=Chip(ToolIcon(path,muted,false),tip,click);
            button.Width=31;button.Padding=new Thickness(1);return button;
        }
        StackPanel IconText(string text,string path,Brush brush,bool filled) {
            var stack=new StackPanel{Orientation=Orientation.Horizontal};
            stack.Children.Add(ToolIcon(path,brush,filled));
            var title=Popup.Txt(text,13,brush,FontWeights.SemiBold);title.Margin=new Thickness(6,0,0,0);
            stack.Children.Add(title);return stack;
        }
        void AddTool(Panel panel,MarkTool mode,string text,string path,string key) {
            var b=Chip(IconText(text,path,ink,mode==MarkTool.Arrow),text+"  "+key,delegate{PickTool(mode);});
            tools.Add(mode,b);panel.Children.Add(b);
        }
        void PickTool(MarkTool mode) {
            CommitText();CancelDraft();tool=mode;
            if(mode==MarkTool.Mosaic && extraction.Visibility==Visibility.Visible)HideExtraction();
            if(mode!=MarkTool.Select)Select(-1);
            foreach(var pair in tools) {
                pair.Value.Background=pair.Key==mode?soft:Brushes.Transparent;
                pair.Value.BorderBrush=pair.Key==mode?Popup.ColorOf("#97D8C4"):Brushes.Transparent;
            }
            UpdateCursor(null);RefreshHistory();
        }
        Mark Styled {get{return typing??document.At(selected);}}
        bool MaskStyle {get{return Styled!=null?Styled.Tool==MarkTool.Mosaic:tool==MarkTool.Mosaic;}}
        void UpdateStyles() {
            var mark=Styled;
            Color current=mark==null?color:mark.Color;
            for(int i=0;i<colors.Count;i++){
                colors[i].IsEnabled=!MaskStyle;
                colors[i].Opacity=MaskStyle?.32:1;
                bool active=!MaskStyle && current==((SolidColorBrush)Popup.ColorOf(Swatches[i])).Color;
                colors[i].BorderBrush=active?accent:Brushes.Transparent;
                colors[i].Background=active?soft:Brushes.Transparent;
            }
            if(MaskStyle) {
                sizeLabel.Text="遮盖";
                less.IsEnabled=more.IsEnabled=false;
                return;
            }
            bool text=mark!=null?mark.Tool==MarkTool.Text:tool==MarkTool.Text;
            double value=text?(mark==null?fontSize:mark.FontSize):(mark==null?stroke:mark.Weight);
            sizeLabel.Text=value.ToString("0",CultureInfo.InvariantCulture)+(text?" 号":" px");
            less.IsEnabled=value>(text?6:1);more.IsEnabled=value<(text?256:30);
        }
        void ChooseColor(int index) {
            if(MaskStyle)return;
            color=((SolidColorBrush)Popup.ColorOf(Swatches[index])).Color;
            if(input!=null){typing.Color=color;input.Foreground=new SolidColorBrush(color);PositionInput();ScheduleCopy();}
            else if(document.At(selected)!=null) {
                var updated=document.At(selected).Clone();updated.Color=color;
                if(document.Replace(selected,updated))Changed();
            }
            UpdateStyles();
        }
        void ResizeStyle(int direction) {
            if(MaskStyle)return;
            Mark mark=Styled;
            bool text=mark!=null?mark.Tool==MarkTool.Text:tool==MarkTool.Text;
            if(text)fontSize=Math.Min(256,Math.Max(6,(mark==null?fontSize:mark.FontSize)+direction*2));
            else stroke=Math.Min(30,Math.Max(1,(mark==null?stroke:mark.Weight)+direction));
            if(input!=null){
                typing=document.SizedText(typing,fontSize);
                input.FontSize=fontSize;PositionInput();ScheduleCopy();
            }else if(mark!=null) {
                var next=text?document.SizedText(mark,fontSize):mark.Clone();
                if(!text)next.Weight=stroke;
                if(document.Replace(selected,next))Changed();
            }
            UpdateStyles();
        }
        void RefreshHistory() {
            undo.IsEnabled=document.HasUndo || typing!=null && typing.Visible;
            redo.IsEnabled=document.HasRedo && typing==null;
            delete.IsEnabled=selected>=0 || typing!=null && typing.Visible;
            var mark=Styled;
            hint.Text=typing!=null?"拖绿柄移动或缩放，回车确认，Shift + 回车换行":
                MaskStyle?(privateCapture?"框住隐私，核对后按 Esc 复制并关闭":"拖动遮盖，建议多留一圈边缘") :
                mark!=null?(mark.Tool==MarkTool.Text?"拖动文字或角点，双击可修改":"拖动标记或控制点，Delete 删除"):
                tool==MarkTool.Text?"单击输入文字，双击可修改":
                tool==MarkTool.Rectangle?"按住 Shift 画正方形":
                tool==MarkTool.Select?"拖动标记，拖角点调整大小":"Shift 对齐箭头，Esc 复制并关闭";
            hint.ToolTip=hint.Text;UpdateStyles();
        }
    }
}
