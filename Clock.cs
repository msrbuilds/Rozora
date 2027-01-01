using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

partial class Clock : Window {
    static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    static readonly JavaScriptSerializer preferences=new JavaScriptSerializer{MaxJsonLength=32*1024*1024};
    static readonly JavaScriptSerializer json = new JavaScriptSerializer();
    #if VERIFY
    static readonly string folder=Path.Combine(Path.GetTempPath(),"RozoraTests-"+Guid.NewGuid().ToString("N"));
    #else
    static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LahoreClock");
    #endif
    static readonly string settings = Path.Combine(folder,"settings.json");
    static readonly string[] names = { "Panorama", "Portrait", "Compact", "Dashboard" };
    static readonly int[] widths = { 570, 348, 440, 1260 }, heights = { 232, 398, 136, 900 };
    static TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById("Pakistan Standard Time");
    TimeZoneInfo copyZone;
    DateTime Now { get {
#if STORE && VERIFY
        if(listingTime.HasValue)return listingTime.Value;
#endif
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,copyZone??zone);
    } }
    public class Options {
        public FaithOptions faith=new FaithOptions();
        public WorkspaceOptions workspace=new WorkspaceOptions();
        public Desktop desktop=new Desktop();
        public Dictionary<string,Profile> profiles=new Dictionary<string,Profile>();
        public string activeProfile="Default";
        public bool shortcuts=true;
        public bool freeform;
        public System.Collections.Generic.Dictionary<string,double[]> positions=new System.Collections.Generic.Dictionary<string,double[]>();
        public LayoutOptions dashboard=new LayoutOptions();
        public City city=Lahore();
        public string[] hidden;
        public string[] added=new string[0];
        public System.Collections.Generic.Dictionary<string,string> data=new System.Collections.Generic.Dictionary<string,string>();
#if !STORE
        public bool autoUpdate=true;
        public long lastUpdateCheck;
#endif
        public int method=1,school=1;
        public int layout;
        public double opacity=1, foregroundOpacity=1;
        public string cardColor,matrixAccent;
        public Personalization look=new Personalization();
        public string wallpaperFile;
        public string cardTheme=classic;
        public bool liveGlass=true;
        public System.Collections.Generic.Dictionary<string,string> cardThemes=new System.Collections.Generic.Dictionary<string,string>();
        public System.Collections.Generic.Dictionary<string,double> cardOpacities=new System.Collections.Generic.Dictionary<string,double>();
        public double cardOpacity=-1;
        public System.Collections.Generic.Dictionary<string,string> cardColors=new System.Collections.Generic.Dictionary<string,string>();
        public string monitor;
        public bool outlook;

        public bool military, pinned, light;
        public double x = -99999, y = -99999;
    }
    public class Reading {
        public double temperature_2m {get;set;}
        public double apparent_temperature {get;set;}
        public int weather_code {get;set;}
        public int relative_humidity_2m {get;set;}
        public int is_day {get;set;}
        public string time {get;set;}
    }
    public class Forecast {
        public string[] sunrise {get;set;} public string[] sunset {get;set;}
        public string[] time {get;set;}
        public int[] weather_code {get;set;}
        public double[] temperature_2m_max {get;set;} public double[] temperature_2m_min {get;set;}
    }
    public class Report { public Forecast daily {get;set;} public Reading current {get;set;} }
    Forecast days;
    static readonly string[] prayers={"Fajr","Dhuhr","Asr","Maghrib","Isha"};
    public class PrayerResponse { public Schedule data {get;set;} }
    public class Schedule {
        public System.Collections.Generic.Dictionary<string,string> timings {get;set;}
        public CalendarDate date {get;set;}
    }
    public class CalendarDate { public DayStamp gregorian {get;set;} }
    public class DayStamp { public string date {get;set;} }
    DateTime prayerDay, retry;
    DateTime[] times;
    bool requesting;
    static DateTime[] ParseSchedule(string data,DateTime day){
        Schedule schedule=json.Deserialize<PrayerResponse>(data).data;
        if(schedule.date.gregorian.date!=day.ToString("dd-MM-yyyy")) throw new FormatException();
        var parsed=Array.ConvertAll(prayers,p=>day.Date.Add(TimeSpan.ParseExact(schedule.timings[p],"hh\\:mm",CultureInfo.InvariantCulture)));
        if(parsed[3]<=parsed[0])throw new FormatException();
        return parsed;
    }
    void LoadPrayers(string data, DateTime day) {
        times=ParseSchedule(data,day);
        prayerDay=day.Date;
    }
    async void FetchPrayers(DateTime day) {
        if(requesting) return;
        requesting=true;
        int version=locationVersion;
        try {
            string data=await client.GetStringAsync(PrayerUrl(day));
            if(version!=locationVersion) return;
            LoadPrayers(data,day);
            Write(prayerCache,data);
        } catch(Exception) { if(version!=locationVersion) return; retry=DateTime.UtcNow.AddMinutes(3); }
        requesting=false;
        Draw(Now);
    }
    Options opt = new Options();
    Reading weather;
    DateTime observed, next;
    bool busy, failed;
    string last;
    Canvas face;
    Forms.NotifyIcon tray;
    System.Drawing.Icon trayIcon;
    Stream iconStream;
    DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    string ink { get { if(Mono)return lightInkPalette?"#171717":"#FAFAFA";return lightInkPalette ? "#132339" : "#F6FAFF"; } }
    string muted { get { if(Mono)return lightInkPalette?"#505050":"#BEBEBE";return lightInkPalette ? "#425875" : "#B6C7DE"; } }
    string accent { get { return CardAccent(); } }
    static Color ColorOf(string s) { return (Color)ColorConverter.ConvertFromString(s); }
    static Brush Paint(string s) { return new SolidColorBrush(ColorOf(s)); }
    static void Write(string path,string data) {
        try { Directory.CreateDirectory(folder); File.WriteAllText(path,data); } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    void Save() {
        if(companion)return;
        if(host!=null){ SaveCopy();return; }
        if(placedOn==opt.monitor){opt.x=Left; opt.y=Top;}
        try{
            Directory.CreateDirectory(folder);
            string temp=settings+".tmp";
            File.WriteAllText(temp,preferences.Serialize(opt));
            if(File.Exists(settings))File.Replace(temp,settings,null);
            else File.Move(temp,settings);
        }catch(Exception error){
            if(!(error is IOException||error is UnauthorizedAccessException||error is InvalidOperationException))throw;
            if(tray!=null)tray.ShowBalloonTip(5000,"Rozora","Unable to save settings. Check disk space and profile size.",Forms.ToolTipIcon.Warning);
        }
    }
    void Parse(string data) {
        Report report=json.Deserialize<Report>(data);
        Reading r=report.current;
        Forecast f=report.daily;
        if(f!=null && (f.time.Length!=7 || f.weather_code.Length!=7 || f.temperature_2m_max.Length!=7 || f.temperature_2m_min.Length!=7)) throw new FormatException();
        DateTime t=DateTime.ParseExact(r.time,"yyyy-MM-dd'T'HH:mm",CultureInfo.InvariantCulture);
        days=f; observed=t; weather=r;
    }
    async void Refresh() {
        if(busy) return;
        busy=true;
        int version=locationVersion;
        try {
            string data=await client.GetStringAsync(Endpoint);
            if(version!=locationVersion) return;
            Parse(data);
            Write(cache,data);
            failed=false;
        } catch(Exception) { if(version!=locationVersion) return; failed=true; }
        next=DateTime.UtcNow.AddMinutes(failed ? 3 : 15);
        busy=false;
        Draw(Now);
    }
    void Tick() {
        CheckDisplay();
        DateTime now=Now;
        Sample(now);
        TickWidgets();
        TickDesktop();WorkspaceTick(now);FaithTick(now);
#if !STORE
        if(counter%3600==1) CheckUpdates(false);
#endif
        if(now.ToString("yyyyMMddHHmm")!=last) Draw(now);
        if(NeedsSchedule && prayerDay!=now.Date && DateTime.UtcNow>=retry) FetchPrayers(now.Date);
        if((WantsWeather || (opt.layout==3 && Enabled("Sky"))) && !busy && (DateTime.UtcNow>=next || (!failed && observed.Date!=now.Date))) Refresh();
    }
    double dpi=1;
    static Forms.Screen FirstDisplay(Forms.Screen[] screens){
        if(screens.Length==1) return screens[0];
        return Array.Find(screens,s=>s.DeviceName==@"\\.\DISPLAY2") ??
            Array.Find(screens,s=>!s.Primary) ?? Array.Find(screens,s=>s.Primary);
    }
    System.Drawing.Rectangle DisplayArea(Forms.Screen screen){
        return opt.layout==3 && Forms.Screen.AllScreens.Length>1 ? screen.Bounds : screen.WorkingArea;
    }
    string placedOn;
    System.Drawing.Rectangle placedArea;
    bool awaitingDisplay;
    bool boardStarted;
    void SetWaiting(bool waiting){
        awaitingDisplay=waiting;
        if(tray!=null) tray.Text=waiting?Title+" · Waiting for "+(String.IsNullOrEmpty(opt.monitor)?"display":opt.monitor.Replace(@"\\.\","")):Title;
    }
    Forms.Screen PreferredDisplay(){
        var screens=Forms.Screen.AllScreens;
        if(String.IsNullOrEmpty(opt.monitor)){
            var initial=FirstDisplay(screens);
            if(initial!=null) opt.monitor=initial.DeviceName;
            return initial;
        }
        return Array.Find(screens,s=>s.DeviceName==opt.monitor);
    }
    void CheckDisplay(){
        var screen=PreferredDisplay();
        if(screen==null){
            if(IsVisible){ if(Editing) FinishEdit(false); SetWaiting(true); Hide(); }
            return;
        }
        if(awaitingDisplay){
            SetWaiting(false);
            PlaceOn(screen);
            Show();
            return;
        }
        var area=DisplayArea(screen);
        if(placedOn!=screen.DeviceName || placedArea!=area ||
           (opt.layout==3 && IsVisible && ScreenForWindow().DeviceName!=screen.DeviceName)){
            PlaceOn(screen);
            Save();
        }
    }
    void BeginStartup(){
        SetWaiting(true);
        timer.Start();
        CheckDisplay();
    }
    Forms.Screen ScreenForWindow() {
        if(Double.IsNaN(Left)||Double.IsNaN(Top))return Forms.Screen.PrimaryScreen;
        return Forms.Screen.FromPoint(new System.Drawing.Point((int)((Left+Width/2)*dpi),(int)((Top+Height/2)*dpi)));
    }
    void Center(Forms.Screen screen) {
        SetWaiting(false);
        opt.monitor=screen.DeviceName; opt.x=opt.y=-99999;
        PlaceOn(screen); Save(); Show(); Activate();
    }
    void PlaceOn(Forms.Screen screen) {
        var a=DisplayArea(screen);
        placedOn=screen.DeviceName;
        placedArea=a;
        double w=a.Width/dpi, h=a.Height/dpi;
        double scale=opt.layout==3 ? Math.Min(w*.9/1260,h*.86/900) : 1;
        Width=Math.Round(widths[opt.layout]*scale); Height=Math.Round(heights[opt.layout]*scale);
        double x=a.X/dpi,y=a.Y/dpi;
        Left=opt.x<x || opt.x+Width>x+w ? x+(w-Width)/2 : opt.x;
        Top=opt.y<y || opt.y+Height>y+h ? y+(h-Height)/2 : opt.y;
        if(opt.layout==3){Left=x; Top=y; Width=w; Height=h;}
        NormalizeAppearance();
        Topmost=opt.pinned;
        Draw(Now);
    }
    void NormalizeAppearance(){
        opt.opacity=Math.Max(0,Math.Min(1,opt.opacity));
        if(host==null)NormalizeDesktop();
        if(!ValidLook(opt.look))opt.look=new Personalization();
        if(opt.added==null)opt.added=new string[0];
        if(opt.data==null)opt.data=new System.Collections.Generic.Dictionary<string,string>();
        if(opt.positions==null)opt.positions=new System.Collections.Generic.Dictionary<string,double[]>();
        if(opt.cardOpacities==null) opt.cardOpacities=new System.Collections.Generic.Dictionary<string,double>();
        if(!ValidColor(opt.matrixAccent))opt.matrixAccent=null;
        if(Array.IndexOf(styles,opt.cardTheme)<0)opt.cardTheme=classic;
        if(opt.cardThemes==null)opt.cardThemes=new System.Collections.Generic.Dictionary<string,string>();
        if(opt.cardColors==null) opt.cardColors=new System.Collections.Generic.Dictionary<string,string>();
        opt.cardOpacity=opt.cardOpacity<0?opt.opacity:Math.Min(1,opt.cardOpacity);
        opt.foregroundOpacity=Math.Max(.1,Math.Min(1,opt.foregroundOpacity));
        if(opt.cardColor!=null && !System.Text.RegularExpressions.Regex.IsMatch(opt.cardColor,"^#[0-9a-fA-F]{6}$")) opt.cardColor=null;
    }
    static bool SettingsShortcut(Key key,Key systemKey,ModifierKeys modifiers){
        return modifiers==ModifierKeys.None && (key==Key.System?systemKey:key)==Key.F10;
    }
    void DashboardKey(object sender,KeyEventArgs e){
        if(Editing && e.KeyboardDevice.Modifiers==ModifierKeys.Control && (e.Key==Key.Z||e.Key==Key.Y)){
            if(e.Key==Key.Z)UndoEdit();else RedoEdit();e.Handled=true;return;
        }
        if(!SettingsShortcut(e.Key,e.SystemKey,e.KeyboardDevice.Modifiers))return;
        e.Handled=true;
        if(!Editing && !e.IsRepeat)OpenSettings();
    }
    Clock(bool test) {
        Title="Rozora";
        Icon=RozoraBrand.Artwork("rozora.svg");
        WindowStyle=WindowStyle.None; AllowsTransparency=true;
        ResizeMode=ResizeMode.NoResize; ShowInTaskbar=false; Background=Brushes.Transparent;
        UseLayoutRounding=true;
        PreviewKeyDown+=DashboardKey;
        if(test) return;
        GlassFeed.dashboard=this;
        try { opt=preferences.Deserialize<Options>(File.ReadAllText(settings)) ?? new Options(); } catch(Exception) {}
        using(var graphics=System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) dpi=graphics.DpiX/96.0;
        NormalizeAppearance();
        if(String.IsNullOrEmpty(opt.monitor) || opt.layout<0 || opt.layout>3) {
            opt.layout=3; opt.x=opt.y=-99999;
        }
        RestoreLocation();
        SourceInitialized+=(s,e)=>ConnectShortcuts();
        MouseLeftButtonDown+=(s,e)=>{ if(opt.layout!=3 && e.LeftButton==MouseButtonState.Pressed){
            DragMove();
            var destination=ScreenForWindow();
            opt.monitor=placedOn=destination.DeviceName;
            placedArea=destination.WorkingArea;
            Save();
        } };
        MouseRightButtonUp+=(s,e)=>{e.Handled=true;ShowContext();};
        KeyDown+=(s,e)=>{ if(Editing){if(e.Key==Key.Escape)FinishEdit(false);e.Handled=true;return;} if(e.Key==Key.Escape) Hide(); if(e.Key==Key.Apps) OpenSettings(); };
        iconStream=typeof(Clock).Assembly.GetManifestResourceStream("Rozora.ico");
        trayIcon=new System.Drawing.Icon(iconStream,Forms.SystemInformation.SmallIconSize);
        tray=new Forms.NotifyIcon { Icon=trayIcon, Text=Title, Visible=true };
        tray.MouseClick+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{
            if(awaitingDisplay || e.Button==Forms.MouseButtons.Right) Menu();
            else { SetFloatsOnly(false);Show(); Activate(); }
        }));
        IsVisibleChanged+=(s,e)=>{SyncWindows();if(!IsVisible){StopWidgets();CloseCompanions();}else RefreshExtras();};
        Closed+=(s,e)=>{ if(galleryWindow!=null && galleryWindow.Owner==null)galleryWindow.Close(); if(settingsWindow!=null && settingsWindow.Owner==null) settingsWindow.Close(); timer.Stop(); StopAzan(); CloseCompanions(); CloseDesktop(); StopWidgets(); if(boardStarted) StoreActivity(); tray.Dispose(); trayIcon.Dispose(); iconStream.Dispose(); };
        timer.Tick+=(s,e)=>{if(!boardStarted) CheckDisplay(); else Tick();};
        Loaded+=(s,e)=>{ if(boardStarted) return; boardStarted=true; Save(); InitBoard(); Tick(); };
    }
#if !STORE
    const string StartKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    static string StartCommand {
        get { return "\""+typeof(Clock).Assembly.Location+"\""; }
    }
    static bool StartsWithWindows(){
        using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(StartKey))
            return key!=null && String.Equals(key.GetValue("Rozora") as string,StartCommand,StringComparison.OrdinalIgnoreCase);
    }
    static void SetStartup(bool enabled){
        using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(StartKey)){
            if(enabled) key.SetValue("Rozora",StartCommand,Microsoft.Win32.RegistryValueKind.String);
            else if(StartsWithWindows()) key.DeleteValue("Rozora",false);
        }
        if(StartsWithWindows()!=enabled) throw new IOException("Windows did not save the startup setting.");
    }
#endif
    void Menu() {
        if(Editing){FinishEdit(false);}
        if(settingsWindow!=null && !clickThrough){OpenSettings(settingsPage);return;}
        ContextMenu m=new ContextMenu();
        Action<string,bool,Action> item=(label,check,action)=>{
            MenuItem i=new MenuItem { Header=label, IsChecked=check };
            i.Click+=(s,e)=>action();
            m.Items.Add(i);
        };
        item("Settings…",false,()=>Dispatcher.BeginInvoke(new Action(OpenSettings)));
        DesktopMenu(m);
        if(awaitingDisplay) m.Items.Add(new MenuItem{Header=tray.Text,IsEnabled=false});
        else for(int n=3;n>=0;n--){
            int k=n;
            item(names[k],opt.layout==k,()=>{ opt.layout=k; Center(ScreenForWindow()); });
        }
        m.Items.Add(new Separator());
        MenuItem display=new MenuItem {Header="Move to screen"};
        foreach(var monitor in Forms.Screen.AllScreens) {
            var target=monitor;
            var entry=new MenuItem { Header=target.DeviceName.Replace(@"\\.\","")+(target.Primary?" (primary)":""), IsChecked=target.DeviceName==opt.monitor };
            entry.Click+=(s,e)=>Center(target);
            display.Items.Add(entry);
        }
        m.Items.Add(display);
        item("Setup and widgets…",false,()=>Dispatcher.BeginInvoke(new Action(Configure)));
#if STORE
        item("Microsoft Store…  v"+ReleaseVersion,false,OpenStore);
#else
        item("Check for updates…  v"+ReleaseVersion,false,()=>CheckUpdates(true));
        item("Check daily for updates",opt.autoUpdate,()=>{opt.autoUpdate=!opt.autoUpdate;Save();});
#endif
        if(awaitingDisplay){
            item("Exit",false,()=>Close());
            m.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            m.IsOpen=true;
            return;
        }
        item("Location and Azan settings…",false,()=>Dispatcher.BeginInvoke(new Action(LocationDialog)));
        AppearanceMenu(m,null);
        item("24-hour clock",opt.military,()=>{opt.military=!opt.military; Draw(Now); Save();});
        item("Light theme",opt.light,()=>{opt.light=!opt.light; Draw(Now); Save();});
        item("Always on top",opt.pinned,()=>{Topmost=opt.pinned=!opt.pinned; Save();});
#if STORE
        item("Startup apps…",false,()=>Launch("ms-settings:startupapps"));
#else
        try{
            bool enabled=StartsWithWindows();
            item("Start with Windows",enabled,()=>{
                try { SetStartup(!enabled); }
                catch(Exception ex){MessageBox.Show("Could not change startup.\n"+ex.Message,Title,MessageBoxButton.OK,MessageBoxImage.Warning);}
            });
        }catch(Exception){
            m.Items.Add(new MenuItem{Header="Start with Windows (unavailable)",IsEnabled=false});
        }
#endif
        item("Reset position",false,()=>{Center(ScreenForWindow());});
        m.Items.Add(new Separator());
        if(WantsWeather) item(busy?"Updating weather…":"Refresh weather",false,()=>Refresh());
        item("Weather by Open-Meteo ↗",false,()=>System.Diagnostics.Process.Start("https://open-meteo.com/"));
        item(IsVisible?"Hide":"Show",false,()=>{if(IsVisible) Hide(); else {Show();Activate();}});
        item("Exit",false,()=>Close());
        m.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        m.IsOpen=true;
    }
    void Put(UIElement element,double x,double y) {
        Canvas.SetLeft(element,x); Canvas.SetTop(element,y); face.Children.Add(element);
    }
    Grid Label(string text,double x,double y,double w,double h,double size,string color,bool bold=false,bool center=false) {
        TextBlock t=new TextBlock {Text=text, FontFamily=currentCard==Card.Azan&&HasScript(text)?ReadingFont(text):CardFont, FontSize=size,
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal, Foreground=Paint(color)};
        if(currentCard==Card.Azan&&!HasScript(text))t.FlowDirection=FlowDirection.LeftToRight;
        Viewbox box=new Viewbox {Child=t,StretchDirection=StretchDirection.DownOnly,Stretch=Stretch.Uniform,
            HorizontalAlignment=center?HorizontalAlignment.Center:HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
        GlassShadow(t);
        Grid g=Dotted?(Grid)new MatrixGrid(t,center){signal=Paint(accent)}:new Grid();
        g.Width=w;g.Height=h;g.Children.Add(box); Put(g,x,y);
        return g;
    }
    void Rule(int x,int y,int w,int h) {
        Put(new Border {Width=w,Height=h,Background=Paint(muted),Opacity=.27},x,y);
    }
    string Condition(out string symbol) {
        symbol="";
        if(weather==null) return failed?"Weather offline":"Updating…";
        return Describe(weather.weather_code,weather.is_day==1,out symbol);
    }
    string Describe(int c,bool day,out string symbol) {
        if(c==0){symbol=day?"sun":"moon";return "Clear";}
        if(c<=2){symbol="partly";return c==1?"Mostly clear":"Partly cloudy";}
        if(c==3){symbol="cloud";return "Overcast";}
        if(c<=48){symbol="fog";return "Fog";}
        if(c>=95){symbol="storm";return "Thunderstorms";}
        if((c>=71 && c<=77)||c>=85){symbol="snow";return "Snow";}
        symbol="rain";return c<60?"Drizzle":c>=80?"Showers":"Rain";
    }
    void WeatherIcon(string glyph,int x,int y,int size) {
        if(glyph=="") return;
        const string cloud="M12 37 A9 9 0 0 1 11 19 A12 12 0 0 1 34 21 A8 8 0 1 1 36 37 Z";
        const string sun="M14 24 A10 10 0 1 0 34 24 A10 10 0 1 0 14 24 M24 3 V9 M24 39 V45 M3 24 H9 M39 24 H45 M9 9 L13 13 M35 35 L39 39 M9 39 L13 35 M35 13 L39 9";
        string path=cloud;
        switch(glyph){
            case "sun": path=sun; break;
            case "moon": path="M17 4 A21 21 0 1 1 4 33 A20 20 0 0 0 17 4 Z"; break;
            case "fog": path="M5 13 H28 M34 13 H41 M10 21 H45 M3 29 H15 M21 29 H39 M8 37 H33"; break;
            case "storm": path="M22 4 H38 L26 20 H38 L12 45 L21 26 H10 Z";break;
            case "snow": path="M24 3 V45 M6 13 L42 35 M6 35 L42 13 M17 8 L24 14 L31 8 M17 40 L24 34 L31 40 M6 21 L15 18 L14 9 M34 39 L33 30 L42 27 M6 27 L15 30 L14 39 M34 9 L33 18 L42 21";break;
            case "rain": path="M10 30 A8 8 0 0 1 11 14 A12 12 0 0 1 34 16 A7 7 0 1 1 37 30 H35 M18 28 L13 39 M26 32 L21 43 M34 32 L29 43";break;
        }
        Canvas art=new Canvas {Width=48,Height=48};
        bool warm=glyph=="sun"||glyph=="storm";
        string tone=warm?gold:glyph=="moon"?(lightInkPalette?"#6243A5":"#C7BCFF"):glyph=="fog"?muted:blue;
        if(glyph=="partly"){
            art.Children.Add(new System.Windows.Shapes.Ellipse{Width=19,Height=19,Fill=Paint(gold),Margin=new Thickness(25,4,0,0)});
        }
        bool solid=glyph=="cloud"||glyph=="partly"||glyph=="moon"||warm;
        var fill=solid?new LinearGradientBrush(ColorOf(lightInkPalette?"#FFFFFF":"#F1F8FF"),ColorOf(tone),85):null;
        art.Children.Add(new System.Windows.Shapes.Path { Data=Geometry.Parse(path), Stroke=Paint(tone),Fill=fill,
            StrokeThickness=3,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round });
        Put(new Viewbox {Width=size,Height=size,Child=art},x,y);
    }
    void Draw(DateTime now) {
        if(dragging || disposedCopy)return;
        themeHour=now.Hour;
        if(opt.layout!=3){boardScroll=null;SyncWindows();}
        last=now.ToString("yyyyMMddHHmm");
        face=new Canvas();
        if(opt.layout!=3) BuildLayers();
        string clock=now.ToString(opt.military?"HH:mm":"h:mm",CultureInfo.InvariantCulture);
        string period=opt.military?"":now.ToString("tt",CultureInfo.InvariantCulture);
        string date=now.ToString("dddd, d MMMM yyyy",CultureInfo.InvariantCulture);
        string glyph, desc=Condition(out glyph);
        string temp=weather==null?"—":weather.temperature_2m.ToString("0")+"°C";
        bool stale=failed || (now-observed).TotalMinutes>45;
        string status=weather==null?(failed?"Retrying in 3 min":"Open-Meteo"):
            (stale?"Last data  ":"As of  ")+observed.ToString(observed.Date==now.Date?"HH:mm":"d MMM HH:mm",CultureInfo.InvariantCulture);
        string details=weather==null?"":String.Format("Feels like {0:0}°   ·   Humidity {1}%",weather.apparent_temperature,weather.relative_humidity_2m);
        face.ToolTip=opt.city.ToString()+"   ·   "+status+"   ·   Open-Meteo\n"+details+"\nDrag to move   ·   Right-click for options";
        if(opt.layout==3) {
            face.ToolTip=null;
            face.Width=1260; face.Height=900;
            Board();
            if(SeparateCenter || !HasCenter) return;
            if(CompactCenter(now))return;
            var location=Label(cityHeading,0,25,1260,42,25,accent,true,true);
            location.Cursor=Cursors.Hand;
            location.ToolTip=opt.city+" · Change city and Azan settings";
            location.MouseLeftButtonUp+=(s,e)=>LocationDialog();
            int group=face.Children.Count;
            if(Enabled("Clock")){
            if(!CustomTime(now,140,61,980,235)){
            Label(clock,140,44,Dotted&&!opt.military?820:980,283,230,ink,true,true);
            Label(period,Dotted?960:clock.Length==4?868:930,207,104,70,43,accent,true,true);}
            Label(date,25,315,1210,65,44,ink,false,true);
            }
            int mid=face.Children.Count;
            if(WantsWeather){
            WeatherIcon(glyph,310,405,42);
            Label(temp+"   "+desc+"     ·     "+details,363,395,680,58,26,muted,true);
            Rule(50,477,1160,1);
            Label("7-DAY FORECAST",60,496,450,38,21,accent,true);
            Label(status,966,496,240,38,20,muted,false,true);
            for(int i=0;i<7;i++){
                int x=56+i*164;
                DateTime d=now.Date.AddDays(i);
                int j=days==null?-1:Array.IndexOf(days.time,d.ToString("yyyy-MM-dd"));
                Label(i==0?"Today":d.ToString("ddd d"),x,543,164,42,25,i==0?accent:ink,true,true);
                if(j<0){Label("—",x,594,164,48,28,muted,false,true);continue;}
                string icon;
                string summary=Describe(days.weather_code[j],true,out icon);
                WeatherIcon(icon,x+58,594,48);
                face.Children[face.Children.Count-1].SetValue(ToolTipProperty,summary);
                Label(days.temperature_2m_max[j].ToString("0")+"°",x+8,651,74,42,29,ink,true,true);
                Label(days.temperature_2m_min[j].ToString("0")+"°",x+82,651,74,42,26,muted,false,true);
            }
            }
            int bottom=face.Children.Count;
            if(WantsPrayer){
            Rule(50,716,1160,1);
            var outer=face;
            face=new Canvas{Width=1200,Height=164};
            PrayerContent(now,1200,164);
            var prayerPanel=face;face=outer;
            Put(prayerPanel,30,722);
            }
            int height=(Enabled("Clock")?330:0)+(WantsWeather?310:0)+(WantsPrayer?180:0);
            int delta=(820-height)/2;
            for(int i=group;i<face.Children.Count;i++){
                var child=face.Children[i];
                int shift=delta-(i>=mid && !Enabled("Clock")?330:0)-(i>=bottom && !WantsWeather?310:0);
                Canvas.SetTop(child,Canvas.GetTop(child)+shift);
            }
        } else if(opt.layout==0) {
            Label(cityHeading,28,19,200,26,14,accent,true);
            if(!CustomTime(now,22,51,318,104)){
            Label(clock,22,40,opt.military?320:275,125,106,ink,true);
            Label(period,Dotted?298:clock.Length==4?226:304,109,44,34,21,accent,true);}
            Label(date,29,167,325,39,22,muted);
            Rule(367,27,1,178);
            WeatherIcon(glyph,438,25,42);
            Label(temp,375,70,183,57,44,ink,true,true);
            Label(desc,375,128,183,29,18,ink,false,true);
            Label(status,375,170,183,30,14,muted,false,true);
        } else if(opt.layout==1) {
            Label(cityHeading,0,20,348,30,14,accent,true,true);
            if(!CustomTime(now,18,52,312,105,false))Label(clock,18,43,312,125,111,ink,true,true);
            Label(period==""?date:period+"   ·   "+date,15,165,318,33,18,muted,false,true);
            Rule(26,220,296,1);
            WeatherIcon(glyph,41,250,56);
            Label(temp,123,232,195,58,44,ink,true);
            Label(desc,125,288,200,26,18,ink);
            Label(details,12,326,324,25,16,accent,false,true);
            Label(status,15,357,318,22,14,muted,false,true);
        } else {
            if(!CustomTime(now,17,13,210,68)){
            Label(clock,17,5,opt.military?208:168,83,68,ink,true);
            Label(period,Dotted?186:clock.Length==4?150:192,47,33,25,16,accent,true);}
            Label(now.ToString("ddd, d MMM yyyy",CultureInfo.InvariantCulture),22,86,212,31,18,muted);
            Rule(243,20,1,96);
            Label(cityName,266,12,140,22,13,accent,true);
            WeatherIcon(glyph,266,45,32);
            Label(temp,307,34,120,52,34,ink,true);
            Label(stale && weather!=null?status:desc,266,86,161,29,16,muted);
        }
    }
    void Preview(string path) {
        Parse("{\"current\":{\"temperature_2m\":10.4,\"apparent_temperature\":9.7,\"relative_humidity_2m\":85,\"is_day\":0,\"weather_code\":3,\"time\":\"2026-12-16T02:45\"}}");
        for(int i=0;i<7;i++){
            opt.layout=i%3; opt.light=opt.military=i>=3;
            weather.weather_code=new int[]{3,0,61,95,2,45,0}[i];
            weather.is_day=i>=3?1:0;
            Width=widths[opt.layout]; Height=heights[opt.layout]; opt.cardOpacity=1;
            if(i==6) {
                opt.layout=3; opt.military=opt.light=false; Width=1680; Height=945;
                // Release previews must never include account, activity, or mail data.
                var now=Now;
                SampleTokens();
                observed=codexAt=claudeAt=now.AddMinutes(-3);
                long epoch=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                codex=new[]{new Usage{label="7d",used=32,reset=epoch+223200}};
                claude=new[]{new Usage{label="5h",used=46,reset=epoch+7200},new Usage{label="7d",used=25,reset=epoch+356400}};
                grok=new DesktopReport{At=observed,Percent=18,Reset=now.AddDays(3),Expires=now.AddDays(1)};
                today=new Activity{active=10980,apps=new[]{1800,900,300},focus=3};
                days=new Forecast{time=new string[7],weather_code=new[]{0,1,2,3,61,2,0},
                    temperature_2m_max=new double[]{20,21,22,19,18,20,21},temperature_2m_min=new double[]{10,11,11,9,8,10,11}};
                for(int j=0;j<7;j++) days.time[j]=now.AddDays(j).ToString("yyyy-MM-dd");
                prayerDay=now.Date;
                times=Array.ConvertAll(new[]{330,720,925,1020,1110},m=>prayerDay.AddMinutes(m));
            }
            Draw(i==6?Now:observed.AddMinutes(11));
            FrameworkElement b=(FrameworkElement)Content;
            b.Measure(new Size(Width,Height)); b.Arrange(new Rect(0,0,Width,Height)); b.UpdateLayout();
            RenderTargetBitmap bmp=new RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
            bmp.Render(b);
            PngBitmapEncoder png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create(Path.Combine(path,"Lahore"+i+".png"))) png.Save(f);
        }
    }
    [STAThread] static void Main(string[] args) {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
#if !STORE
        if(args.Length==2 && args[0]=="--complete-update"){CompleteUpdate(args[1]);return;}
        if(args.Length==2 && args[0]=="--check"){
            var test=new Clock(true);
            test.Player();
            var check=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
            check.Tick+=(s,e)=>{
                File.WriteAllText(args[1],json.Serialize(new {manager=test.media!=null,spotify=test.connected,playing=test.playing}));
                System.Windows.Threading.Dispatcher.ExitAllFrames();
            };
            check.Start(); System.Windows.Threading.Dispatcher.Run(); return;
        }
        if(args.Length==2 && args[0]=="--preview"){new Clock(true).Preview(args[1]);return;}
#endif
        bool first;
        using(var mutex=new System.Threading.Mutex(true,"Local\\MSRLahoreClock",out first)){
            if(first){
                var app=new Application();
                var clock=new Clock(false);
                app.MainWindow=clock;
                if(!File.Exists(settings)){
                    clock.tray.Visible=false;
                    clock.opt.hidden=new[]{"Activity","Outlook","Codex","Claude","Grok"};
                    if(!clock.EditLocation(true)){clock.Close();return;}
                    clock.tray.Visible=true;
                }
                clock.BeginStartup();
#if !STORE
                if(args.Length==2 && args[0]=="--updated") CleanPrevious(args[1]);
#endif
                app.Run();
            }
        }
    }
}
