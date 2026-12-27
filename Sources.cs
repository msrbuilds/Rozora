using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Windows.Media.Control;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Media.Imaging;

partial class Clock {
    public class Usage {
        [ScriptIgnore] public DateTime ReportedAt {get;set;}
        public string label {get;set;}
        public double used {get;set;}
        public long reset {get;set;}
        public DateTime Until {get{return TimeZoneInfo.ConvertTimeFromUtc(DateTimeOffset.FromUnixTimeSeconds(reset).UtcDateTime,zone);}}
    }
    public class WindowLimit {
        public int window_minutes {get;set;}
        public double used_percent {get;set;}
        public long resets_at {get;set;}
    }
    public class Credits { public string balance {get;set;} public bool has_credits {get;set;} }
    public class Limits {
        public Credits credits {get;set;}
        public string limit_id {get;set;}
        public WindowLimit primary {get;set;}
        public WindowLimit secondary {get;set;}
    }
    public class Payload { public Limits rate_limits {get;set;} }
    public class EventLine { public Payload payload {get;set;} public string timestamp {get;set;} }
    Usage[] codex={},claude={};
    DateTime codexAt, claudeAt;
    static string Home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static string localClaude=Path.Combine(folder,"claude.json");
    static string creditText;
    static Usage[] ReadCodex(out DateTime stamp) {
        stamp=DateTime.MinValue;
        var root=new DirectoryInfo(Path.Combine(Home,".codex","sessions"));
        if(!root.Exists) return new Usage[0];
        var files=root.EnumerateDirectories().OrderByDescending(d=>d.Name).Take(2)
            .SelectMany(d=>d.EnumerateDirectories()).OrderByDescending(d=>d.FullName).Take(2)
            .SelectMany(d=>d.EnumerateFiles("*.jsonl",SearchOption.AllDirectories))
            .OrderByDescending(f=>f.LastWriteTimeUtc).Take(6);
        var parser=new JavaScriptSerializer();
        foreach(var file in files) {
            using(var stream=file.Open(FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                stream.Seek(Math.Max(0,stream.Length-524288),SeekOrigin.Begin);
                using(var reader=new StreamReader(stream)){
                    foreach(string line in reader.ReadToEnd().Split('\n').Reverse()){
                        if(!line.Contains("\"type\":\"token_count\"") || !line.Contains("\"rate_limits\":{")) continue;
                        try{
                            var row=parser.Deserialize<EventLine>(line);
                            var r=row.payload.rate_limits;
                            if(r.limit_id!=null && r.limit_id!="codex") continue;
                            creditText=r.credits!=null && r.credits.balance!=null ? "Credit balance   "+r.credits.balance : null;
                            stamp=TimeZoneInfo.ConvertTimeFromUtc(DateTimeOffset.Parse(row.timestamp).UtcDateTime,zone);
                            return new[]{r.primary,r.secondary}.Where(q=>q!=null && q.resets_at>0)
                                .Select(q=>new Usage {label=q.window_minutes%1440==0?q.window_minutes/1440+"d":q.window_minutes%60==0?q.window_minutes/60+"h":q.window_minutes+"m",used=q.used_percent,reset=q.resets_at}).ToArray();
                        }catch(Exception){}
                    }
                }
            }
        }
        return new Usage[0];
    }
    bool checking;
    async void CheckLimits(){
        if(checking) return;
        checking=true;
        if(Enabled("Codex"))RefreshTokens(false);
        if(Enabled("Claude"))RefreshTokens(true);
        try{
            DateTime stamp=default(DateTime);
            if(Enabled("Codex")) codex=await Task.Run(()=>ReadCodex(out stamp));
            codexAt=stamp;
        } catch(Exception) {}
        ReadDesktop();
        checking=false;
        Repaint();
    }

    GlobalSystemMediaTransportControlsSessionManager media;
    bool polling;
    string song="Open Spotify to start", artist="Waiting for a playback session", coverId;
    BitmapImage cover;
    bool playing,connected;
    async void Player(string action=""){
        if(polling && action=="") return;
        polling=true;
        try{
            if(media==null) media=await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var session=media.GetSessions().FirstOrDefault(s=>s.SourceAppUserModelId.IndexOf("spotify",StringComparison.OrdinalIgnoreCase)>=0);
            if(session==null){
                if(action!="") Launch("spotify:");
                if(connected){connected=playing=false; song="Open Spotify to start"; artist="Waiting for a playback session"; cover=null; coverId=null; Repaint();}
                return;
            }
            if(action=="prev") await session.TrySkipPreviousAsync();
            if(action=="next") await session.TrySkipNextAsync();
            if(action=="play") await session.TryTogglePlayPauseAsync();
            var props=await session.TryGetMediaPropertiesAsync();
            bool active=session.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            if(connected && props.Title==song && artist==props.Artist && active==playing) return;
            connected=true; playing=active; song=props.Title; artist=props.Artist;
            if(coverId!=song+artist){
                coverId=song+artist; cover=null;
                if(props.Thumbnail!=null) try{
                    using(var stream=await props.Thumbnail.OpenReadAsync())
                    using(var input=stream.AsStreamForRead()){
                        var bmp=new BitmapImage();
                        bmp.BeginInit(); bmp.DecodePixelWidth=180; bmp.CacheOption=BitmapCacheOption.OnLoad;
                        bmp.StreamSource=input; bmp.EndInit(); bmp.Freeze(); cover=bmp;
                    }
                }catch(Exception){}
            }
            Repaint();
        } catch(Exception){ if(action!="") Launch("spotify:"); }
        finally{polling=false;}
    }
    static void Launch(string url){
        try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(Exception){}
    }
    public class Mail {public string sender {get;set;} public string subject {get;set;} public string link {get;set;} }
    Mail[] inbox={};
    bool mailBusy;
    string mailState="Connect your Microsoft account";
    async void Outlook(bool signIn){
        if(mailBusy) return;
        mailBusy=true; mailState=signIn?"Complete Microsoft sign-in…":"Checking your inbox…"; Repaint();
        try{
            string script=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"outlook.ps1");
            var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File \""+script+"\""+(signIn?" -Connect":"")){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
            var result=await Task.Run(()=>{
                using(var p=Process.Start(start)){
                    var read=p.StandardOutput.ReadToEndAsync();
                    if(!p.WaitForExit(signIn?240000:45000)){p.Kill(); throw new TimeoutException();}
                    if(p.ExitCode!=0) throw new InvalidOperationException();
                    return read.Result;
                }
            });
            inbox=json.Deserialize<Mail[]>(result.Trim())??new Mail[0];
            opt.outlook=true; Save();
            mailState=inbox.Length==0?"No priority mail in the latest 75":"Updated "+Now.ToString("HH:mm");
        } catch(Exception){mailState="Could not sync. Reconnect Outlook."; inbox=new Mail[0];}
        mailBusy=false; Repaint();
    }
    void OpenMail(string url){
        Uri uri;
        if(Uri.TryCreate(url,UriKind.Absolute,out uri) && uri.Scheme=="https" &&
            new[]{"outlook.office.com","outlook.office365.com","outlook.live.com","outlook.cloud.microsoft","outlook.office365.us"}.Contains(uri.Host)) Launch(url);
        else Launch("ms-outlook:");
    }
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public uint size,time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput info);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    public class Activity {
        public string day;
        public int active,focus;
        public int[] apps=new int[3];
    }
    static readonly string activityPath=Path.Combine(folder,"today.json");
    Activity today=new Activity();
    static string Duration(int s){return s>=3600?s/3600+"h "+s/60%60+"m":s>=60?s/60+"m":s+"s";}
    int counter;
    void StoreActivity(){
        Write(activityPath,json.Serialize(today));
    }
    void InitBoard(){
        try{today=json.Deserialize<Activity>(File.ReadAllText(activityPath))??new Activity();}catch(Exception){}
        if(today.apps==null || today.apps.Length!=3) today=new Activity();
        if(opt.outlook && Enabled("Outlook")) Outlook(false);
        if(Enabled("Spotify")) Player();
        CheckLimits();
    }
    void Sample(DateTime now){
        if(today.day!=now.ToString("yyyy-MM-dd")) today=new Activity{day=now.ToString("yyyy-MM-dd")};
        var info=new LastInput{size=8};
        uint id;
        bool activityEnabled=Enabled("Activity")||copies.Values.Any(c=>c.Enabled("Activity"));
        var hwnd=activityEnabled?GetForegroundWindow():IntPtr.Zero;
        if(activityEnabled && hwnd!=IntPtr.Zero && GetLastInputInfo(ref info) && unchecked((uint)Environment.TickCount-info.time)<60000){
            GetWindowThreadProcessId(hwnd,out id);
            try{
                using(var proc=Process.GetProcessById((int)id)){
                    string app=proc.ProcessName.ToLowerInvariant();
                    if(app!="lockapp" && app!="logonui"){
                        today.active++;
                        if(app=="codex" || app=="chatgpt") today.apps[0]++;
                        if(app=="claude") today.apps[1]++;
                        if(app=="grok bot" || app=="grok") today.apps[2]++;
                    }
                }
            }catch(Exception){}
        }
        if(++counter%4==0 && Enabled("Spotify")) Player();
        if(counter%30==0){ StoreActivity(); CheckLimits(); }
        if(counter%300==0 && opt.outlook && Enabled("Outlook")) Outlook(false);
        UpdateTimers();
    }
}
