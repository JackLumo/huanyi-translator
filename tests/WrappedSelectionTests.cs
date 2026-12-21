using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;

namespace HuanYi {
    internal static class WrappedSelectionTests {
        // Render two disjoint selection rectangles with an unrelated line
        // between the endpoints. The test never touches the screen.
        static Bitmap Render(Color highlight,Color text,Color outside) {
            var bmp=new Bitmap(530,104,PixelFormat.Format32bppRgb);
            using(var g=Graphics.FromImage(bmp))
            using(var bg=new SolidBrush(highlight))
            using(var fg=new SolidBrush(text))
            using(var other=new SolidBrush(outside))
            using(var font=new Font("Segoe UI",16,FontStyle.Regular,GraphicsUnit.Pixel)){
                g.Clear(Color.White);
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.DrawString("Unselected text",font,other,162,29);
                g.DrawString("Another label",font,other,152,51);
                g.FillRectangle(bg,427,28,67,22);
                g.FillRectangle(bg,34,50,110,22);
                g.DrawString("North",font,fg,429,28,StringFormat.GenericTypographic);
                g.DrawString("Station",font,fg,36,50,StringFormat.GenericTypographic);
            }
            return bmp;
        }
        internal static void Core(Action<bool,string> check) {
            check(Highlight.JoinSoftBreak("Market\nSquare")=="Market Square","soft wrap");
            check(Highlight.JoinSoftBreak("Open.\nClosed")=="Open.\nClosed","sentence break");
            check(Highlight.JoinSoftBreak("A\n\nB")=="A\n\nB","paragraph break");
            check(Highlight.JoinSoftBreak("8\n30")=="8\n30","number boundary");
            check(Highlight.JoinSoftBreak("入口\nExit")=="入口\nExit","script boundary");
            check(Highlight.JoinSoftBreak("one\ntwo\nthree")=="one\ntwo\nthree","three lines");
            var names=ProperNames.Parse(new[]{"# comment","River  Gate\t河门\t英语","river gate\t重复",
                "invalid","New Road\tno translation","x\t未知","Hill Park\t山丘公园","空白\t无"});
            check(names.Count==2,"local name validation");
            check(names["river gate"].Chinese=="河门" && names["RIVER GATE"].Language=="英语","exact name and language");
            check(!names.ContainsKey("River") && names["Hill Park"].Language=="","optional language");
            var a=new Point(427,42);
            var b=new Point(144,54);
            foreach(Color color in new[]{Color.LightBlue,Color.RoyalBlue,Color.LightGray}) {
                Color fg=color==Color.RoyalBlue?Color.White:Color.Black;
                using(var image=Render(color,fg,Color.Black))
                using(var clean=Render(color,fg,Color.White)) {
                    var first=Highlight.Mask(image,a,b,false,()=>false);
                    var reverse=Highlight.Mask(image,b,a,false,()=>false);
                    var only=Highlight.Mask(clean,a,b,false,()=>false);
                    check(first!=null && first.Wrapped && !first.Single,"opposite edges");
                    check(first!=null && reverse!=null && first.Mask.SequenceEqual(reverse.Mask),"reverse drag");
                    check(first!=null && only!=null && first.Mask.SequenceEqual(only.Mask),"exclude surrounding pixels");
                    check(Highlight.Mask(image,a,b,false,()=>true)==null,"cancel selection");
                }
            }
            // Hide the first stroke against the left edge and cover an entire
            // scanline in the second row. Both strokes must survive masking.
            using(var image=new Bitmap(420,84,PixelFormat.Format32bppRgb)) {
                using(var g=Graphics.FromImage(image)) {
                    g.Clear(Color.White);
                    g.FillRectangle(Brushes.LightBlue,343,18,40,18);
                    g.FillRectangle(Brushes.LightBlue,25,36,65,18);
                    g.FillRectangle(Brushes.Black,343,22,2,10);
                    g.FillRectangle(Brushes.Black,350,22,2,10);
                    g.FillRectangle(Brushes.Black,25,44,65,1);
                    g.FillRectangle(Brushes.Black,88,40,2,10);
                }
                var sample=Highlight.Mask(image,new Point(343,26),new Point(90,44),false,()=>false);
                check(sample!=null && sample.Wrapped,"ink against edges");
                if(sample!=null){
                    int k=sample.GlyphScale;
                    check(sample.Mask[((22-18+8)*sample.Width+343-25+8)*k]<60,"initial stroke");
                    check(sample.Mask[((44-18+8)*sample.Width+45-25+8)*k]<60,"ink row");
                }
            }
        }
        internal static void Runtime(Action<bool,string> check) {
            using(var image=Render(Color.LightBlue,Color.Black,Color.Black)){
                var text=Highlight.FromBitmap(image,new Point(427,40),new Point(144,59),false,()=>false);
                check(text=="North Station","read across opposite margins");
            }
        }
    }
}
