using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace HuanYi {
    internal static class Tests {
        static int count,failed;
        static void Check(bool ok,string name) {
            count++;
            if(!ok) {
                failed++;
                Console.WriteLine("FAIL "+name);
            }
        }
        static void Core() {
            MarkupTests.Run(Check);
            EditorTests.Run(Check);
            StartupTests.Run(Check);
            ShortcutTests.Run(Check);
            CaptureTests.Run(Check);
            SmallGlyphTests.Run(Check);
            WrappedSelectionTests.Core(Check);
            PopupTests.Run(Check);
            DeferredImageTests.Run(Check);
            Check(Pick.Prepare("",false)==null,"empty");
            Check(Pick.Prepare("   346!",true)==null,"numbers");
            Check(Pick.Prepare("纯中文和数字 123",true).Chinese,"Chinese");
            Check(Pick.Prepare(" \tMay\u200bbe \r\n  ",false).Text=="Maybe","invisible characters");
            Check(Pick.Prepare(new string('a',4001),false).Long,"limit");
            Check(!Pick.Prepare(new string('a',4000),false).Long,"exact limit");
            Check(Languages.Simplify("翻譯")=="翻译","traditional");
            bool clean=true;
            for(int i=0;i<200;i++)clean&=Languages.Simplify("請點擊這裡開啟設定")=="请点击这里开启设定";
            Check(clean,"conversion length");
            Check(Languages.Name("今日はいい天気ですね。")=="日语","Japanese");
            Check(Languages.Name("订单已经提交，状态为 Pending")=="简体中文、英语","minority English");
            Check(Languages.Name("最新消息 1시간 전")=="简体中文、韩语","minority Korean");
            Check(Languages.Name("中文与 Bị từ chối")=="简体中文、越南语","minority Vietnamese");
            Check(UiText.CheckTranslation("Paid 2.15","已付 2.15")==null,"amount");
            Check(UiText.CheckTranslation("Paid 2.15","已付 2.51")!=null,"changed amount");
            Check(UiText.CheckTranslation("10 and 10","10")!=null,"missing duplicate");
            Check(UiText.CheckTranslation("Good night","晚安…")!=null,"truncation");
            Check(UiText.CheckTranslation("No fee","需付 30 元")!=null,"unexpected amount");
            Check(UiText.CheckTranslation("Paid","已付 100 元")!=null,"inserted digits");
            Check(UiText.CheckTranslation("Do not send","请发送")!=null,"lost negative");
            Check(UiText.CheckTranslation("Do not send","请勿发送")==null,"negative preserved");
            Check(!Quality.LostNegation("No. 489","编号 489"),"number prefix");
            Check(Quality.LostNegation("Đơn hàng chưa được giao.","订单已送达。"),"Vietnamese negative");
            Check(Quality.LostNegation("입금되지 않았습니다","已到账"),"Korean negative");
            Check(Quality.LostNegation("注文は発送されていません","订单已发货"),"Japanese negative");
            Check(Quality.LostNegation("لا تشارك","分享"),"Arabic negative");
            Check(Quality.LostNegation("Do not cancel the order.","请取消订单。"),"cancel can be prohibited");
            Check(!Quality.LostNegation("Do not cancel the order.","不要取消订单。"),"prohibition preserved");
            Check(Quality.LostNegation("Never reveal the category.","显示类别。"),"category is not a prohibition");
            Check(Quality.LostNegation("Don't make it free.","设为免费。"),"free is not a prohibition");
            Check(!Quality.LostNegation("Do not share.","请避免分享。"),"avoid preserves prohibition");
            Check(Quality.LostNegation("예약을 취소하지 마세요.","取消预约。"),"Korean prohibition");
            Check(!Quality.LostNegation("예약을 취소하지 마세요.","请勿取消预约。"),"Korean prohibition preserved");
            Check(Languages.Name("订单编号 AB-9901，按钮显示 Do not disturb。")=="简体中文、英语","ID and negative label");
            Check(Languages.Name("Meeting room 204")=="英语","short room label");
            Check(Languages.Name("活动将在 Meeting room 204 举办")=="简体中文、英语","short mixed meeting label");
            Check(Languages.Name("Je bericht is verzonden")=="荷兰语","Dutch pronoun in context");
            Check(Languages.Name("Je vous remercie")=="法语","French pronoun in context");
            Check(Languages.Name("Há 3 semanas")=="葡萄牙语","Portuguese timestamp");
            Check(Languages.Name("Hace 3 semanas")=="西班牙语","Spanish timestamp");
            Check(UiText.Lookup("Meeting room 009")=="009 号会议室","keep leading zeroes in room");
            Check(UiText.Lookup("Il y a 13 minutes")=="13 分钟前","relative French time");
            Check(UiText.Lookup("2 giorni fa")=="2 天前","relative Italian time");
            Check(UiText.Lookup("Vor 7 Monaten")=="7 个月前","relative German time");
            Check(UiText.Lookup("3 weken geleden")=="3 周前","relative Dutch time");
            Check(UiText.Lookup("Hace 4 horas")=="4 小时前","relative Spanish time");
            Check(UiText.Lookup("Há 5 dias")=="5 天前","relative Portuguese time");
            Check(UiText.Lookup("3 dias")==null,"duration alone is not an age");
            Check(UiText.Lookup("The meeting room is on the next floor")==null,"do not override sentences");
            Check(Languages.Name("04/03/2027 at 11:59 PM")=="英语","AM/PM label");
            var border=RegionPicker.Between(new Point(-8,65),new Point(-45,5));
            Check(border==new Rectangle(-45,5,37,60),"negative monitor origin");
            Check(RegionPicker.Between(new Point(90,40),new Point(20,8))==new Rectangle(20,8,70,32),"reverse drag");
            Check(ScreenOcr.Validate(new Rectangle(0,0,250,120))==null,"normal crop");
            Check(ScreenOcr.Validate(new Rectangle(0,0,1,18))!=null,"tiny crop");
            Check(ScreenOcr.Validate(new Rectangle(0,0,7680,4320))!=null,"oversized crop");
            using(var bmp=new Bitmap(120,52,PixelFormat.Format32bppRgb)) {
                Check(ScreenOcr.Read(bmp,()=>false)==null,"blank");
                Check(ScreenOcr.Read(bmp,()=>true)==null,"cancel screenshot");
            }
            var lead="申请已提交，详细信息请查看记录。当前状态为";
            var tail="，请按照提示完成操作。";
            var terms=new string[,] {
                {"Pending","待处理"},{"Declined","已拒绝"},{"Approved","已批准"},{"1h","1 小时"},
                {"8시간 전","8 小时前"},{"방금","刚刚"},{"네","是的"},{"Bị từ chối","已拒绝"},
                {"Đã xem","已查看"},{"ログイン","登录"},{"Привет","你好"},{"สวัสดี","你好"},
                {"Merci","谢谢"},{"Hola","你好"},{"OK","确定"},{"No","否"}
            };
            Func<string,string> pass=s=>null;
            for(int i=0;i<terms.GetLength(0);i++) {
                string text=lead+terms[i,0]+tail;
                var result=MixedText.Convert(text,()=>false,pass,null);
                Check(!Pick.Prepare(text,false).Chinese && result!=null && result.Value==lead+terms[i,1]+tail &&
                    result.Changes.Count==1 && result.Changes[0].Offset==lead.Length,"mixed "+i);
            }
            var example="请点 Save 保存。编号 XY-2031，状态 Pending。";
            var pair=MixedText.Convert(example,()=>false,pass,null);
            Check(pair.Value=="请点 保存。编号 XY-2031，状态 待处理。","label and identifier");
            var other="页面 https://example.org/page?q=1 和 @sample_user 保持原样。";
            Check(MixedText.Convert(other,()=>false,pass,null).Value==other,"protected strings");
            bool cancelled=false;
            try{MixedText.Convert("中文 Pending",()=>true,pass,null);}catch(OperationCanceledException){cancelled=true;}
            Check(cancelled,"cancel translation");
            Check(!MixedText.IsMixed("本日は晴れです。"),"Japanese kanji");
            var context=new string[,] {
                {"3 shares","3 次分享"},{"12 comments","12 条评论"},{"1.2K members","1.2 千名成员"},
                {"1,205 views","1,205 次浏览"},{"3 giờ trước","3 小时前"},{"방금 전","刚刚"},
                {"어제 오후 11:20","昨天晚上 11:20"},{"오늘 오전 8:45","今天上午 8:45"},
                {"Yesterday at 9:15 PM","昨天晚上 9:15"},{"Đã xem lúc 17:45","已于 17:45 查看"},
                {"2h","2 小时"},{"No. 1234","编号 1234"},{"Order No. R-458","订单编号 R-458"},
                {"Your payment of $19.99 was declined","金额为 $19.99 的付款已被拒绝"},
                {"Payment of EUR 1,234.56 was received","金额为 EUR 1,234.56 的付款已收到"},
                {"لم يتم شحن الطلب بعد.","订单尚未发货"},{"لم يتم شحن طلبك","您的订单未发货"},
                {"Chưa được phê duyệt","尚未获批"},{"Not approved","未获批准"},
                {"Refund requested","已申请退款"},{"Request refund","申请退款"},
                {"Vừa xong","刚刚"},{"Not now","暂不"},
                {"Do not ship before 2027-01-02.","请勿在 2027-01-02 之前发货"},
                {"Ship before 2027-01-02.","请在 2027-01-02 之前发货"},
                {"Don't send this message until 14:45.","请勿在 14:45 之前发送该消息"},
                {"Send this message after 14:45.","请在 14:45 之后发送该消息"},
                {"Submit the application by tomorrow","请最迟于明天提交该申请"},
                {"You won't be charged until the free trial ends.","免费试用期结束前不会向您收费。"},
                {"04/03/2027 at 11:59 PM","04/03/2027 晚上 11:59"},
                {"Não cancele este pedido.","请不要取消此订单。"}
            };
            for(int i=0;i<context.GetLength(0);i++)
                Check(UiText.Lookup(context[i,0])==context[i,1],"context "+i);
            Check(UiText.Lookup("I own 12 shares of stock.")==null,"stock shares");
            Check(UiText.Lookup("No. I have no data.")==null,"sentence boundary");
            Check(UiText.Lookup("Do not mark as read") == null,"do not");
            Check(UiText.Lookup("not 3 hours ago")==null,"negative time");
            Check(UiText.Lookup("Don't ship until the invoice has been paid.")==null,"conditional order");
            Check(UiText.Lookup("We did not approve this request before 2028-03-15")==null,"past tense");
            Check(UiText.Lookup("I need a bank loan.")==null,"bank in a sentence");
            Check(MixedText.Convert("文章有 3 shares。",()=>false,pass,null).Value=="文章有 3 次分享。","social");
            Check(MixedText.Convert("股票持有数量 3 shares。",()=>false,pass,null).Value=="股票持有数量 3 股。","finance");
            var japanese=MixedText.Convert("对方说こんにちは然后是ありがとう。",()=>false,pass,null);
            Check(japanese.Changes.Count==2 && japanese.Value=="对方说你好然后是谢谢。","separate Japanese phrases");
            var unsafeText="消息是 Don't enter the room，请留意。";
            var unsafeResult=MixedText.Convert(unsafeText,()=>false,s=>"请进入房间",null);
            Check(unsafeResult.Unresolved && unsafeResult.Value==unsafeText,"do not replace a negative with its opposite");
            Check(MixedText.Convert("手机显示 Charge，请检查电量。",()=>false,pass,null).Value=="手机显示 充电，请检查电量。","charging");
            Check(MixedText.Convert("账单中的 Charge 已列明。",()=>false,pass,null).Value=="账单中的 收费 已列明。","billing");
            Check(MixedText.Convert("表格中 No. 1234，状态 Pending",()=>false,pass,null).Value=="表格中 编号 1234，状态 待处理","number in context");
            Check(MixedText.Convert("提示 Your payment of $19.99 was declined，请核对",()=>false,pass,null).Value=="提示 金额为 $19.99 的付款已被拒绝，请核对","currency in context");
            var drag=new Gesture {A=new Point(5,4),B=new Point(225,4)};
            Check(WebRanges.Near(drag,new Rectangle(2,1,8,16),new Rectangle(220,1,8,16)),"complete range");
            Check(!WebRanges.Near(drag,new Rectangle(2,1,8,16),new Rectangle(82,1,8,16)),"partial range");
        }
        static Bitmap Render(string value,string family,int size,bool dark) {
            using(var font=new Font(family,size,FontStyle.Regular,GraphicsUnit.Pixel)){
                int width;
                using(var probe=new Bitmap(1,1))using(var g=Graphics.FromImage(probe))
                    width=(int)Math.Ceiling(g.MeasureString(value,font).Width)+30;
                var image=new Bitmap(width,40+size,PixelFormat.Format32bppRgb);
                using(var g=Graphics.FromImage(image)) {
                    g.Clear(dark?Color.FromArgb(26,33,44):Color.FromArgb(247,250,252));
                    g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
                    g.DrawString(value,font,dark?Brushes.White:Brushes.Black,12,10);
                }
                return image;
            }
        }
        static void Runtime(string dir) {
            Translator.Setup(Path.GetFullPath(dir));
            using(var model=new Translator()){
                string[,] samples={
                    {"The book is on the table.","书"},{"今日はいい天気ですね。","天气"},
                    {"Merci pour votre aide !","谢"},{"¿Dónde está la estación de tren?","火车站"},
                    {"안녕하세요. 만나서 반갑습니다.","好"},{"Wie spät ist es jetzt?","几点"},
                    {"هل يمكنك مساعدتي؟","帮"},{"Сегодня хорошая погода.","天气"},
                    {"订单已提交，当前状态为 Pending，请耐心等待。","待处理"},
                    {"最后更新于 1시간 전","1 小时前"},{"This product is sold out.","售"}
                };
                for(int i=0;i<samples.GetLength(0);i++)
                    Check(model.Translate(samples[i,0],()=>false,null).Contains(samples[i,1]),"translation "+i);
                int step=0;
                try{model.Translate("Please cancel this operation.",()=>++step>3,null);Check(false,"model cancellation");}
                catch(OperationCanceledException){Check(true,"model cancellation");}
                Check(model.Translate("apple",()=>false,null).Contains("苹果"),"context reset");
                string negative=model.Translate("Do not approve any requests from this person.",()=>false,null);
                Check(Regex.IsMatch(negative,"[不勿禁]") && negative.Contains("批准"),"negative command");
                string multi=model.Translate("Do not reply. Please wait for an update.",()=>false,null);
                Check(Regex.IsMatch(multi,"[不勿禁]") && multi.Contains("回复") && multi.Contains("等"),"negative sentence boundary");
            }
            var texts=new[]{"Hello World","Please try again later.","Payment failed","Order 12345","99.50","그룹 보기","방금","こんにちは","Bị từ chối","Привет","สวัสดี","本次请求已提交，请等待处理。"};
            for(int i=0;i<texts.Length;i++) {
                string face=i==5||i==6?"Malgun Gothic":i==7?"Yu Gothic UI":i==10?"Leelawadee UI":i==11?"Microsoft YaHei UI":"Segoe UI";
                using(var img=Render(texts[i],face,16,false)) {
                    string seen=ScreenOcr.Read(img,()=>false)??"";
                    Check(String.Equals(Regex.Replace(seen,@"\s",""),Regex.Replace(texts[i],@"\s",""),StringComparison.OrdinalIgnoreCase),"OCR "+i);
                }
            }
            using(var img=Render("Hello World","Segoe UI",19,true))
                Check(ScreenOcr.Read(img,()=>false)=="Hello World","dark mode");
            RecognitionTests.Run(Check);
            WrappedSelectionTests.Runtime(Check);
        }
        [STAThread] static int Main(string[] args) {
            Console.OutputEncoding=Encoding.UTF8;
            Core();
            if(args.Length==1)Runtime(args[0]);
            Console.WriteLine("{0} passed, {1} failed",count-failed,failed);
            return failed==0?0:1;
        }
    }
}
