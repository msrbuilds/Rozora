using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Globalization;

partial class Clock {
    double FreeHeight {get{return Width>0&&Height>0?Math.Max(780,2520*Height/Width):1418;}}
    void DrawSeparateCards(DateTime now,System.Collections.Generic.Dictionary<Card,Rect> slots){
        foreach(var c in new[]{Card.Clock,Card.Weather,Card.Azan}){
            if(!Enabled(c.ToString()))continue;
            double ratio=slots[c].Width/slots[c].Height*workHeight/(FreeHeight-179);
            Widget(c,()=>{
                if(c==Card.Clock){
                    bool narrow=ratio<1.9;
                    int width=narrow?680:1260;
                    Surface(0,0,width,400,Paint(panelColor));
                    var city=Label(cityHeading,24,16,width-48,48,narrow?30:25,accent,true,true);
                    city.Cursor=Cursors.Hand;
                    city.MouseLeftButtonUp+=(s,e)=>LocationDialog();
                    var time=now.ToString(opt.military?"HH:mm":"h:mm",CultureInfo.InvariantCulture);
                    int extra=opt.military?0:narrow?84:135;
                    Label(time,14,65,width-28-extra,245,narrow?170:230,ink,true,true);
                    if(!opt.military)Label(now.ToString("tt",CultureInfo.InvariantCulture),narrow?565:938,193,100,78,42,accent,true,true);
                    Label(now.ToString("dddd, d MMMM yyyy",CultureInfo.InvariantCulture),24,308,width-48,66,narrow?32:44,ink,false,true);
                }else if(c==Card.Weather)ForecastCard(now,ratio);
                else PrayerCard(now,ratio);
            });
        }
    }
    void ForecastCard(DateTime now,double ratio){
        int cols=ratio<1.1?3:ratio<2.55?4:7;
        int width=cols*164+100;
        Surface(0,0,width,cols==7?320:cols==4?498:674,Paint(panelColor));
        string glyph;
        string condition=Condition(out glyph);
        WeatherIcon(glyph,34,21,48);
        string temp=weather==null?"":weather.temperature_2m.ToString("0")+"°C   ";
        var current=Label(temp+condition,98,19,cols==7?520:width-126,53,34,ink,true);
        if(weather!=null)current.ToolTip="Feels like "+weather.apparent_temperature.ToString("0")+"°C  ·  Humidity "+weather.relative_humidity_2m.ToString("0")+"%";
        if(cols==7 && weather!=null)Label(current.ToolTip.ToString(),640,19,width-672,53,25,muted,false,true);
        Rule(32,86,width-64,1);
        Label("7-DAY FORECAST",38,96,224,36,21,accent,true);
        Label(weather==null?cityName:(failed?"Last data  ":"As of  ")+observed.ToString("HH:mm"),width-275,96,244,36,21,muted,false,true);
        for(int i=0;i<7;i++){
            int x=50+i%cols*164,y=140+i/cols*176;
            DateTime d=now.Date.AddDays(i);
            int j=days==null?-1:Array.IndexOf(days.time,d.ToString("yyyy-MM-dd"));
            Label(i==0?"Today":d.ToString("ddd d"),x,y,164,42,25,i==0?accent:ink,true,true);
            if(j<0){Label("—",x,y+50,164,48,28,muted,false,true);continue;}
            string symbol;
            string summary=Describe(days.weather_code[j],true,out symbol);
            WeatherIcon(symbol,x+58,y+47,48);
            face.Children[face.Children.Count-1].SetValue(ToolTipProperty,summary);
            Label(days.temperature_2m_max[j].ToString("0")+"°",x+8,y+104,74,42,29,ink,true,true);
            Label(days.temperature_2m_min[j].ToString("0")+"°",x+82,y+104,74,42,26,muted,false,true);
        }
    }
    void PrayerCard(DateTime now,double ratio){
        // Match the slot before placing labels so short banners use their full width.
        int width=Math.Max(556,(int)Math.Round(180*ratio));
        int height=Math.Min(640,(int)Math.Round(width/ratio));
        Surface(0,0,width,height,Paint(panelColor));
        PrayerContent(now,width,height);
    }
    void PrayerContent(DateTime now,int width,int height){
        bool list=height>=344;
        double pad=Math.Min(26,width*.025),head=Math.Min(60,height*.29);
        double usable=width-2*pad;
        Label("AZAN TIMES",pad,2,usable*.42,head,25,accent,true);
        var method=Label(MethodLabel,width-pad-usable*.56,2,usable*.56,head,23,muted);
        ((Viewbox)method.Children[0]).HorizontalAlignment=HorizontalAlignment.Right;
        if(prayerDay!=now.Date){
            Label(requesting?"Updating prayer times…":"Prayer times unavailable",pad,head,usable,height-head,28,muted,false,true);
            return;
        }
        int upcoming=Array.FindIndex(times,t=>t>now);
        double cell=usable/(list?1:prayers.Length);
        double row=(height-head-Math.Min(12,height*.06))/(list?prayers.Length:1);
        for(int i=0;i<prayers.Length;i++){
            double x=pad+(list?0:i*cell),y=head+(list?i*row:0);
            bool active=i==upcoming;
            if(active)Put(new Border{Width=cell-6,Height=row-2,Background=Paint(accent),Opacity=.14,CornerRadius=new CornerRadius(14)},x+3,y);
            Label(prayers[i],x,y,list?cell*.46:cell,list?row:row*.45,list?31:25,active?accent:muted,true,true);
            string time=times[i].ToString(opt.military?"HH:mm":"h:mm tt",CultureInfo.InvariantCulture);
            Label(time,list?x+cell*.46:x+4,list?y:y+row*.42,list?cell*.54:cell-8,list?row:row*.53,list?34:32,active?accent:ink,true,true);
        }
    }
    static void CompactFocus(Canvas widget,double aspect){
        // Keep the timer and the button row on the same centerline at every aspect ratio.
        double w=widget.Width=Limit(218*aspect,324,448);
        double h=widget.Height=Limit(w/aspect,174,306);
        double font=Limit(w/25,15,18);
        double gap=8,buttonHeight=36;
        double side=Limit(w*.24,76,112),mode=Limit(w*.35,128,158);
        double left=(w-2*side-mode-2*gap)/2;
        var buttons=widget.Children.OfType<Button>().ToArray();
        for(int i=0;i<buttons.Length;i++){
            var b=buttons[i];
            b.Width=i==2?mode:side;
            b.Height=buttonHeight;
            b.FontSize=font;
            b.Padding=new Thickness(0);
            SetActionTemplate(b);
            Canvas.SetLeft(b,left+i*(side+gap));
            Canvas.SetTop(b,h*.91-buttonHeight);
        }
        var rows=widget.Children.OfType<Grid>().ToArray();
        double[] centers={.14,.39,.61};
        double[] sizes={font*.91,Limit(h*.26,45,62),font};
        for(int i=0;i<rows.Length;i++){
            var row=rows[i];
            var text=(TextBlock)row.Children[0];
            text.TextAlignment=TextAlignment.Center;
            text.FontSize=sizes[i];
            row.Width=w;row.Height=sizes[i]*1.4;
            Canvas.SetLeft(row,0);
            Canvas.SetTop(row,h*centers[i]-row.Height/2);
        }
    }
    void AdaptWidget(Card card,Canvas widget,double aspect){
        if(card==Card.Focus && aspect<3.2){
            CompactFocus(widget,aspect);
            return;
        }
        // Keep typography and icons proportional. Reflow rows and stretch meters into extra space.
        double w=widget.Width,h=widget.Height;
        double dy=Math.Min(h*.65,Math.Max(0,w/aspect-h));
        double dx=Math.Min(w*.55,Math.Max(0,h*aspect-w));
        foreach(FrameworkElement e in widget.Children){
            double x=Canvas.GetLeft(e),y=Canvas.GetTop(e);
            if(double.IsNaN(e.Width)||double.IsNaN(e.Height))continue;
            if(dx>0 && e is Border && e.Height<=12){
                if(e.Height==12)e.Width*=1+dx/(w-64);
                else e.Width+=dx;
            }else if(dx>0){
                double anchor=(x+e.Width/2)/w;
                if(card==Card.Clock || card==Card.Weather || card==Card.Azan)anchor=.5;
                Canvas.SetLeft(e,x+dx*anchor);
            }
            if(dy>0)Canvas.SetTop(e,y+dy*(y+e.Height/2)/h);
        }
        widget.Width+=dx;widget.Height+=dy;
    }
}
