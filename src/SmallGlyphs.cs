using System;
using System.Drawing;
using System.Linq;
using System.Text;
using Result=HuanYi.LineReader.Result;

namespace HuanYi {
    internal static partial class LocalOcr {
        static bool Paper(Highlight.Sample image,Rectangle box,int x,int y) {
            return !box.Contains(x,y) || image.Mask[image.Width*y+x]>205;
        }
        static bool Ink(Highlight.Sample image,Rectangle box,int x,int y) {
            return box.Contains(x,y) && image.Mask[image.Width*y+x]<90;
        }
        // In small bitmap fonts the handakuten is a hollow 3x3 diamond.
        // Two diagonal strokes can share the same centre. Require clear
        // corners and margins above and to the right, in source pixels.
        static bool Ring(Highlight.Sample image,Rectangle box,double position) {
            int d=image.Scale>0?image.Scale:image.GlyphScale;
            if(d<1 || box.Height<7*d || box.Height>17*d)return false;
            int from=box.Left+Math.Max(1,(int)((position-box.Left-box.Height*.10)/d))*d;
            int to=Math.Min(box.Right-d,(int)(position+box.Height*.60));
            int bottom=box.Top+(int)(box.Height*.32);
            for(int y=box.Top+d;y<=bottom;y+=d) {
                for(int x=from;x<to;x+=d) {
                    if(!Paper(image,box,x,y) || !Ink(image,box,x-d,y) || !Ink(image,box,x+d,y)
                        || !Ink(image,box,x,y-d) || !Ink(image,box,x,y+d))continue;
                    if(Paper(image,box,x-d,y-d) && Paper(image,box,x+d,y-d)
                        && Paper(image,box,x+d,y+d) && Paper(image,box,x-d,y+d)
                        && Paper(image,box,x-d,y-2*d) && Paper(image,box,x+d,y-2*d)
                        && Paper(image,box,x+2*d,y-d) && Paper(image,box,x+2*d,y+d)
                        && Paper(image,box,x,y-2*d) && Paper(image,box,x+2*d,y))return true;
                }
            }
            return false;
        }
        internal static string ReadMarks(Highlight.Sample image,Rectangle row,Result result) {
            const string plain="ハヒフヘホバビブベボはひふへほばびぶべぼ";
            const string marked="パピプペポパピプペポぱぴぷぺぽぱぴぷぺぽ";
            string text=result.Text;
            if(result.Position.Count<text.Length)return text;
            char[] changed=null;
            for(int i=0;i<text.Length;i++) {
                int c=plain.IndexOf(text[i]);
                if(c<0 || !Ring(image,row,result.Position[i]))continue;
                if(changed==null)changed=text.ToCharArray();
                changed[i]=marked[c];
            }
            return changed==null?text:new String(changed);
        }
        static void RefineKana(Highlight.Sample image,Rectangle row,Result result,Func<bool> stop) {
            if(!result.Text.Any(Kana))return;
            result.Text=ReadMarks(image,row,result);
            string raw=result.Text;
            // A second crop may resolve one uncertain character in a short label.
            // Keep numbers, punctuation, and any mixed-script text unchanged here.
            if(result.Low>=.89 || result.Score<.77 || raw.Length<3 || raw.Length>16 ||
                !raw.All(Kana) || Known(raw))return;
            var retry=Run("line",image,row,stop,.23);
            if(retry.Score<Math.Max(.85,result.Score-.03) || retry.Text.Length!=raw.Length ||
                !retry.Text.All(Kana) || !Known(retry.Text))return;
            int diff=0;
            for(int i=0;i<raw.Length;i++) {
                if(raw[i]==retry.Text[i])continue;
                if(i>=result.Confidence.Count || result.Confidence[i]>=.90)return;
                diff++;
            }
            if(diff==1)result.Text=retry.Text;
        }
        // Restore a space before digits only when a clear band separates
        // the preceding Hangul syllable from the number in the source.
        internal static string KoreanSpacing(Highlight.Sample image,Rectangle row,Result result) {
            string text=result.Text;
            if(result.Position.Count<text.Length || row.Height<7)return text;
            StringBuilder output=null;
            int start=0;
            for(int i=1;i<text.Length;i++) {
                if(!Hangul(text[i-1]) || text[i]<'0' || text[i]>'9')continue;
                double a=result.Position[i-1],b=result.Position[i];
                if(b-a<row.Height*.9 || b-a>row.Height*1.65)continue;
                int gap=0,right=Math.Min(row.Right,(int)Math.Ceiling(b));
                for(int x=Math.Max(row.Left,(int)a);x<right;x++) {
                    int y=row.Top;
                    while(y<row.Bottom && image.Mask[image.Width*y+x]>172)y++;
                    gap=y==row.Bottom?gap+1:0;
                    if(gap<row.Height*.46 || Math.Abs(x+1-gap*.5-(a+b)*.5)>row.Height*.20)continue;
                    if(output==null)output=new StringBuilder();
                    output.Append(text,start,i-start).Append(' ');
                    start=i;
                    break;
                }
            }
            return output==null?text:output.Append(text,start,text.Length-start).ToString();
        }
    }
}
