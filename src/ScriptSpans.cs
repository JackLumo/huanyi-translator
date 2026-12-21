using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using Result=HuanYi.LineReader.Result;

namespace HuanYi {
    internal static partial class LocalOcr {
        static bool Quote(char c){return "“”‘’\"「」".IndexOf(c)>=0;}
        static bool Punct(char c){return "，。！？；：、".IndexOf(c)>=0;}
        static bool Kana(char c){return c>='\u3041' && c<='\u30ff';}
        static double Pitch(Result text,Rectangle row) {
            var d=new List<double>();
            for(int i=1;i<text.Text.Length;i++){
                if(!Pick.Han(text.Text[i-1]) || !Pick.Han(text.Text[i]))continue;
                double dist=text.Position[i]-text.Position[i-1];
                if(dist>row.Height*.58 && dist<row.Height*1.4)d.Add(dist);
            }
            if(d.Count==0)return row.Height;
            d.Sort();return d[d.Count/2];
        }
        static int Cut(Highlight.Sample img,Rectangle rect,double expected,double radius) {
            int best=rect.Left;
            double cost=Double.MaxValue;
            int from=Math.Max(rect.Left,(int)(expected-radius)),to=Math.Min(rect.Right-1,(int)(expected+radius));
            for(int x=from;x<=to;x++){
                double here=Math.Abs(expected-x)/radius;
                for(int y=rect.Top;y<rect.Bottom;y++)if(img.Mask[y*img.Width+x]<158)here+=.38;
                if(here<cost){cost=here;best=x;}
            }
            return best;
        }
        static Rectangle Inner(Highlight.Sample image,Rectangle rect,Result main,double pitch,int before,int after) {
            int left=rect.Left,right=rect.Right;
            if(before>=0) {
                char c=main.Text[before];
                double split=main.Position[before]+pitch*(Quote(c)?.15:Punct(c)?.35:.51);
                left=Cut(image,rect,Math.Min(split,right-1),pitch*(Quote(c)?.17:.28));
            }
            if(after<main.Text.Length) {
                char c=main.Text[after];
                double split=main.Position[after]-pitch*(Quote(c)?.25:Punct(c)?.25:.52);
                right=Cut(image,rect,Math.Max(rect.Left,split),pitch*(Quote(c)?.18:Punct(c)?.20:.3));
            }
            if(right<=left+3)return Rectangle.Empty;
            return OcrLayout.Bounds(image,Rectangle.FromLTRB(left,rect.Top,right,rect.Bottom));
        }
        static bool Known(string text){return !String.IsNullOrWhiteSpace(text) && UiText.Lookup(text)!=null;}
        static bool IsLatin(char c){return c<=0x24f && Char.IsLetter(c) || c>=0x1e00 && c<=0x1eff;}
        static Result Refined(string model,Highlight.Sample image,Rectangle rect,Func<bool> stop,double padding=.13){
            var first=Run(model,image,rect,stop,padding);
            if(first.Low>.88 || first.Score>.78 && Known(first.Text))return first;
            var second=Run(model,image,rect,stop,.235);
            if(second.Score>.7 && Known(second.Text) && !Known(first.Text))return second;
            return second.Score>first.Score?second:first;
        }
        static string Reread(Highlight.Sample img,Rectangle span,string raw,bool missing,bool weak,bool hangul,bool hasKana,Func<bool> stop) {
            if(span.Width<5 || span.Height<7 || span.Width<span.Height*.31)return null;
            if(hangul || missing || weak && raw.Any(Pick.Han)){
                var k=Refined("korean",img,span,stop,.16);
                bool credible=k.Text.Any(Hangul) && k.Text.All(c=>Hangul(c) || Char.IsDigit(c) || " .?!,".Contains(c)) &&
                    (k.Score>=.86 && k.Low>=.44 || k.Score>.64 && Known(k.Text));
                if(credible && (hangul || k.Score>.96 || Known(k.Text)) && SameDigits(k.Text,raw) &&
                    Density(k.Text,span)>.56 && (k.Text.Length>=2 || k.Score>.94 || Known(k.Text)))return k.Text;
            }
            if(hasKana) {
                var result=Refined("line",img,span,stop,.18);
                if(result.Text.Any(Kana) && SameDigits(result.Text,raw) && result.Score>.79 && Known(result.Text))return result.Text;
            }
            if(raw.Any(c=>c>127 && !Pick.Han(c) && Char.IsLetter(c)) && !hasKana || raw.Any(IsLatin) && (weak || missing)){
                var vi=Refined("viet",img,span,stop,.17);
                if(Viet(vi.Text) && SameDigits(raw,vi.Text) && (vi.Score>=.90 || vi.Score>.70 && Known(vi.Text)))return vi.Text;
            }
            if(missing || weak || raw.Any(IsLatin) && !Known(raw) && raw.Length<=7){
                foreach(string model in new[]{"cyrillic","thai","arabic"}){
                    var r=model=="thai"?Refined(model,img,span,stop):Run(model,img,span,stop);
                    if(model=="arabic")r.Text=ArabicOrder(r.Text);
                    if(!Regex.IsMatch(r.Text,@"[\u0400-\u052f\u0e00-\u0e7f\u0600-\u06ff]{2}") ||
                        !SameDigits(raw,r.Text))continue;
                    if(r.Score>.72 && Known(r.Text) || (missing || weak) && r.Score>=.95 && r.Low>=.68)return r.Text;
                }
            }
            return null;
        }
        // Treat reliable ideographs and punctuation as boundaries. A large
        // distance between two emitted characters may be a missing word.
        // Check the corresponding pixels with a script-specific recognizer.
        static string RecoverSpans(Highlight.Sample img,Rectangle row,Result main,Result ko,Func<bool> stop){
            string text=main.Text;
            double pitch=Pitch(main,row);
            var boundaries=new List<int>{-1};
            int quoteEnd=-1;
            for(int i=0;i<text.Length;i++) {
                char c=text[i];
                if(Quote(c) || Punct(c)){
                    boundaries.Add(i);
                    if(Quote(c) && quoteEnd<i){
                        // Internal anchors in a short, uncertain quotation can
                        // split a word into fragments from different scripts.
                        bool uncertain=false;
                        for(int j=i+1;j<text.Length && j<=i+12;j++) {
                            if(main.Position[j]-main.Position[j-1]>1.62*pitch)uncertain=true;
                            if(Quote(text[j])){if(uncertain)quoteEnd=j;break;}
                            if(Punct(text[j]))break;
                            if(main.Confidence[j]<.80)uncertain=true;
                        }
                    }
                    continue;
                }
                if(i<quoteEnd || !Pick.Han(c))continue;
                bool numberNext=i+1<text.Length && Char.IsDigit(text[i+1]);
                if(main.Confidence[i]<(numberNext?.75:.90))continue;
                if(c=='口' && i+1<text.Length && Kana(text[i+1]))continue;
                bool covered=false;
                for(int n=0;n<ko.Text.Length;n++){
                    if(!Hangul(ko.Text[n]))continue;
                    double d=(ko.Position[n]-main.Position[i])/pitch;
                    if(Math.Abs(d)<.46){covered=true;break;}
                    if(d>.48 && d<1.26 && i+1<text.Length && main.Position[i+1]-main.Position[i]>1.52*pitch &&
                        (main.Confidence[i]<.93 || n>0 && Hangul(ko.Text[n-1]) &&
                        main.Position[i]-ko.Position[n-1]<1.32*pitch)){covered=true;break;}
                }
                if(!covered)boundaries.Add(i);
            }
            boundaries.Add(text.Length);
            string changed=text;
            int tries=0;
            for(int n=boundaries.Count-1;n>0 && tries<14;n--){
                int a=boundaries[n-1],b=boundaries[n];
                double ax=a<0?row.Left-pitch/2:main.Position[a];
                double bx=b==text.Length?row.Right+pitch/2:main.Position[b];
                string raw=text.Substring(a+1,b-a-1);
                bool quoted=a>=0 && b<text.Length && Quote(text[a]) && Quote(text[b]);
                if(raw.Length==0 && !quoted && (bx-ax)<pitch*1.59)continue;
                if(raw.Length==0 && a>=0 && Punct(text[a]) && bx-ax<pitch*1.85)continue;
                if(raw.Trim().Length!=0 && Known(raw))continue;
                if(raw.Length>95)continue;
                bool hangul=false,weak=false;
                for(int j=0;j<ko.Text.Length;j++)if(Hangul(ko.Text[j]) &&
                    ko.Position[j]>ax+.3*pitch && ko.Position[j]<bx-.28*pitch){hangul=true;break;}
                for(int j=a+1;j<b;j++)if(main.Confidence[j]<.92){weak=true;break;}
                bool kana=raw.Any(Kana);
                bool latin=raw.Any(IsLatin);
                bool accent=raw.Any(c=>c>127 && Char.IsLetter(c) && !Pick.Han(c) && !Kana(c));
                if(!hangul && !kana && !accent && !weak && raw.Length>0 && !latin && !quoted &&
                    bx-ax<pitch*(raw.Length+1.68))continue;
                var rect=Inner(img,row,main,pitch,a,b);
                if(rect.Height<row.Height*.43 || rect.Width<pitch*.3)continue;
                double expected=0;
                foreach(char c in raw)expected+=Char.IsWhiteSpace(c)?.34:c<256?.54:1;
                bool missing=rect.Width>pitch*(expected+.60) || raw.Length==0;
                if(!hangul && !kana && !accent && !missing && !weak &&
                    (!latin || raw.Trim().Length>7 || raw.Any(Char.IsDigit)))continue;
                tries++;
                string better=Reread(img,rect,raw,missing,weak,hangul,kana,stop);
                if(better==null || raw.Trim()==better)continue;
                string part=better.Trim();
                // A crop may include part of the following full-width mark.
                // Keep that mark exactly once, in the original punctuation.
                if(b<text.Length && Punct(text[b])){
                    int index="，。！？；：、".IndexOf(text[b]);
                    if(part.EndsWith(",.!?;:,"[index].ToString(),StringComparison.Ordinal))
                        part=part.Substring(0,part.Length-1).TrimEnd();
                }
                if(part.Length==0)continue;
                if(raw.StartsWith(" ",StringComparison.Ordinal))part=" "+part;
                if(raw.EndsWith(" ",StringComparison.Ordinal))part+=" ";
                changed=changed.Substring(0,a+1)+part+changed.Substring(b);
            }
            return Regex.Replace(changed,@"[“”""]([^“”""]{1,60})[”""](?=[，。！？])","“$1”");
        }
    }
}
