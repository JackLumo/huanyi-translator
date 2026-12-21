using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HuanYi {
    // Match whole labels. A substring such as "shares" or "charge" inside a
    // sentence has other meanings and must retain its surrounding context.
    internal static class ContextLabels {
        const RegexOptions Options=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
        static readonly Regex counter=new Regex(
            @"^(?<n>(?:[0-9]{1,3}(?:,[0-9]{3})+|[0-9]+)(?:\.[0-9]+)?)(?<scale>[KMB]?)\s*(?<noun>shares?|comments?|likes?|reactions?|members?|posts?|replies|reply|views?|followers?|friends?|messages?|notifications?|orders?|items?|طلبات|lượt chia sẻ|bình luận|thành viên|tin nhắn)$",Options);
        static readonly Dictionary<string,string> Units=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
            {"share","次分享"},{"shares","次分享"},{"comment","条评论"},{"comments","条评论"},
            {"like","个赞"},{"likes","个赞"},{"reaction","次互动"},{"reactions","次互动"},
            {"member","名成员"},{"members","名成员"},{"post","篇帖子"},{"posts","篇帖子"},
            {"reply","条回复"},{"replies","条回复"},{"view","次浏览"},{"views","次浏览"},
            {"follower","位关注者"},{"followers","位关注者"},{"friend","位好友"},{"friends","位好友"},
            {"message","条消息"},{"messages","条消息"},{"notification","条通知"},{"notifications","条通知"},
            {"order","个订单"},{"orders","个订单"},{"item","项"},{"items","项"},
            {"lượt chia sẻ","次分享"},{"bình luận","条评论"},{"thành viên","名成员"},{"tin nhắn","条消息"},
            {"طلبات","个订单"}
        };
        static readonly Regex duration=new Regex(@"^(?<n>[0-9]{1,5})\s*(?<u>h|hr|hrs|d|wk|wks|min|mins|sec|secs)$",Options);
        static readonly Regex vietnameseAgo=new Regex(@"^(?<n>[0-9]{1,5})\s*(?<u>giây|phút|giờ|ngày|tuần|tháng|năm)\s+trước$",Options);
        static readonly Regex koreanClock=new Regex(
            @"^(?<day>어제|오늘|그저께|내일)?\s*(?<ap>오전|오후)\s*(?<hh>1[012]|0?[1-9]):(?<mm>[0-5][0-9])$");
        static readonly Regex englishClock=new Regex(
            @"^(?:(?<label>last active|last seen|last visited|last updated|seen|active)\s*:?\s+)?(?<day>yesterday|today|tomorrow)\s+(?:at\s+)?(?<hh>1[012]|0?[1-9]):(?<mm>[0-5][0-9])\s*(?<ap>am|pm)$",Options);
        static readonly Regex seen=new Regex(@"^(?:đã xem lúc|seen at)\s+(?<t>(?:[01]?\d|2[0-3]):[0-5]\d)$",Options);
        static readonly Regex viewers=new Regex(@"^seen by (?<n>[0-9]+(?:,[0-9]{3})*)$",Options);
        static readonly Regex koreanCount=new Regex(@"^(?:회원|멤버)\s*(?<n>[0-9.,]+)\s*(?<power>만|천|억)?\s*명$");
        static readonly Regex orderNo=new Regex(@"^(?:order\s+)?no\.\s*(?<n>[A-Za-z0-9_-]*\d[A-Za-z0-9_-]*)$",Options);
        static readonly Regex payment=new Regex(
            @"^(?:your\s+)?payment\s+of\s+(?<amount>(?:[$€£¥]|USD|EUR|GBP|CNY|VND|KRW)\s*[\d,]+(?:\.\d+)?|[\d,]+(?:\.\d+)?\s*(?:USD|EUR|GBP|CNY|VND|KRW))\s+(?:has been|was|is)\s+(?<state>declined|rejected|approved|received|refunded|pending|cancelled|canceled)$",Options);
        static readonly Regex arabicOrder=new Regex(@"^لم يتم شحن (?<order>الطلب|طلبك|الطرد|المنتج)(?<yet> بعد)?$");
        static readonly Regex instruction=new Regex(
            @"^(?:please\s+)?(?<no>do not |don['’]t |never )?(?<verb>ship|dispatch|send|deliver|pay|cancel|refund|delete|submit|approve|publish|release|confirm)(?<item> (?:this|the|my|your) (?:order|package|parcel|payment|request|message|post|application|file))? (?<time>before|after|until|by|on) (?<date>\d{4}[-/]\d{1,2}[-/]\d{1,2}|\d{1,2}[-/]\d{1,2}[-/]\d{2,4}|today|tomorrow|\d{1,2}:\d{2}(?:\s?[ap]m)?)$",Options);
        static readonly Dictionary<string,string> Actions=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
            {"ship","发货"},{"dispatch","发货"},{"send","发送"},{"deliver","送达"},{"pay","付款"},
            {"cancel","取消"},{"refund","退款"},{"delete","删除"},{"submit","提交"},{"approve","批准"},
            {"publish","发布"},{"release","发布"},{"confirm","确认"}
        };
        static readonly Dictionary<string,string> Objects=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
            {"order","订单"},{"package","包裹"},{"parcel","包裹"},{"payment","付款"},{"request","请求"},
            {"message","消息"},{"post","帖子"},{"application","申请"},{"file","文件"}
        };
        static readonly Regex trial=new Regex(
            @"^you (?:will not|won['’]t) be (?:charged|billed) (?:until|before) (?:your|the) (?<free>free )?trial(?: period)? (?:ends|expires)$",Options);
        static readonly Regex calendar=new Regex(
            @"^(?<date>\d{1,2}[-/]\d{1,2}[-/]\d{2,4}|\d{4}[-/]\d{1,2}[-/]\d{1,2})(?:\s+at)?\s+(?<hh>1[012]|0?[1-9]):(?<mm>[0-5]\d)\s*(?<ap>am|pm)$",Options);
        static string Instruction(Match m) {
            bool negative=m.Groups["no"].Success;
            string date=m.Groups["date"].Value,when=m.Groups["time"].Value.ToLowerInvariant();
            if(when=="until"&&!negative || when=="by"&&negative)return null;
            if(date.ToLowerInvariant()=="tomorrow")date="明天";
            if(date.ToLowerInvariant()=="today")date="今天";
            string verb=m.Groups["verb"].Value,action=Actions[verb];
            string item=m.Groups["item"].Value.ToLowerInvariant();
            if(item.Length>0) {
                if(Regex.IsMatch(verb,"^(ship|dispatch|pay|refund|deliver)$",Options))return null;
                string owner=item.StartsWith(" my ")?"我的":item.StartsWith(" your ")?"您的":"该";
                action+=owner+Objects[item.Substring(item.LastIndexOf(' ')+1)];
            }
            string suffix=when=="after"?"之后":when=="on"?"":"之前";
            string padded=Char.IsDigit(date[0])?" "+date+" ":date;
            return (negative?"请勿":"请")+(when=="by"?"最迟于":"在")+padded+(when=="by"?"":suffix)+action;
        }
        static string Number(Match m){return m.Groups["n"].Value;}
        static string Clock(Match m) {
            string day=m.Groups["day"].Value.ToLowerInvariant(),ap=m.Groups["ap"].Value.ToLowerInvariant();
            int hour=Int32.Parse(m.Groups["hh"].Value);
            bool afternoon=ap=="pm"||ap=="오후";
            string period=afternoon?(hour==12?"中午":hour>=6?"晚上":"下午"):(hour==12||hour<6?"凌晨":"上午");
            string when=(day=="yesterday"||day=="어제"?"昨天":day=="today"||day=="오늘"?"今天":
                day=="tomorrow"||day=="내일"?"明天":day=="그저께"?"前天":"");
            string label=m.Groups["label"].Value.ToLowerInvariant();
            string prefix=label=="last visited"?"上次访问时间为":label=="last updated"?"上次更新时间为":
                label=="seen"?"查看时间为":label.Length==0?"":"上次在线时间为";
            return prefix+when+period+" "+m.Groups["hh"].Value+":"+m.Groups["mm"].Value;
        }
        internal static string MatchLabel(string value) {
            if(value.Length>140)return null;
            string s=value.TrimEnd('.','。','!');
            if(s.Length>0 && s[0]<128) {
                var command=instruction.Match(s);
                if(command.Success)return Instruction(command);
                var billing=trial.Match(s);
                if(billing.Success)return (billing.Groups["free"].Success?"免费":"")+"试用期结束前不会向您收费。";
                var stamp=calendar.Match(s);
                if(stamp.Success)return stamp.Groups["date"].Value+" "+Clock(stamp);
            }
            Match m=counter.Match(s);
            if(m.Success) {
                var scale=m.Groups["scale"].Value.ToUpperInvariant();
                return Number(m)+" "+(scale=="K"?"千":scale=="M"?"百万":scale=="B"?"十亿":"")+Units[m.Groups["noun"].Value];
            }
            m=duration.Match(s);
            if(m.Success) {
                string u=m.Groups["u"].Value.ToLowerInvariant();
                return Number(m)+" "+(u[0]=='h'?"小时":u[0]=='d'?"天":u[0]=='w'?"周":u[0]=='m'?"分钟":"秒");
            }
            m=vietnameseAgo.Match(s);
            if(m.Success){
                string u=m.Groups["u"].Value.ToLowerInvariant();
                return Number(m)+" "+(u=="giây"?"秒":u=="phút"?"分钟":u=="giờ"?"小时":
                    u=="ngày"?"天":u=="tuần"?"周":u=="tháng"?"个月":"年")+"前";
            }
            m=koreanClock.Match(s);
            if(m.Success)return Clock(m);
            m=englishClock.Match(s);
            if(m.Success)return Clock(m);
            m=seen.Match(s);
            if(m.Success)return "已于 "+m.Groups["t"].Value+" 查看";
            m=viewers.Match(s);
            if(m.Success)return "已有 "+Number(m)+" 人查看";
            m=koreanCount.Match(s);
            if(m.Success) {
                var unit=m.Groups["power"].Value;
                return Number(m)+" "+(unit=="만"?"万":unit=="천"?"千":unit=="억"?"亿":"")+"名成员";
            }
            m=orderNo.Match(s);
            if(m.Success)return (s.StartsWith("Order",StringComparison.OrdinalIgnoreCase)?"订单编号 ":"编号 ")+Number(m);
            m=payment.Match(s);
            if(m.Success) {
                string state=m.Groups["state"].Value.ToLowerInvariant();
                string label=state=="declined"||state=="rejected"?"已被拒绝":state=="approved"?"已获批准":
                    state=="received"?"已收到":state=="refunded"?"已退款":state=="pending"?"待处理":"已取消";
                return "金额为 "+m.Groups["amount"].Value+" 的付款"+label;
            }
            m=arabicOrder.Match(s);
            if(m.Success) {
                string noun=m.Groups["order"].Value;
                return (noun=="طلبك"?"您的订单":noun=="الطرد"?"包裹":noun=="المنتج"?"商品":"订单")+
                    (m.Groups["yet"].Success?"尚未发货":"未发货");
            }
            return null;
        }
    }
}
