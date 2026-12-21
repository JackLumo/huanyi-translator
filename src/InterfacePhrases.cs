using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HuanYi {
    // Short controls and status labels often have too few trigrams to rank.
    // Keep their language and translation together. Match complete labels only.
    internal static class InterfacePhrases {
        sealed class Phrase {
            internal readonly string Language,Translation;
            internal Phrase(string language,string translation){Language=language;Translation=translation;}
        }
        static readonly Dictionary<string,Phrase> entries=new Dictionary<string,Phrase>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string,string> units=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string,string> ages=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        static void Add(string language,string translation,params string[] terms) {
            foreach(string term in terms)entries.Add(term,new Phrase(language,translation));
        }
        static void TimeWords(string language,string prefix,string suffix,string seconds,string minutes,string hours,
            string days,string weeks,string months,string years) {
            var list=new[]{seconds,minutes,hours,days,weeks,months,years};
            var labels=new[]{"秒","分钟","小时","天","周","个月","年"};
            for(int i=0;i<list.Length;i++)foreach(string form in list[i].Split('|')) {
                string key=(prefix+" "+form+" "+suffix).Trim();
                units.Add(key,labels[i]);ages.Add(key,language);
            }
        }
        static InterfacePhrases() {
            Add("英语","会议室","meeting room","conference room");
            Add("英语","会议详情","meeting details","meeting information");
            Add("英语","加入会议","join meeting","join a meeting");
            Add("英语","安排会议","schedule a meeting","book a meeting");
            Add("英语","在线会议","online meeting");
            Add("英语","会议提醒","meeting reminder");
            Add("英语","日程","schedule");
            Add("英语","提醒","reminder","reminders");
            Add("英语","收件箱","inbox");
            Add("英语","发件箱","outbox");
            Add("英语","草稿","draft","drafts");
            Add("英语","到期日","due date");
            Add("英语","应付金额","amount due");
            Add("英语","开始使用","get started");
            Add("英语","主页","home page","homepage");
            Add("英语","已续期","renewed");
            Add("英语","借书证","library card");
            Add("英语","图书馆开放时间","library hours");
            Add("英语","归还日期","return date");
            Add("英语","正在加载","loading");
            Add("英语","已发送请求","request sent");
            Add("英语","已发送邀请","invitation sent","invite sent");
            Add("英语","发送反馈","send feedback");
            Add("英语","全部标为已读","mark all as read");
            Add("英语","标为已读","mark as read");
            Add("英语","标为未读","mark as unread");
            Add("英语","新建聊天","new chat");
            Add("英语","搜索消息","search for messages","search messages");
            Add("英语","投递地址","delivery address");
            Add("英语","搜索结果","search results");
            Add("英语","最近查看","recently viewed");
            Add("荷兰语","会议室","vergaderruimte","vergaderzaal");
            Add("荷兰语","设置","instellingen");
            Add("荷兰语","消息已发送","je bericht is verzonden","bericht verzonden");
            Add("荷兰语","通知","meldingen");
            Add("荷兰语","重试","probeer opnieuw");
            Add("荷兰语","忘记密码","wachtwoord vergeten");
            Add("德语","登录","anmelden","einloggen");
            Add("德语","退出登录","abmelden","ausloggen");
            Add("德语","设置","einstellungen");
            Add("德语","会议室","besprechungsraum","konferenzraum");
            Add("德语","发送消息","nachricht senden");
            Add("德语","了解更多","mehr erfahren");
            Add("德语","修改密码","passwort ändern");
            Add("法语","设置","paramètres");
            Add("法语","待处理","en attente");
            Add("法语","查看更多","voir plus");
            Add("法语","了解更多","en savoir plus");
            Add("法语","登录","se connecter","connexion");
            Add("法语","退出登录","se déconnecter","déconnexion");
            Add("法语","会议室","salle de réunion");
            Add("法语","发送消息","envoyer un message");
            Add("法语","加入群组","rejoindre le groupe");
            Add("法语","未找到结果","aucun résultat");
            Add("西班牙语","查看更多","ver más");
            Add("西班牙语","会议室","sala de reuniones","sala de reunión");
            Add("西班牙语","登录","iniciar sesión");
            Add("西班牙语","退出登录","cerrar sesión");
            Add("西班牙语","设置","configuración","ajustes");
            Add("西班牙语","待处理","pendiente");
            Add("西班牙语","加入群组","únete al grupo","unirse al grupo");
            Add("西班牙语","标为已读","marcar como leído");
            Add("西班牙语","重试","volver a intentar","intentar de nuevo");
            Add("西班牙语","未找到结果","no hay resultados","sin resultados");
            Add("西班牙语","发送消息","enviar mensaje");
            Add("西班牙语","查看翻译","ver traducción");
            Add("西班牙语或葡萄牙语","取消订单","cancelar pedido");
            Add("葡萄牙语","查看更多","ver mais");
            Add("葡萄牙语","了解更多","saiba mais");
            Add("葡萄牙语","加入群组","entrar no grupo");
            Add("葡萄牙语","您的账户","sua conta");
            Add("葡萄牙语","付款被拒绝","pagamento recusado");
            Add("葡萄牙语","重试","tentar novamente");
            Add("葡萄牙语","修改密码","alterar senha");
            Add("葡萄牙语","设置","configurações");
            Add("葡萄牙语","会议室","sala de reunião");
            Add("葡萄牙语","发送消息","enviar mensagem");
            Add("葡萄牙语","查看翻译","ver tradução");
            Add("意大利语","设置","impostazioni");
            Add("意大利语","登录","accedi");
            Add("意大利语","退出","esci");
            Add("意大利语","会议室","sala riunioni");
            Add("意大利语","发送消息","invia messaggio");
            TimeWords("法语","il y a","","seconde|secondes","minute|minutes","heure|heures","jour|jours","semaine|semaines","mois","an|ans");
            TimeWords("西班牙语","hace","","segundo|segundos","minuto|minutos","hora|horas","día|días","semana|semanas","mes|meses","año|años");
            TimeWords("葡萄牙语","há","","segundo|segundos","minuto|minutos","hora|horas","dia|dias","semana|semanas","mês|meses","ano|anos");
            TimeWords("德语","vor","","sekunde|sekunden","minute|minuten","stunde|stunden","tag|tagen","woche|wochen","monat|monaten","jahr|jahren");
            TimeWords("荷兰语","","geleden","seconde|seconden","minuut|minuten","uur","dag|dagen","week|weken","maand|maanden","jaar");
            TimeWords("意大利语","","fa","secondo|secondi","minuto|minuti","ora|ore","giorno|giorni","settimana|settimane","mese|mesi","anno|anni");
        }
        internal static string Language(string words) {
            if(words.Length>64)return null;
            Phrase label;
            if(entries.TryGetValue(words,out label))return label.Language;
            string name;
            return ages.TryGetValue(words,out name)?name:null;
        }
        static readonly Regex age=new Regex(@"^(?:(?<prefix>il y a|hace|há|vor) )?(?<n>[0-9]{1,5}) (?<unit>\p{L}+)(?: (?<suffix>geleden|fa))?$",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex room=new Regex(@"^(?<name>.+?) (?<code>[A-Za-z]?[0-9]{1,6}[A-Za-z]?)$");
        internal static string Translate(string text) {
            if(text.Length>64)return null;
            Phrase label;
            if(entries.TryGetValue(text,out label))return label.Translation;
            if(text.EndsWith(".",StringComparison.Ordinal) && entries.TryGetValue(text.Substring(0,text.Length-1),out label))
                return label.Translation+"。";
            var m=age.Match(text);
            if(m.Success) {
                string key=(m.Groups["prefix"].Value+" "+m.Groups["unit"].Value+" "+m.Groups["suffix"].Value).Trim();
                string unit;
                if(units.TryGetValue(key,out unit))return m.Groups["n"].Value+" "+unit+"前";
            }
            m=room.Match(text);
            if(m.Success && entries.TryGetValue(m.Groups["name"].Value,out label) && label.Translation=="会议室")
                return m.Groups["code"].Value+" 号会议室";
            return null;
        }
    }
}
