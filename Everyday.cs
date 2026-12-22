using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Windows.Media.Control;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

partial class Clock {
    Window ToolWindow(Card c,out StackPanel content){
        Window owner;
        if(host!=null || !floats.TryGetValue(c,out owner))owner=DialogOwner;
        var w=new Window{Title="Rozora · "+CardLabel(c),Owner=owner,ShowInTaskbar=false,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=520,Height=530,
            MinWidth=410,MinHeight=340,Background=Paint("#F3F6F9"),FontSize=15};
#if VERIFY
        w.Opacity=0;w.ShowActivated=false;
#endif
        content=new StackPanel{Margin=new Thickness(22)};
        w.Content=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        content.Children.Add(CopyText(CardLabel(c),23,"#163049",true));
        w.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)w.Close();};
        return w;
    }
    static WrapPanel ToolActions(Panel parent,params object[] actions){
        var bar=new WrapPanel{Margin=new Thickness(0,8,0,6)};
        for(int i=0;i<actions.Length;i+=2){
            var b=PanelButton((string)actions[i],(Action)actions[i+1]);
            b.Margin=new Thickness(0,0,6,5);bar.Children.Add(b);
        }
        parent.Children.Add(bar);return bar;
    }
    void EverydayCard(Card c){
        switch(c){
            case Card.MediaPlayer: TransportCard();break;
            case Card.Mixer: case Card.QuickControls: AudioToolsCard(c);break;
            case Card.Hourly: case Card.AirQuality: LocalForecast(c);break;
            case Card.Processes: ProcessCard();break;
            case Card.Calculator: CalculatorCard();break;
            case Card.Search: SearchCard();break;
        }
    }
    void TickEveryday(){
        if(Enabled("MediaPlayer") && DateTime.UtcNow>=transportDue)Transport("");
        if(Enabled("Mixer")||Enabled("QuickControls"))ReadSound();
        if(Enabled("Processes") && DateTime.UtcNow>=processDue)SampleProcesses();
        if(Enabled("Hourly"))LoadForecast(Card.Hourly);
        if(Enabled("AirQuality"))LoadForecast(Card.AirQuality);
    }
    void SampleEveryday(){
        track="After the rain";performer="Quiet Keys";sourceApp="Spotify";
        canBack=canForward=canPlay=isPlaying=true;sessionCount=2;
        processes=new[]{new ProcessRow{name="Code",cpu=12.6,mb=821},new ProcessRow{name="Browser",cpu=4.8,mb=547},new ProcessRow{name="Music",cpu=2.3,mb=189}};
        sound=Sound.Sample();
        SampleForecasts();
    }

    Session selectedMedia;
    Session[] lastPlaying=new Session[0];
    bool manualSource;

    // Windows can return no current session even while a browser is playing.
    // A direct command always targets the displayed session, never a replacement.
    static int MediaIndex(bool[] playing,int previous,int current,int started,bool manual,string command){
        if(playing.Length==0)return -1;
        if(command=="source" && previous>=0)return (previous+1)%playing.Length;
        if(previous>=0 && (command!="" || manual))return previous;
        if(current>=0 && playing[current])return current;
        if(started>=0)return started;
        if(previous>=0 && playing[previous])return previous;
        int active=Array.IndexOf(playing,true);
        return active>=0?active:previous>=0?previous:current>=0?current:0;
    }
    static string MediaName(string id){
        // Firefox's default Windows install reports its installation ID as the app name.
        if(id.Split(';')[0]=="308046B0AF4A39CB" || id.IndexOf("Firefox",StringComparison.OrdinalIgnoreCase)>=0)return "Firefox";
        if(id.StartsWith("5319275A.WhatsAppDesktop",StringComparison.OrdinalIgnoreCase))return "WhatsApp";
        return id.Split('!')[0].Split('_')[0];
    }
    bool transportBusy,canBack,canForward,canPlay,isPlaying;
    DateTime transportDue;
    string track="No media playing",performer="Start music or a video",sourceApp="Windows media sessions";
    int sessionCount,sessionIndex;
    async void Transport(string command){await RefreshTransport(command);}
    async Task RefreshTransport(string command){
        if(transportBusy)return;
        transportBusy=true;
        try{
            if(media==null)media=await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var available=new List<Session>();
            var playingNow=new List<Session>();
            foreach(var session in media.GetSessions()){
                try{
                    var infoForSession=session.GetPlaybackInfo();
                    if(infoForSession==null)continue;
                    if(infoForSession.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)playingNow.Add(session);
                    available.Add(session);
                }catch(Exception){continue;} // A closing session should not block the other players.
            }
            var sessions=available.ToArray();
            sessionCount=sessions.Length;
            if(sessionCount==0){
                selectedMedia=null;manualSource=false;lastPlaying=new Session[0];track="No media playing";performer="Start music or a video";sourceApp="Windows media sessions";
                canBack=canForward=canPlay=false;isPlaying=false;return;
            }
            int previous=available.IndexOf(selectedMedia);
            int preferred=available.IndexOf(media.GetCurrentSession());
            int started=available.IndexOf(playingNow.FirstOrDefault(s=>!lastPlaying.Contains(s)));
            if(previous<0 || started>=0 || sessionCount==1)manualSource=false;
            if(command=="source" && sessionCount>1)manualSource=true;
            int i=MediaIndex(sessions.Select(playingNow.Contains).ToArray(),previous,preferred,started,manualSource,command);
            lastPlaying=playingNow.ToArray();
            var current=selectedMedia=sessions[i];sessionIndex=i;
            bool ok=true;
            if(previous==i){
                if(command=="play"){
                    var prior=current.GetPlaybackInfo();
                    if(prior.Controls.IsPlayPauseToggleEnabled)ok=await current.TryTogglePlayPauseAsync();
                    else ok=prior.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing?
                        await current.TryPauseAsync():await current.TryPlayAsync();
                }
                if(command=="next")ok=await current.TrySkipNextAsync();
                if(command=="prev")ok=await current.TrySkipPreviousAsync();
            }
            var info=current.GetPlaybackInfo();
            isPlaying=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            canBack=info.Controls.IsPreviousEnabled;canForward=info.Controls.IsNextEnabled;
            canPlay=info.Controls.IsPlayPauseToggleEnabled || (isPlaying?info.Controls.IsPauseEnabled:info.Controls.IsPlayEnabled);
            var meta=await current.TryGetMediaPropertiesAsync();
            sourceApp=MediaName(current.SourceAppUserModelId);
            track=meta==null||String.IsNullOrWhiteSpace(meta.Title)?sourceApp:meta.Title;
            performer=!ok?"Control declined by player":meta==null||String.IsNullOrWhiteSpace(meta.Artist)?(isPlaying?"Playing":"Paused"):meta.Artist;
        }catch(Exception){
            canBack=canForward=canPlay=isPlaying=false;track="Player unavailable";performer="Waiting for a media session";
            sourceApp="Windows media sessions";selectedMedia=null;sessionCount=0;
        }finally{
            transportBusy=false;transportDue=DateTime.UtcNow.AddSeconds(3);
            if(!disposedCopy)UpdateCard(Card.MediaPlayer);
        }
    }
    void TransportCard(){
        Line(track,0,ink,30);Line(performer,1,muted,23);
        Line((sessionCount>0?(sessionIndex+1)+" / "+sessionCount+"   ·   ":"")+sourceApp,2,accent,22);
        Controls("Prev",(Action)(()=>Transport("prev")),isPlaying?"Pause":"Play",(Action)(()=>Transport("play")),
            "Next",(Action)(()=>Transport("next")),"Source",(Action)(()=>Transport("source")));
        var buttons=face.Children.OfType<Button>().ToArray();
        string[] symbols={"\uE892",isPlaying?"\uE769":"\uE768","\uE893"};
        for(int i=0;i<3;i++){
            var button=buttons[i];
            button.ToolTip=(string)button.Content;
            button.Content=symbols[i];
            button.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
            button.Background=Paint(i==1?accent:tile);
            button.Foreground=Paint(i!=1?ink:lightInkPalette?"#FFFFFF":"#102032");
        }
        var enabled=new[]{canBack,canPlay,canForward,sessionCount>1};
        for(int i=0;i<buttons.Length;i++)if(!enabled[i]){buttons[i].IsEnabled=false;buttons[i].Opacity=.45;}
    }

    class ProcessRow { public string name;public int id;public double cpu,mb,seconds; }
    ProcessRow[] processes={};
    DateTime processDue;
    bool processBusy;
    static Task<ProcessRow[]> processRead;
    static DateTime sampledAt;
    static readonly Stopwatch cpuClock=Stopwatch.StartNew();
    static double previousTime;
    static Dictionary<int,ProcessRow> previousProcesses=new Dictionary<int,ProcessRow>();
    static ProcessRow[] ReadProcesses(){
        var current=new Dictionary<int,ProcessRow>();
        double now=cpuClock.Elapsed.TotalSeconds,elapsed=now-previousTime;
        bool warming=previousTime==0||elapsed>12;
        foreach(var p in Process.GetProcesses())using(p){
            try{
                if(p.Id==0)continue;
                var item=new ProcessRow{id=p.Id,name=p.ProcessName,mb=p.WorkingSet64/1048576.0,seconds=p.TotalProcessorTime.TotalSeconds};
                ProcessRow old;
                if(warming)item.cpu=-1;
                else if(elapsed>0 && previousProcesses.TryGetValue(item.id,out old) && old.name==item.name)
                    item.cpu=Limit((item.seconds-old.seconds)*100/elapsed/Environment.ProcessorCount,0,100);
                current[item.id]=item;
            }catch(Exception){/* Protected or exited process. */}
        }
        previousTime=now;previousProcesses=current;
        return current.Values.ToArray();
    }
    async void SampleProcesses(){
        if(processBusy)return;
        processBusy=true;
        try{
            if(processRead==null || (processRead.IsCompleted && DateTime.UtcNow>=sampledAt.AddSeconds(2))){
                sampledAt=DateTime.UtcNow;processRead=Task.Run(()=>ReadProcesses());
            }
            processes=await processRead;
        }catch(Exception){processes=new ProcessRow[0];}
        finally{processBusy=false;processDue=DateTime.UtcNow.AddSeconds(3);}
        if(!disposedCopy)UpdateCard(Card.Processes);
    }
    void ProcessCard(){
        bool ram=ReadValue("Processes")=="RAM";
        int page=IndexFor(Card.Processes,(processes.Length+2)/3);
        if(processes.Length==0)Line("Waiting for process data");
        int n=0;
        if(!ram && processes.Length>0 && processes[0].cpu<0)Line("Measuring CPU use…");
        else foreach(var row in processes.OrderByDescending(p=>ram?p.mb:p.cpu).ThenByDescending(p=>p.mb).Skip(page*3).Take(3)){
            string name=row.name.Length>17?row.name.Substring(0,16)+"…":row.name;
            MetricLine(new Metric((page*3+n+1)+"   "+name,ram?row.mb.ToString("N0")+" MB":row.cpu.ToString("0.0")+"%",ram?-1:row.cpu),n,n==0?accent:ink);
            ((FrameworkElement)face.Children[face.Children.Count-1]).ToolTip=row.name+"  ·  PID "+row.id;
            n++;
        }
        Controls(ram?"By RAM":"By CPU",(Action)(()=>{pagesOf[Card.Processes]=0;Record("Processes",ram?"CPU":"RAM");}),
            "Next",(Action)(()=>Advance(Card.Processes,(processes.Length+2)/3)),"Top 3",(Action)(()=>{pagesOf[Card.Processes]=0;UpdateCard(Card.Processes);}));
    }
}
