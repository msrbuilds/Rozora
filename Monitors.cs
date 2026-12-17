using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Http;
using System.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Windows.Devices.Enumeration;
using Forms=System.Windows.Forms;

partial class Clock {
    readonly Dictionary<string,List<double>> samples=new Dictionary<string,List<double>>();
    void SampleValue(string key,double n){
        List<double> values;
        if(!samples.TryGetValue(key,out values))samples[key]=values=new List<double>();
        values.Add(n);if(values.Count>48)values.RemoveAt(0);
    }
    void Graph(string key,int x,int y,int w,int h,string color){
        List<double> values;
        if(!samples.TryGetValue(key,out values))return;
        int step=w/48;
        for(int i=0;i<values.Count;i++){
            int height=Math.Max(2,(int)(h*Math.Min(100,values[i])/100));
            Box(x+(48-values.Count+i)*step,y+h-height,step-1,height,color,2);
        }
    }
    static double CounterValue(string query,string field){
        using(var search=new ManagementObjectSearcher(query))
        using(var results=search.Get()){
            double max=-1;
            foreach(ManagementObject obj in results)using(obj)max=Math.Max(max,Convert.ToDouble(obj[field]));
            return max;
        }
    }
    bool collecting,testing;
    async void SystemSample(){
        if(collecting)return;
        collecting=true;
        try{
            var values=await Task.Run(()=>{
                var n=new[]{-1d,-1d,-1d};
                try{n[0]=CounterValue("SELECT PercentProcessorTime FROM Win32_PerfFormattedData_PerfOS_Processor WHERE Name='_Total'","PercentProcessorTime");}catch(ManagementException){}
                try{
                    var ram=new Microsoft.VisualBasic.Devices.ComputerInfo();
                    n[1]=100-100.0*ram.AvailablePhysicalMemory/ram.TotalPhysicalMemory;
                }catch(Exception){}
                try{n[2]=CounterValue("SELECT UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine","UtilizationPercentage");}catch(ManagementException){}
                return n;
            });
            for(int i=0;i<3;i++)SampleValue(metrics[i],values[i]);
            UpdateCard(Card.SystemStats);
        }catch(Exception){}finally{collecting=false;}
    }
    static readonly string[] metrics={"CPU","RAM","GPU"};
    long lastRx,lastTx;
    DateTime netStamp;
    string down="—",up="—",latency="Checking connection…";
    static string Rate(double bytes){return bytes>=1048576?(bytes/1048576).ToString("0.0")+" MB/s":(bytes/1024).ToString("0.0")+" KB/s";}
    void Traffic(){
        try{
            long rx=0,tx=0;
            foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces().Where(a=>a.OperationalStatus==OperationalStatus.Up && a.NetworkInterfaceType!=NetworkInterfaceType.Loopback)){
                var data=adapter.GetIPStatistics();rx+=data.BytesReceived;tx+=data.BytesSent;
            }
            var time=DateTime.UtcNow;
            var dt=(time-netStamp).TotalSeconds;
            if(netStamp!=default(DateTime)&&dt>0&&rx>=lastRx&&tx>=lastTx){
                down=Rate((rx-lastRx)/dt);up=Rate((tx-lastTx)/dt);
            }
            lastRx=rx;lastTx=tx;netStamp=time;
        }catch(Exception){down=up="Unavailable";}
        UpdateCard(Card.Network);
    }
    // Each point stores the elapsed time of an HTTPS request. Missing minutes are unknown.
    async void Probe(){
        if(testing)return;
        testing=true;
        int ms=-1;
        try{
            var sw=System.Diagnostics.Stopwatch.StartNew();
            using(var response=await client.GetAsync("https://www.cloudflare.com/cdn-cgi/trace")){
                if(response.IsSuccessStatusCode)ms=(int)sw.ElapsedMilliseconds;
            }
        }catch(Exception){}finally{testing=false;}
        latency=ms<0?"Cloudflare check failed":ms+" ms  ·  Cloudflare HTTPS";
        if(Enabled("Health")){
            long minute=DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute;
            var points=Lines(ReadValue("history")).Where(x=>{long t;return long.TryParse(x.Split(',')[0],out t)&&t>minute-1440&&t<minute;});
            opt.data["history"]=String.Join("\n",points.Concat(new[]{minute+","+ms}));Save();
            UpdateCard(Card.Health);
        }
        UpdateCard(Card.Network);
    }
    CancellationTokenSource speedRun;
    string speedStatus;
    const int SpeedSeconds=6,SpeedStreams=3,MaxChunk=8000000;
    static int SpeedSampleSize(int bytes,double seconds){
        // Keep requests short enough for frequent progress updates and a small final tail.
        return (int)Math.Min(MaxChunk,Math.Max(16000,bytes*.45/Math.Max(.001,seconds)));
    }
    static double SpeedMbps(long bytes,double seconds){
        return bytes*8.0/1000000/Math.Max(.001,seconds);
    }
    static async Task<double> SpeedTransfer(HttpClient http,byte[] payload,int bytes,CancellationToken token){
        const string root="https://speed.cloudflare.com/";
        bool upload=payload!=null;
        string path=upload?"__up":"__down?bytes="+bytes+"&nonce="+Guid.NewGuid().ToString("N");
        using(var request=new HttpRequestMessage(upload?HttpMethod.Post:HttpMethod.Get,root+path)){
            if(upload){
                request.Content=new ByteArrayContent(payload,0,bytes);
                request.Content.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
                request.Headers.ExpectContinue=false;
            }
            var timer=System.Diagnostics.Stopwatch.StartNew();
            using(var response=await http.SendAsync(request,token).ConfigureAwait(false)){
                response.EnsureSuccessStatusCode();
                if(!upload && (await response.Content.ReadAsStreamAsync().ConfigureAwait(false)).Length!=bytes)
                    throw new InvalidDataException("Incomplete speed sample");
                return timer.Elapsed.TotalSeconds;
            }
        }
    }
    sealed class SpeedPhase {
        readonly System.Diagnostics.Stopwatch timer=new System.Diagnostics.Stopwatch();
        long total;
        readonly byte[] payload;
        public SpeedPhase(bool upload){
            if(upload){
                payload=new byte[MaxChunk];
                using(var rng=System.Security.Cryptography.RandomNumberGenerator.Create())rng.GetBytes(payload);
            }
        }
        public string Progress(){
            string direction=payload==null?"Download":"Upload";
            double elapsed=timer.Elapsed.TotalSeconds;
            if(elapsed==0)return direction+"  ·  Warming up…";
            long bytes=Interlocked.Read(ref total);
            return direction+"  ·  "+Math.Min(SpeedSeconds,(int)elapsed)+"/"+SpeedSeconds+" s"+
                (bytes==0?"":"  ·  "+SpeedMbps(bytes,elapsed).ToString("0.0")+" Mbps");
        }
        async Task TransferLoop(HttpClient http,int size,CancellationToken token){
            do{
                token.ThrowIfCancellationRequested();
                double elapsed=await SpeedTransfer(http,payload,size,token).ConfigureAwait(false);
                Interlocked.Add(ref total,size);
                size=SpeedSampleSize(size,elapsed);
            }while(timer.Elapsed.TotalSeconds<SpeedSeconds);
        }
        public async Task<string> Measure(HttpClient http,CancellationToken token){
            // Warm all connections, then count completed bytes over one shared wall clock.
            var warm=await Task.WhenAll(Enumerable.Range(0,SpeedStreams).Select(i=>SpeedTransfer(http,payload,64000,token)));
            timer.Start();
            await Task.WhenAll(warm.Select(t=>TransferLoop(http,SpeedSampleSize(64000,t),token)));
            timer.Stop();
            return SpeedMbps(total,timer.Elapsed.TotalSeconds).ToString("0.##")+" Mbps";
        }
    }
    SpeedPhase phase;
    void StopSpeedTest(){
        if(speedRun!=null)speedRun.Cancel();
    }
    async void SpeedTest(){
        if(speedRun!=null)return;
        speedRun=new CancellationTokenSource();
        var token=speedRun.Token;
        speedStatus=null;
        try{
            using(var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,MaxConnectionsPerServer=SpeedStreams})){
                http.Timeout=TimeSpan.FromSeconds(15);
                http.MaxResponseContentBufferSize=MaxChunk;
                phase=new SpeedPhase(false);
                UpdateCard(Card.Network);
                string download=await phase.Measure(http,token);
                token.ThrowIfCancellationRequested();
                phase=new SpeedPhase(true);
                UpdateCard(Card.Network);
                string upload=await phase.Measure(http,token);
                token.ThrowIfCancellationRequested();
                opt.data["speedDown"]=download;
                opt.data["speedUp"]=upload;
                opt.data["speedAt"]=DateTime.Now.ToString("dd MMM HH:mm");
                Save();
            }
        }catch(OperationCanceledException){speedStatus="Test timed out";}
        catch(HttpRequestException){speedStatus="Speed test unavailable";}
        catch(IOException){speedStatus="Incomplete speed test";}
        catch(InvalidDataException){speedStatus="Incomplete speed test";}
        finally{
            if(token.IsCancellationRequested)speedStatus=null;
            phase=null;
            speedRun.Dispose();speedRun=null;
            UpdateCard(Card.Network);
        }
    }
    static void NetworkRows(Grid[] rows,double x,double y,double width,double height){
        double cell=width/2,line=height/4;
        for(int i=0;i<6;i++){
            bool label=i%3==0;
            TypeRow(rows[i],x+i/3*cell,y+i%3*line,cell,line,label?24:Math.Min(38,cell*.12));
        }
        TypeRow(rows[6],x,y+3*line,width,line,26);
    }
    void NetworkCard(){
        string stamp=ReadValue("speedAt");
        Txt("Live traffic",0,0,1,1,24,accent,true);
        Txt("↓  "+down,0,0,1,1,30,green,true);
        Txt("↑  "+up,0,0,1,1,30,blue,true);
        Txt("Last test"+(stamp==""?"":" · "+stamp.Substring(Math.Max(0,stamp.Length-5))),0,0,1,1,24,muted,true).ToolTip=stamp;
        Txt("↓  "+ReadValue("speedDown","—"),0,0,1,1,30,green,true);
        Txt("↑  "+ReadValue("speedUp","—"),0,0,1,1,30,blue,true);
        Txt(phase!=null?phase.Progress():speedStatus??latency,0,0,1,1,24,muted);
        NetworkRows(face.Children.OfType<Grid>().Skip(2).ToArray(),20,77,516,180);
        if(speedRun!=null){Controls("Cancel",(Action)StopSpeedTest);return;}
        Controls("Check latency",(Action)(()=>{speedStatus=null;Probe();}),"Speed test",(Action)SpeedTest);
        ((Button)face.Children[face.Children.Count-1]).ToolTip="Cloudflare · 6 seconds each way plus warm-up. Can use hundreds of MB on fast connections.";
    }
    void HealthChart(){
        long minute=DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute;
        var bins=Enumerable.Range(0,48).Select(x=>new List<int>()).ToArray();
        foreach(var line in Lines(ReadValue("history"))){
            var p=line.Split(',');long t;int ms;
            if(p.Length==2 && long.TryParse(p[0],out t)&&int.TryParse(p[1],out ms)&&minute-t>=0&&minute-t<1440)
                bins[47-(int)((minute-t)/30)].Add(ms);
        }
        Line(latency,0,accent);
        for(int i=0;i<48;i++){
            var bin=bins[i];
            int height=bin.Count==0?4:bin.Any(v=>v<0)?80:(int)Math.Max(10,Math.Min(80,bin.Average()/6));
            Box(36+i*10,230-height,8,height,bin.Count==0?tile:bin.Any(v=>v<0)?gold:green,3);
        }
        Txt("24h  ·  "+bins.Sum(b=>b.Count(v=>v<0))+" failed checks  ·  gaps unmeasured",30,252,500,49,22,muted);
    }
    string[] drives=new string[0],devices=new string[0];
    bool scanning;
    async void Hardware(){
        if(scanning)return;
        scanning=true;
        try{
            if(Enabled("Storage")){
                drives=await Task.Run(()=>DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed && d.IsReady)
                    .Select(d=>d.Name+"   "+(d.AvailableFreeSpace/1073741824d).ToString("0.#")+" / "+(d.TotalSize/1073741824d).ToString("0.#")+" GB free"+(d.AvailableFreeSpace<d.TotalSize/10?"  ·  LOW":"")).ToArray());
                UpdateCard(Card.Storage);
            }
            if(Enabled("Battery")){
                var power=Forms.SystemInformation.PowerStatus;
                var rows=new List<string>();
                if((power.BatteryChargeStatus&Forms.BatteryChargeStatus.NoSystemBattery)==0 && power.BatteryLifePercent<=1)
                    rows.Add("PC  ·  "+power.BatteryLifePercent.ToString("0%")+"  ·  "+power.PowerLineStatus);
                else rows.Add("PC  ·  "+power.PowerLineStatus);
                const string prop="{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
                try{
                    var found=await DeviceInformation.FindAllAsync("System.Devices.Present:=System.StructuredQueryType.Boolean#True",new[]{prop},DeviceInformationKind.Device);
                    foreach(var d in found){
                        object v;
                        if(d.Properties.TryGetValue(prop,out v)&&v!=null && Convert.ToInt32(v)<=100)
                            rows.Add(d.Name+"  ·  "+v+"%");
                    }
                }catch(Exception){}
                if(rows.Count==1)rows.Add("No accessory levels reported");
                devices=rows.Distinct().ToArray();UpdateCard(Card.Battery);
            }
        }catch(Exception){}finally{scanning=false;}
    }
    bool capture;
    string lastClip="";
    readonly List<string> clips=new List<string>();
    void ClipSample(){
        if(!capture)return;
        try{
            if(!Clipboard.ContainsText())return;
            string s=Clipboard.GetText();
            if(s==lastClip || s.Length==0 || s.Length>2000)return;
            lastClip=s;clips.Remove(s);clips.Insert(0,s);
            if(clips.Count>12)clips.RemoveAt(12);
            pagesOf[Card.Clips]=0;UpdateCard(Card.Clips);
        }catch(System.Runtime.InteropServices.ExternalException){}
    }
    void ClearClips(){capture=false;clips.Clear();lastClip="";}
    void ClipBoardCard(){
        var pinned=Lines(ReadValue("pins")).ToList();
        var all=pinned.Concat(clips).Distinct().ToArray();
        var entry=all.ElementAtOrDefault(IndexFor(Card.Clips,all.Length));
        Line(entry??"History is empty",0,ink,23);
        Line((capture?"Recording":"Paused")+"  ·  "+pinned.Count+" pinned",1,muted,22);
        ActionButton(capture?"Stop & clear":"Start capture",28,194,237,50,()=>{
            if(capture)ClearClips();
            else if(MessageBox.Show(this,"While visible, this card can display sensitive clipboard text. Recent entries stay in memory. Pinned lines are saved in plain text on this PC. Start?","Clipboard",MessageBoxButton.OKCancel)==MessageBoxResult.OK)capture=true;
            UpdateCard(Card.Clips);
        });
        if(entry==null)return;
        ActionButton("Next",278,194,241,50,()=>Advance(Card.Clips,all.Length));
        Controls("Copy",(Action)(()=>{try{Clipboard.SetText(entry);}catch(Exception){MessageBox.Show("Clipboard busy.");}}),pinned.Contains(entry)?"Unpin":"Pin locally",(Action)(()=>{
            if(!pinned.Remove(entry))pinned.Add(entry.Replace("\r"," ").Replace("\n"," ").Trim());
            Record("pins",String.Join("\n",pinned.Take(20)));
        }));
    }
    static bool LocalTarget(string path){
        return path.Length>3 && Char.IsLetter(path[0]) && path.Substring(1,2)==@":\" &&
            (Directory.Exists(path) || path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(path));
    }
    void Launcher(){
        var links=Lines(ReadValue("Launcher"));
        int count=(links.Length+2)/3,i=0;
        if(links.Length==0)Line("Pin an app, folder or link");
        foreach(string path in links.Skip(IndexFor(Card.Launcher,count)*3).Take(3)){
            string name=Https(path)?new Uri(path).Host:Path.GetFileName(path.TrimEnd('\\'));
            ActionButton(String.IsNullOrEmpty(name)?path:name.Substring(0,Math.Min(34,name.Length)),28,88+54*i++,495,47,()=>{
                if(Https(path)||LocalTarget(path))Launch(path);
                else MessageBox.Show("This shortcut is unavailable.");
            },null,path);
        }
        Controls("Edit shortcuts",(Action)(()=>ConfigureText(Card.Launcher,"Enter one HTTPS URL, local folder or full .exe path per line.","",s=>Lines(s).All(x=>Https(x)||LocalTarget(x)))),"Next",(Action)(()=>Advance(Card.Launcher,count)));
    }
    void MonitorCard(Card c){
        if(c==Card.Launcher){Launcher();return;}
        if(c==Card.Clips){ClipBoardCard();return;}
        if(c==Card.Health){HealthChart();return;}
        if(c==Card.Network){NetworkCard();return;}
        if(c==Card.SystemStats){
            for(int i=0;i<3;i++){
                string key=metrics[i];
                double v=samples.ContainsKey(key)?samples[key].Last():-1;
                Txt(key,30,91+68*i,86,51,26,muted,true);
                Txt(v<0?"—":v.ToString("0")+"%",124,91+68*i,100,51,29,ink,true);
                Graph(key,226,92+68*i,294,48,new[]{green,blue,lavender}[i]);
            }
            Txt("GPU shows the busiest reported engine",30,283,500,30,20,muted);return;
        }
        var rows=c==Card.Storage?drives:devices;
        if(rows.Length==0)Line("Waiting for Windows…");
        int count=(rows.Length+2)/3,j=0;
        foreach(var text in rows.Skip(IndexFor(c,count)*3).Take(3))Line(text,j++,text.EndsWith("LOW")?gold:ink,23);
        Controls("Refresh",(Action)Hardware,"Next",(Action)(()=>Advance(c,count)));
    }
    void TickMonitors(){
        if(Enabled("SystemStats") && counter%4==1)SystemSample();
        if(Enabled("Network"))Traffic();else StopSpeedTest();
        if((Enabled("Network") || Enabled("Health")) && (counter%60==1 || latency.StartsWith("Checking")&&!testing))Probe();
        if((Enabled("Storage")||Enabled("Battery")) && (counter%60==1 || Enabled("Storage")&&drives.Length==0 || Enabled("Battery")&&devices.Length==0))Hardware();
        if(Enabled("Clips"))ClipSample();else ClearClips();
    }
}
