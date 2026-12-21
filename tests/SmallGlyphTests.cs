using System;
using System.Drawing;
using System.Linq;
using Result=HuanYi.LineReader.Result;

namespace HuanYi {
    internal static class SmallGlyphTests {
        static Highlight.Sample Sheet(int scale,bool selection) {
            int w=26*scale,h=12*scale;
            return new Highlight.Sample {
                Width=w, Height=h, Mask=Enumerable.Repeat((byte)255,w*h).ToArray(),
                Scale=selection?0:scale, GlyphScale=selection?scale:0
            };
        }
        static void Dot(Highlight.Sample image,int step,int x,int y,byte color=0) {
            for(int j=y*step;j<(y+1)*step;j++)
                for(int i=x*step;i<(x+1)*step;i++)image.Mask[j*image.Width+i]=color;
        }
        static Result Read(string text,params double[] positions) {
            var result=new Result {Text=text};
            result.Position.AddRange(positions);
            return result;
        }
        internal static void Run(Action<bool,string> check) {
            for(int d=1;d<=3;d++) {
                var box=new Rectangle(0,0,26*d,12*d);
                foreach(bool selection in new[]{true,false}) {
                    var img=Sheet(d,selection);
                    var pair=Read("ベベ",6*d,18*d);
                    Dot(img,d,9,1);Dot(img,d,8,2);Dot(img,d,10,2);Dot(img,d,9,3);
                    check(LocalOcr.ReadMarks(img,box,pair)=="ペベ","small circular mark stays with its glyph");
                    check(LocalOcr.ReadMarks(img,box,Read("プ",6*d))=="プ","preserve recognised mark");
                    check(LocalOcr.ReadMarks(img,box,Read("A",6*d))=="A","other scripts unchanged");
                    check(LocalOcr.ReadMarks(img,box,Read("ベ"))=="ベ","missing character location");
                    Dot(img,d,10,0);
                    check(LocalOcr.ReadMarks(img,box,pair)=="ベベ","two diagonal strokes are not a ring");
                    Dot(img,d,10,0,255);Dot(img,d,9,2);
                    check(LocalOcr.ReadMarks(img,box,pair)=="ベベ","solid dot");
                    Dot(img,d,9,2,255);Dot(img,d,8,2,255);
                    check(LocalOcr.ReadMarks(img,box,pair)=="ベベ","open ring");
                }
                var sample=Sheet(d,true);
                var label=Read("원12",6*d,19*d,24*d);
                Dot(sample,d,9,4);Dot(sample,d,16,6);
                check(LocalOcr.KoreanSpacing(sample,box,label)=="원 12","spaced count");
                check(LocalOcr.KoreanSpacing(sample,box,Read("원 12",6*d,12*d,19*d,24*d))=="원 12","space already present");
                check(LocalOcr.KoreanSpacing(sample,box,Read("A12",6*d,19*d,24*d))=="A12","alphanumeric identifier");
                check(LocalOcr.KoreanSpacing(sample,box,Read("12원",6*d,10*d,23*d))=="12원","preserve trailing unit");
                Dot(sample,d,12,5);
                check(LocalOcr.KoreanSpacing(sample,box,label)=="원12","no gap");
            }
        }
    }
}
