using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace HuanYi {
    // Pinned C ABI from llama.cpp b13435, Windows x64.
    internal static class NativeModel {
        const string Lib = "llama.dll";
        const CallingConvention Call = CallingConvention.Cdecl;
        [StructLayout(LayoutKind.Sequential)]
        internal struct Options {
            public IntPtr devices, overrides;
            public int layers, splitMode, loadMode, lazyMode, mainGpu;
            public IntPtr tensorSplit, progress, state, kvOverrides;
            public byte vocabOnly, check, extra, noHost, noAlloc, mtp;
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct Context {
            public uint window, batch, ubatch, sequences, snapshots, outputs, perSeq;
            public int threads, batchThreads, ctxType, rope, pool, attention, flash;
            public float freq, scale, ext, att, fast, slow;
            public uint orig;
            public IntPtr eval, evalData;
            public int typeK, typeV;
            public UIntPtr moe;
            public float share;
            public IntPtr abort, abortData;
            public byte embed, offload, noPerf, opOffload, swa, unified;
            public IntPtr samplers;
            public UIntPtr nSamplers;
            public IntPtr other;
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct Batch {
            public int count;
            public IntPtr token, embd, pos, nseq, seq, logits;
        }
        [UnmanagedFunctionPointer(Call)] internal delegate void Log(int level, IntPtr text, IntPtr data);
        [DllImport("kernel32.dll",SetLastError=true)] internal static extern bool SetDefaultDllDirectories(uint flags);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] internal static extern IntPtr AddDllDirectory(string folder);
        [DllImport("ggml.dll",CallingConvention=Call)] internal static extern void ggml_backend_load_all_from_path(byte[] path);
        [DllImport(Lib,CallingConvention=Call)] internal static extern void llama_log_set(Log log, IntPtr data);
        [DllImport(Lib,CallingConvention=Call)] internal static extern void llama_backend_init();
        [DllImport(Lib,CallingConvention=Call)] internal static extern Options llama_model_default_params();
        [DllImport(Lib,CallingConvention=Call)] internal static extern Context llama_context_default_params();
        [DllImport(Lib,CallingConvention=Call)] internal static extern IntPtr llama_model_load_from_file(byte[] path, Options parameters);
        [DllImport(Lib,CallingConvention=Call)] internal static extern IntPtr llama_init_from_model(IntPtr model, Context options);
        [DllImport(Lib,CallingConvention=Call)] internal static extern IntPtr llama_model_get_vocab(IntPtr model);
        [DllImport(Lib,CallingConvention=Call)] internal static extern int llama_vocab_n_tokens(IntPtr vocab);
        [DllImport(Lib,CallingConvention=Call)] internal static extern int llama_tokenize(IntPtr vocab, byte[] text, int size, [Out] int[] tokens, int max, byte add, byte special);
        [DllImport(Lib,CallingConvention=Call)] internal static extern int llama_token_to_piece(IntPtr vocab, int token, [Out] byte[] text, int max, int trim, byte special);
        [DllImport(Lib,CallingConvention=Call)] internal static extern byte llama_vocab_is_eog(IntPtr vocab, int token);
        [DllImport(Lib,CallingConvention=Call)] internal static extern byte llama_vocab_is_control(IntPtr vocab, int token);
        [DllImport(Lib,CallingConvention=Call)] internal static extern int llama_decode(IntPtr ctx, Batch batch);
        [DllImport(Lib,CallingConvention=Call)] internal static extern IntPtr llama_get_memory(IntPtr ctx);
        [DllImport(Lib,CallingConvention=Call)] internal static extern void llama_memory_clear(IntPtr memory, byte clear);
        [DllImport(Lib,CallingConvention=Call)] internal static extern IntPtr llama_sampler_chain_init(byte noPerf);
        [DllImport(Lib,CallingConvention=Call)] internal static extern IntPtr llama_sampler_init_penalties(int vocab, int count, float repeat, float freq, float pres);
        [DllImport(Lib,CallingConvention=Call)] internal static extern void llama_sampler_chain_add(IntPtr chain, IntPtr sampler);
        [DllImport(Lib,CallingConvention=Call)] internal static extern IntPtr llama_sampler_init_greedy();
        [DllImport(Lib,CallingConvention=Call)] internal static extern int llama_sampler_sample(IntPtr sampler, IntPtr ctx, int idx);
        [DllImport(Lib,CallingConvention=Call)] internal static extern void llama_sampler_free(IntPtr sampler);
        [DllImport(Lib,CallingConvention=Call)] internal static extern void llama_free(IntPtr ctx);
        [DllImport(Lib,CallingConvention=Call)] internal static extern void llama_model_free(IntPtr model);
    }

    internal sealed class Translator : IDisposable {
        const string FileName = "Hy-MT2-1.8B-Q6_K.gguf";
        const int Window = 3072;
        static bool initialized;
        static NativeModel.Log logger = delegate {};
        IntPtr model, ctx, vocab;
        int[] start, end;
        readonly List<KeyValuePair<string,string>> glossary = new List<KeyValuePair<string,string>>();
        internal static void Setup(string dir) {
            if(initialized) return;
            string folder = Path.GetFullPath(dir);
            if(Marshal.SizeOf(typeof(NativeModel.Options))!=80 || Marshal.SizeOf(typeof(NativeModel.Context))!=176 ||
               Marshal.SizeOf(typeof(NativeModel.Batch))!=56) throw new InvalidOperationException("ABI");
            if(!File.Exists(Path.Combine(folder,FileName)) || new FileInfo(Path.Combine(folder,FileName)).Length!=1474785120L)
                throw new FileNotFoundException("Missing model");
            RuntimeFiles.Prepare(folder);
            ProperNames.Load(folder);
            NativeModel.llama_log_set(logger,IntPtr.Zero);
            NativeModel.ggml_backend_load_all_from_path(Encoding.UTF8.GetBytes(".\0"));
            NativeModel.llama_backend_init();
            initialized=true;
        }

        internal Translator() {
            try {
                var opts=NativeModel.llama_model_default_params();
                opts.layers=0;
                model=NativeModel.llama_model_load_from_file(Encoding.UTF8.GetBytes(FileName+"\0"),opts);
                if(model==IntPtr.Zero) throw new InvalidOperationException("Model");
                vocab=NativeModel.llama_model_get_vocab(model);
                var c=NativeModel.llama_context_default_params();
                c.window=Window; c.batch=256; c.ubatch=128;
                c.threads=c.batchThreads=Math.Max(1, Math.Min(6,Environment.ProcessorCount/2));
                ctx=NativeModel.llama_init_from_model(model,c);
                if(ctx==IntPtr.Zero) throw new InvalidOperationException("Context");
                start=Tokens("<｜hy_begin▁of▁sentence｜><｜hy_User｜>",true);
                end=Tokens("<｜hy_Assistant｜>",true);
                if(end.Length!=1 || start.Length!=2) throw new InvalidOperationException("Vocabulary");
                if(File.Exists("常用短语.txt")) {
                    foreach(string line in File.ReadLines("常用短语.txt",Encoding.UTF8)) {
                        if(line.StartsWith("#") || line.Length>120)continue;
                        int split=line.IndexOf('=');
                        if(split<2 || split>=line.Length-1)continue;
                        string phrase=line.Substring(0,split).Trim(), value=line.Substring(split+1).Trim();
                        if(phrase.Length>=2 && value.Length>0)glossary.Add(new KeyValuePair<string,string>(phrase,value));
                        if(glossary.Count>=1000)break;
                    }
                }
            } catch { Dispose(); throw; }
        }

        int[] Tokens(string input, bool special) {
            byte[] utf8=Encoding.UTF8.GetBytes(input);
            int[] tokens=new int[utf8.Length+32];
            int n=NativeModel.llama_tokenize(vocab,utf8,utf8.Length,tokens,tokens.Length,0,(byte)(special?1:0));
            if(n<=0) throw new InvalidOperationException("Tokenizer");
            Array.Resize(ref tokens,n);
            return tokens;
        }
        unsafe void Decode(int[] data,int offset,int count) {
            fixed(int* ptr=&data[offset]) {
                var b=new NativeModel.Batch {count=count, token=(IntPtr)ptr};
                if(NativeModel.llama_decode(ctx,b)!=0) throw new InvalidOperationException("Decode");
            }
        }
        static bool Loop(StringBuilder b) {
            for(int len=1;len<=Math.Min(48,b.Length/4);len++) {
                if(len<5 && b.Length<len*10)continue;
                int match=len<5?9*len:3*len;
                int i=0;
                for(;i<match;i++) if(b[b.Length-i-1]!=b[b.Length-i-1-len])break;
                if(i==match)return true;
            }
            return false;
        }

        // Relative-time labels are often split across a timestamp link and a
        // separate status span. Never infer an unselected timestamp.
        static readonly Regex KoreanTime=new Regex(
            @"^(?:(?<value>[0-9]{1,5})(?<unit>초|분|시간|일|주일|주|개월|달|년)전|(?<day>방금|어제|오늘|그저께))?(?:에)?(?<last>마지막으로|최근에?)?(?<action>방문|접속|로그인|확인|수정|업데이트|게시|공유)(?:했습니다|하였습니다|했어요|함|됨|되었습니다|됐습니다)?[.!。]?$",
            RegexOptions.CultureInvariant);
        static string LocalTimeLabel(string input) {
            if(input.Length>120||input.IndexOfAny(new[]{'방','접','로','확','수','업','게','공'})<0)return null;
            var prefix=Regex.Match(input,@"^\s*([0-9]{1,5}\s*[a-zA-Z]+\s+ago)\s*(?=[에마최])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            string foreignTime=prefix.Success ? UiText.TryTranslate(prefix.Groups[1].Value):null;
            string clean=Regex.Replace(foreignTime==null?input:input.Substring(prefix.Length),@"\s+","");
            var match=KoreanTime.Match(clean);
            if(!match.Success)return null;
            bool hasTime=foreignTime!=null || match.Groups["value"].Success||match.Groups["day"].Success;
            if(!hasTime&&!match.Groups["last"].Success)return null;
            string when=foreignTime??"";
            if(match.Groups["value"].Success) {
                string unit=match.Groups["unit"].Value;
                switch(unit) {
                    case "초":unit="秒";break;case "분":unit="分钟";break;case "시간":unit="小时";break;
                    case "일":unit="天";break;case "주":case "주일":unit="周";break;
                    case "개월":case "달":unit="个月";break;case "년":unit="年";break;
                }
                when=match.Groups["value"].Value+" "+unit+"前";
            } else {
                switch(match.Groups["day"].Value) {
                    case "방금":when="刚刚";break;case "어제":when="昨天";break;case "오늘":when="今天";break;case "그저께":when="前天";break;
                }
            }
            string action=match.Groups["action"].Value;
            switch(action) {
                case "방문":case "접속": action="访问";break;case "로그인":action="登录";break;
                case "확인":action="查看";break;case "수정":action="修改";break;case "업데이트":action="更新";break;
                case "게시":action="发布";break;case "공유":action="分享";break;
            }
            if(!match.Groups["last"].Success)return when+action;
            string label=match.Groups["last"].Value.StartsWith("최근")?"最近一次":"上次";
            if(!hasTime)return label+action+(clean.StartsWith("에")?"时间（未选中具体时间）":"");
            return label+action+"时间为"+(Char.IsDigit(when[0])?" ":"")+when+"。";
        }
        internal string Translate(string input, Func<bool> stale, Action<string> partial) {
            return TranslateDetailed(input,stale,partial,null);
        }
        internal string TranslateDetailed(string input, Func<bool> stale, Action<string> partial,Action<MixedText> details) {
            if(stale())throw new OperationCanceledException();
            var mixed=MixedText.Convert(input,stale,delegate(string part) {
                foreach(var entry in glossary)
                    if(String.Equals(entry.Key,part,StringComparison.OrdinalIgnoreCase))return entry.Value;
                return Plain(part,stale,null);
            },partial);
            if(mixed!=null) {
                if(stale())throw new OperationCanceledException();
                if(details!=null)details(mixed);
                return mixed.Value;
            }
            return Plain(input,stale,partial);
        }
        string Plain(string input,Func<bool> stale,Action<string> partial) {
            var ui=LocalTimeLabel(input)??UiText.TryTranslate(input);
            if(ui!=null)return ui;
            var result=new StringBuilder();
            string preceding=null,precedingResult=null;
            foreach(string chunk in Split(input)) {
                if(stale()) throw new OperationCanceledException();
                if(result.Length>0)result.Append('\n');
                string previous=result.ToString();
                // Reuse only adjacent identical blocks in this one call.
                string translated=chunk==preceding ? precedingResult : UiText.Lookup(chunk);
                if(translated==null) {
                    string negative=Quality.NegativeTerm(chunk);
                    translated=Generate(chunk,stale,delegate(string text) {
                        if(negative==null && partial!=null)partial(previous+text);
                    },null);
                    if(negative!=null && Quality.LostNegation(chunk,translated)) {
                        string retry=Generate(chunk,stale,delegate{},negative);
                        if(!String.IsNullOrWhiteSpace(retry) && !Quality.LostNegation(chunk,retry) &&
                            UiText.CheckTranslation(chunk,retry)==null)translated=retry;
                        else translated="〔否定含义待核对〕"+chunk;
                    }
                }
                preceding=chunk;precedingResult=translated;
                result.Append(translated.Trim());
            }
            return result.ToString().Trim();
        }
        static IEnumerable<string> Split(string input) {
            const int limit=720;
            string previous=null;
            while (input.Length>0) {
                int n=Math.Min(input.Length,limit);
                int cut=0,sentences=0;
                int lastBoundary=0;
                string priorSentence=null;
                // Keep fewer sentences than the generation-loop guard. In longer
                // lists this preserves legitimate repetition and following text.
                for(int i=0;i<n;i++) {
                    char c=input[i];
                    bool end=c=='。'||c=='！'||c=='？'||c=='۔'||c=='\n'||
                        ((c=='!'||c=='?'||c=='.'||c=='…') && (i+1==input.Length || Char.IsWhiteSpace(input[i+1])));
                    if(!end)continue;
                    string sentence=input.Substring(cut,i+1-cut).Trim();
                    if(sentence.Length==0)continue;
                    if(Quality.NegativeTerm(sentence)!=null) {
                        n=cut=cut==0?i+1:cut;
                        break;
                    }
                    if(priorSentence==sentence) {
                        n=cut=lastBoundary==0?cut:lastBoundary;
                        break;
                    }
                    priorSentence=sentence;lastBoundary=cut;
                    cut=i+1;sentences++;
                    if(sentences==1 && sentence==previous){n=cut;break;}
                    if(sentences==3) {n=cut;break;}
                }
                if(n<input.Length && cut!=n) {
                    if(cut>0)n=cut;
                    else {
                        int i=input.LastIndexOfAny(new[]{' ','\t','，',',',';','；'},n-1,n);
                        if(i>=limit/3)n=i+1;
                    }
                }
                if(n>1 && Char.IsHighSurrogate(input[n-1]))n--;
                string s=input.Substring(0,n).Trim();
                if(s.Length>0){previous=s;yield return s;}
                input=input.Substring(n).TrimStart();
            }
        }
        string Generate(string input,Func<bool> stale,Action<string> partial,string hint) {
            // Only model control tokens in our template are parsed. Selections are always plain text.
            var instructions=new StringBuilder();
            if(hint!=null)instructions.Append("参考下面的翻译：\n").Append(hint).Append('\n');
            foreach(var pair in glossary) {
                if(input.IndexOf(pair.Key,StringComparison.OrdinalIgnoreCase)<0)continue;
                if(instructions.Length==0)instructions.Append("参考下面的翻译：\n");
                instructions.Append(pair.Key).Append(" 翻译成 ").Append(pair.Value).Append('\n');
                if(instructions.Length>=120)break;
            }
            // Hy-MT2 default translation format from the public model card.
            instructions.Append("将以下文本翻译为简体中文，注意只需要输出翻译后的结果，不要额外解释：\n\n");
            int[] words=Tokens(instructions.Append(input).ToString(),false);
            int[] prompt=new int[start.Length+words.Length+end.Length];
            start.CopyTo(prompt,0); words.CopyTo(prompt,start.Length); end.CopyTo(prompt,prompt.Length-end.Length);
            int cap=Math.Min(Window-prompt.Length-4, Math.Max(48,Math.Min(1030,input.Length*3+22)));
            if(cap<32) throw new InvalidOperationException("Length");
            var sequence=NativeModel.llama_get_memory(ctx);
            var sampler=NativeModel.llama_sampler_chain_init(1);
            try {
                NativeModel.llama_sampler_chain_add(sampler,NativeModel.llama_sampler_init_penalties(NativeModel.llama_vocab_n_tokens(vocab),64,1.05f,0,0));
                NativeModel.llama_sampler_chain_add(sampler,NativeModel.llama_sampler_init_greedy());
                for(int i=0;i<prompt.Length;i+=128) {
                    if(stale()) throw new OperationCanceledException();
                    Decode(prompt,i,Math.Min(128,prompt.Length-i));
                }
                var buffer=new byte[2048];
                var chars=new char[2050];
                var token=new int[1];
                var decoder=Encoding.UTF8.GetDecoder();
                var output=new StringBuilder();
                var interval=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<cap;i++) {
                    if(stale()) throw new OperationCanceledException();
                    int t=NativeModel.llama_sampler_sample(sampler,ctx,-1);
                    if(t<0 || NativeModel.llama_vocab_is_eog(vocab,t)!=0 || NativeModel.llama_vocab_is_control(vocab,t)!=0)
                        return output.ToString();
                    int n=NativeModel.llama_token_to_piece(vocab,t,buffer,buffer.Length,0,0);
                    if(n<0)throw new InvalidOperationException("Invalid token");
                    int count=decoder.GetChars(buffer,0,n,chars,0,false);
                    output.Append(chars,0,count);
                    if(Loop(output))return output.ToString().TrimEnd()+"…";
                    if(interval.ElapsedMilliseconds>85 && count>0) {
                        partial(output.ToString().TrimStart()); interval.Restart();
                    }
                    token[0]=t; Decode(token,0,1);
                }
                return output.ToString().TrimEnd()+"…";
            } finally {
                NativeModel.llama_sampler_free(sampler);
                NativeModel.llama_memory_clear(sequence,1);
            }
        }
        public void Dispose() {
            if(ctx!=IntPtr.Zero){NativeModel.llama_free(ctx);ctx=IntPtr.Zero;}
            if(model!=IntPtr.Zero){NativeModel.llama_model_free(model);model=IntPtr.Zero;}
        }
    }
}
