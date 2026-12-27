using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Net.NetworkInformation;
using System.Net.Http;
using System.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Windows.Devices.Enumeration;
using Forms=System.Windows.Forms;

partial class Clock {
    readonly Dictionary<string,List<double>> samples=new Dictionary<string,List<double>>();
    void SampleValue(string key,double n){
        List<double> values;
        if(!samples.TryGetValue(key,out values))samples[key]=values=new List<double>();
        values.Add(n);if(values.Count>48)values.RemoveAt(0);
    }
    Brush SystemHistory(string key,Brush color){
        List<double> values;
        if(!samples.TryGetValue(key,out values))return null;
        var plot=new DrawingGroup();
        using(var dc=plot.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,192,48));
            var fill=Dotted?DotFill(color,4):color;
            for(int i=0;i<values.Count;i++){
                if(values[i]<0)continue;
                double height=Math.Max(2,48*Limit(values[i]/100,0,1));
                dc.DrawRoundedRectangle(fill,null,new Rect(4*(48-values.Count+i),48-height,3,height),1.5,1.5);
            }
        }
        var brush=new DrawingBrush(plot);
        brush.Freeze();return brush;
    }
    void SystemCard(){
        var colors=new[]{green,blue,lavender};
        for(int i=0;i<metrics.Length;i++){
            string key=metrics[i],tone=colors[i];
            double usage=samples.ContainsKey(key)?samples[key].Last():-1;
            var label=Txt(key,0,0,1,1,22,ink,true);
            MatrixHeading(label);
            var number=Txt(usage<0?"—":Limit(usage,0,100).ToString("0")+"%",0,0,1,1,32,tone,true);
            MatrixHeading(number);
            var dial=(Grid)number.Parent;
            dial.Background=DialArt(number.Foreground,Limit(usage/100,0,1),Dotted);
            string summary=key+" · "+(usage<0?"Unavailable":number.Text);
            System.Windows.Automation.AutomationProperties.SetName(dial,summary);
            var detail=Txt(systemValues[i],0,0,1,1,23,muted,true);
            detail.ToolTip=i==0?"Windows processor frequency":i==1?"Installed physical memory":gpuHint;
            var history=SystemHistory(key,number.Foreground);
            var graph=new Border{Background=history,IsHitTestVisible=false};
            Put(graph,0,0);
            dial.Tag=graph;
            var tip=new StackPanel();
            tip.Children.Add(new TextBlock{Text=summary+"   ·   "+detail.ToolTip});
            if(history!=null)tip.Children.Add(new Border{Background=history,Width=192,Height=48,Margin=new Thickness(0,6,0,0)});
            dial.ToolTip=tip;
        }
        Footnote("GPU · busiest engine and dedicated VRAM",0,0,1,1,muted);
        SystemRows(face.Children.OfType<Grid>().Skip(1).ToArray(),20,77,516,230);
    }
    static void SystemRows(Grid[] rows,double x,double y,double width,double height){
        bool stacked=height>=390;
        double foot=height>=155?Math.Min(height*.15,34):0;
        double cell=stacked?width:width/3;
        double room=(height-foot)/(stacked?3:1);
        bool beside=stacked||cell>265;
        double chart=beside?room*.34:room>=230?Math.Min(54,room*.19):0;
        double line=Math.Min(38,room*.22);
        double side=beside?Math.Min(room*.94,cell*.44):Math.Min(cell*.93,room-line-chart);
        for(int i=0;i<3;i++){
            var label=rows[i*3];
            var dial=rows[i*3+1];
            var detail=rows[i*3+2];
            var graph=(Border)dial.Tag;
            double left=x+(stacked?0:i*cell);
            double top=y+(stacked?i*room:0);
            double cx=left+(beside?side/2+8:cell/2);
            double start=top+(room-side-(beside?0:line+chart))/2;
            Place(dial,cx-side/2,start,side,side);
            var value=CardText(dial);
            value.TextAlignment=TextAlignment.Center;
            value.FontSize=side*(value.Text.Length>3?.255:.295);
            value.Margin=new Thickness(side*.14,0,side*.14,side*.08);
            TypeRow(label,cx-side*.285,start+side*.715,side*.57,side*.26,side*.18);
            double infoX=beside?left+side+16:left+5;
            double infoWidth=beside?cell-side-36:cell-10;
            double infoY=beside?top+(room-chart-line)/2:start+side;
            TypeRow(detail,infoX,infoY,infoWidth,line,beside?26:23);
            graph.Visibility=chart>0?Visibility.Visible:Visibility.Collapsed;
            Place(graph,infoX+6,infoY+line+3,infoWidth-12,Math.Max(0,chart-7));
        }
        rows[9].Visibility=foot>0?Visibility.Visible:Visibility.Collapsed;
        if(foot>0)TypeRow(rows[9],x,y+height-foot,width,foot,footerSize);
    }
    static double CounterValue(string query,string field,string engineId=null){
        using(var search=new ManagementObjectSearcher(query))
        using(var results=search.Get()){
            double max=-1;
            foreach(ManagementObject obj in results)using(obj){
                if(engineId!=null && Convert.ToString(obj["Name"]).IndexOf(engineId,StringComparison.OrdinalIgnoreCase)<0)continue;
                max=Math.Max(max,Convert.ToDouble(obj[field]));
            }
            return max;
        }
    }
    // DXGI reports pointer-sized dedicated memory, unlike the 32-bit WMI AdapterRAM.
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct AdapterInfo {
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Name;
        public uint Vendor,Device,Subsystem,Revision;
        public UIntPtr Video,SystemMemory,Shared;
        public uint Low,High;
    }
    // Keep the inherited IDXGIObject slots in native order.
    [ComImport,Guid("7b7166ec-21c7-44ae-b21a-c9ae321ae369"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface GraphicsFactory {
        void SetPrivateData();void SetPrivateDataInterface();void GetPrivateData();void GetParent();
        [PreserveSig] int EnumAdapters(uint index,out GraphicsAdapter adapter);
    }
    [ComImport,Guid("2411e7e1-12ac-4ccf-bd14-9798e8534dc0"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface GraphicsAdapter {
        void SetPrivateData();void SetPrivateDataInterface();void GetPrivateData();void GetParent();
        void EnumOutputs();
        void GetDesc(out AdapterInfo info);
    }
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("dxgi.dll",ExactSpelling=true,PreserveSig=false)]
    static extern void CreateDXGIFactory(ref Guid id,out GraphicsFactory factory);
    static AdapterInfo MainAdapter(){
        GraphicsFactory factory;
        Guid id=typeof(GraphicsFactory).GUID;
        CreateDXGIFactory(ref id,out factory);
        var best=new AdapterInfo();
        try{
            GraphicsAdapter adapter;
            for(uint i=0;factory.EnumAdapters(i,out adapter)==0;i++){
                try{
                    AdapterInfo info;
                    adapter.GetDesc(out info);
                    if(info.Vendor==0x1414 && info.Device==0x8c)continue;
                    if(best.Name==null || info.Video.ToUInt64()>best.Video.ToUInt64())best=info;
                }finally{Marshal.ReleaseComObject(adapter);}
            }
        }finally{Marshal.ReleaseComObject(factory);}
        return best;
    }
    static string MemorySize(ulong bytes){
        if(bytes==0)return "—";
        return bytes<1073741824?(bytes/1048576.0).ToString("0")+" MB":(bytes/1073741824.0).ToString("0.#")+" GB";
    }
    sealed class SystemSpecs {
        public string Ram="—",Video="—",GpuName,EngineId;
        public SystemSpecs(){
            try{
                ulong total=0;
                using(var query=new ManagementObjectSearcher("SELECT Capacity FROM Win32_PhysicalMemory"))
                using(var modules=query.Get())foreach(ManagementObject module in modules)using(module)total+=Convert.ToUInt64(module["Capacity"]);
                Ram=MemorySize(total);
            }catch(Exception){}
            try{
                var gpu=MainAdapter();
                if(gpu.Name==null)return;
                GpuName=gpu.Name;
                Video=gpu.Video.ToUInt64()==0?"Shared":MemorySize(gpu.Video.ToUInt64());
                EngineId=String.Format("_luid_0x{0:X8}_0x{1:X8}_",gpu.High,gpu.Low);
            }catch(Exception){}
        }
    }
    readonly Lazy<SystemSpecs> systemSpecs=new Lazy<SystemSpecs>(()=>new SystemSpecs());
    string[] systemValues={"—","—","—"};
    string gpuHint="Dedicated GPU memory";
    bool collecting,testing;
    double[] ReadSystem(){
        var specs=systemSpecs.Value;
        var n=new[]{-1d,-1d,-1d,-1d};
        try{n[0]=CounterValue("SELECT PercentProcessorTime FROM Win32_PerfFormattedData_PerfOS_Processor WHERE Name='_Total'","PercentProcessorTime");}catch(ManagementException){}
        try{n[3]=CounterValue("SELECT ProcessorFrequency FROM Win32_PerfFormattedData_Counters_ProcessorInformation WHERE Name='_Total'","ProcessorFrequency");}catch(ManagementException){}
        try{
            var ram=new Microsoft.VisualBasic.Devices.ComputerInfo();
            n[1]=100-100.0*ram.AvailablePhysicalMemory/ram.TotalPhysicalMemory;
        }catch(Exception){}
        try{
            n[2]=CounterValue("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine","UtilizationPercentage",specs.EngineId);
        }catch(ManagementException){}
        return n;
    }
    async void SystemSample(){
        if(collecting)return;
        collecting=true;
        try{
            var values=await Task.Run(()=>ReadSystem());
            var specs=systemSpecs.Value;
            systemValues=new[]{values[3]>0?(values[3]/1000).ToString("0.00")+" GHz":"—",specs.Ram,specs.Video};
            gpuHint=specs.GpuName==null?"Dedicated memory unavailable":specs.GpuName+" · "+specs.Video+" VRAM";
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
    // Compare directions on one scale per pair. Live rates use KB/s internally,
    // while the last test uses Mbps. Neither represents a percentage of capacity.
    static double NetworkRate(string reading){
        var parts=reading.Split(' ');
        double value;
        if(parts.Length!=2 || !double.TryParse(parts[0].Replace(',','.'),
            System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out value))return 0;
        return parts[1]=="MB/s"?value*1024:value;
    }
    static double DialScale(double peak){
        if(peak<=1)return 1;
        double step=Math.Pow(10,Math.Floor(Math.Log10(peak)));
        return step*(peak<=2*step?2:peak<=5*step?5:10);
    }
    static Brush DialArt(Brush color,double fraction,bool dotted,bool? upload=null){
        var group=new DrawingGroup();
        using(var dc=group.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,100,100));
            Func<double,Point> at=t=>{
                double a=(130+280*t)*Math.PI/180;
                return new Point(50+44*Math.Cos(a),50+44*Math.Sin(a));
            };
            if(dotted){
                for(int i=0;i<32;i++){
                    dc.PushOpacity(i<32*fraction?1:.18);
                    dc.DrawEllipse(color,null,at(i/31d),2.65,2.65);
                    dc.Pop();
                }
            }else{
                var pen=new Pen(color,6){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                Action<double> arc=end=>{
                    var path=new StreamGeometry();
                    using(var ctx=path.Open()){
                        ctx.BeginFigure(at(0),false,false);
                        ctx.ArcTo(at(end),new Size(44,44),0,end*280>180,SweepDirection.Clockwise,true,false);
                    }
                    dc.DrawGeometry(null,pen,path);
                };
                dc.PushOpacity(.16);arc(1);dc.Pop();
                if(fraction>0)arc(fraction);
            }
            if(upload.HasValue){
                var arrow=new Pen(color,2.7){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                double tip=upload.Value?77:92;
                dc.DrawLine(arrow,new Point(50,77),new Point(50,92));
                foreach(int sign in new[]{-1,1})dc.DrawLine(arrow,new Point(50,tip),new Point(50+sign*6,tip+(upload.Value?6:-6)));
            }
        }
        var brush=new DrawingBrush(group){Stretch=Stretch.Uniform};
        brush.Freeze();return brush;
    }
    void NetworkGauge(string reading,bool upload,bool live,double scale){
        var color=upload?blue:green;
        var parts=reading.Split(' ');
        var number=Txt(parts.Length==2?parts[0]:"—",0,0,1,1,28,color,true);
        MatrixHeading(number);
        var row=(Grid)number.Parent;
        var unit=new TextBlock{Text=parts.Length==2?parts[1]:"",FontFamily=widgetFont,Foreground=Paint(muted),
            VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        row.Children.Add(unit);
        row.Background=DialArt(number.Foreground,NetworkRate(reading)/scale,Dotted,upload);
        string label=(live?"Live ":"Last test ")+(upload?"upload":"download")+" · "+reading;
        System.Windows.Automation.AutomationProperties.SetName(row,label);
        row.ToolTip=label+"\nScale  0 – "+scale+(live?" KB/s":" Mbps");
    }
    static void NetworkRows(Grid[] rows,double x,double y,double width,double height,bool wide=false){
        bool stacked=height>=390;
        double foot=wide?0:Math.Min(34,height*.17);
        double gap=stacked?0:16;
        double groupWidth=((wide?width*.76:width)-gap)/(stacked?1:2);
        double groupHeight=(height-foot)/(stacked?2:1);
        double label=Math.Min(36,groupHeight*.23);
        double side=Math.Min(groupWidth*.48,groupHeight-label);
        for(int pair=0;pair<2;pair++){
            double left=x+(stacked?0:pair*(groupWidth+gap));
            double top=y+(stacked?pair*groupHeight:0)+(groupHeight-label-side)/2;
            TypeRow(rows[pair*3],left,top,groupWidth,label,23);
            for(int i=0;i<2;i++){
                var gauge=rows[pair*3+i+1];
                var number=CardText(gauge);
                var unit=(TextBlock)gauge.Children[1];
                Place(gauge,left+groupWidth*(.25+i*.5)-side/2,top+label,side,side);
                number.TextAlignment=TextAlignment.Center;
                double inset=side*(gauge is MatrixGrid?.17:.1);
                number.Margin=new Thickness(inset,0,inset,side*.16);
                number.FontSize=Math.Min(side*.27,side*1.29/Math.Max(1,number.Text.Length));
                if(gauge is MatrixGrid)number.FontSize=side*.26;
                unit.FontSize=side*.145;
                unit.Margin=new Thickness(0,side*.255,0,0);
            }
        }
        if(wide){
            CardText(rows[6]).TextWrapping=TextWrapping.Wrap;
            TypeRow(rows[6],x+2*groupWidth+gap,y,width-2*groupWidth-gap,height,footerSize);
        }else TypeRow(rows[6],x,y+height-foot,width,foot,footerSize);
    }
    void NetworkCard(){
        string stamp=ReadValue("speedAt");
        string testedDown=ReadValue("speedDown","—"),testedUp=ReadValue("speedUp","—");
        double live=DialScale(Math.Max(NetworkRate(down),NetworkRate(up)));
        double tested=DialScale(Math.Max(NetworkRate(testedDown),NetworkRate(testedUp)));
        Txt("Live traffic",0,0,1,1,24,accent,true);
        NetworkGauge(down,false,true,live);
        NetworkGauge(up,true,true,live);
        Txt("Last test"+(stamp==""?"":" · "+stamp.Substring(Math.Max(0,stamp.Length-5))),0,0,1,1,24,muted,true).ToolTip=stamp;
        NetworkGauge(testedDown,false,false,tested);
        NetworkGauge(testedUp,true,false,tested);
        Footnote(phase!=null?phase.Progress():speedStatus??latency,0,0,1,1,muted);
        NetworkRows(face.Children.OfType<Grid>().Skip(1).ToArray(),20,77,516,180);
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
        bool empty=bins.All(b=>b.Count==0);
        for(int i=0;i<48;i++){
            var bin=bins[i];
            int height=bin.Count==0?4:bin.Any(v=>v<0)?80:(int)Math.Max(10,Math.Min(80,bin.Average()/6));
            Box(36+i*10,230-height,8,height,bin.Count==0?tile:bin.Any(v=>v<0)?gold:green,3);
        }
        Footnote(empty?"No checks recorded in the last 24 hours":"24h  ·  "+bins.Sum(b=>b.Count(v=>v<0))+" failed checks  ·  gaps unmeasured",30,252,500,49,muted).Tag=empty;
    }
    struct Metric {
        public readonly string name,value;
        public readonly double level;
        public readonly bool warning;
        public Metric(string name,string value,double level=-1,bool warning=false){
            this.name=name;this.value=value;this.level=level;this.warning=warning;
        }
        public override string ToString(){return name+(value==""?"":"  ·  "+value);}
    }
    Metric[] drives=new Metric[0],devices=new Metric[0];
    void MetricLine(Metric item,int index,string color){
        // A metric stays a data row even when the chosen accent matches the text color.
        var label=Txt(item.ToString(),30,85+index*53,496,50,24,item.warning?gold:color,index==0);
        label.ToolTip=label.Text;
        ((Grid)label.Parent).Tag=item;
    }
    bool scanning;
    async void Hardware(){
        if(scanning)return;
        scanning=true;
        try{
            if(Enabled("Storage")){
                drives=await Task.Run(()=>DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed && d.IsReady)
                    .Select(d=>{
                        long free=d.AvailableFreeSpace,total=d.TotalSize;
                        bool low=free<total/10;
                        return new Metric(d.Name,(free/1073741824d).ToString("0.#")+" / "+(total/1073741824d).ToString("0.#")+" GB free"+(low?" · LOW":""),total>0?100.0*free/total:-1,low);
                    }).ToArray());
                UpdateCard(Card.Storage);
            }
            if(Enabled("Battery")){
                var power=Forms.SystemInformation.PowerStatus;
                var rows=new List<Metric>();
                if((power.BatteryChargeStatus&Forms.BatteryChargeStatus.NoSystemBattery)==0 && power.BatteryLifePercent<=1)
                    rows.Add(new Metric("PC · "+power.PowerLineStatus,power.BatteryLifePercent.ToString("0%"),power.BatteryLifePercent*100,power.BatteryLifePercent<.2));
                else rows.Add(new Metric("PC",power.PowerLineStatus.ToString()));
                const string prop="{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
                try{
                    var found=await DeviceInformation.FindAllAsync("System.Devices.Present:=System.StructuredQueryType.Boolean#True",new[]{prop},DeviceInformationKind.Device);
                    foreach(var d in found){
                        object v;
                        if(d.Properties.TryGetValue(prop,out v)&&v!=null && Convert.ToInt32(v)<=100)
                            rows.Add(new Metric(d.Name,v+"%",Convert.ToInt32(v),Convert.ToInt32(v)<20));
                    }
                }catch(Exception){}
                if(rows.Count==1)rows.Add(new Metric("No accessory levels reported",""));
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
        Action edit=()=>ConfigureText(Card.Launcher,"Enter one HTTPS URL, local folder or full .exe path per line.","",s=>Lines(s).All(x=>Https(x)||LocalTarget(x)));
        if(count>1)Controls("Edit shortcuts",edit,"Next",(Action)(()=>Advance(Card.Launcher,count)));
        else Controls("Edit shortcuts",edit);
    }
    void MonitorCard(Card c){
        if(c==Card.Launcher){Launcher();return;}
        if(c==Card.Clips){ClipBoardCard();return;}
        if(c==Card.Health){HealthChart();return;}
        if(c==Card.Network){NetworkCard();return;}
        if(c==Card.SystemStats){SystemCard();return;}
        var rows=c==Card.Storage?drives:devices;
        if(rows.Length==0)Line("Waiting for Windows…");
        int count=(rows.Length+2)/3,j=0;
        foreach(var item in rows.Skip(IndexFor(c,count)*3).Take(3))MetricLine(item,j++,ink);
        if(count>1)Controls("Refresh",(Action)Hardware,"Next",(Action)(()=>Advance(c,count)));
        else Controls("Refresh",(Action)Hardware);
    }
    void TickMonitors(){
        if(Enabled("SystemStats") && counter%4==1)SystemSample();
        if(Enabled("Network"))Traffic();else StopSpeedTest();
        if((Enabled("Network") || Enabled("Health")) && (counter%60==1 || latency.StartsWith("Checking")&&!testing))Probe();
        if((Enabled("Storage")||Enabled("Battery")) && (counter%60==1 || Enabled("Storage")&&drives.Length==0 || Enabled("Battery")&&devices.Length==0))Hardware();
        if(Enabled("Clips"))ClipSample();else ClearClips();
    }
}
