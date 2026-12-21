using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace HuanYi {
    internal sealed partial class ScreenshotEditor : Window {
        readonly MarkupDocument document;
        readonly Func<MarkupDocument,bool> write;
        readonly Surface surface;
        readonly Image background;
        readonly Canvas layer;
        readonly TextBlock status=Popup.Txt("",12,Popup.ColorOf("#107463"),FontWeights.Medium);
        readonly TextBlock hint=Popup.Txt("",12,Popup.ColorOf("#526B7B"),FontWeights.Normal);
        readonly DispatcherTimer copyTimer=new DispatcherTimer(DispatcherPriority.Background);
        MarkTool tool=MarkTool.Arrow;
        Color color=Color.FromRgb(235,53,68);
        double stroke=4,fontSize=24;
        TextBox input;
        Mark typing;
        bool dirty=true,closed,saving,hadMosaic;
        readonly bool privateCapture;
        internal bool NeedsConfirmation {get{return privateCapture && dirty;}}
        bool MissingMask {get{return (privateCapture || hadMosaic) && !document.HasMosaic;}}
        bool CheckMask() {
            if(!MissingMask)return true;
            hint.Text="请先完全遮盖隐私，或点右上角 × 放弃截图";
            status.Text="请先打码";
            status.Foreground=Popup.ColorOf("#A34A09");
            return false;
        }
        int retries;
        internal bool IsEditing {get{return drawing || panning || saving || input!=null;}}
        internal ScreenshotEditor(MarkupDocument model,Func<MarkupDocument,bool> clipboard,
            Func<string,bool> textClipboard=null,Func<MarkupDocument,Func<bool>,string> recognize=null,
            bool privateCapture=false,bool alreadyCopied=false) {
            this.privateCapture=privateCapture;
            hadMosaic=model.HasMosaic;
            dirty=privateCapture || !alreadyCopied;
            document=model;write=clipboard;
            writeText=textClipboard??Popup.CopyExtraction;readOriginal=recognize??RecognizeOriginal;
            Title="截图标注  ·  划词翻译";
            FontFamily=MarkupDocument.TextFace;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            double dpi=VisualTreeHelper.GetDpi(this).DpiScaleX;
            MinWidth=342;MinHeight=162;
            var initial=WindowForImage(model.Width,model.Height,dpi,SystemParameters.WorkArea.Size,16,153,MinWidth);
            Width=initial.Width;Height=initial.Height;
            Background=Brushes.White;UseLayoutRounding=true;SnapsToDevicePixels=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            var root=new DockPanel();Content=root;
            layer=new Canvas{Width=model.Width,Height=model.Height,ClipToBounds=true,Background=Brushes.White,Focusable=true,
                UseLayoutRounding=false,SnapsToDevicePixels=true};
            background=new Image{Width=model.Width,Height=model.Height,Source=model.Original,Stretch=Stretch.Fill,
                SnapsToDevicePixels=true,IsHitTestVisible=false};
            layer.Children.Add(background);
            surface=new Surface(model);layer.Children.Add(surface);
            BuildToolbar(root);BuildFooter(root);BuildExtraction(root);BuildViewport(root);
            layer.MouseLeftButtonDown+=Down;
            layer.MouseMove+=Move;
            layer.MouseLeftButtonUp+=Up;
            layer.LostMouseCapture+=delegate{if(drawing)CancelDraft();};
            copyTimer.Tick+=delegate{CopyNow(false);};
            PickTool(privateCapture?MarkTool.Mosaic:MarkTool.Arrow);UpdateStyles();RefreshHistory();
            if(privateCapture)status.Text="请先打码";
            else if(alreadyCopied)status.Text="已自动复制";
            PreviewKeyDown+=KeyPress;
            PreviewKeyUp+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Space && !panning)UpdateCursor(null);};
            Loaded+=delegate{
                SizeForImage(true);Reflow();
                if(zoom>1 && document.Count==0){
                    double factor=Math.Min(1,1.25/zoom);
                    fontSize=Math.Max(8,Math.Round(24*factor));stroke=Math.Max(1,Math.Round(4*factor));
                    UpdateStyles();
                }
                CopyNow(false);
            };
            DpiChanged+=delegate{Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(Reflow));};
            Deactivated+=delegate{if(!saving && !closed){StopPan();CancelDraft();CommitText();CopyNow(false);}};
            Closing+=delegate{StopPan();CancelDraft();CommitText();if(!closed && dirty)CopyNow(false);};
            Closed+=delegate{closed=true;copyTimer.Stop();ClearExtraction();};
        }
        void Changed(){
            surface.InvalidateVisual();RefreshHistory();
            if((hadMosaic || document.HasMosaic) && extraction.Visibility==Visibility.Visible)HideExtraction();
            hadMosaic|=document.HasMosaic;
            dirty=true;retries=0;CopyNow(false);
        }
        void ScheduleCopy() {
            dirty=true;retries=0;
            if(MissingMask || privateCapture){copyTimer.Stop();status.Text=MissingMask?"请先打码":"复制打码图";return;}
            status.Text="正在更新图片…";
            copyTimer.Stop();copyTimer.Interval=TimeSpan.FromMilliseconds(170);copyTimer.Start();
        }
        bool CopyNow(bool force) {
            copyTimer.Stop();
            if(closed || !dirty && !force)return !dirty;
            if(!CheckMask())return false;
            if(privateCapture && !force) {
                status.Text="复制打码图";status.Foreground=accent;
                hint.Text="隐私截图  ·  核对后按 Esc 或完成复制";
                return false;
            }
            bool ok=false;
            try {
                ok=write(document.Snapshot(typing,editing));
            }catch{}
            dirty=!ok;
            if(ok){copiedText=false;RefreshCopyButton();}
            status.Text=ok?(document.HasMosaic?"已复制打码图":force?"已复制图片":"已自动复制"):"点击重试";
            status.Foreground=ok?accent:Popup.ColorOf("#BC4419");
            if(!ok && !privateCapture && IsActive && retries++<3){
                copyTimer.Interval=TimeSpan.FromMilliseconds(180);
                copyTimer.Start();
            }
            return ok;
        }
        void Undo(){CommitText();CancelDraft();Select(-1);if(document.Undo())Changed();}
        void Redo(){CommitText();CancelDraft();Select(-1);if(document.Redo())Changed();}
        void Delete(){
            CommitText();CancelDraft();
            int index=selected;Select(-1);
            if(document.Remove(index))Changed();
        }
        void Save(){
            CommitText();if(!CheckMask())return;saving=true;
            try {
                var dialog=new Microsoft.Win32.SaveFileDialog{Title="保存标注图片",Filter="PNG 图片 (*.png)|*.png",
                    FileName="截图-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png",AddExtension=true,DefaultExt=".png",OverwritePrompt=true};
                if(dialog.ShowDialog(this)!=true)return;
                File.WriteAllBytes(dialog.FileName,ImageClipboard.EncodePng(document.Render(null)));
                status.Text=copiedText?"复制图片":privateCapture && dirty?"已保存 · 复制":dirty?"点击重试":"已保存 · 已复制";
            } catch {status.Text="保存失败，请重试";}
            finally{saving=false;}
        }
        internal bool CopyAndClose() {
            if(saving || closed)return false;
            StopPan();
            if(drawing)FinishDraft();
            CommitText();
            // Esc means "copy the visible image", even if OCR text or another
            // application has replaced the clipboard since the last edit.
            if(!CopyNow(true))return false;
            Close();return true;
        }
        internal bool TryFinish(){
            if(saving || closed)return false;
            CommitText();
            if(!CopyNow(privateCapture && dirty))return false;
            Close();return true;
        }
    }
}
