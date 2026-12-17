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
    string speedDown,speedUp,speedStatus;
    static int SpeedSampleSize(double seconds){
        // Aim for a 1.5 second sample, bounded for metered connections.
        return (int)Math.Min(10000000,Math.Max(128000,128000*1.5/Math.Max(.001,seconds)));
    }
    static double SpeedMbps(int bytes,double seconds){
        return bytes*8.0/1000000/Math.Max(.001,seconds);
    }
    static async Task<double> SpeedTransfer(HttpClient http,bool upload,int bytes,CancellationToken token){
        const string root="https://speed.cloudflare.com/";
        string path=upload?"__up":"__down?bytes="+bytes+"&nonce="+Guid.NewGuid().ToString("N");
        using(var request=new HttpRequestMessage(upload?HttpMethod.Post:HttpMethod.Get,root+path)){
            if(upload){
                var payload=new byte[bytes];
                new Random().NextBytes(payload);
                request.Content=new ByteArrayContent(payload);
                request.Content.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
                request.Headers.ExpectContinue=false;
            }
            var timer=System.Diagnostics.Stopwatch.StartNew();
            using(var response=await http.SendAsync(request,token).ConfigureAwait(false)){
                response.EnsureSuccessStatusCode();
                if(!upload && (await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false)).Length!=bytes)
                    throw new InvalidDataException("Incomplete speed sample");
                return timer.Elapsed.TotalSeconds;
            }
        }
    }
    static async Task<double> MeasureSpeed(HttpClient http,bool upload,CancellationToken token){
        double elapsed=await SpeedTransfer(http,upload,128000,token).ConfigureAwait(false);
        if(elapsed>=1.5)return SpeedMbps(128000,elapsed);
        int bytes=SpeedSampleSize(elapsed);
        return SpeedMbps(bytes,await SpeedTransfer(http,upload,bytes,token).ConfigureAwait(false));
    }
    void StopSpeedTest(){
        if(speedRun!=null)speedRun.Cancel();
    }
    void LiveTraffic(){
        speedStatus=null;
        UpdateCard(Card.Network);
    }
    async void SpeedTest(){
        if(speedRun!=null)return;
        speedRun=new CancellationTokenSource();
        var token=speedRun.Token;
        speedDown=speedUp=null;speedStatus="Testing download…";
        UpdateCard(Card.Network);
        try{
            using(var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})){
                http.Timeout=TimeSpan.FromSeconds(15);
                http.MaxResponseContentBufferSize=10000000;
                // Establish the HTTPS connection before timing the samples.
                await SpeedTransfer(http,false,10000,token);
                double result=await MeasureSpeed(http,false,token);
                speedDown=result.ToString("0.##")+" Mbps";
                speedStatus="Testing upload…";
                UpdateCard(Card.Network);
                result=await MeasureSpeed(http,true,token);
                speedUp=result.ToString("0.##")+" Mbps";
                speedStatus="Cloudflare test  ·  "+DateTime.Now.ToString("HH:mm");
            }
        }catch(OperationCanceledException){speedStatus="Test timed out";}
        catch(HttpRequestException){speedStatus="Speed test unavailable";}
        catch(IOException){speedStatus="Incomplete speed test";}
        finally{
            if(token.IsCancellationRequested)speedStatus=null;
            speedRun.Dispose();speedRun=null;
            UpdateCard(Card.Network);
        }
    }
    void NetworkCard(){
        bool live=speedStatus==null;
        Line("↓   "+(live?down:speedDown??(speedRun==null?"—":"Testing…")),0,green,33);
        Line("↑   "+(live?up:speedUp??(speedRun==null?"—":speedDown==null?"Waiting…":"Testing…")),1,blue,33);
        Line(live?latency:speedStatus,2,muted,23);
        if(speedRun!=null){Controls("Cancel",(Action)StopSpeedTest);return;}
        Controls(live?"Check latency":"Live traffic",live?(Action)Probe:(Action)LiveTraffic,
            live?"Speed test":"Test again",(Action)SpeedTest);
        ((Button)face.Children[face.Children.Count-1]).ToolTip="Estimate download and upload via Cloudflare (up to 21 MB of test data)";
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
