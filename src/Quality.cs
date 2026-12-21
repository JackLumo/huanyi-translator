using System;
using System.Text.RegularExpressions;

namespace HuanYi {
    // The check is intentionally conservative. It detects a missing negative
    // marker, not whether an arbitrary translation is semantically equivalent.
    internal static class Quality {
        const RegexOptions Options=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
        static readonly Regex negative=new Regex(
            @"\b(?:do not|don['’]t|must not|mustn['’]t|never|cannot|can['’]t|won['’]t|will not|should not|shouldn['’]t|couldn['’]t|wouldn['’]t|didn['’]t|doesn['’]t|isn['’]t|aren['’]t|wasn['’]t|weren['’]t|hasn['’]t|haven['’]t|hadn['’]t|not(?! only)|no(?!\.\s*\d)|không|chưa|đừng|não|nunca|jamás|nicht|kein(?:e|en|em|er|es)?|никогда|не|нельзя|нет|لا|لم|لن|ليس|ليست)\b"+
            @"|않(?:았|습|는|고|아|을|은)|없(?:습|어|는|을|다)|지\s*마세요|(?:ないで|ません|できない|しないで)|ไม่ได้|ยังไม่|ห้าม", Options);
        static readonly Regex chineseNegative=new Regex(
            @"[没不否未无無勿莫别別禁免缺非拒毋]|切忌|仅限|失效|失败|尚待|暂缓|取消|只能|仅有|才会|以外|仍需|尚需|避免");
        static readonly Regex prohibition=new Regex(
            @"\b(?:do not|don['’]t|must not|mustn['’]t|never|đừng|nunca|jamás|никогда)\b|ห้าม|しないで|지\s*마세요",Options);
        static readonly Regex chineseProhibition=new Regex(
            @"[没不未勿莫禁毋非]|(?<!区|分|特|性|类|辨|识|个|差|级|告|另|离)别|切忌|避免|切勿|不可|无需|无须|無需|严防|以免|谨防");
        internal static string NegativeTerm(string text) {
            Match m=negative.Match(text);
            if(!m.Success)return null;
            if(m.Value.EndsWith("마세요",StringComparison.Ordinal))return m.Value+" 翻译成 请勿";
            string word=m.Value.ToLowerInvariant();
            switch(word) {
                case "do not":case "don't":case "don’t":case "must not":case "mustn't":
                case "mustn’t":case "đừng":case "ห้าม":case "しないで":return m.Value+" 翻译成 不要";
                case "never":case "nunca":case "jamás":case "никогда":return m.Value+" 翻译成 绝不";
                case "will not":case "won't":case "won’t":case "لن":return m.Value+" 翻译成 不会";
                case "cannot":case "can't":case "can’t":case "нельзя":case "できない":return m.Value+" 翻译成 不能";
                case "chưa":case "ยังไม่":case "لم":return m.Value+" 翻译成 尚未";
                default:return m.Value+" 翻译成 不";
            }
        }
        internal static bool LostNegation(string text,string translation) {
            if(String.IsNullOrWhiteSpace(text) || String.IsNullOrWhiteSpace(translation))return false;
            // A verb such as "cancel" can itself be the subject of a prohibition.
            if(prohibition.IsMatch(text))return !chineseProhibition.IsMatch(translation);
            return !chineseNegative.IsMatch(translation) && negative.IsMatch(text);
        }
    }
}
