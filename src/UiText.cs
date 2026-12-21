using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace HuanYi {
    // Short standalone interface labels. Don't replace a term inside a sentence.
    internal static class UiText {
        static readonly Dictionary<string,string> labels=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
            {"Join group","加入群组"},{"Leave group","退出群组"},{"View group","查看群组"},{"Create group","创建群组"},
            {"Like","赞"},{"Sign up","注册"},{"Log in","登录"},{"Sign in","登录"},{"Log out","退出登录"},
            {"Try again","重试"},{"Payment failed","支付失败"},{"Learn more","了解更多"},{"See more","查看更多"},
            {"Next","下一步"},{"Back","返回"},{"OK","确定"},{"Cancel","取消"},{"Confirm","确认"},{"Continue","继续"},{"Go","前往"},
            {"Save","保存"},{"Save changes","保存更改"},{"Send","发送"},{"Download","下载"},{"Share","分享"},
            {"Close","关闭"},{"Comment","评论"},{"Reply","回复"},{"New messages","新消息"},{"Settings","设置"},
            {"Hello","你好"},{"Thank you","谢谢"},{"Thanks","谢谢"},{"Good morning","早上好"},{"Good night","晚安"},
            {"Hi","你好"},{"Bonjour","你好"},{"Merci","谢谢"},{"Gracias","谢谢"},{"Hola","你好"},{"Guten Tag","你好"},
            {"Cảm ơn","谢谢"},{"Xin chào","你好"},{"Привет","你好"},{"Спасибо","谢谢"},{"สวัสดี","你好"},
            {"Invite","邀请"},{"Pending review","待审核"},{"Under review","审核中"},{"Notifications","通知"},
            {"그룹 보기","查看群组"},{"그룹 가입","加入群组"},{"그룹에 가입","加入群组"},{"그룹 만들기","创建群组"},
            {"그룹 탈퇴","退出群组"},{"멤버","成员"},{"가입 요청","加入请求"},{"가입하기","加入"},{"활동","活动"},
            {"로그인","登录"},{"로그아웃","退出登录"},{"계정 설정","账户设置"},{"계정","账户"},{"메시지","消息"},
            {"저장","保存"},{"닫기","关闭"},{"더 보기","查看更多"},{"좋아요","赞"},{"공유하기","分享"},
            {"댓글","评论"},{"알림","通知"},{"다음","下一步"},{"취소","取消"},{"확인","确定"},
            {"안녕하세요","你好"},{"감사합니다","谢谢"},{"고맙습니다","谢谢"},{"다시 시도","重试"},
            {"こんにちは","你好"},{"ありがとう","谢谢"},{"ありがとうございます","谢谢"},{"ログイン","登录"},
            {"ログアウト","退出登录"},{"グループを見る","查看群组"},{"キャンセル","取消"},{"メッセージ","消息"},
            {"Pending","待处理"},{"Approved","已批准"},{"Declined","已拒绝"},{"Rejected","已拒绝"},
            {"Suspended","已暂停"},{"Blocked","已屏蔽"},{"Unblocked","已取消屏蔽"},{"Overdue","已逾期"},
            {"Waiting for approval","等待批准"},{"Verification required","需要验证"},{"Account suspended","账户已停用"},
            {"Not delivered","未送达"},{"Delivered","已送达"},{"Not paid","未付款"},{"Paid","已付款"},
            {"Processing","处理中"},{"Completed","已完成"},{"Cancelled","已取消"},{"Canceled","已取消"},
            {"Failed","失败"},{"Disabled","已禁用"},{"Enabled","已启用"},{"Enabled notifications","已开启通知"},
            {"Active","活跃"},{"Inactive","不活跃"},{"Offline","离线"},{"Online","在线"},{"Just now","刚刚"},
            {"Open","打开"},{"Yes","是"},{"No","否"},{"Retry","重试"},{"Follow","关注"},{"Following","已关注"},
            {"Join","加入"},{"Joined","已加入"},{"Group","群组"},{"Groups","群组"},{"Public group","公开群组"},
            {"Private group","私密群组"},{"Members","成员"},{"Member","成员"},{"Post","帖子"},{"Posts","帖子"},
            {"Add friend","加为好友"},{"Message","消息"},{"Messages","消息"},{"Commenting","评论中"},
            {"Comments","评论"},{"Replies","回复"},{"Like this post","赞这篇帖子"},{"See translation","查看翻译"},
            {"Read more","阅读更多"},{"Hide","隐藏"},{"Remove","移除"},{"Delete","删除"},{"Edit","编辑"},
            {"Accept","接受"},{"Reject","拒绝"},{"Allow","允许"},{"Deny","拒绝"},{"Skip","跳过"},
            {"Previous","上一步"},{"Submit","提交"},{"Done","完成"},{"Refresh","刷新"},{"Update","更新"},
            {"Search","搜索"},{"Details","详情"},{"Copy","复制"},{"Account settings","账户设置"},
            {"Account","账户"},{"Privacy","隐私"},{"Reply to comment","回复评论"},{"Order","订单"},
            {"New","新建"},{"Error","错误"},{"Warning","警告"},{"Success","成功"},{"Unknown","未知"},
            {"Available","可用"},{"Unavailable","不可用"},{"Expired","已过期"},{"Not available","暂不可用"},
            {"Read","已读"},{"Unread","未读"},{"Sent","已发送"},{"Seen","已查看"},{"Received","已收到"},
            {"Today","今天"},{"Yesterday","昨天"},{"Tomorrow","明天"},{"Free","免费"},{"Price","价格"},
            {"방금","刚刚"},{"지금","现在"},{"오늘","今天"},{"어제","昨天"},{"내일","明天"},{"시간","小时"},
            {"왜","为什么"},{"네","是的"},{"아니요","不是"},{"예","是"},{"안녕","你好"},{"좋아","好"},
            {"회원","会员"},{"회원님","您"},{"가입","加入"},{"가입됨","已加入"},{"공유","分享"},
            {"게시물","帖子"},{"게시글","帖子"},{"친구","好友"},{"친구 추가","添加好友"},{"답글","回复"},
            {"승인","批准"},{"승인됨","已批准"},{"승인 대기 중","等待批准"},{"미승인","未批准"},{"거절됨","已拒绝"},
            {"대기 중","等待中"},{"완료","完成"},{"삭제","删除"},{"보기","查看"},{"번역 보기","查看翻译"},
            {"팔로우","关注"},{"팔로잉","已关注"},{"온라인","在线"},{"오프라인","离线"},{"읽음","已读"},
            {"はい","是的"},{"いいえ","不是"},{"いいね","赞"},{"見る","查看"},{"次へ","下一步"},
            {"Bị từ chối","已拒绝"},{"Đã phê duyệt","已批准"},{"Đang chờ","等待中"},{"Đã xem","已查看"},
            {"Đăng nhập","登录"},{"Xem thêm","查看更多"},{"Xem nhóm","查看群组"},{"Tham gia","加入"},
            {"Chưa thanh toán","尚未付款"},{"Đã thanh toán","已付款"},{"Vui lòng thử lại","请重试"},
            {"Нет","否"},{"Да","是"},{"Отмена","取消"},{"Принять","接受"},{"Войти","登录"},
            {"Sí","是"},{"Gracias por tu ayuda","谢谢你的帮助"},{"Oui","是"},{"Non","否"},
            {"Nein","否"},{"Danke","谢谢"},{"Ciao","你好"},{"Grazie","谢谢"},{"เข้าร่วม","加入"},
            {"Refund requested","已申请退款"},{"Request refund","申请退款"},{"Refund pending","退款处理中"},
            {"Refunded","已退款"},{"Not shipped","未发货"},{"Not shipped yet","尚未发货"},{"Not approved","未获批准"},
            {"Not yet","尚未"},{"Not now","暂不"},{"Not paid yet","尚未付款"},{"Unpaid","未付款"},
            {"Pending payment","待付款"},{"Waiting for payment","等待付款"},{"Pending approval","等待批准"},
            {"Payment pending","待付款"},{"Payment declined","付款被拒绝"},{"Account restricted","账户受限"},
            {"Locked","已锁定"},{"Unlocked","已解锁"},{"Sold out","已售罄"},{"Out of stock","缺货"},
            {"In stock","有库存"},{"Shipped","已发货"},{"Shipping","配送"},{"Cancelled by seller","卖家已取消"},
            {"Cancel order","取消订单"},{"Mark as read","标记为已读"},{"Mark as unread","标记为未读"},
            {"Submit for review","提交审核"},{"No more results","没有更多结果"},{"New notification","新通知"},
            {"Shares","分享次数"},{"Delete account","删除账户"},{"Charge","收费、充电或指控（需结合语境）"},
            {"Bank","银行或河岸（需结合语境）"},{"No charge","免费"},{"No changes","没有变化"},
            {"No access","无访问权限"},{"No results","没有结果"},{"Not allowed","不允许"},
            {"No data","暂无数据"},{"No notifications","暂无通知"},{"No internet connection","未连接到互联网"},
            {"Do not disturb","请勿打扰"},{"Payment not received","未收到付款"},{"Not received","未收到"},
            {"Not sent","未发送"},{"Not yet shipped","尚未发货"},{"Not yet delivered","尚未送达"},
            {"Not yet approved","尚未获批"},{"Not yet paid","尚未付款"},{"Not refunded","未退款"},
            {"Không thể đăng nhập","无法登录"},{"Payment processing","正在处理付款"},{"Payment received","已收到付款"},
            {"Your order has not been shipped yet","您的订单尚未发货"},{"No new messages","没有新消息"},
            {"Your payment has not been processed yet","您的付款尚未处理完毕"},
            {"We will charge you twice","我们会向您收取两次费用"},{"We will not charge you twice","我们不会向您重复收费"},
            {"Não cancele este pedido","请不要取消此订单"},{"Cancelar pedido","取消订单"},
            {"Không hủy đơn hàng này","请不要取消此订单"},{"Cancel this order","取消此订单"},
            {"Do not cancel this order","请不要取消此订单"},{"Do not cancel the order","请不要取消该订单"},
            {"¿Dónde?","在哪里？"},{"Cómo estás","你好吗"},{"支払いに失敗しました","付款失败"},
            {"마지막으로 방문했습니다","上次访问"},
            {"회원을 초대했습니다","已邀请成员"},{"주문이 취소되었습니다","订单已取消"},
            {"가입 요청이 승인되지 않았습니다","加入申请尚未获批"},{"방금 전","刚刚"},{"배송중","配送中"},
            {"승인 대기","等待批准"},{"지급 완료","已付款"},{"承認待ちです","正在等待批准"},
            {"Vừa xong","刚刚"},{"Đã hủy","已取消"},{"Chưa được phê duyệt","尚未获批"},
            {"Thanh toán chưa thành công","付款尚未成功"},{"Đã gửi lời mời kết bạn","已发送好友请求"},
            {"Yêu cầu tham gia đang chờ phê duyệt","加入申请正在等待批准"},
            {"ยกเลิก","取消"},{"รับทราบ","已知悉"}
        };
        internal static bool IsEnglishWord(string word){
            return labels.ContainsKey(word) || Languages.CommonEnglish(word);
        }
        static readonly Regex englishTime=new Regex(@"^(?:(?<before>last seen|last active|last visited|last updated|active)\s*:?\s*)?(?<n>[0-9]{1,5})\s*(?<unit>second|sec|minute|min|hour|hr|day|week|month|year|yr|wk|h|d|m)s?\s+ago[.!]?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex koreanTime=new Regex(@"^(?<n>[0-9]{1,5})\s*(?<unit>초|분|시간|일|주|개월|년)\s*전(?:에?\s*활동(?:함|했습니다)?)?[.!]?$");
        internal static string Lookup(string text) {
            string normalized=Regex.Replace(text,@"\s+"," ").Trim();
            var name=ProperNames.Find(normalized);
            if(name!=null)return name.Chinese;
            string value;
            if(labels.TryGetValue(normalized,out value))return value;
            if(normalized.Length>2 && (normalized.EndsWith(".") || normalized.EndsWith("。")) &&
                labels.TryGetValue(normalized.Substring(0,normalized.Length-1),out value))return value+"。";
            value=InterfacePhrases.Translate(normalized);
            if(value!=null)return value;
            value=ContextLabels.MatchLabel(normalized);
            if(value!=null)return value;
            if(Regex.IsMatch(normalized,@"[\uac00-\ud7a3]") && normalized.IndexOf(' ')<0)
                foreach(var pair in labels)
                    if(pair.Key.Replace(" ","")==normalized)return pair.Value;
            var m=englishTime.Match(normalized);
            bool korean=!m.Success;
            if(korean)m=koreanTime.Match(normalized);
            if(!m.Success)return null;
            string unit;
            switch(m.Groups["unit"].Value.ToLowerInvariant()){
                case "sec":case "second":case "초":unit="秒";break;
                case "m":case "min":case "minute":case "분":unit="分钟";break;
                case "h":case "hr":case "hour":case "시간":unit="小时";break;
                case "d":case "day":case "일":unit="天";break;
                case "wk":case "week":case "주":unit="周";break;
                case "month":case "개월":unit="个月";break;
                default:unit="年";break;
            }
            string time=m.Groups["n"].Value+" "+unit+"前";
            if(korean)return normalized.Contains("활동")?time+"在线":time;
            switch(m.Groups["before"].Value.ToLowerInvariant()){
                case "last seen":case "last active":return "上次在线时间为 "+time;
                case "last visited":return "上次访问时间为 "+time;
                case "last updated":return "上次更新时间为 "+time;
                case "active":return time+"在线";
            }
            return time;
        }
        static int Script(char c) {
            if(Pick.Han(c))return 1;
            if(c>=0xac00 && c<=0xd7a3)return 2;
            if(c>=0x3041 && c<=0x30ff)return 3;
            return Char.IsLetter(c)?4:0;
        }
        // Preserve the original Chinese and numbers when the remaining items
        // are all recognizable labels. Otherwise let the model see the full sentence.
        internal static string TryTranslate(string input) {
            if(input.Length>260)return null;
            string full=Lookup(input);
            if(full!=null)return full;
            int first=0;bool mixed=false;
            foreach(char c in input) {
                int script=Script(c);
                if(script==0)continue;
                if(first==0)first=script;
                if(script!=first){mixed=true;break;}
            }
            if(!mixed)return null;
            var result=new StringBuilder();
            int converted=0;
            for(int i=0;i<input.Length;){
                int script=Script(input[i]);
                if(script<=1 && !Char.IsDigit(input[i])){result.Append(input[i++]);continue;}
                int j=i;
                while(j<input.Length) {
                    char c=input[j];
                    if(Char.IsDigit(c) || c==' ' || c=='\t'){j++;continue;}
                    int t=Script(c);
                    if(t<=1)break;
                    if(script==0)script=t;
                    if(t!=script)break;
                    j++;
                }
                string part=input.Substring(i,j-i);
                if(script==0)result.Append(part);
                else {
                    string replacement=Lookup(part);
                    if(replacement==null)return null;
                    bool skip=input.Substring(j).TrimStart().StartsWith(replacement,StringComparison.Ordinal);
                    if(!skip)result.Append(replacement);
                    converted++;
                    if(!skip && part.EndsWith(" ") && (j>=input.Length || !Char.IsPunctuation(input[j])))result.Append(" ");
                }
                i=j;
            }
            string output=result.ToString().Trim();
            return converted==0?null:Regex.Replace(output,@"[ \t]{2,}"," ");
        }
        // Compare digit groups without assuming the order of a translated date.
        // A missing group can also be a harmless change to written numerals.
        internal static string CheckTranslation(string source,string result) {
            if(String.IsNullOrWhiteSpace(source)||String.IsNullOrWhiteSpace(result))return null;
            if(result.Contains("〔否定含义待核对〕"))return "无法确认否定含义，已保留这部分原文。";
            if(Quality.LostNegation(source,result))return "译文可能漏掉否定含义，请仔细核对原文。";
            if(result.EndsWith("…",StringComparison.Ordinal) && !source.EndsWith("…",StringComparison.Ordinal))
                return "译文可能不完整，请分段划选。";
            var numbers=new Dictionary<string,int>();
            foreach(Match m in Regex.Matches(source,@"[0-9]+")) {
                int n;numbers.TryGetValue(m.Value,out n);numbers[m.Value]=n+1;
            }
            foreach(Match m in Regex.Matches(result,@"[0-9]+")){
                int n;
                if(numbers.TryGetValue(m.Value,out n) && n>0)numbers[m.Value]=n-1;
                else return "数字写法或数值有变化，请核对原文。";
            }
            foreach(var n in numbers.Values)if(n>0)return "数字写法或数值有变化，请核对原文。";
            if(Regex.IsMatch(result,@"[\u3041-\u3096\u30a1-\u30fa\uac00-\ud7a3]{2,}|[A-Za-z]{3,}\s+[A-Za-z]{3,}") &&
                Regex.IsMatch(result,@"[\u3400-\u9fff]"))return "译文中仍有外文，请对照原文核对。";
            return null;
        }
    }
}
