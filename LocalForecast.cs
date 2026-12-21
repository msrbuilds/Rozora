using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

partial class Clock {
    public class HourResponse {
        public HourData hourly {get;set;}
    }
    public class HourData {
        public long[] time {get;set;}
        public double?[] temperature_2m {get;set;}
        public double?[] precipitation_probability {get;set;}
        public double?[] us_aqi {get;set;}
        public double?[] pm2_5 {get;set;}
    }
    class LocalSeries {
        public HourData data;
        public DateTime due,updated;
        public bool loading,failed;
    }
    readonly Dictionary<Card,LocalSeries> forecasts=new Dictionary<Card,LocalSeries>();
    static long UnixHour(){return DateTimeOffset.UtcNow.ToUnixTimeSeconds()/3600*3600;}
    string HoursUrl(bool air){
        return (air?"https://air-quality-api.open-meteo.com/v1/air-quality?":"https://api.open-meteo.com/v1/forecast?")+
            Coordinates+"&timeformat=unixtime&past_days=1&forecast_days=3&hourly="+
            (air?"us_aqi,pm2_5":"temperature_2m,precipitation_probability");
    }
    static HourData ParseHours(string data,bool air,long hour){
        var reply=json.Deserialize<HourResponse>(data);
        var h=reply==null?null:reply.hourly;
        if(h==null||h.time==null)throw new InvalidDataException();
        int start=Array.IndexOf(h.time,hour);
        var a=air?h.us_aqi:h.temperature_2m;
        var b=air?h.pm2_5:h.precipitation_probability;
        if(a==null||b==null||start<0||start+24>h.time.Length||a.Length!=h.time.Length||b.Length!=a.Length||
            !a.Skip(start).Take(24).Any(v=>v.HasValue))throw new InvalidDataException();
        for(int n=0;n<h.time.Length;n++)if(h.time[n]!=hour+(n-start)*3600L)throw new InvalidDataException();
        return h;
    }
    async void LoadForecast(Card c,bool force=false){
        LocalSeries series;
        if(!forecasts.TryGetValue(c,out series))forecasts[c]=series=new LocalSeries();
        if(series.loading || !force && DateTime.UtcNow<series.due)return;
        series.loading=true;
        int version=locationVersion;
        bool air=c==Card.AirQuality;
        try{
            var text=await client.GetStringAsync(HoursUrl(air));
            series.data=ParseHours(text,air,UnixHour());
            series.updated=DateTime.UtcNow;
            series.failed=false;
        }catch(Exception){series.failed=true;}
        finally{series.loading=false;series.due=DateTime.UtcNow.AddMinutes(series.failed?5:15);}
        if(!disposedCopy&&version==locationVersion)UpdateCard(c);
    }
    void SampleForecasts(){
        foreach(var c in new[]{Card.AirQuality,Card.Hourly}){
            var d=new HourData{time=Enumerable.Range(-6,30).Select(i=>UnixHour()+3600*i).ToArray()};
            d.temperature_2m=d.us_aqi=Enumerable.Range(0,30).Select(i=>(double?)Math.Round((c==Card.Hourly?23:94)+6*Math.Sin(i*.4))).ToArray();
            d.pm2_5=d.precipitation_probability=Enumerable.Repeat((double?)32,30).ToArray();
            forecasts[c]=new LocalSeries{data=d,updated=DateTime.UtcNow};
        }
    }
    static string ValueOrDash(double? n,string unit,string fmt="0"){return n.HasValue?n.Value.ToString(fmt)+unit:"—";}
    string HourLabel(long unix){
        return TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(unix),copyZone??zone).ToString("ddd HH:mm");
    }
    static string ReadingAt(HourData h,bool air,int i){
        return air?"US AQI "+ValueOrDash(h.us_aqi[i],"")+"   ·   PM2.5 "+ValueOrDash(h.pm2_5[i]," µg/m³","0.#"):
            ValueOrDash(h.temperature_2m[i]," °C","0.#")+"   ·   Precipitation "+ValueOrDash(h.precipitation_probability[i],"%");
    }
    void LocalForecast(Card c){
        bool air=c==Card.AirQuality;
        string credit=air?"CAMS ENSEMBLE / Open-Meteo":"Open-Meteo";
        LocalSeries s;
        forecasts.TryGetValue(c,out s);
        var h=s==null?null:s.data;
        int first=h==null?-1:Array.IndexOf(h.time,UnixHour());
        if(first<0){
            Line(cityName,0,accent);
            Line(s!=null && s.failed?"No data · retrying in 5 minutes":"Loading local forecast…",1,muted,23);
            Line(credit,2,muted,19);
        }else{
            var series=air?h.us_aqi:h.temperature_2m;
            Line(ReadingAt(h,air,first),0,ink,25);
            string stamp=TimeZoneInfo.ConvertTimeFromUtc(s.updated,copyZone??zone).ToString("HH:mm");
            Line((s.failed?"Stale · ":"")+stamp+" · "+cityName+" · "+credit,1,muted,18);
            int begin=air?Math.Max(0,first-6):first;
            var values=series.Skip(begin).Take(24).ToArray();
            double lo=values.Min()??0,hi=values.Max()??0;
            for(int i=0;i<values.Length;i++){
                double height=values[i].HasValue?10+42*(values[i].Value-lo)/Math.Max(1,hi-lo):2;
                int index=begin+i;
                Box(30+i*21,242-height,16,height,index==first?accent:index<first?muted:blue,4);
                ((Border)face.Children[face.Children.Count-1]).ToolTip=HourLabel(h.time[index])+"  ·  "+ReadingAt(h,air,index);
            }
        }
        var buttons=new List<object>();
        if(first>=0){
            int start=first;
            buttons.Add("24 hours");buttons.Add((Action)(()=>{
                StackPanel content;var dialog=ToolWindow(c,out content);
                content.Children.Add(Note(cityName+"  ·  "+credit+(s.failed?"  ·  Stale forecast":"")));
                for(int i=air?Math.Max(0,start-6):start;i<Math.Min(h.time.Length,start+24);i++){
                    if(i==start)content.Children.Add(CopyText("Current hour and forecast",16,"#006D64",true));
                    content.Children.Add(Note(HourLabel(h.time[i])+"    "+ReadingAt(h,air,i)));
                }
                dialog.ShowDialog();
            }));
        }
        buttons.Add(host==null?"Main city":"City");buttons.Add((Action)LocationDialog);
        buttons.Add("Refresh");buttons.Add((Action)(()=>LoadForecast(c,true)));
        Controls(buttons.ToArray());
    }
    static void ForecastLayout(Grid[] rows,Border[] bars,double x,double y,double width,double height){
        double info=Math.Min(height*.62,112);
        TypeRow(rows[0],x,y,width,info*.58,32,TextAlignment.Left);
        TypeRow(rows[1],x,y+info*.58,width,info*.42,22,TextAlignment.Left);
        foreach(var b in bars){
            double bh=b.Height/52*(height-info)*.88;
            Place(b,x+(Canvas.GetLeft(b)-30)*width/504,y+height-bh,width/32,bh);
        }
    }
}
