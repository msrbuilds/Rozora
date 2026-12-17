using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

partial class Clock {
    public class ClaudeHistory {
        public int version {get;set;}
        public ClaudeSample[] samples {get;set;}
    }
    public class ClaudeSample {
        public long t {get;set;}
        public Utilization u {get;set;}
    }
    public class Utilization { public double? sd {get;set;} }
    public class GrokCache {
        public int schemaVersion {get;set;}
        public GrokValue value {get;set;}
    }
    public class GrokValue {
        public string kind {get;set;}
        public long expiresAtMs {get;set;}
        public GrokReading reading {get;set;}
    }
    public class GrokReading {
        public long readAtMs {get;set;}
        public GrokUsage usage {get;set;}
    }
    public class GrokUsage {
        public double? percentUsed {get;set;}
        public long nextResetMs {get;set;}
    }
    class DesktopReport {
        public double Percent;
        public DateTime At, Reset, Expires;
        public bool Fresh { get { var now=TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,zone);return now<Expires && now<Reset; } }
    }
    DesktopReport grok,desktopClaude;
    static DateTime LocalTime(long ms){
        return TimeZoneInfo.ConvertTimeFromUtc(DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime,zone);
    }
    // Only match the weekly usage cache. The account-specific middle of the key varies.
    static bool IsUsageFile(string path){
        const string alphabet="abcdefghijklmnopqrstuvwxyz234567";
        var key=new StringBuilder();
        int bits=0, buffer=0;
        foreach(char c in Path.GetFileNameWithoutExtension(path).ToLowerInvariant()){
            int v=alphabet.IndexOf(c);
            if(v<0) return false;
            buffer=(buffer<<5)|v;
            bits+=5;
            if(bits>=8){
                bits-=8;
                key.Append((char)((buffer>>bits)&255));
            }
        }
        string name=key.ToString();
        return name.StartsWith("sand.client.slice.account.",StringComparison.Ordinal) &&
            name.EndsWith(".weekly-usage.cache",StringComparison.Ordinal);
    }
    static T ReadReport<T>(string path){
        using(var stream=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
        using(var input=new StreamReader(stream)){
            if(stream.Length>2097152) throw new InvalidDataException();
            return new JavaScriptSerializer().Deserialize<T>(input.ReadToEnd());
        }
    }
    static DesktopReport ReadGrok(string root){
        if(!Directory.Exists(root)) return null;
        DesktopReport latest=null;
        foreach(string path in Directory.EnumerateFiles(root,"*.blob").Where(IsUsageFile)){
            var cacheData=ReadReport<GrokCache>(path);
            var value=cacheData.value;
            if(cacheData.schemaVersion!=3 || value==null || value.kind!="present" || value.reading==null) continue;
            var r=value.reading;
            if(r.usage==null || !r.usage.percentUsed.HasValue || r.usage.percentUsed<0 || r.readAtMs<=0) continue;
            DateTime at=LocalTime(r.readAtMs);
            if(latest!=null && latest.At>=at) continue;
            latest=new DesktopReport {At=at,Percent=r.usage.percentUsed.Value,
                Expires=LocalTime(value.expiresAtMs), Reset=LocalTime(r.usage.nextResetMs)};
        }
        return latest;
    }
    static DesktopReport ReadClaude(string root){
        if(!Directory.Exists(root)) return null;
        DesktopReport latest=null;
        foreach(string dir in Directory.EnumerateDirectories(root,"claude_*")){
            string file=Path.Combine(dir,"plan-usage-history.json");
            if(!File.Exists(file)) continue;
            var history=ReadReport<ClaudeHistory>(file);
            if(history.version!=2 || history.samples==null) continue;
            foreach(var s in history.samples){
                if(s==null || s.t<=0 || s.u==null || !s.u.sd.HasValue || s.u.sd<0) continue;
                DateTime at=LocalTime(s.t);
                if(latest==null || latest.At<at)
                    latest=new DesktopReport {At=at,Percent=s.u.sd.Value,Reset=DateTime.MaxValue,Expires=at.AddDays(1)};
            }
        }
        return latest;
    }
    void ReadDesktop(){
        try{if(Enabled("Claude")) desktopClaude=ReadClaude(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Claude-Data"));}
        catch(Exception){desktopClaude=null;}
        try{if(Enabled("Grok")) grok=ReadGrok(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Grok Bot","sand-client-persistence"));}
        catch(Exception){grok=null;}
        if(!Enabled("Claude")) return;
        try{
            if(File.Exists(localClaude)){
                claude=ReadReport<Usage[]>(localClaude)??new Usage[0];
                claudeAt=TimeZoneInfo.ConvertTimeFromUtc(File.GetLastWriteTimeUtc(localClaude),zone);
            }else claude=new Usage[0];
        } catch(Exception){claude=new Usage[0];}
        ReadPlanCache();
    }
    public class ClaudeConfig { public PlanSnapshot cachedUsageUtilization {get;set;} }
    public class PlanSnapshot {
        public long fetchedAtMs {get;set;}
        public PlanWindows utilization {get;set;}
    }
    public class PlanWindows {
        public PlanWindow five_hour {get;set;}
        public PlanWindow seven_day {get;set;}
    }
    public class PlanWindow {
        public double? utilization_precise {get;set;}
        public double? utilization {get;set;}
        public string resets_at {get;set;}
    }
    static Usage ToUsage(PlanWindow window,string label){
        DateTimeOffset reset;
        if(window==null || !DateTimeOffset.TryParse(window.resets_at,out reset)) return null;
        var percent=window.utilization_precise??window.utilization;
        return percent.HasValue?new Usage {label=label,used=percent.Value,reset=reset.ToUnixTimeSeconds()}:null;
    }
    void ReadPlanCache(){
        try{
            var snapshot=ReadReport<ClaudeConfig>(Path.Combine(Home,".claude.json")).cachedUsageUtilization;
            if(snapshot==null || snapshot.utilization==null) return;
            var at=LocalTime(snapshot.fetchedAtMs);
            // The status line may round the same usage report to a whole percent.
            if(claude.Length!=0 && at.AddSeconds(30)<claudeAt) return;
            var windows=snapshot.utilization;
            var reports=new[]{ToUsage(windows.five_hour,"5h"),ToUsage(windows.seven_day,"7d")}
                .Where(r=>r!=null).ToArray();
            if(reports.Length==0) return;
            claude=reports.Concat(claude.Where(v=>!reports.Any(r=>r.label==v.label) && v.Until>Now)).ToArray();
            claudeAt=at;
        }catch(Exception){ /* Keep the independent status-line report. */ }
    }
    readonly System.Collections.Generic.Dictionary<System.Windows.Controls.TextBlock,DateTime> resets=
        new System.Collections.Generic.Dictionary<System.Windows.Controls.TextBlock,DateTime>();
    static string Countdown(DateTime until,DateTime now){
        if(until<=now) return "Awaiting refresh";
        var left=TimeSpan.FromSeconds(Math.Ceiling((until-now).TotalSeconds));
        return "Resets in "+(left.Days>0?left.Days+"d ":"")+left.ToString(@"hh\:mm\:ss");
    }
    void ResetClock(int y,DateTime until){
        var text=Txt(Countdown(until,Now),2168,y,280,43,21,muted);
        text.TextAlignment=System.Windows.TextAlignment.Right;
        text.ToolTip=until.ToString("'Resets' d MMM yyyy, h:mm:ss tt")+" "+ZoneLabel(until);
        resets.Add(text,until);
    }
    void TickResets(){
        if(opt.layout!=3) return;
        var now=Now;
        foreach(var entry in resets){
            if(entry.Value<=now){Repaint();return;}
            entry.Key.Text=Countdown(entry.Value,now);
        }
    }
    void ClaudeRow(int y,string label,double? used,DateTime? until){
        Txt(label+(used.HasValue?"   "+used.Value.ToString("0.#")+"% used":""),1954,y,232,43,23,ink,true);
        if(until.HasValue) ResetClock(y,until.Value);
        else {
            var text=Txt(used.HasValue?"Reset not reported":"Not reported",2182,y,265,43,21,muted);
            text.TextAlignment=System.Windows.TextAlignment.Right;
            text.ToolTip="Claude has not reported an active window with a reset time.";
        }
        Meter(1954,y+50,492,used??0,gold);
    }
    void ClaudeCard(){
        var now=Now;
        var shortLimit=claude.FirstOrDefault(q=>q.label=="5h" && q.Until>now);
        var weekly=claude.FirstOrDefault(q=>q.label=="7d");
        var r=desktopClaude;
        bool desktop=r!=null && r.Fresh && (weekly==null || (r.At>claudeAt && (weekly.Until>now || r.At>=weekly.Until)));
        if(weekly!=null && weekly.Until<=now) weekly=null;
        TitleCard(1922,474,315,"Claude","PLAN USAGE",gold);
        ClaudeRow(554,"5-hour",shortLimit==null?(double?)null:shortLimit.used,shortLimit==null?(DateTime?)null:shortLimit.Until);
        ClaudeRow(630,"Weekly",desktop?r.Percent:weekly==null?(double?)null:weekly.used,weekly==null?(DateTime?)null:weekly.Until);
        var stamp=desktop?r.At:claudeAt;
        Txt(stamp==DateTime.MinValue?"Awaiting report":stamp.ToString("'Reported' d MMM HH:mm"),1954,716,286,48,21,muted);
        ActionLink("View usage ↗",2244,716,202,48,gold,()=>Launch("https://claude.ai/settings/usage"),null,System.Windows.HorizontalAlignment.Right);
    }

    void GrokCard(){
        TitleCard(1922,811,267,"Grok Bot","DESKTOP",lavender);
        var r=grok;
        if(r==null || !r.Fresh){
            Txt("Awaiting new report",1954,893,490,49,29,ink,true);
            Txt("Open Grok Bot to refresh its data",1954,952,490,45,23,muted);
        }else{
            Txt("Weekly   "+r.Percent.ToString("0.#")+"% used",1954,891,232,43,24,ink,true);
            ResetClock(891,r.Reset);
            Meter(1954,941,492,r.Percent,lavender);
        }
        Txt(r==null?"No report yet":r.At.ToString("'Reported' d MMM HH:mm"),1954,1002,309,48,21,muted);
        ActionLink("Refresh",2270,1002,176,48,lavender,CheckLimits,"Read all local usage reports",System.Windows.HorizontalAlignment.Right);
    }
}
