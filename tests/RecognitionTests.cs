using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Text;
using System.Text.RegularExpressions;

namespace HuanYi {
    // All inputs are generated in memory. No screen or clipboard access.
    internal static class RecognitionTests {
        static string Compact(string s){
            return Regex.Replace((s??"").Normalize(NormalizationForm.FormKC),@"\s+","");
        }
        static Bitmap Make(int width,int height,Action<Graphics> paint) {
            var bmp=new Bitmap(width,height,PixelFormat.Format32bppRgb);
            using(var g=Graphics.FromImage(bmp)){
                g.Clear(Color.White);
                g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
                paint(g);
            }
            return bmp;
        }
        static string Read(Bitmap b) {
            return ScreenOcr.Read(b,()=>false)??"";
        }
        internal static void Run(Action<bool,string> check) {
            using(var empty=Make(120,30,g=>{})){
                check(ScreenOcr.Normalize(empty,()=>false)==null,"flat background");
            }
            using(var f=new Font("Microsoft YaHei UI",16,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var en=new Font("Segoe UI",16,FontStyle.Regular,GraphicsUnit.Pixel)) {
                using(var card=Make(470,104,delegate(Graphics g) {
                    g.FillRectangle(Brushes.RoyalBlue,0,0,470,45);
                    g.DrawString("Library hours",en,Brushes.White,12,10);
                    g.DrawString("Open from 09:30 to 17:00",en,Brushes.Black,12,62);
                })){
                    var value=Read(card);
                    check(Compact(value)=="LibraryhoursOpenfrom09:30to17:00","light and dark areas");
                    check(value.Contains("\n"),"separate label lines");
                    check(ScreenOcr.Read(card,()=>true)==null,"cancelled screenshot");
                }
                using(var table=Make(450,144,delegate(Graphics g) {
                    for(int i=0;i<3;i++){
                        g.DrawString("Room "+(100+i),en,Brushes.Black,14,8+40*i);
                        g.DrawString(i==0?"Open":"Reserved",en,Brushes.Black,224,8+40*i);
                    }
                })) {
                    var value=Read(table);
                    check(Compact(value)=="Room100OpenRoom101ReservedRoom102Reserved","table reading order");
                    check(value.Split('\n').Length==3,"table row separation");
                }
                using(var mixed=Make(560,65,delegate(Graphics g) {
                    g.Clear(Color.FromArgb(24,28,37));
                    g.DrawRectangle(Pens.Gray,1,1,557,62);
                    g.DrawString("图书馆的开放状态为 Open，请按时归还。",f,Brushes.White,14,19);
                })){
                    check(Compact(Read(mixed))=="图书馆的开放状态为Open,请按时归还。","border and minority script");
                }
                using(var small=new Font("Microsoft YaHei UI",12,FontStyle.Regular,GraphicsUnit.Pixel))
                using(var multi=Make(255,112,delegate(Graphics g){
                    g.Clear(Color.FromArgb(23,25,36));
                    g.DrawString("使用说明\nOpen settings.\nSelect a region.\nSave changes.",small,Brushes.White,10,5);
                })){
                    check(Compact(Read(multi))=="使用说明Opensettings.Selectaregion.Savechanges.","small text across lines");
                }
                using(var ko=new Font("Malgun Gothic",16,FontStyle.Regular,GraphicsUnit.Pixel))
                using(var image=Make(460,46,delegate(Graphics g){
                    g.DrawString("当前状态",f,Brushes.Black,10,9);
                    g.DrawString("미승인",ko,Brushes.Black,84,9);
                    g.DrawString("请稍后再试",f,Brushes.Black,145,9);
                })){
                    var s=Read(image);
                    check(Compact(s)=="当前状态미승인请稍后再试","preserve Chinese around a Korean label");
                    check(Languages.Name(s)=="简体中文、韩语","language label after OCR");
                }
            }
        }
    }
}
