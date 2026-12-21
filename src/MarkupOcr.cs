using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace HuanYi {
    internal sealed partial class ScreenshotEditor {
        readonly Func<string,bool> writeText;
        readonly Func<MarkupDocument,Func<bool>,string> readOriginal;
        readonly TextBlock ocrTitle=Popup.Txt("",13,Popup.ColorOf("#216252"),FontWeights.SemiBold);
        readonly TextBlock copyTitle=Popup.Txt("复制文字",13,Brushes.White,FontWeights.SemiBold);
        readonly TextBox resultText=new TextBox {
            FontFamily=MarkupDocument.TextFace,FontSize=16,Foreground=Popup.ColorOf("#183446"),IsReadOnly=true,
            BorderThickness=new Thickness(0),Background=Brushes.Transparent,TextWrapping=TextWrapping.Wrap,
            Padding=new Thickness(0,2,6,0),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            IsUndoEnabled=false,ContextMenu=null,IsReadOnlyCaretVisible=true,AllowDrop=false
        };
        Border extraction;
        Button scan,copyResult;
        int ocrGeneration;
        static int busyReaders;
        bool copiedText;
        double savedHeight,savedTop,expandedHeight,savedMinimum;

        void AddExtractionButton(Panel bar) {
            var path="M 1,6 L 1,2 5,2 M 13,2 L 17,2 17,6 M 1,12 L 1,16 5,16 M 13,16 L 17,16 17,12 M 5,6 L 13,6 M 9,6 L 9,13";
            scan=Chip(IconText("识别文字",path,accent,false),"识别图片文字，跳过打码内容  Ctrl + Shift + O",ToggleExtraction);
            scan.Margin=new Thickness(8,1,0,1);scan.Background=soft;
            bar.Children.Add(scan);
        }
        void BuildExtraction(DockPanel root) {
            var content=new DockPanel();
            extraction=new Border{Background=Popup.ColorOf("#F4FAF8"),BorderBrush=border,
                BorderThickness=new Thickness(0,1,0,0),Child=content,Padding=new Thickness(16,9,14,10),
                Height=142,Visibility=Visibility.Collapsed};
            DockPanel.SetDock(extraction,Dock.Bottom);root.Children.Add(extraction);
            var row=new DockPanel{Margin=new Thickness(0,0,0,5)};
            DockPanel.SetDock(row,Dock.Top);content.Children.Add(row);
            var close=Symbol("M 4,4 L 14,14 M 14,4 L 4,14","收起识别结果",HideExtraction);
            close.Margin=new Thickness(8,1,0,1);DockPanel.SetDock(close,Dock.Right);row.Children.Add(close);
            copyResult=Chip(copyTitle,"复制识别文字，选中部分文字可仅复制选区",CopyResult);
            copyResult.Background=accent;copyResult.Height=31;copyResult.MinWidth=90;
            DockPanel.SetDock(copyResult,Dock.Right);row.Children.Add(copyResult);
            ocrTitle.TextTrimming=TextTrimming.CharacterEllipsis;row.Children.Add(ocrTitle);
            System.Windows.Automation.AutomationProperties.SetName(resultText,"原图文字识别结果");
            resultText.PreviewMouseDown+=delegate{CommitText();};
            resultText.SelectionChanged+=delegate{RefreshCopyButton();};
            resultText.CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy,
                delegate(object s,ExecutedRoutedEventArgs e){e.Handled=true;CopyResult();},
                delegate(object s,CanExecuteRoutedEventArgs e){e.CanExecute=resultText.Text.Length>0;e.Handled=true;}));
            DataObject.AddCopyingHandler(resultText,delegate(object s,DataObjectCopyingEventArgs e){e.CancelCommand();});
            content.Children.Add(resultText);
        }
        static string RecognizeOriginal(MarkupDocument source,Func<bool> stop) {
            for(int i=0;i<300 && !RuntimeFiles.Ready && !stop();i++)Thread.Sleep(50);
            if(stop() || !RuntimeFiles.Ready)return null;
            using(var pixels=source.CopyOriginal())return ScreenOcr.Read(pixels,stop);
        }
        void RefreshCopyButton() {
            copyTitle.Text=resultText.SelectionLength>0?"复制选中":"复制文字";
            copyResult.IsEnabled=!String.IsNullOrWhiteSpace(resultText.Text);
        }
        void ToggleExtraction() {
            if(extraction.Visibility==Visibility.Visible){HideExtraction();return;}
            if(saving || drawing || panning || closed)return;
            CommitText();CancelDraft();
            if(!CheckMask())return;
            var snapshot=document.Snapshot(null,-1);
            int ticket=Interlocked.Increment(ref ocrGeneration);
            extraction.Visibility=Visibility.Visible;
            scan.BorderBrush=accent;
            ocrTitle.Text=snapshot.HasMosaic?"正在本机识别已打码图片…":"正在本机识别原图…";
            resultText.Text="";RefreshCopyButton();
            savedHeight=Height;savedTop=Top;savedMinimum=MinHeight;expandedHeight=0;
            if(IsLoaded && WindowState==WindowState.Normal) {
                var work=WorkArea();
                expandedHeight=Math.Max(Height,Math.Min(work.Height-16,Height+extraction.Height));
                Height=expandedHeight;
                Top=Math.Max(work.Top,Math.Min(savedTop,work.Bottom-Height-8));
            }
            if(IsLoaded)MinHeight=Math.Min(Height,MinHeight+extraction.Height);
            UpdateLayout();Reflow();
            Func<bool> stop=()=>Volatile.Read(ref ocrGeneration)!=ticket;
            if(Interlocked.Increment(ref busyReaders)>2) {
                Interlocked.Decrement(ref busyReaders);
                SetResult(null,"上一张截图正在结束，请稍后再试。");
                return;
            }
            ThreadPool.QueueUserWorkItem(delegate {
                string value=null;
                try { if(!stop())value=readOriginal(snapshot,stop); }
                catch(Exception) {value=null;}
                finally {Interlocked.Decrement(ref busyReaders);}
                if(stop() || Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke(DispatcherPriority.Normal,new Action(delegate{
                    if(stop() || closed)return;
                    SetResult(value,RuntimeFiles.Ready?"没有识别到清晰文字。请放大原页面后重新截图。":RuntimeFiles.Problem);
                }));
            });
        }
        void SetResult(string value,string error) {
            bool ok=!String.IsNullOrWhiteSpace(value);
            resultText.Text=ok?value:"";
            resultText.ScrollToHome();
            string name=ok?Languages.Name(value):null;
            ocrTitle.Text=ok?(document.HasMosaic?"打码后文字  ·  ":"原图文字  ·  ")+(name=="语种未确定"?"本机 OCR":name)+"  ·  请核对结果":error;
            ocrTitle.ToolTip=ocrTitle.Text;
            RefreshCopyButton();
        }
        void CopyResult(){
            if(!copyResult.IsEnabled || closed)return;
            CommitText();
            if(!copyResult.IsEnabled || !CheckMask())return;
            var text=resultText.SelectionLength>0?resultText.SelectedText:resultText.Text;
            bool ok=false;
            try {ok=writeText(text);}catch{}
            if(ok){
                copyTimer.Stop();dirty=false;copiedText=true;
                status.Text="复制图片";status.Foreground=accent;
            }
            copyTitle.Text=ok?"已复制文字":"点击重试";
        }
        void ClearExtraction() {
            Interlocked.Increment(ref ocrGeneration);
            resultText.Clear();ocrTitle.Text="";ocrTitle.ToolTip=null;
            RefreshCopyButton();
            extraction.Visibility=Visibility.Collapsed;scan.BorderBrush=Brushes.Transparent;
        }
        void HideExtraction(){
            ClearExtraction();
            if(IsLoaded)MinHeight=savedMinimum;
            if(WindowState==WindowState.Normal && expandedHeight>0 && Math.Abs(Height-expandedHeight)<1.5) {
                Height=savedHeight;Top=savedTop;
            }
            if(IsActive)layer.Focus();
            UpdateLayout();Reflow();
        }
    }
}
