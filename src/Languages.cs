using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Linq;

namespace HuanYi {
    // Language labels do not gate translation. The worker receives the whole selection.
    internal static class Languages {
        const string Auto="语种未确定";
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int LCMapStringEx(string locale,uint flags,string input,int length,
            [Out] char[] output,int capacity,IntPtr version,IntPtr reserved,IntPtr sort);
        internal static string Simplify(string text) {return Map(text,0x02000000);}
        static string Map(string text,uint flags) {
            if(String.IsNullOrEmpty(text))return text;
            var s=new char[text.Length*2+4];
            try {
                int n=LCMapStringEx("zh-CN",flags,text,text.Length,s,s.Length,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
                // Explicit source lengths do not request a terminating NUL.
                if(n>0 && n<=s.Length)return new string(s,0,n);
            }catch{}
            return text;
        }
        internal static string ChineseName(string text) {
            var han=new String((text??"").Where(Pick.Han).ToArray());
            string simple=Simplify(han),traditional=Map(han,0x04000000);
            int traditionalLetters=0,simplifiedLetters=0;
            for(int i=0;i<han.Length;i++) {
                if(i<simple.Length&&simple[i]!=han[i])traditionalLetters++;
                if(i<traditional.Length&&traditional[i]!=han[i])simplifiedLetters++;
            }
            return traditionalLetters>simplifiedLetters && (han.Length<25||traditionalLetters>=2)?"繁体中文":"简体中文";
        }
        static string[] names={"英语","法语","西班牙语","德语","葡萄牙语","意大利语","捷克语","波兰语","荷兰语","土耳其语","越南语","印尼语","菲律宾语","俄语","乌克兰语","阿拉伯语","波斯语","乌尔都语","印地语","马拉地语"};
        static readonly Lazy<Dictionary<string,byte[]>> data=new Lazy<Dictionary<string,byte[]>>(Read);
        static Dictionary<string,byte[]> Read() {
            var p=new Dictionary<string,byte[]>(StringComparer.Ordinal);
            using(var r=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Profiles"))) {
                int n=r.ReadInt32(), keys=r.ReadInt32();
                if(n!=names.Length)throw new InvalidDataException();
                for(int i=0;i<keys;i++)p.Add(r.ReadString(),r.ReadBytes(n));
            }
            return p;
        }
        static readonly string[] symbols={
            "英语|hello|hi|hey|ok|yes|no|apple|thanks|thank you|good|good morning|good night|welcome|please|help|settings|about|test|next|save|save changes|like|group|join group|view group|try again|payment failed|login|log in|log out|sign up|cancel|open|close|go|back|share|download|continue|new|english|world|message|messages|see more|learn more|copy|edit|search|delete|add|reply|comment|invite|account|free|confirm|send|translate|translation|notification|notifications|yesterday|today|pending review|click|access|update|buy|price|last seen|online|sale|shipping|charge|privacy|email|password|error|order|view|more|posts|community|joined",
            "英语|pending|approved|approval|waiting|declined|rejected|verified|verification|verification required|suspended|overdue|disabled|enabled|warning|completed|failed|processing|shipped|received|not delivered|delivered|payment|paid|unpaid|rejected|refunded|decline|pending approval|sign in|sign out|not paid|account suspended|active|inactive|offline|online|snooze|seen|sent|read|unread|public|private|just now|tomorrow|yesterday|follow|following|group|member|members|post|groups|hide|show|add friend|friend|friends|comments|likes|replies|see translation|read more|retry|skip|messages|archive|copy link|attach|paused|remove|report|block|blocked|unblocked|accept|reject|allow|deny|submit|done|refresh|previous|billing|details|issue|status|orders|pending payment|payment pending|unavailable|available|expired|unknown|success|cancelled|canceled|join|now|not available|confirm|off|on|public group|private group|hrs|hr|hours|mins|min|days|day|sec|hour|week|month|second|minute",
            "英语|stock|refund|pending|processing|charge|bank|payment|shares|share|locked|unlocked|approved|yet|not|shipped|unpaid|limit|discount|orders|restricted|seller|available|comments|read|more|no|now|charge|tip|items|delivery|email|e mail|cancelled|free|per|trial|balance|paid|delivered|account|shares|notice",
            "法语|bonjour|merci|salut|bonsoir|bienvenue|au revoir|oui|non|merci beaucoup|français|s il vous plaît",
            "西班牙语|hola|gracias|muchas gracias|buenas tardes|buenos días|buenos dias|amigo|adiós|español",
            "德语|hallo|danke|danke schön|guten tag|guten morgen|tschüss|willkommen|deutsch|vielen dank",
            "意大利语|grazie|ciao|buongiorno|buonasera|arrivederci","葡萄牙语|olá|obrigada|obrigado|bom dia|português",
            "越南语|xin chào|cảm ơn|tiếng việt|xin chao|cam on|đăng nhập|xem nhóm|tham gia|xem thêm|đã xem|xin lỗi|giờ|phút|ngày","印尼语|terima kasih|selamat pagi",
            "荷兰语|bedankt|dank je|goedemorgen","土耳其语|merhaba|teşekkürler","波兰语|dziękuję|dzień dobry",
            "捷克语|děkuji|dobrý den","俄语|привет|здравствуйте|спасибо|группа","乌克兰语|привіт|дякую",
            "阿拉伯语|مرحبا|شكرا|السلام عليكم","印地语|नमस्ते","波斯语|متشکرم"
        };
        static readonly Lazy<Dictionary<string,string>> frequent=new Lazy<Dictionary<string,string>>(delegate {
            var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string row in symbols) {
                var words=row.Split('|');
                for(int i=1;i<words.Length;i++)d[words[i]]=words[0];
            }
            return d;
        });
        internal static bool CommonEnglish(string term){
            string value;
            return frequent.Value.TryGetValue(term,out value)&&value=="英语";
        }
        static string Script(char c) {
            if(Pick.Han(c))return "中文";
            if((c>=0x3041&&c<=0x30ff)||(c>=0xff66&&c<=0xff9f))return "日语";
            if((c>=0xac00&&c<=0xd7a3)||(c>=0x1100&&c<=0x11ff)||(c>=0x3130&&c<=0x318f))return "韩语";
            if(c>=0x0e00&&c<=0x0e7f)return "泰语";
            if(c>=0x590&&c<=0x5ff)return "希伯来语";
            if(c>=0x370&&c<=0x3ff)return "希腊语";
            if(c>=0x980&&c<=0x9ff)return "孟加拉语";
            if(c>=0xa00&&c<=0xa7f)return "旁遮普语";
            if(c>=0xa80&&c<=0xaff)return "古吉拉特语";
            if(c>=0xb80&&c<=0xbff)return "泰米尔语";
            if(c>=0xc00&&c<=0xc7f)return "泰卢固语";
            if(c>=0xc80&&c<=0xcff)return "卡纳达语";
            if(c>=0xd00&&c<=0xd7f)return "马拉雅拉姆语";
            if(c>=0x1000&&c<=0x109f)return "缅甸语";
            if(c>=0x1780&&c<=0x17ff)return "高棉语";
            if(c>=0xf00&&c<=0xfff)return "藏语";
            if(c>=0xe80&&c<=0xeff)return "老挝语";
            if(c>=0x400&&c<=0x52f)return "Cyrillic";
            if(c>=0x600&&c<=0x6ff)return "Arabic";
            if(c>=0x900&&c<=0x97f)return "Devanagari";
            if(c<0x250 || (c>=0x1e00 && c<=0x1eff))return "Latin";
            return Auto;
        }
        static string Label(string script,string letters) {
            string v;
            if(frequent.Value.TryGetValue(letters,out v))return v;
            if(script=="Latin") {
                string phrase=InterfacePhrases.Language(letters);
                if(phrase!=null)return phrase;
                if(Regex.IsMatch(letters,@"\b(bericht|verzonden|instellingen|wachtwoord|vergaderzaal|vergaderruimte)\b"))return "荷兰语";
            }
            if(script=="Latin" && Regex.IsMatch(letters,@"[ăơưđạ-ỹ]"))return "越南语";
            if(script=="Latin" && Regex.IsMatch(letters,@"\b(do not|did not|not yet|should not|cannot|won t|is not|will not|before|after|until|at \w?m|disturb|bank|charge|shares)\b"))return "英语";
            if(script=="Latin" && Regex.IsMatch(letters,@"\b(por favor no|comparta|nadie|código con|pago|envío)\b"))return "西班牙语";
            if(script=="Latin" && Regex.IsMatch(letters,@"\b(discount|total usd|per order|pay twice|don t|hasn t|won t|isn t|wasn t|no more results|notification|unpaid)\b"))return "英语";
            if(script=="Latin" && (Regex.IsMatch(letters,@"\b(ago|pending|failed|hours|minutes|payment|members|posts|approved|declined|verification|yesterday|tomorrow|today|refund|requested|stock|sold|shipping|delivered|stop)\b") ||
                letters.Split(' ').All(CommonEnglish)))return "英语";
            if(script=="Cyrillic" && Regex.IsMatch(letters,@"[ґєії]"))return "乌克兰语";
            if(script=="Arabic" && Regex.IsMatch(letters,@"[پچژگ]"))return "波斯语";
            if(script=="Latin" && Regex.IsMatch(letters,@"[ß]"))return "德语";
            if(script=="Latin" && Regex.IsMatch(letters,@"[ãõ]|\b(você|vocês|não|obrigado|obrigada|estou|estamos)\b"))return "葡萄牙语";
            if(script=="Latin" && Regex.IsMatch(letters,@"\b(aucun|aucune|merci|je|vous|êtes|cette|nous|dans|avec|votre|pourquoi|bonjour|aujourd hui)\b"))return "法语";
            if(script=="Latin" && Regex.IsMatch(letters,@"\b(hola|gracias|cómo|tu cuenta|usted|ustedes|dónde|podido|nuestro|ningún|aquí|todavía|español)\b"))return "西班牙语";
            if(script=="Latin" && Regex.IsMatch(letters,@"\b(danke|vielen|ich|nicht|noch|bitte|anfrage|bestellung|haben|werden|jetzt)\b"))return "德语";
            string result=Rank(letters);
            if(result!=Auto)return result;
            if(script=="Arabic")return "阿拉伯语";
            if(script=="Cyrillic")return "俄语";
            if(script=="Devanagari")return "印地语";
            if(script=="Latin"){
                foreach(string w in letters.Split(' '))
                    if(w.Length>=3 && frequent.Value.TryGetValue(w,out v))return v;
                if(Regex.IsMatch(letters,@"\b(the|what|please|your|new|now|this|are|you|and|last|ago|for|with)\b"))return "英语";
            }
            return Auto;
        }
        internal static string Name(string text) {
            if(String.IsNullOrWhiteSpace(text))return Auto;
            var name=ProperNames.Find(text);
            if(name!=null && name.Language.Length!=0)return name.Language;
            if(Regex.IsMatch(text.Trim(),@"^[0-9]{1,5}\s*(?:h|hr|hrs|d|wk|wks|min|mins|sec|secs)$",RegexOptions.IgnoreCase))return "英语";
            try {
                var parts=new Dictionary<string,StringBuilder>();
                var order=new List<string>();
                var labels=new List<string>();
                string previous=null;
                string sample=MixedText.WithoutIdentifiers(text.Normalize(NormalizationForm.FormKC));
                foreach(char c in sample.ToLowerInvariant()) {
                    if(!Char.IsLetter(c)) {previous=null;continue;}
                    string script=Script(c);
                    if(!parts.ContainsKey(script)){parts[script]=new StringBuilder();order.Add(script);}
                    var sb=parts[script];
                    if(sb.Length>0 && previous!=script)sb.Append(' ');
                    sb.Append(c);
                    previous=script;
                }
                bool kana=parts.ContainsKey("日语");
                foreach(string script in order) {
                    string word=parts[script].ToString(),label=script;
                    if(script=="中文"){
                        if(kana && !Regex.IsMatch(text,@"(?:[\u3400-\u9fff]{2,}[\s，,]+[\u3041-\u30ff]|[\u3041-\u30ff][\s，,]+[\u3400-\u9fff]{2,}|[这们说吗为简汉欢请谢群组]|中文)"))continue;
                        label=ChineseName(word);
                    }
                    if(script=="Latin" || script=="Arabic" || script=="Cyrillic" || script=="Devanagari") {
                        var term=ProperNames.Find(word);
                        if(term!=null && term.Language.Length!=0) {
                            if(!labels.Contains(term.Language))labels.Add(term.Language);
                            continue;
                        }
                        if(script=="Latin" && order.Count>1 && word.Split(' ').All(t=>t.Length==1)){
                            if(Regex.IsMatch(text,@"\d\s*[hHdD](?![a-zA-Z])|(?<![a-zA-Z])I(?![a-zA-Z])") && !labels.Contains("英语"))labels.Add("英语");
                            continue;
                        }
                        var words=word.Split(' ');
                        if(words.Length>=2 && words.All(w=>frequent.Value.ContainsKey(w)) &&
                            words.Select(w=>frequent.Value[w]).Distinct().Count()>1) {
                            foreach(var w in words)if(!labels.Contains(frequent.Value[w]))labels.Add(frequent.Value[w]);
                            continue;
                        }
                        label=Label(script,word);
                    }
                    if(label!=Auto && !labels.Contains(label))labels.Add(label);
                }
                if(labels.Count==1&&labels[0].EndsWith("中文",StringComparison.Ordinal) && parts.ContainsKey("Latin") &&
                   Regex.IsMatch(parts["Latin"].ToString(),@"[a-z]{2,}"))labels.Add("语种未确定");
                return labels.Count==0?Auto:String.Join("、",labels);
            }catch{return Auto;}
        }
        static string Rank(string text) {
            if(String.IsNullOrWhiteSpace(text))return Auto;
            try {
                int size=0,latin=0,cyrillic=0,arabic=0,dev=0;
                var normalized=new StringBuilder(" ");
                for(int i=0;i<Math.Min(text.Length,640);i++) {
                    char c=Char.ToLowerInvariant(text[i]);
                    if(!Char.IsLetter(c)) {
                        if(normalized[normalized.Length-1]!=' ')normalized.Append(' ');
                        continue;
                    }
                    if(c>=0x3041 && c<=0x30ff)return "日语";
                    if(c>=0xac00 && c<=0xd7a3)return "韩语";
                    if(c>=0xe00 && c<=0xe7f)return "泰语";
                    if(c>=0x590 && c<=0x5ff)return "希伯来语";
                    if(c>=0x980 && c<=0x9ff)return "孟加拉语";
                    if(c>=0xa80 && c<=0xaff)return "古吉拉特语";
                    if(c>=0xb80 && c<=0xbff)return "泰米尔语";
                    if(c>=0xc00 && c<=0xc7f)return "泰卢固语";
                    if(c>=0x1000 && c<=0x109f)return "缅甸语";
                    if(c>=0x1780 && c<=0x17ff)return "高棉语";
                    if(c>=0x0f00 && c<=0x0fff)return "藏语";
                    if(c<0x250 || (c>=0x1e00 && c<=0x1eff))latin++;
                    else if(c>=0x0400 && c<=0x052f)cyrillic++;
                    else if(c>=0x0600 && c<=0x06ff)arabic++;
                    else if(c>=0x0900 && c<=0x097f)dev++;
                    else continue;
                    normalized.Append(c);size++;
                }
                if(size<4)return Auto;
                if(normalized[normalized.Length-1]!=' ')normalized.Append(' ');
                var s=normalized.ToString();
                int group=0;
                if(cyrillic>size/2)group=1;
                else if(arabic>size/2)group=2;
                else if(dev>size/2)group=3;
                else if(latin<size*0.8)return Auto;
                int lo=new[]{0,13,15,18}[group], hi=new[]{13,15,18,20}[group];
                var dict=data.Value;
                double[] scores=new double[names.Length];
                int seen=0;
                for(int i=0;i<s.Length-1;i++) {
                    for(int n=2;n<=3 && n<=s.Length-i;n++) {
                        byte[] v;
                        if(!dict.TryGetValue(s.Substring(i,n),out v))continue;
                        if(n==3)seen++;
                        for(int j=lo;j<hi;j++)scores[j]+=v[j]*(n==3?1:0.33);
                    }
                }
                int best=lo;
                for(int i=lo+1;i<hi;i++)if(scores[i]>scores[best]) best=i;
                double runner=0;
                for(int i=lo;i<hi;i++)if(i!=best)runner=Math.Max(runner,scores[i]);
                if(seen<size/3 || scores[best]-runner<Math.Max(65,size*3.2))return Auto;
                return names[best];
            }catch{return Auto;}
        }
    }
}
