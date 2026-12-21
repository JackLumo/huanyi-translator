using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HuanYi {
    // Optional local terminology. Match a complete normalized name, never
    // part of a sentence or URL. The dictionary is immutable after publication.
    internal static class ProperNames {
        internal sealed class Entry {
            internal readonly string Chinese,Language;
            internal Entry(string chinese,string language){Chinese=chinese;Language=language;}
        }
        static volatile Dictionary<string,Entry> entries;
        internal static Dictionary<string,Entry> Parse(IEnumerable<string> lines) {
            var names=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
            int count=0;
            foreach(string line in lines) {
                if(++count>20000)break;
                if(line.Length<4 || line.Length>300 || line[0]=='#')continue;
                string[] parts=line.Split('\t');
                if(parts.Length<2 || parts.Length>3)continue;
                string key=MixedText.Normalize(parts[0]);
                string value=parts[1].Trim(),language=parts.Length==3?parts[2].Trim():"";
                if(key.Length<2 || key.Length>120 || value.Length==0 || value.Length>120 ||
                    language.Length>24 || names.ContainsKey(key) || !Pick.Foreign(key))continue;
                if(!Array.Exists(value.ToCharArray(),Pick.Han))continue;
                names.Add(key,new Entry(Languages.Simplify(value),language));
            }
            return names;
        }
        internal static void Load(string directory) {
            string file=Path.Combine(directory,"专名对照.tsv");
            try {
                var info=new FileInfo(file);
                if(!info.Exists || info.Length>2097152 || (info.Attributes&FileAttributes.ReparsePoint)!=0)return;
                entries=Parse(File.ReadLines(file,new UTF8Encoding(false,true)));
            }catch(IOException){}
             catch(UnauthorizedAccessException){}
             catch(DecoderFallbackException){}
        }
        internal static Entry Find(string text) {
            var table=entries;
            if(table==null || String.IsNullOrWhiteSpace(text) || text.Length>260)return null;
            Entry entry;
            return table.TryGetValue(MixedText.Normalize(text),out entry)?entry:null;
        }
    }
}
