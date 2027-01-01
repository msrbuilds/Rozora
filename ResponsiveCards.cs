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
                    if(!CustomTime(now,20,76,width-40,216)){
                    Label(time,14,65,width-28-extra,245,narrow?170:230,ink,true,true);
                    if(!opt.military)Label(now.ToString("tt",CultureInfo.InvariantCulture),narrow?565:938,193,100,78,42,accent,true,true);}
                    Label(now.ToString("dddd, d MMMM yyyy",CultureInfo.InvariantCulture),24,308,width-48,66,narrow?32:44,ink,false,true);
                }else if(c==Card.Weather)ForecastCard(now,ratio);
                else PrayerCard(now,ratio);
            });
        }
    }
    void ForecastCard(DateTime now,double ratio){
        int width=Math.Max(556,(int)Math.Round(224*ratio));
        int height=Math.Min(640,(int)Math.Round(width/ratio));
        Surface(0,0,width,height,Paint(panelColor));
        ForecastContent(now,width,height);
    }
    void PrayerCard(DateTime now,double ratio){
        // Match the slot before placing labels so short banners use their full width.
        int width=Math.Max(556,(int)Math.Round(180*ratio));
        int height=Math.Min(640,(int)Math.Round(width/ratio));
        Surface(0,0,width,height,Paint(panelColor));
        PrayerContent(now,width,height);
    }
    void PrayerContent(DateTime now,int width,int height){
        face.FlowDirection=FaithFlow;
        bool list=height>=344;
        double pad=Math.Min(26,width*.03);
        double usable=width-2*pad;
        int upcoming=prayerDay==now.Date?Array.FindIndex(times,t=>t>now):-1;
        bool banner=width>=820;
        double edge=Math.Min(20,VerticalInset(height));
        double headingHeight=Math.Min(42,height*.23);
        double head=edge+headingHeight+Math.Min(14,height*.065);
        var title=Txt(Tr("Azan times","مواقيت الصلاة","نماز کے اوقات"),(int)pad,(int)edge,202,(int)headingHeight,25,ink,true);
        if(Faith.language!=0)title.FontFamily=ReadingFont(title.Text);
        HeaderIcon((Grid)title.Parent,Card.Azan,accent);
        FitUrduTitle((Grid)title.Parent);
        double methodWidth=usable*(banner||list?.48:.34);
        var method=Label(MethodLabel,width-pad-methodWidth,edge,methodWidth,headingHeight,21,muted);
        ((Viewbox)method.Children[0]).HorizontalAlignment=HorizontalAlignment.Right;
        if(prayerDay!=now.Date){
            Label(requesting?Tr("Updating prayer times…","تحديث المواقيت…","اوقات کی تازہ کاری…"):Tr("Prayer times unavailable","المواقيت غير متاحة","اوقات دستیاب نہیں"),pad,head,usable,height-head-edge,28,muted,false,true);
            return;
        }
        if(upcoming>=0){
            int minutes=(int)Math.Ceiling((times[upcoming]-now).TotalMinutes);
            string next=NextPrayerLabel(upcoming,minutes);
            title.ToolTip=next;
            if(banner)Label(next,pad+212,edge,usable*.48-212,headingHeight,22,accent,true);
            else if(list){
                Label(next,pad+6,head,usable,34,23,accent,true);
                head+=40;
            }else Label(next,pad+193,edge,usable-methodWidth-201,headingHeight,20,accent,true,true);
        }
        double cell=usable/(list?1:prayers.Length);
        double row=(height-head-edge)/(list?prayers.Length:1);
        for(int i=0;i<prayers.Length;i++){
            double x=pad+(list?0:i*cell),y=head+(list?i*row:0);
            bool active=i==upcoming;
            if(active){
                Put(new Border{Width=cell-6,Height=row-2,Background=Paint(accent),Opacity=.125,CornerRadius=new CornerRadius(15)},x+3,y);
                if(!list)Put(new Border{Width=cell*.24,Height=4,CornerRadius=new CornerRadius(2),Background=Paint(accent)},x+cell*.38,y+row-10);
            }else if(!list && i>0 && i-1!=upcoming)Rule((int)x,(int)(y+row*.2),1,(int)(row*.6));
            string time=times[i].ToString(opt.military?"HH:mm":"h:mm tt",CultureInfo.InvariantCulture);
            if(list){
                Label(PrayerName(i),x+22,y,cell*.45,row,27,active?accent:muted,true);
                var value=Label(time,x+cell*.46,y,cell*.54-22,row,31,active?accent:ink,true);
                ((Viewbox)value.Children[0]).HorizontalAlignment=HorizontalAlignment.Right;
                continue;
            }
            bool narrow=!opt.military && cell<135;
            Label(PrayerName(i),x,y+row*.025,cell,row*(narrow?.32:.38),banner?22:24,active?accent:muted,true,true);
            var stamp=Label(times[i].ToString(opt.military?"HH:mm":"h:mm",CultureInfo.InvariantCulture),x+5,y+row*.34,cell-10,row*(narrow?.35:.55),banner?37:32,active?accent:ink,true,true);
            stamp.ToolTip=time;
            if(narrow)Label(times[i].ToString("tt",CultureInfo.InvariantCulture),x,y+row*.68,cell,row*.22,19,active?accent:muted,false,true);
            else if(!opt.military)CardText(stamp).Inlines.Add(new System.Windows.Documents.Run(" "+times[i].ToString("tt",CultureInfo.InvariantCulture)){FontSize=21,Foreground=Paint(active?accent:muted)});
        }
    }
    static void CompactFocus(Canvas widget,double aspect){
        double w=widget.Width=Math.Max(556,224*aspect);
        double h=widget.Height=Limit(w/aspect,224,640);
        var rows=widget.Children.OfType<Grid>().ToArray();
        var controls=widget.Children.OfType<Button>().ToArray();
        double side=Limit(h*.18,44,52),pad=VerticalInset(h);
        Toolbar(controls,w-24,pad,side,CardText(rows[0]).Foreground);
        TypeRow(rows[0],24,pad,w-48-controls.Length*(side+8),side,25,TextAlignment.Left);
        double top=pad+side,space=h-top-pad;
        TypeRow(rows[1],16,top,w-32,space*.72,Math.Min(152,space*.52));
        TypeRow(rows[2],16,top+space*.72,w-32,space*.28,28);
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
