using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;

namespace HuanYi {
    // Each result belongs to exactly one current selection. No cross-selection cache.
    internal sealed class MixedText {
        internal sealed class Change {
            internal int Offset;
            internal string Source,Chinese;
        }
        internal readonly List<Change> Changes=new List<Change>();
        internal string Value;
        internal bool Unresolved;

        // Keep names, addresses, codes and numeric literals out of the language model.
        static readonly Regex Keep=new Regex(
            @"(?:https?://|www\.)[a-z0-9._~:/?#\[\]@!$&'()*+,;=%-]+|[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}"+
            @"|(?:[a-z0-9][a-z0-9-]{0,61}\.)+(?:com|org|net|cn|io|vn|kr|jp|co|me|edu|de|fr|uk|info|app|dev|gov|html?|pdf|png|jpe?g|docx?|xlsx?|zip)(?![a-z])(?:/[a-z0-9._~:/?#\[\]@!$&'()*+,;=%-]*)?"+
            @"|[@#][a-z_][a-z0-9_.-]*|(?<![a-z0-9])(?:[a-z]{1,12}[-_]\d[a-z0-9_-]*|[a-z]{1,7}\d{3,}[a-z0-9_-]*|[0-9]{3,}[-_][a-z][a-z0-9_-]*)(?![a-z0-9])",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex Cues=new Regex(@"[\u3400-\u9fff]{8,}|[这该们说吗为简汉欢请谢群组您认条见户发领点输关页头别时帮写标现态还问设个后订单显经让应对话语词]|中文|内容是|内容为|消息是|标题为|点击|这里|你好|以及|然后|如果|文件|操作|结果|我的|我们|账号|提醒|提示|状态|这个|就是|已经|详情|即可|返回|表示");
        static readonly Regex Quantity=new Regex(@"^(?<n>[0-9]{1,5}(?:\.[0-9]+)?)\s*(?<u>sec(?:ond)?s?|mins?|minutes?|h|hrs?|hours?|days?|weeks?|months?|years?|초|분|시간|일|주|개월|년|giờ|phút|ngày|時間|分|秒)$",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
        static readonly Regex SmallCode=new Regex(@"^(?:[A-Z][0-9_-]*|[A-Z]{2,5}|[0-9]+(?:\.[0-9]+)?\s*(?:px|cm|kg|mb|gb|mm|km|ml|kb|tb|fps|hz|usd|cny)|[A-Za-z]\d+(?:\.\d+)*)$",RegexOptions.CultureInvariant);
        static readonly HashSet<string> Proper=new HashSet<string>(new[]{"Facebook","Instagram","Google","AdsPower","Chrome","SunBrowser","WhatsApp","YouTube","TikTok","WeChat","Gmail","Telegram","Android","iPhone","Windows","AI","ID","URL","VPN","IP","API","CPU","GPU","USDT","USD","CNY","RMB","EUR","VND","KRW","JPY","VIP","SMS","PDF","HTML","WiFi","HTTP","HTTPS"},StringComparer.OrdinalIgnoreCase);
        internal static string WithoutIdentifiers(string s){return Keep.Replace(s," ");}
        internal static string Normalize(string s){
            try{return Regex.Replace(s.Normalize(NormalizationForm.FormKC),@"\s+"," ").Trim();}
            catch{return s.Trim();}
        }
        static int Script(char c) {
            if(Pick.Han(c))return 1;
            if((c>=0x3041 && c<=0x30ff)||(c>=0xff66 && c<=0xff9f))return 2;
            if((c>=0xac00 && c<=0xd7a3)||(c>=0x1100 && c<=0x11ff)||(c>=0x3130 && c<=0x318f))return 3;
            if(!Char.IsLetter(c))return 0;
            if(c>=0x400 && c<=0x52f)return 4;
            if(c<=0x24f || c>=0x1e00 && c<=0x1eff || c>=0xff21 && c<=0xff5a)return 5;
            if(c>=0x600 && c<=0x6ff)return 6;
            return 20+(c>>7);
        }
        internal static bool IsMixed(string s) {
            if(String.IsNullOrWhiteSpace(s))return false;
            int han=0,kana=0,other=0;
            foreach(char c in s) {
                int type=Script(c);
                if(type==1)han++;
                else if(type==2)kana++;
                else if(type>2)other++;
            }
            if(han==0 || (other==0&&kana==0))return false;
            // Kanji in a Japanese sentence are part of that sentence, not by
            // themselves an indication that the selection contains Chinese.
            if(kana>0 && !Cues.IsMatch(s) && !Regex.IsMatch(s,@"[\u3400-\u9fff]{2,}[\s:：，、]+[\u3041-\u30ff]|[\u3041-\u30ff][\s：，、]+[\u3400-\u9fff]{2,}"))return false;
            return true;
        }
        static bool Joiner(char c) {
            return c==' '||c=='\t'||c=='\u00a0'||c=='\u202f'||c=='\u3000'||c=='\''||c=='’'||c=='-'||c=='‑'||c=='\u200c'||c=='\u200d';
        }
        static bool Mark(char c) {
            UnicodeCategory k=Char.GetUnicodeCategory(c);
            return k==UnicodeCategory.NonSpacingMark || k==UnicodeCategory.SpacingCombiningMark;
        }
        // Mark isolated Japanese phrases including their internal kanji, without
        // treating an adjacent Chinese paragraph as Japanese.
        static void Japanese(string text,int[] script) {
            if(Array.IndexOf(script,2)<0)return;
            for(int i=0;i<script.Length;) {
                if(script[i]!=1 && script[i]!=2){i++;continue;}
                int a=i,first=-1,last=-1;
                while(i<script.Length && (script[i]==1||script[i]==2)){
                    if(script[i]==2) {if(first<0)first=i;last=i;}
                    i++;
                }
                if(first<0)continue;
                for(int j=first;j<=last;) {
                    if(script[j]==2){j++;continue;}
                    int from=j;
                    while(j<=last && script[j]==1)j++;
                    string middle=text.Substring(from,j-from);
                    if(!Cues.IsMatch(middle))for(int k=from;k<j;k++)script[k]=2;
                }
                string before=text.Substring(a,first-a);
                string after=text.Substring(last+1,i-last-1);
                if(before.Length>0) {
                    int begin=a;
                    if(Cues.IsMatch(before)||before.Length>5) {
                        begin=first;
                        var m=Regex.Match(before,@"(?:提示|状态|内容|文字|显示|点击|回复|写着|操作|的是|为|是|请)(?<jp>[^，。！？]{1,4})$",RegexOptions.RightToLeft);
                        if(m.Success && !Cues.IsMatch(m.Groups["jp"].Value))begin=a+m.Groups["jp"].Index;
                    }
                    for(int j=begin;j<first;j++)script[j]=2;
                }
                if(after.Length>0 && after.Length<=4 && !Cues.IsMatch(after))for(int j=last+1;j<i;j++)script[j]=2;
            }
        }
        static string Unit(Match m) {
            string u=m.Groups["u"].Value.ToLowerInvariant();
            string cn;
            switch(u) {
                case "초":case "秒":cn="秒";break;
                case "분":case "分":case "phút":cn="分钟";break;
                case "시간":case "時間":case "giờ":cn="小时";break;
                case "일":case "ngày":cn="天";break;
                case "주":cn="周";break;
                case "개월":cn="个月";break;
                case "년":cn="年";break;
                default:cn=u.StartsWith("s")?"秒":u.StartsWith("min")?"分钟":u.StartsWith("h")?"小时":u.StartsWith("d")?"天":u.StartsWith("w")?"周":u.StartsWith("mo")?"个月":"年";break;
            }
            return m.Groups["n"].Value+" "+cn;
        }
        static bool SameDigits(string a,string b) {
            return Regex.Matches(a,@"\d+").Cast<Match>().Select(x=>x.Value)
                .SequenceEqual(Regex.Matches(b,@"\d+").Cast<Match>().Select(x=>x.Value));
        }
        static string TrimResult(string src,string val){
            if(String.IsNullOrWhiteSpace(val))return null;
            val=val.Trim();
            if(val.Length>=2 && ((val[0]=='“' && val[val.Length-1]=='”') || (val[0]=='"' && val[val.Length-1]=='"')))
                val=val.Substring(1,val.Length-2);
            if(!src.EndsWith(".") && !src.EndsWith("。"))val=val.TrimEnd('。');
            if(val.Length==0 || val.Length>Math.Max(28,src.Length*3+10) || !val.Any(Pick.Han) || Quality.LostNegation(src,val) ||
                !SameDigits(src,val) || val.Contains("\ufffd") || val.EndsWith("…") ||
                val.IndexOf('\n')>=0 && src.IndexOf('\n')<0)return null;
            return val;
        }
        static string ConvertPart(string piece, Func<string,string> translate) {
            var s=Normalize(piece);
            if(s.Length==0 || Proper.Contains(s) || Regex.IsMatch(s,@"^(?:ID|SKU|ISBN|EAN|IMEI|USD|RMB|CNY|EUR|JPY|VND|KRW)\s*[\d.,-]+$",RegexOptions.IgnoreCase))return null;
            string hit=UiText.Lookup(s);
            if(hit!=null)return hit;
            if(s=="I")return "我";
            Match unit=Quantity.Match(s);
            if(unit.Success)return Unit(unit);
            if(SmallCode.IsMatch(s) && !UiText.IsEnglishWord(s))return null;
            if(Regex.IsMatch(s,@"^[a-zA-Z]$"))return null;
            if(!s.Any(Char.IsLetter))return null;
            string translated=translate(s);
            return TrimResult(s,translated);
        }
        internal static MixedText Convert(string input,Func<bool> stale,Func<string,string> translate,Action<string> progress) {
            if(!IsMixed(input))return null;
            var script=input.Select(Script).ToArray();
            Japanese(input,script);
            foreach(Match m in Keep.Matches(input))for(int k=m.Index;k<m.Index+m.Length;k++)script[k]=-1;
            var cache=new Dictionary<string,string>(StringComparer.Ordinal);
            var result=new MixedText();
            var output=new StringBuilder(input.Length);
            int cursor=0;
            for(int i=0;i<input.Length;) {
                if(stale())throw new OperationCanceledException();
                if(script[i]<0 || (script[i]<=1 && !Char.IsDigit(input[i]))) {i++;continue;}
                int start=i,kind=0,finish=i;
                for(;i<input.Length;i++){
                    char c=input[i];
                    int sc=script[i];
                    if(sc<0||sc==1)break;
                    if(sc>1) {
                        if(kind!=0 && sc!=kind)break;
                        kind=sc;finish=i+1;continue;
                    }
                    if(Char.IsDigit(c)||Mark(c)){finish=i+1;continue;}
                    if(Joiner(c))continue;
                    if(i>start && i+1<input.Length && "$€£¥".IndexOf(c)>=0 && Char.IsDigit(input[i+1]) &&
                       kind!=0 && Char.IsWhiteSpace(input[i-1]))continue;
                    if(c=='%' && i>start && Char.IsDigit(input[i-1]) && kind!=0){finish=i+1;continue;}
                    if(c=='.' && i-start>=2 && i+1<input.Length &&
                       String.Compare(input,i-2,"no",0,2,StringComparison.OrdinalIgnoreCase)==0 &&
                       Regex.IsMatch(input.Substring(i+1,Math.Min(24,input.Length-i-1)),@"^\s*[a-zA-Z_-]*\d"))continue;
                    if(i>start && i+1<input.Length && (c=='.'||c==','||c==':') && Char.IsDigit(input[i-1]) && Char.IsDigit(input[i+1]))continue;
                    break;
                }
                if(i==start){i++;continue;}
                if(kind==0||finish<=start)continue;
                var raw=input.Substring(start,finish-start);
                string key=Normalize(raw);
                string cn;
                if(!cache.TryGetValue(key,out cn)) {
                    cn=ConvertPart(raw,translate);
                    cache[key]=cn;
                }
                if(key.Equals("charge",StringComparison.OrdinalIgnoreCase) || key.Equals("bank",StringComparison.OrdinalIgnoreCase) ||
                    Regex.IsMatch(key,@"^(?:\d[\d.,]*[kmb]?\s+)?shares?$",RegexOptions.IgnoreCase)){
                    string context=input.Substring(Math.Max(0,start-16),Math.Min(16,start))+
                        input.Substring(finish,Math.Min(16,input.Length-finish));
                    if(key.Equals("bank",StringComparison.OrdinalIgnoreCase))
                        cn=Regex.IsMatch(context,"河流|湖边|河边|岸边|河岸|河畔")?"岸边":"银行";
                    else if(key.EndsWith("share",StringComparison.OrdinalIgnoreCase)||key.EndsWith("shares",StringComparison.OrdinalIgnoreCase)) {
                        if(Regex.IsMatch(context,"股权|股票|股市|股东|持股|持有|证券|股份"))
                            cn=Char.IsDigit(key[0]) && cn!=null?cn.Replace("次分享","股"):"股份";
                    }
                    else if(Regex.IsMatch(context,"电池|电量|充电|手机"))cn="充电";
                    else if(Regex.IsMatch(context,"费用|收费|账单|付款|扣款|支付"))cn="收费";
                    else if(Regex.IsMatch(context,"检察|指控|罪名|案件"))cn="指控";
                }
                if(stale())throw new OperationCanceledException();
                if(String.IsNullOrWhiteSpace(cn) || String.Equals(cn,key,StringComparison.OrdinalIgnoreCase)) {
                    if(!Proper.Contains(key) && !Regex.IsMatch(key,@"^(?:ID|SKU|ISBN|EAN|IMEI|USD|RMB|CNY|EUR|JPY|VND|KRW)\s*[\d.,-]+$",RegexOptions.IgnoreCase))result.Unresolved=true;
                    continue;
                }
                output.Append(input,cursor,start-cursor);
                int at=output.Length;
                int following=finish;
                while(following<input.Length && (input[following]==' '||input[following]=='\t'))following++;
                // A bilingual label such as "Save 保存" already supplies the
                // Chinese equivalent. Use it once and still show the correspondence.
                bool duplicate=following+cn.Length<=input.Length &&
                    String.CompareOrdinal(input,following,cn,0,cn.Length)==0;
                if(!duplicate)output.Append(cn);
                result.Changes.Add(new Change{Offset=at,Source=raw,Chinese=cn});
                cursor=duplicate?following:finish;
                if(progress!=null && i<input.Length && result.Changes.Count%3==0)progress(output.ToString()+input.Substring(cursor));
            }
            output.Append(input,cursor,input.Length-cursor);
            result.Value=output.ToString();
            return result;
        }
    }
}
