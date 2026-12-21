using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace HuanYi {
    internal sealed partial class ScreenshotEditor {
        int selected=-1,editing=-1,handle=-1;
        bool drawing;
        Point dragStart;
        Mark original;
        void Select(int index) {
            selected=document.At(index)==null?-1:index;
            surface.Selected=selected;
            surface.InvalidateVisual();RefreshHistory();
        }
        int HandleAt(Point p) {
            var points=document.Handles(document.At(selected));
            double best=surface.Unit*7;
            if(points.Length==4){
                // Keep a draggable centre even for a single small character.
                best=Math.Min(best,Math.Min((points[0]-points[1]).Length,(points[0]-points[3]).Length)*.4);
            }
            int hit=-1;
            for(int i=0;i<points.Length;i++){
                double distance=(points[i]-p).Length;
                if(distance<=best){hit=i;best=distance;}
            }
            return hit;
        }
        void UpdateCursor(Point? point) {
            if(drawing || panning)return;
            if(input==null && Keyboard.IsKeyDown(Key.Space)){layer.Cursor=Cursors.Hand;return;}
            if(point.HasValue) {
                int knob=HandleAt(point.Value);
                if(knob>=0 && input==null) {
                    layer.Cursor=document.At(selected).Tool==MarkTool.Arrow?Cursors.Cross:
                        (knob%2==0?Cursors.SizeNWSE:Cursors.SizeNESW);
                    return;
                }
                if(HitForTool(point.Value)>=0){layer.Cursor=Cursors.SizeAll;return;}
            }
            layer.Cursor=tool==MarkTool.Text?Cursors.IBeam:tool==MarkTool.Select?Cursors.Arrow:Cursors.Cross;
        }
        int HitForTool(Point p) {
            int hit=document.Hit(p,4*surface.Unit);
            if(tool!=MarkTool.Mosaic || hit<0)return hit;
            // Starting on a label should cover it, not move it.
            return document.At(hit).Tool==MarkTool.Mosaic && hit==selected?hit:-1;
        }
        void Down(object sender,MouseButtonEventArgs e) {
            if(drawing || panning || input!=null && (input.IsMouseOver || grip.IsMouseOver || resizeGrip.IsMouseOver))return;
            e.Handled=true;
            Point p=document.Clamp(e.GetPosition(layer));
            CommitText();
            layer.Focus();
            int knob=HandleAt(p);
            int index=knob>=0?selected:HitForTool(p);
            Select(index);
            if(index>=0 && document.At(index).Tool==MarkTool.Text && e.ClickCount==2){
                EditText(index);return;
            }
            if(index<0 && tool==MarkTool.Text){BeginText(p);return;}
            if(index<0 && tool==MarkTool.Select)return;
            UpdateCursor(p);
            if(!layer.CaptureMouse())return;
            StartDraft(p,knob);
        }
        void StartDraft(Point p,int knob) {
            original=document.At(selected);
            dragStart=p;handle=knob;drawing=true;
            surface.Replace=selected;
            surface.Draft=original!=null?original.Clone():new Mark{Tool=tool,A=p,B=p,Color=color,Weight=stroke};
            surface.InvalidateVisual();
        }
        void Move(object sender,MouseEventArgs e) {
            if(panning)return;
            var p=e.GetPosition(layer);
            if(!drawing){UpdateCursor(p);return;}
            if(e.LeftButton!=MouseButtonState.Pressed){CancelDraft();return;}
            MoveDraft(p);
        }
        void MoveDraft(Point p) {
            bool shift=(Keyboard.Modifiers&ModifierKeys.Shift)!=0;
            if(original!=null) {
                Vector delta=p-dragStart;
                if(delta.Length<surface.Unit*1.5)surface.Draft=original.Clone();
                else if(handle<0)surface.Draft=document.Moved(original,delta);
                else surface.Draft=document.Adjust(original,handle,document.Handles(original)[handle]+delta,shift);
                if(surface.Draft.Tool==MarkTool.Text)sizeLabel.Text=surface.Draft.FontSize.ToString("0")+" 号";
            }else {
                var mark=surface.Draft;
                mark.B=!shift?document.Clamp(p):(mark.Tool==MarkTool.Rectangle || mark.Tool==MarkTool.Mosaic)?document.Square(mark.A,p):document.SnapDirection(mark.A,p);
            }
            surface.InvalidateVisual();
        }
        void Up(object sender,MouseButtonEventArgs e) {
            if(!drawing)return;
            e.Handled=true;
            Point p=e.GetPosition(layer);
            MoveDraft(p);FinishDraft();UpdateCursor(p);
        }
        void FinishDraft(){
            var mark=surface.Draft;
            int index=surface.Replace;
            CancelDraft();
            if(mark==null || !mark.Visible)return;
            if(index>=0) {
                if(document.Replace(index,mark))Changed();
            }else if(document.Add(mark)){
                Select(document.Count-1);Changed();
            }
        }
        void CancelDraft(){
            if(!drawing)return;
            drawing=false;surface.Draft=null;surface.Replace=-1;
            original=null;handle=-1;
            if(layer.IsMouseCaptured)layer.ReleaseMouseCapture();
            surface.InvalidateVisual();UpdateStyles();
        }
        void KeyPress(object sender,KeyEventArgs e) {
            if(e.Key==Key.ImeProcessed || e.Key==Key.System || e.Key==Key.DeadCharProcessed || saving)return;
            bool ctrl=(Keyboard.Modifiers&ModifierKeys.Control)!=0;
            bool shift=(Keyboard.Modifiers&ModifierKeys.Shift)!=0;
            if(e.Key==Key.Escape){
                if(!e.IsRepeat)CopyAndClose();
                e.Handled=true;return;
            }
            if(panning || drawing)return;
            if(ctrl && shift && e.Key==Key.O){ToggleExtraction();e.Handled=true;return;}
            if(resultText.IsKeyboardFocusWithin) {
                if(ctrl && (e.Key==Key.C || e.Key==Key.Insert)){CopyResult();e.Handled=true;}
                else if(ctrl && e.Key==Key.S){Save();e.Handled=true;}
                return;
            }
            if(input!=null) {
                if(e.Key==Key.Enter && !shift){CommitText();e.Handled=true;}
                else if(ctrl && e.Key==Key.S){Save();e.Handled=true;}
                return;
            }
            if(ctrl) {
                switch(e.Key){
                    case Key.Z: if(shift)Redo();else Undo();break;
                    case Key.Y: Redo();break;
                    case Key.C: CopyNow(true);break;
                    case Key.S: Save();break;
                    case Key.D0: case Key.NumPad0: Fit();break;
                    case Key.D1: case Key.NumPad1: ZoomBy(1/zoom);break;
                    case Key.OemPlus: case Key.Add: ZoomBy(1.25);break;
                    case Key.OemMinus: case Key.Subtract: ZoomBy(.8);break;
                    default:return;
                }
            }else {
                switch(e.Key) {
                    case Key.Space:UpdateCursor(null);break;
                    case Key.Enter:TryFinish();break;
                    case Key.Delete:case Key.Back:Delete();break;
                    case Key.V:PickTool(MarkTool.Select);break;
                    case Key.A:PickTool(MarkTool.Arrow);break;
                    case Key.R:PickTool(MarkTool.Rectangle);break;
                    case Key.T:PickTool(MarkTool.Text);break;
                    case Key.M:PickTool(MarkTool.Mosaic);break;
                    case Key.F2:if(Styled!=null && Styled.Tool==MarkTool.Text)EditText(selected);break;
                    case Key.OemOpenBrackets:case Key.OemMinus:case Key.Subtract:ResizeStyle(-1);break;
                    case Key.OemCloseBrackets:case Key.OemPlus:case Key.Add:ResizeStyle(1);break;
                    case Key.Left:case Key.Right:case Key.Up:case Key.Down:
                        if(Styled==null)return;
                        int delta=shift?10:1;
                        var move=new Vector(e.Key==Key.Left?-delta:e.Key==Key.Right?delta:0,
                            e.Key==Key.Up?-delta:e.Key==Key.Down?delta:0);
                        if(document.Replace(selected,document.Moved(Styled,move)))Changed();
                        break;
                    default:return;
                }
            }
            e.Handled=true;
        }
    }
}
