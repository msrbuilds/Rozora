using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Clock {
    public class City {
        public string name {get;set;}
        public string country {get;set;}
        public string admin1 {get;set;}
        public string timezone {get;set;}
        public double latitude {get;set;}
        public double longitude {get;set;}
        public override string ToString(){
            return String.Join(", ",new[]{name,admin1,country}.Where(s=>!String.IsNullOrWhiteSpace(s)).Distinct());
        }
    }
    public class CityResults { public City[] results {get;set;} }
    static City Lahore(){
        return new City{name="Lahore",admin1="Punjab",country="Pakistan",timezone="Asia/Karachi",
            latitude=31.5204,longitude=74.3587};
    }
    static readonly string[] methods={"Karachi","ISNA","Muslim World League","Umm Al-Qura, Makkah",
        "Egyptian General Authority","Gulf Region","Kuwait","Qatar","Singapore","France","Turkey (experimental)",
        "Russia","Moonsighting Committee","Dubai (experimental)","Malaysia (JAKIM)","Tunisia","Algeria",
        "Indonesia","Morocco","Lisbon","Jordan","Shia Ithna-Ashari, Qum","University of Tehran"};
    static readonly int[] methodIds={1,2,3,4,5,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,0,7};
    int locationVersion;
    string cityName {get{return opt.city.name.ToUpperInvariant();}}
    string cityHeading {get{return cityName+"   /   "+ZoneLabel(Now);}}
    string ZoneLabel(DateTime local){
        var offset=(copyZone??zone).GetUtcOffset(local);
        return "UTC"+(offset<TimeSpan.Zero?"−":"+")+offset.Duration().ToString(@"hh\:mm");
    }
    string MethodLabel {get{return methods[Array.IndexOf(methodIds,opt.method)]+"   ·   "+(opt.school==1?"Hanafi":"Standard");}}
    string Coordinates {get{return String.Format(CultureInfo.InvariantCulture,"latitude={0:0.######}&longitude={1:0.######}",opt.city.latitude,opt.city.longitude);}}
    string Endpoint {get{return "https://api.open-meteo.com/v1/forecast?"+Coordinates+
        "&timezone="+Uri.EscapeDataString(opt.city.timezone)+"&current=temperature_2m,weather_code,is_day,apparent_temperature,relative_humidity_2m&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset&forecast_days=7";}}
    string PrayerUrl(DateTime date){
        return "https://api.aladhan.com/v1/timings/"+date.ToString("dd-MM-yyyy")+"?"+Coordinates+
            "&method="+opt.method+"&school="+opt.school+"&timezonestring="+Uri.EscapeDataString(opt.city.timezone);
    }
    string CityKey {get{return String.Format(CultureInfo.InvariantCulture,"{0:F6}_{1:F6}_",opt.city.latitude,opt.city.longitude)+
        Uri.EscapeDataString(opt.city.timezone);}}
    string cache {get{return Path.Combine(folder,"weather-"+CityKey+".json");}}
    string prayerCache {get{return Path.Combine(folder,"prayers-"+CityKey+"-"+opt.method+"-"+opt.school+".json");}}

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("icu.dll",CharSet=CharSet.Unicode,ExactSpelling=true,CallingConvention=CallingConvention.Cdecl)]
    static extern int ucal_getWindowsTimeZoneID(string id,int len,StringBuilder result,int capacity,ref int status);
    static TimeZoneInfo ResolveZone(string id){
        if(String.IsNullOrWhiteSpace(id)) throw new TimeZoneNotFoundException();
        if(id=="Asia/Karachi") return TimeZoneInfo.FindSystemTimeZoneById("Pakistan Standard Time");
        var result=new StringBuilder(160);
        int status=0;
        int len=ucal_getWindowsTimeZoneID(id,id.Length,result,result.Capacity,ref status);
        if(status>0 || len<=0 || len>=result.Capacity) throw new TimeZoneNotFoundException();
        return TimeZoneInfo.FindSystemTimeZoneById(result.ToString());
    }
    static bool ValidCity(City c){
        return c!=null && !String.IsNullOrWhiteSpace(c.name) && !String.IsNullOrWhiteSpace(c.timezone)
            && Math.Abs(c.latitude)<=90 && Math.Abs(c.longitude)<=180;
    }
    static async Task<City[]> FindCities(string query){
        string url="https://geocoding-api.open-meteo.com/v1/search?name="+Uri.EscapeDataString(query.Trim())+
            "&count=20&language=en&format=json";
        string body=await client.GetStringAsync(url);
        return (json.Deserialize<CityResults>(body).results??new City[0]).Where(ValidCity).ToArray();
    }
    void SetZone(TimeZoneInfo value){if(host==null)zone=value;else copyZone=value;}
    void RestoreLocation(){
        if(!ValidCity(opt.city)) opt.city=Lahore();
        try{SetZone(ResolveZone(opt.city.timezone));}
        catch(Exception){opt.city=Lahore();SetZone(ResolveZone(opt.city.timezone));}
        if(Array.IndexOf(methodIds,opt.method)<0) opt.method=1;
        if(opt.school!=0 && opt.school!=1) opt.school=1;
        try{LoadPrayers(File.ReadAllText(prayerCache),Now.Date);}catch(Exception){}
        try{Parse(File.ReadAllText(cache));}catch(Exception){}
    }
    void ApplyCity(City city,int method,int school){
        var target=ResolveZone(city.timezone);
        locationVersion++;
        forecasts.Clear();
        opt.city=city;opt.method=method;opt.school=school;
        SetZone(target);
        ResetCalendarTimes();
        Save();
        weather=null; days=null; times=null; dawn=nextDawnCheck=DateTime.MinValue;
        observed=next=retry=prayerDay=DateTime.MinValue;
        busy=failed=requesting=false;
        RestoreLocation();
        codexAt=claudeAt=DateTime.MinValue;
        desktopClaude=grok=null;
        codex=claude=new Usage[0];
        if(!boardStarted){if(host!=null)Draw(Now);return;}
        CheckLimits();
        var now=Now;
        if(NeedsSchedule) FetchPrayers(now.Date);
        if(WantsWeather) Refresh();
        Draw(now);
    }

    void LocationDialog(){if(EditLocation(false)) RefreshSettings();}
    bool EditLocation(bool setup){
        var dialog=new Window {Title="Rozora  ·  Location",Width=536,Height=600,
            MinWidth=440,MinHeight=480,MaxHeight=SystemParameters.WorkArea.Height,
            WindowStartupLocation=IsVisible?WindowStartupLocation.CenterOwner:WindowStartupLocation.CenterScreen,
            ShowInTaskbar=false,Background=Paint("#F3F7FB"),Foreground=Paint("#142335"),FontSize=15,
            Icon=this.Icon,Topmost=this.Topmost};
        if(settingsWindow!=null) dialog.Owner=settingsWindow;
        else if(IsVisible) dialog.Owner=this;
        var stack=new StackPanel {Margin=new Thickness(26,20,26,20)};
        dialog.Content=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var title=new TextBlock{Text="City and prayer settings",FontSize=24,FontWeight=FontWeights.SemiBold};
        stack.Children.Add(title);
        Action<string> heading=text=>stack.Children.Add(new TextBlock{Text=text,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,14,0,6)});
        heading("City for the clock, forecast and Azan times");
        var row=new DockPanel();
        var search=new Button{Content="Search",Width=94,Margin=new Thickness(8,0,0,0),IsDefault=true};
        var query=new TextBox{Text=opt.city.name,Padding=new Thickness(7),MaxLength=100};
        DockPanel.SetDock(search,Dock.Right);row.Children.Add(search);row.Children.Add(query);
        stack.Children.Add(row);
        var list=new ListBox{Height=132,Margin=new Thickness(0,9,0,0),Padding=new Thickness(4)};
        stack.Children.Add(list);
        var info=new TextBlock{TextWrapping=TextWrapping.Wrap,MinHeight=28,Margin=new Thickness(0,6,0,0),Foreground=Paint("#11665F")};
        stack.Children.Add(info);
        heading("Calculation method");
        var method=new ComboBox{ItemsSource=methods,SelectedIndex=Array.IndexOf(methodIds,opt.method),Padding=new Thickness(6)};
        stack.Children.Add(method);
        heading("Asr calculation");
        var asr=new ComboBox{ItemsSource=new[]{"Standard (Shafi, Maliki, Hanbali)","Hanafi"},SelectedIndex=opt.school,Padding=new Thickness(6)};
        stack.Children.Add(asr);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,21,0,0)};
        var cancel=new Button{Content="Cancel",IsCancel=true,Width=88,Height=36};
        var save=new Button{Content="Apply location",Width=150,Height=36,Margin=new Thickness(10,0,0,0),Background=Paint("#09665B"),Foreground=Brushes.White};
        actions.Children.Add(cancel);actions.Children.Add(save);stack.Children.Add(actions);
        System.Windows.Automation.AutomationProperties.SetName(query,"City");
        System.Windows.Automation.AutomationProperties.SetName(list,"Matching cities");
        System.Windows.Automation.AutomationProperties.SetName(method,"Calculation method");
        System.Windows.Automation.AutomationProperties.SetName(asr,"Asr calculation");
        list.SelectionChanged+=(s,e)=>{
            var city=list.SelectedItem as City;
            save.IsEnabled=false;
            if(city==null) return;
            try{
                var local=TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,ResolveZone(city.timezone));
                info.Text=city.timezone+"    ·    "+local.ToString("ddd d MMM, HH:mm");
                save.IsEnabled=true;
            }catch(Exception){info.Text="Windows could not resolve this time zone. Choose another city.";}
        };
        list.ItemsSource=new[]{opt.city};list.SelectedIndex=0;
        query.TextChanged+=(s,e)=>{list.ItemsSource=null;info.Text="Search and choose a city to apply changes.";};
        search.Click+=async(s,e)=>{
            if(query.Text.Trim().Length<2){info.Text="Enter at least two characters.";return;}
            query.IsEnabled=search.IsEnabled=false;
            list.ItemsSource=null;save.IsEnabled=false;
            info.Text="Searching Open-Meteo…";
            try{
                var matches=await FindCities(query.Text);
                list.ItemsSource=matches;
                if(matches.Length==0) info.Text="No matching cities. Try another spelling.";
                else if(matches.Length==1) list.SelectedIndex=0;
                else info.Text="Select a city from the results above.";
            }catch(Exception){info.Text="Search failed. Check your connection and try again.";}
            finally{query.IsEnabled=search.IsEnabled=true;}
        };
        if(setup) SetupPages(dialog,stack,actions,save,search);
        else save.Click+=(s,e)=>{if(list.SelectedItem!=null) dialog.DialogResult=true;};
        dialog.Loaded+=(s,e)=>{query.Focus();query.SelectAll();};
        #if VERIFY
        if(setup) ExerciseWizard(dialog);
        #endif
        if(dialog.ShowDialog()!=true) return false;
        ApplyCity((City)list.SelectedItem,methodIds[method.SelectedIndex],asr.SelectedIndex);
        return true;
    }
}
