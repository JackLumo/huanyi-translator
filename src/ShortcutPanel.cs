using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HuanYi {
    internal sealed partial class Trial {
        const string DefaultTips="点卡片标题启动，点快捷键更改。截图自动复制，点右下角预览可标注，编辑时按 Esc 复制图片并关闭。";
        readonly TextBlock help,tips;
        readonly Border examplesPanel;
        readonly TextBlock[] keys=new TextBlock[3], conflicts=new TextBlock[3];
        readonly Border[] cards=new Border[3];
        readonly Button[] editButtons=new Button[3], modifierButtons=new Button[3];
        readonly int[] bits={CaptureShortcut.Ctrl,CaptureShortcut.Alt,CaptureShortcut.Shift};
        readonly List<int> options=new List<int>(CaptureShortcut.Keys());
        readonly ComboBox letter=new ComboBox();
        readonly Brush warning=Popup.ColorOf("#A34A09");
        readonly Brush active=Popup.ColorOf("#E0F4EE");
        readonly Brush idle=Popup.ColorOf("#EFF4F5");
        readonly Brush rule=Popup.ColorOf("#D9E7E3");
        CaptureShortcut[] shortcuts=ShortcutFile.Defaults();
        Border editPanel;
        TextBlock editTitle,preview,feedback;
        Button saveButton;
        int modifiers;
        CaptureMode editing;
        bool setting;
        internal bool Editing { get {return editPanel.Visibility==Visibility.Visible;} }
        internal Func<CaptureMode,CaptureShortcut,string> ChangeKey;

        Button ActionButton(string name,UIElement face,Action run,Brush background,Brush hover) {
            var template=new ControlTemplate(typeof(Button));
            var border=new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
            border.SetValue(Border.BorderBrushProperty,Brushes.Transparent);
            border.SetValue(Border.BorderThicknessProperty,new Thickness(1));
            var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            presenter.SetValue(ContentPresenter.ContentProperty,new TemplateBindingExtension(ContentControl.ContentProperty));
            border.AppendChild(presenter);
            border.Name="surface";
            template.VisualTree=border;
            var over=new Trigger {Property=UIElement.IsMouseOverProperty,Value=true};
            over.Setters.Add(new Setter(Border.BackgroundProperty,hover,"surface"));
            template.Triggers.Add(over);
            var focused=new Trigger {Property=UIElement.IsKeyboardFocusedProperty,Value=true};
            focused.Setters.Add(new Setter(Border.BorderBrushProperty,Popup.ColorOf("#22A588"),"surface"));
            template.Triggers.Add(focused);
            var button=new Button {Content=face,Template=template,Cursor=Cursors.Hand,Background=background,
                Padding=new Thickness(9,6,9,6),FocusVisualStyle=null};
            button.Click+=delegate{run();};
            AutomationProperties.SetName(button,name);
            return button;
        }
        Button LabelButton(string name,Action run,bool primary) {
            var label=Popup.Txt(name,14,primary?Brushes.White:dark,FontWeights.SemiBold);
            label.HorizontalAlignment=HorizontalAlignment.Center;
            return ActionButton(name,label,run,primary?teal:idle,Popup.ColorOf(primary?"#086352":"#DCF0EA"));
        }
        Border CaptureButton(CaptureMode mode) {
            int i=(int)mode;
            var box=new StackPanel();
            string title=CaptureCommand.Title(mode);
            var top=new DockPanel();
            var conflict=Popup.Txt("已占用",11.5,warning,FontWeights.SemiBold);
            conflict.Visibility=Visibility.Collapsed;
            conflicts[i]=conflict;
            DockPanel.SetDock(conflict,Dock.Right);
            top.Children.Add(conflict);
            top.Children.Add(Popup.Txt(title,14.5,dark,FontWeights.SemiBold));
            var launch=ActionButton("启动"+title,top,delegate{if(Capture!=null)Capture(mode);},Brushes.Transparent,active);
            launch.ToolTip="点击启动"+title;
            launch.Padding=new Thickness(7,4,7,5);
            box.Children.Add(launch);
            var line=new DockPanel();
            var change=Popup.Txt("更改",11.5,teal,FontWeights.SemiBold);
            DockPanel.SetDock(change,Dock.Right);
            change.Margin=new Thickness(3,0,0,0);
            line.Children.Add(change);
            var key=Popup.Txt(shortcuts[i].ToString(),12,teal,FontWeights.Medium);
            keys[i]=key;
            var fit=new Viewbox {Child=key,MaxWidth=76,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,
                HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
            line.Children.Add(fit);
            var choose=ActionButton("更改"+title+"快捷键",line,()=>BeginEdit(mode),
                Popup.ColorOf("#F1F8F6"),Popup.ColorOf("#D0EEE5"));
            choose.Height=30;
            choose.Padding=new Thickness(7,3,7,3);
            choose.ToolTip="更改"+title+"快捷键";
            editButtons[i]=choose;box.Children.Add(choose);
            var item=new Border {Child=box,Background=Brushes.White,Padding=new Thickness(5,4,5,6),
                Margin=new Thickness(4,0,4,0),CornerRadius=new CornerRadius(11),
                BorderThickness=new Thickness(1),BorderBrush=rule};
            cards[i]=item;
            return item;
        }
        internal void SetKeys(CaptureShortcut[] current,Func<CaptureMode,bool> available) {
            shortcuts=(CaptureShortcut[])current.Clone();
            foreach(var mode in CaptureCommand.All) {
                int i=(int)mode;
                bool ok=available(mode);
                string full=current[i].ToString();
                keys[i].Text=full.Length>10?full.Replace(" + ","+"):full;
                keys[i].Foreground=ok?teal:warning;
                conflicts[i].Visibility=ok?Visibility.Collapsed:Visibility.Visible;
                editButtons[i].Background=Popup.ColorOf(ok?"#F1F8F6":"#FFF2E3");
                string hint=full+(ok?"，点击更改":" 未能注册。点这里更改，或点上方标题直接启动。");
                editButtons[i].ToolTip=hint;
                AutomationProperties.SetName(editButtons[i],CaptureCommand.Title(mode)+" "+hint);
            }
        }
        Border MakeEditor() {
            var panel=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
            editTitle=Popup.Txt("",17,dark,FontWeights.SemiBold);
            panel.Children.Add(editTitle);
            var hint=Popup.Txt("点击选择组合键和主键，或直接按下新组合。",13,gray,FontWeights.Normal);
            hint.Margin=new Thickness(0,6,0,14);panel.Children.Add(hint);
            var row=new StackPanel {Orientation=Orientation.Horizontal};
            string[] names={"Ctrl","Alt","Shift"};
            for(int i=0;i<bits.Length;i++) {
                int bit=bits[i];
                var toggle=LabelButton(names[i],delegate{modifiers^=bit;UpdateChoice();},false);
                toggle.Padding=new Thickness(3,4,3,4);
                toggle.Width=71;toggle.Height=36;
                toggle.Margin=new Thickness(0,0,7,0);
                modifierButtons[i]=toggle;
                row.Children.Add(toggle);
            }
            var plus=Popup.Txt("+",18,gray,FontWeights.Medium);
            plus.Margin=new Thickness(5,0,12,0);row.Children.Add(plus);
            foreach(int vk in options)letter.Items.Add(CaptureShortcut.Name(vk));
            letter.Width=110;letter.Height=36;letter.MaxDropDownHeight=225;
            letter.Foreground=dark;letter.FontSize=15;
            letter.VerticalContentAlignment=VerticalAlignment.Center;
            letter.Padding=new Thickness(10,0,0,0);
            letter.SelectionChanged+=delegate{if(!setting)UpdateChoice();};
            AutomationProperties.SetName(letter,"主键");
            row.Children.Add(letter);
            panel.Children.Add(row);
            preview=Popup.Txt("",20,teal,FontWeights.SemiBold);
            preview.HorizontalAlignment=HorizontalAlignment.Center;
            panel.Children.Add(new Border{Child=preview,Padding=new Thickness(8,9,8,9),
                Background=Popup.ColorOf("#ECF7F4"),CornerRadius=new CornerRadius(9),Margin=new Thickness(0,15,0,8)});
            feedback=Popup.Txt("",12.5,gray,FontWeights.Normal);
            feedback.TextWrapping=TextWrapping.Wrap;feedback.LineHeight=19;feedback.MinHeight=40;
            panel.Children.Add(feedback);
            var actions=new DockPanel {Margin=new Thickness(0,5,0,0)};
            var reset=LabelButton("恢复默认",delegate{PreviewShortcut(CaptureShortcut.Default(editing));},false);
            reset.ToolTip="填入此功能的默认组合，保存后生效";
            reset.Width=94;
            DockPanel.SetDock(reset,Dock.Left);actions.Children.Add(reset);
            saveButton=LabelButton("保存",SaveKey,true);saveButton.Width=84;
            DockPanel.SetDock(saveButton,Dock.Right);actions.Children.Add(saveButton);
            var cancel=LabelButton("取消",EndEdit,false);
            cancel.Width=80;cancel.Margin=new Thickness(0,0,8,0);
            cancel.HorizontalAlignment=HorizontalAlignment.Right;actions.Children.Add(cancel);
            panel.Children.Add(actions);
            editPanel=new Border {Child=panel,Background=Brushes.White,BorderThickness=new Thickness(1),
                BorderBrush=rule,CornerRadius=new CornerRadius(13),Padding=new Thickness(20,13,20,13),
                Visibility=Visibility.Collapsed};
            return editPanel;
        }
        internal void BeginEdit(CaptureMode mode) {
            if(Editing && mode==editing){EndEdit();return;}
            editing=mode;
            editTitle.Text="更改快捷键  ·  "+CaptureCommand.Title(mode);
            help.Text="只更改当前功能。保存后立即生效，下次启动仍可使用。";
            tips.Text="按下已被占用的组合可能触发其他程序，建议用鼠标选。按 Esc 可取消。";
            examplesPanel.Visibility=Visibility.Hidden;
            editPanel.Visibility=Visibility.Visible;
            foreach(var target in CaptureCommand.All)cards[(int)target].BorderBrush=target==mode?teal:rule;
            PreviewShortcut(shortcuts[(int)mode]);
            editPanel.BringIntoView();
        }
        internal void EndEdit() {
            if(!Editing)return;
            letter.IsDropDownOpen=false;
            editPanel.Visibility=Visibility.Collapsed;
            examplesPanel.Visibility=Visibility.Visible;
            foreach(var card in cards)card.BorderBrush=rule;
            help.Text="拖选下面任意一句，松开鼠标查看语种和中文译文。";
            tips.Text=DefaultTips;
            editButtons[(int)editing].Focus();
        }
        internal void PreviewShortcut(CaptureShortcut key) {
            if(!Editing)return;
            setting=true;
            modifiers=key.Modifiers;
            letter.SelectedIndex=options.IndexOf(key.Key);
            setting=false;
            UpdateChoice();
        }
        CaptureShortcut Choice() {
            return new CaptureShortcut(modifiers,letter.SelectedIndex>=0?options[letter.SelectedIndex]:0);
        }
        void UpdateChoice() {
            for(int i=0;i<bits.Length;i++) {
                bool selected=(modifiers&bits[i])!=0;
                var button=modifierButtons[i];
                button.Background=selected?Popup.ColorOf("#CCEEE3"):idle;
                var label=(TextBlock)button.Content;
                label.Foreground=selected?teal:dark;
                label.Text=(selected?"✓ ":"")+(bits[i]==CaptureShortcut.Ctrl?"Ctrl":bits[i]==CaptureShortcut.Alt?"Alt":"Shift");
                AutomationProperties.SetItemStatus(button,selected?"已选中":"未选中");
            }
            var candidate=Choice();
            preview.Text=candidate.ToString();
            string problem=candidate.Problem;
            foreach(var mode in CaptureCommand.All)if(mode!=editing && shortcuts[(int)mode].Equals(candidate))
                problem="这个组合已用于「"+CaptureCommand.Title(mode)+"」，请换一个。";
            saveButton.IsEnabled=problem==null;
            saveButton.Opacity=problem==null?1:.5;
            feedback.Text=problem??(modifiers==CaptureShortcut.Ctrl?"只用 Ctrl 可能覆盖常用操作，建议加上 Shift。":
                "保存时会检查系统占用情况。若有冲突，原设置不变。");
            feedback.Foreground=problem==null?gray:warning;
        }
        internal void SaveKey() {
            if(!Editing || !saveButton.IsEnabled)return;
            var candidate=Choice();
            string error=ChangeKey==null?"暂时无法更改，请稍后重试。":ChangeKey(editing,candidate);
            if(error!=null){feedback.Text=error;feedback.Foreground=warning;return;}
            EndEdit();
            tips.Text=CaptureCommand.Title(editing)+" 快捷键已保存为 "+candidate+"。点卡片标题也可以启动。";
        }
        void HandleKey(object sender,KeyEventArgs e) {
            if(letter.IsDropDownOpen)return;
            Key key=e.Key==Key.System?e.SystemKey:e.Key;
            if(key==Key.Escape) {
                e.Handled=true;
                if(Editing)EndEdit();else Close();
                return;
            }
            if(!Editing)return;
            var mods=Keyboard.Modifiers;
            if(key==Key.Enter && mods==ModifierKeys.None) {
                if(Keyboard.FocusedElement==letter || Keyboard.FocusedElement is Button &&
                    Array.IndexOf(editButtons,Keyboard.FocusedElement as Button)<0)return;
                e.Handled=true;
                if(!e.IsRepeat)SaveKey();
                return;
            }
            int vk=KeyInterop.VirtualKeyFromKey(key);
            if(!options.Contains(vk) || (mods&ModifierKeys.Windows)!=0)return;
            e.Handled=true;
            if(e.IsRepeat)return;
            PreviewShortcut(new CaptureShortcut(mods==ModifierKeys.None?modifiers:(int)mods,vk));
        }
    }
}
