using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

partial class Clock {
    sealed class TokenTotals {
        public long today,month,lifetime;
        public bool partial;
        public DateTime first;
    }
    struct TokenEvent {
        public long id,utc,count;
    }
    sealed class TokenFile {
        public long length,modified,created,previous;
        public bool complete,partial;
        public readonly List<TokenEvent> events=new List<TokenEvent>();
    }
    // One background index per provider, shared by detached widgets and copies.
    // Store only opaque identifiers, file metadata, timestamps and token counts.
    sealed class TokenIndex {
        readonly bool claudeCode;
        readonly string cache;
        Dictionary<long,TokenFile> files;
        Task<TokenEvent[]> pending;
        TokenEvent[] snapshot;
        public bool partial;
        public TokenIndex(bool claude,string directory){
            claudeCode=claude;
            cache=Path.Combine(directory,claude?"claude-tokens-v1.bin":"codex-tokens-v1.bin");
        }
        static long Key(HashAlgorithm hash,string s){
            return BitConverter.ToInt64(hash.ComputeHash(Encoding.UTF8.GetBytes(s)),0);
        }
        void Restore(){
            files=new Dictionary<long,TokenFile>();
            if(!File.Exists(cache))return;
            try{
                using(var r=new BinaryReader(File.OpenRead(cache))){
                    while(r.BaseStream.Position<r.BaseStream.Length){
                        long key=r.ReadInt64();
                        var file=new TokenFile{length=r.ReadInt64(),modified=r.ReadInt64(),created=r.ReadInt64(),
                            previous=r.ReadInt64(),complete=r.ReadBoolean(),partial=r.ReadBoolean()};
                        int n=r.ReadInt32();
                        if(n<0||n>(r.BaseStream.Length-r.BaseStream.Position)/24)throw new InvalidDataException();
                        for(int i=0;i<n;i++){
                            var row=new TokenEvent{id=r.ReadInt64(),utc=r.ReadInt64(),count=r.ReadInt64()};
                            if(row.utc<=0||row.utc>DateTime.MaxValue.Ticks||row.count<0)throw new InvalidDataException();
                            file.events.Add(row);
                        }
                        files[key]=file;
                    }
                }
            }catch(Exception){files.Clear();}
        }
        void Persist(){
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(cache));
                using(var w=new BinaryWriter(File.Create(cache+".tmp"))){
                    foreach(var item in files){
                        var f=item.Value;
                        w.Write(item.Key);w.Write(f.length);w.Write(f.modified);w.Write(f.created);
                        w.Write(f.previous);w.Write(f.complete);w.Write(f.partial);w.Write(f.events.Count);
                        foreach(var row in f.events){w.Write(row.id);w.Write(row.utc);w.Write(row.count);}
                    }
                }
                if(File.Exists(cache))File.Replace(cache+".tmp",cache,null);
                else File.Move(cache+".tmp",cache);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        static Dictionary<string,object> Child(Dictionary<string,object> obj,string key){
            object value;
            return obj!=null&&obj.TryGetValue(key,out value)?value as Dictionary<string,object>:null;
        }
        static long Number(Dictionary<string,object> obj,string key){
            object value;
            if(!obj.TryGetValue(key,out value))return 0;
            if(!(value is int||value is long)||Convert.ToInt64(value)<0)throw new FormatException();
            return Convert.ToInt64(value);
        }
        void ParseRecord(TokenFile file,JavaScriptSerializer parser,HashAlgorithm hash,string line){
            if(line.IndexOf(claudeCode?"\"input_tokens\"":"\"token_count\"",StringComparison.Ordinal)<0)return;
            var root=parser.DeserializeObject(line) as Dictionary<string,object>;
            if(root==null||!root.ContainsKey("type"))return;
            string type=root["type"] as string;
            if(type!=(claudeCode?"assistant":"event_msg"))return;
            long amount;
            string identity;
            if(claudeCode){
                var msg=Child(root,"message");
                var usage=Child(msg,"usage");
                if(usage==null)return;
                // Content blocks and resumed transcripts can repeat one assistant message.
                identity=msg["id"] as string;
                if(String.IsNullOrEmpty(identity))throw new FormatException();
                amount=checked(Number(usage,"input_tokens")+Number(usage,"output_tokens")+
                    Number(usage,"cache_read_input_tokens")+Number(usage,"cache_creation_input_tokens"));
            }else{
                var payload=Child(root,"payload");
                if(payload==null||!Equals(payload["type"],"token_count"))return;
                var usage=Child(Child(payload,"info"),"total_token_usage");
                if(usage==null||!usage.ContainsKey("total_tokens"))return;
                long current=Number(usage,"total_tokens");
                // Codex reports cumulative totals. Cached input and reasoning are already included.
                amount=current>=file.previous?current-file.previous:current;
                file.previous=current;
                identity=root["timestamp"]+"|"+current;
            }
            if(amount==0)return;
            var stamp=DateTimeOffset.Parse((string)root["timestamp"],CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal);
            file.events.Add(new TokenEvent{id=Key(hash,identity),utc=stamp.UtcTicks,count=amount});
        }
        TokenFile ReadFile(FileInfo info,TokenFile old,JavaScriptSerializer parser,HashAlgorithm hash){
            var file=new TokenFile{length=info.Length,modified=info.LastWriteTimeUtc.Ticks,created=info.CreationTimeUtc.Ticks};
            var path=info.FullName;
            if(path.Length>=260&&path[1]==':')path=@"\\?\"+path;
            using(var stream=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                if(old!=null&&old.complete&&old.created==file.created&&file.length>old.length){
                    stream.Position=old.length;
                    file.events.AddRange(old.events);file.previous=old.previous;file.partial=old.partial;
                }
                using(var reader=new StreamReader(stream,Encoding.UTF8,true,65536,true)){
                    string line;
                    while((line=reader.ReadLine())!=null){
                        try{ParseRecord(file,parser,hash,line);}
                        catch(Exception ex){
                            if(!(ex is ArgumentException||ex is InvalidOperationException||ex is FormatException||
                                ex is KeyNotFoundException||ex is OverflowException||ex is InvalidCastException))throw;
                            file.partial=true;
                        }
                    }
                }
                // If the writer was mid-record, revisit this file on the next change.
                file.complete=file.length>0&&stream.Length==file.length;
                if(file.complete){stream.Position=file.length-1;file.complete=stream.ReadByte()==10;}
                if(stream.Length!=file.length)file.modified=0;
            }
            return file;
        }
        internal TokenEvent[] Scan(params string[] roots){
            if(files==null)Restore();
            partial=false;
            var next=new Dictionary<long,TokenFile>();
            var parser=new JavaScriptSerializer{MaxJsonLength=32*1024*1024};
            bool changed=false;
            using(var hash=SHA256.Create()){
                foreach(var root in roots){
                    if(!Directory.Exists(root))continue;
                    try{
                        foreach(var info in new DirectoryInfo(root).EnumerateFiles("*.jsonl",SearchOption.AllDirectories)){
                            long key=Key(hash,info.FullName);
                            TokenFile f;
                            files.TryGetValue(key,out f);
                            try{
                                if(f==null||f.length!=info.Length||f.modified!=info.LastWriteTimeUtc.Ticks||f.created!=info.CreationTimeUtc.Ticks){
                                    f=ReadFile(info,f,parser,hash);changed=true;
                                }
                                next[key]=f;
                                partial|=f.partial;
                            }catch(IOException){partial=true;}catch(UnauthorizedAccessException){partial=true;}
                        }
                    }catch(IOException){partial=true;}catch(UnauthorizedAccessException){partial=true;}
                }
            }
            changed|=next.Count!=files.Count;
            files=next;
            if(!changed&&snapshot!=null)return snapshot;
            if(changed)Persist();
            var distinct=new Dictionary<long,TokenEvent>();
            foreach(var f in files.Values)foreach(var entry in f.events){
                TokenEvent other;
                if(!distinct.TryGetValue(entry.id,out other)||entry.count>other.count)distinct[entry.id]=entry;
            }
            return snapshot=distinct.Values.ToArray();
        }
        public Task<TokenEvent[]> Refresh(){
            if(pending==null||pending.IsCompleted){
                var roots=claudeCode?new[]{Path.Combine(Home,".claude","projects")}:
                    new[]{Path.Combine(Home,".codex","sessions"),Path.Combine(Home,".codex","archived_sessions")};
                pending=Task.Run(()=>Scan(roots));
            }
            return pending;
        }
    }
    static TokenTotals CountTokens(IEnumerable<TokenEvent> rows,DateTime day,TimeZoneInfo tz,bool partial){
        var result=new TokenTotals{partial=partial};
        foreach(var row in rows){
            var date=TimeZoneInfo.ConvertTimeFromUtc(new DateTime(row.utc,DateTimeKind.Utc),tz).Date;
            if(date>day.Date)continue;
            if(result.first==default(DateTime)||date<result.first)result.first=date;
            result.lifetime+=row.count;
            if(date.Year==day.Year&&date.Month==day.Month)result.month+=row.count;
            if(date==day.Date)result.today+=row.count;
        }
        return result;
    }
    static readonly TokenIndex codexIndex=new TokenIndex(false,folder),claudeIndex=new TokenIndex(true,folder);
    TokenTotals codexTotals,claudeTotals;
    bool readingCodex,readingClaude;
    async void RefreshTokens(bool claudeCode){
        if(claudeCode?readingClaude:readingCodex)return;
        if(claudeCode)readingClaude=true;else readingCodex=true;
        var index=claudeCode?claudeIndex:codexIndex;
        TokenTotals result;
        try{
            var rows=await index.Refresh();
            var tz=copyZone??zone;var date=Now;
            result=await Task.Run(()=>CountTokens(rows,date,tz,index.partial));
        }catch(Exception){result=new TokenTotals{partial=true};}
        var old=claudeCode?claudeTotals:codexTotals;
        if(claudeCode){claudeTotals=result;readingClaude=false;}
        else{codexTotals=result;readingCodex=false;}
        if(old!=null&&old.today==result.today&&old.month==result.month&&old.lifetime==result.lifetime&&
            old.partial==result.partial&&old.first==result.first)return;
        if(!disposedCopy)Repaint();
    }
}
