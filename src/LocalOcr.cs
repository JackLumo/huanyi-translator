using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Result=HuanYi.LineReader.Result;

namespace HuanYi {
    // Keep only model sessions between jobs. Text, image crops and positions
    // belong to one operation. A superseded request cannot publish its result.
    internal static partial class LocalOcr {
        static readonly object gate=new object();
        static readonly Dictionary<string,LineReader> models=new Dictionary<string,LineReader>();
        static TextDetector detector;
        static readonly Timer idle=new Timer(Release,null,Timeout.Infinite,Timeout.Infinite);
        static DateTime lastUse;
        static void Release(object state) {
            lock(gate){
                if((DateTime.UtcNow-lastUse).TotalSeconds<115)return;
                foreach(var item in models.Values)item.Dispose();
                models.Clear();
                if(detector!=null){detector.Dispose();detector=null;}
            }
        }
        static void Check(Func<bool> stop){if(stop())throw new OperationCanceledException();}
        static Result Run(string model,Highlight.Sample image,Rectangle area,Func<bool> stop,double pad=.13) {
            Check(stop);
            LineReader reader;
            if(!models.TryGetValue(model,out reader)){
                reader=new LineReader(Path.Combine(RuntimeFiles.DirectoryPath,"ocr-"+model));
                models.Add(model,reader);
            }
            Check(stop);
            return reader.Read(image,area,pad);
        }
        static bool Hangul(char c){return c>='\uac00' && c<='\ud7a3';}
        static bool Viet(string text){return Regex.IsMatch(text,@"[ăĂơƠưƯđĐạ-ỹ]");}
        static bool SameDigits(string x,string y){return Regex.Replace(x,@"\D","")==Regex.Replace(y,@"\D","");}
        static int Letters(string text){return text.Count(Char.IsLetterOrDigit);}
        static double Density(string text,Rectangle area) {
            double width=0;
            foreach(char ch in text)width+=ch<256?.53:1;
            return width*area.Height/Math.Max(1,area.Width);
        }
        static string ArabicOrder(string value){
            var tokens=Regex.Matches(value,@"[a-zA-Z0-9٠-٩][a-zA-Z0-9٠-٩./:+%-]*|.").Cast<Match>().Select(m=>m.Value);
            return String.Concat(tokens.Reverse());
        }
        static string Other(Highlight.Sample image,Rectangle area,Func<bool> stop) {
            string best=null;
            double score=.72;
            foreach(string name in new[]{"cyrillic","thai","arabic"}) {
                var value=Run(name,image,area,stop);
                string pattern=name=="cyrillic"?@"[\u0400-\u052f]":name=="thai"?@"[\u0e00-\u0e7f]":@"[\u0600-\u06ff]";
                if(value.Score<=score || Regex.Matches(value.Text,pattern).Count<2)continue;
                if(Density(value.Text,area)<.35)continue;
                if(value.Score>=.70 && Known(value.Text))return value.Text;
                if(value.Low<.94 || name=="thai") {
                    var alt=Run(name,image,area,stop,.24);
                    if(Known(alt.Text) && alt.Score>.72)return alt.Text;
                    if(alt.Score>value.Score && Regex.Matches(alt.Text,pattern).Count>=2)value=alt;
                    if(name=="thai" && value.Low<.80){
                        foreach(double pad in new[]{.31,.19,.48}){
                            var retry=Run(name,image,area,stop,pad);
                            if(retry.Score>.75 && Known(retry.Text))return retry.Text;
                            if(retry.Score+retry.Low*.12>value.Score+value.Low*.12 &&
                                Regex.Matches(retry.Text,pattern).Count>=2)value=retry;
                        }
                    }
                }
                best=name=="arabic"?ArabicOrder(value.Text):value.Text;score=value.Score;
            }
            return best;
        }
        static string Line(Highlight.Sample image,Rectangle row,Func<bool> stop) {
            var primary=Run("line",image,row,stop);
            RefineKana(image,row,primary,stop);
            string text=primary.Text;
            bool cjk=text.Any(Pick.Han);
            bool shortRead=Density(text,row)<.48 || Letters(text)==0;
            var ko=Run("korean",image,row,stop);
            if(cjk && text.Count(Pick.Han)>=2) {
                string fixedText=RecoverSpans(image,row,primary,ko,stop);
                if(fixedText!=text)return fixedText;
            }else if(ko.Text.Any(Hangul) && ko.Score>.68 &&
                (shortRead || ko.Score>primary.Score-.028 && ko.Text.Count(Hangul)>=2 || ko.Score>=.94 && primary.Score<.91))
                return KoreanSpacing(image,row,ko);
            if(!cjk && text.Any(c=>c<0x0250 && Char.IsLetter(c))) {
                var vi=Refined("viet",image,row,stop);
                if(Viet(vi.Text) && Known(vi.Text) && vi.Score>.70 && SameDigits(text,vi.Text))return vi.Text;
                if(Viet(vi.Text) && vi.Score>=.91 && SameDigits(text,vi.Text) && (vi.Text.Length>=text.Length-1 || Viet(text)) &&
                    (!Regex.IsMatch(text,@"[^\x00-\x7f]")?vi.Score>=.98:vi.Score>=.91))return vi.Text;
            }
            if(shortRead || primary.Score<.82){
                string other=Other(image,row,stop);
                if(!String.IsNullOrWhiteSpace(other))return other;
                if(primary.Score<.82){
                    var alt=Run("line",image,row,stop,.24);
                    if(alt.Score>primary.Score && alt.Score>=.74 && Letters(alt.Text)>0)return alt.Text;
                }
            }
            return primary.Score<.66 || Letters(text)==0?null:text;
        }
        static string Panel(Highlight.Sample image,Func<bool> stop){
            if(detector==null)detector=new TextDetector();
            var rows=TextDetector.Order(detector.Detect(image,stop));
            var lines=new List<string>();
            foreach(var row in rows) {
                var cells=new List<string>();
                foreach(var box in row) {
                    Check(stop);
                    Rectangle content;
                    var local=TextDetector.Crop(image,box,out content);
                    if(local==null)continue;
                    try {
                        string value=Line(local,content,stop);
                        if(!String.IsNullOrWhiteSpace(value))cells.Add(value);
                    }finally{Array.Clear(local.Mask,0,local.Mask.Length);}
                }
                if(cells.Count>0)lines.Add(String.Join(" ",cells));
            }
            return String.Join("\n",lines);
        }
        internal static string Read(Highlight.Sample image,Func<bool> stop) {
            while(!Monitor.TryEnter(gate,25))Check(stop);
            try{
                Check(stop);
                var rows=OcrLayout.Split(image);
                if(TextDetector.Needed(image,rows)){
                    string panel=Panel(image,stop);
                    if(panel.Length!=0 || rows.Count>80 || rows.Any(r=>r.Height>150*image.Scale))return panel;
                }
                var lines=new List<string>();
                foreach(var row in rows) {
                    Check(stop);
                    string value=Line(image,row,stop);
                    if(!String.IsNullOrWhiteSpace(value))lines.Add(value);
                }
                return String.Join("\n",lines);
            }finally{
                lastUse=DateTime.UtcNow;
                idle.Change(120000,Timeout.Infinite);
                Monitor.Exit(gate);
            }
        }
    }
}
