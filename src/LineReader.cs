using System;
using System.Text;
using System.Drawing;
using System.IO;
using System.Collections.Generic;

namespace HuanYi {
    internal sealed class LineReader : IDisposable {
        readonly string[] labels;
        readonly OcrSession session;
        internal LineReader(string name) {
            var lines=File.ReadAllLines(name+".labels",Encoding.UTF8);
            labels=new string[lines.Length+2];
            labels[0]="";labels[lines.Length+1]=" ";
            Array.Copy(lines,0,labels,1,lines.Length);
            session=new OcrSession(name+".onnx");
        }
        internal sealed class Result {
            internal string Text="";
            internal double Score,Low;
            internal readonly List<double> Position=new List<double>();
            internal readonly List<double> Confidence=new List<double>();
        }
        // Decode one line using the model's own CTC character table. Keep the
        // horizontal positions so a second script can replace just its span.
        internal unsafe Result Read(Highlight.Sample sample,Rectangle line,double context) {
            var result=new Result();
            int pad=(int)Math.Round(line.Height*context),dx=pad;
            int w=line.Width+dx*2,h=line.Height+pad*2;
            int nw=Math.Min(2560,(int)Math.Ceiling(48.0*w/h));
            if(nw<5)return result;
            int cols=Math.Max(320,((nw+7)/8)*8);
            int stride=cols*48;
            float[] data=new float[stride*3];
            for(int y=0;y<48;y++){
                double yf=(y+.5)*h/48-.5+line.Top-pad;
                int y0=(int)Math.Floor(yf);
                double gy=yf-y0;
                for(int x=0;x<nw;x++){
                    double xf=(x+.5)*w/nw-.5+line.Left-dx;
                    int x0=(int)Math.Floor(xf);
                    double gx=xf-x0;
                    double pixel=255;
                    if(x0+1>=line.Left && y0+1>=line.Top && x0<line.Right && y0<line.Bottom) {
                        int lx=Math.Max(0,x0),rx=Math.Min(sample.Width-1,x0+1);
                        int ty=Math.Max(0,y0)*sample.Width,by=Math.Min(sample.Height-1,y0+1)*sample.Width;
                        pixel=(sample.Mask[ty+lx]*(1-gx)+sample.Mask[ty+rx]*gx)*(1-gy)
                           +(sample.Mask[by+lx]*(1-gx)+sample.Mask[by+rx]*gx)*gy;
                    }
                    int pos=y*cols+x;
                    data[pos]=data[stride+pos]=data[2*stride+pos]=(float)(pixel/127.5-1);
                }
            }
            session.Evaluate(data,cols,48,delegate(IntPtr output,int count) {
                if(count%labels.Length!=0 || count/labels.Length!=cols/8)throw new InvalidDataException("OCR tensor shape");
                var text=new StringBuilder();
                int last=-1,n=0;
                double score=0,low=1;
                float* p=(float*)output;
                for(int j=0;j<count;j+=labels.Length) {
                    int best=0;
                    float high=p[j];
                    for(int k=1;k<labels.Length;k++)
                        if(p[j+k]>high){best=k;high=p[j+k];}
                    if(best!=0 && best!=last) {
                        text.Append(labels[best]);
                        for(int i=0;i<labels[best].Length;i++){
                            result.Position.Add(line.Left-dx+((j/labels.Length+.5)*8.0)*w/nw);
                            result.Confidence.Add(high);
                        }
                        if(best<labels.Length-1){score+=high;low=Math.Min(low,high);n++;}
                    }
                    last=best;
                }
                string value=text.ToString();
                int leading=value.Length-value.TrimStart().Length;
                if(leading!=0){result.Position.RemoveRange(0,leading);result.Confidence.RemoveRange(0,leading);}
                result.Text=value.Trim();
                result.Score=score/Math.Max(1,n);result.Low=low;
            });
            return result;
        }
        public void Dispose(){session.Dispose();}
    }

}
