using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Forms=System.Windows.Forms;

partial class Clock {
    public class FaithOptions {
        public int language,offset,mask,lead;
        public string audio;
    }
    FaithOptions Faith {get{return host==null?(opt.faith??(opt.faith=new FaithOptions())):host.Faith;}}
    bool FaithRtl {get{return Faith.language==1||Faith.language==2;}}
    FlowDirection FaithFlow {get{return FaithRtl?FlowDirection.RightToLeft:FlowDirection.LeftToRight;}}
    Window FaithWindow(Card card,out StackPanel panel){
        var window=ToolWindow(card,out panel);
        if(FaithRtl){
            panel.FlowDirection=FaithFlow;
            System.Windows.Documents.TextElement.SetFontFamily(panel,ReadingFont(""));
            var heading=(TextBlock)panel.Children[0];
            heading.Text=FaithTitle(card);
            window.Title="Rozora · "+heading.Text;
        }
        return window;
    }
    string Tr(string en,string ar,string ur){return Faith.language==1?ar:Faith.language==2?ur:en;}
    static readonly string[] arabicTitles={"التقويم الهجري","رفيق رمضان","السحور والإفطار","آية اليوم","حديث اليوم","عداد التسبيح","اتجاه القبلة","تذكير الأذان","مناسبات إسلامية","متابعة الصلاة"};
    static readonly string[] urduTitles={"ہجری تقویم","رمضان ساتھی","سحری اور افطار","آج کی آیت","آج کی حدیث","تسبیح","سمت قبلہ","اذان کی یاد دہانی","اسلامی مواقع","نماز کا ریکارڈ"};
    static readonly string[] arPrayers={"الفجر","الظهر","العصر","المغرب","العشاء"},urPrayers={"فجر","ظہر","عصر","مغرب","عشاء"};
    string PrayerName(int i){return Tr(prayers[i],arPrayers[i],urPrayers[i]);}
    string FaithTitle(Card c){
        int i=(int)c-(int)Card.Hijri;
        return Tr(cardNames[(int)c],arabicTitles[i],urduTitles[i]);
    }
    static readonly string[][] monthNames={
        "Muharram|Safar|Rabi I|Rabi II|Jumada I|Jumada II|Rajab|Sha’ban|Ramadan|Shawwal|Dhul Qadah|Dhul Hijjah".Split('|'),
        "محرم|صفر|ربيع الأول|ربيع الآخر|جمادى الأولى|جمادى الآخرة|رجب|شعبان|رمضان|شوال|ذو القعدة|ذو الحجة".Split('|'),
        "محرم|صفر|ربیع الاول|ربیع الثانی|جمادی الاول|جمادی الثانی|رجب|شعبان|رمضان|شوال|ذوالقعدہ|ذوالحجہ".Split('|')
    };
    readonly UmAlQuraCalendar hijri=new UmAlQuraCalendar();
    int Adjustment {get{return Math.Max(-2,Math.Min(2,Faith.offset));}}
    string MonthName(int m){return monthNames[Faith.language==1?1:Faith.language==2?2:0][m-1];}
    string HijriText(DateTime d){return hijri.GetDayOfMonth(d)+" "+MonthName(hijri.GetMonth(d))+" "+hijri.GetYear(d)+" "+Tr("AH","هـ","ھ");}
    DateTime LunarStart(int y,int m,int d=1){return hijri.ToDateTime(y,m,d,0,0,0,0).AddDays(-Adjustment);}
    string DaysLeft(int n){return n==0?Tr("Today","اليوم","آج"):n+" "+Tr(n==1?"day":"days","يوم","دن");}
    // Keep Latin dates, times and fractions together in right-to-left sentences.
    string LtrValue(string value){return Faith.language==0?value:"\u200e"+value+"\u200e\u200f";}
    string CivilDate(DateTime d){return LtrValue(d.ToString("d MMM yyyy",CultureInfo.InvariantCulture));}
    string TimeLabel(DateTime d){return LtrValue(d.ToString(opt.military?"HH:mm":"h:mm tt",CultureInfo.InvariantCulture));}
    static string UntilTime(DateTime from,DateTime until){
        int minutes=(int)Math.Max(0,Math.Ceiling((until-from).TotalMinutes));
        return (minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
    }
    static bool HasScript(string text){return text!=null&&text.Any(ch=>ch>='\u0600'&&ch<='\u06ff');}
    void FaithRows(string main,string detail,string foot,double metric=0){
        if(currentCard!=Card.Quran&&currentCard!=Card.Hadith)
            Put(FaithArt(currentCard,metric),0,0);
        else Put(new System.Windows.Shapes.Path{
            Data=Geometry.Parse("M0,12 H65 M95,12 H160 M80,0 L84,8 92,12 84,16 80,24 76,16 68,12 76,8 Z M50,12 L54,8 58,12 54,16 Z M102,12 L106,8 110,12 106,16 Z"),
            Stroke=Paint(Tint(currentCard)),StrokeThickness=1.5,Opacity=.7,Stretch=Stretch.Uniform,IsHitTestVisible=false
        },0,0);
        int i=0;
        foreach(var value in new[]{main,detail,foot}){
            var t=Script(value,24,HasScript(value));
            if(i==0&&(currentCard==Card.Quran||currentCard==Card.Hadith))t.FontFamily=scriptFont;
            t.Margin=new Thickness(0);t.Foreground=Paint(i==0?Tint(currentCard):i==1?ink:muted);
            t.FontWeight=i==0?FontWeights.SemiBold:FontWeights.Normal;
            t.ToolTip=value;
            var grid=new Grid();
            grid.Children.Add(new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=t});
            Put(grid,24,80+i*64);i++;
        }
    }
    // Nastaliq has a much taller line box than the Latin UI face. Fit the
    // natural line to its slot, including the badge inset, before WPF clips it.
    static void FitUrduTitle(Grid header){
        var text=CardText(header);
        if(text.FontFamily!=nastaliq)return;
        // Borrow the upper inset and the gap below the title, keeping the
        // badge aligned with its action buttons.
        double top=Canvas.GetTop(header),extra=Math.Min(15,Math.Max(0,top-3));
        double below=Math.Min(6,extra);
        Canvas.SetTop(header,top-extra);
        header.Height+=extra+below;
        var badge=header.Children.OfType<Border>().FirstOrDefault();
        if(badge!=null)badge.Margin=new Thickness(0,extra-below,0,0);
        text.FontWeight=FontWeights.Normal;
        text.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        double inset=text.Margin.Left+text.Margin.Right;
        double scale=Math.Min((header.Height-2)/text.DesiredSize.Height,
            (header.Width-inset-2)/Math.Max(1,text.DesiredSize.Width-inset));
        if(scale<1)text.FontSize*=Math.Max(.1,scale);
    }
    static void FitFaith(Card card,Canvas body){
        double w=body.Width,h=body.Height,pad=VerticalInset(h),head=Limit(h*.15,42,50);
        var rows=body.Children.OfType<Grid>().ToArray();
        ActionHeader(rows[0],body.Children.OfType<Button>().ToArray(),w,pad,head,26);
        FitUrduTitle(rows[0]);
        double y=pad+head+6,space=h-pad-y;
        bool wide=w>=800,reading=card==Card.Quran||card==Card.Hadith;
        var art=body.Children.OfType<Image>().FirstOrDefault();
        double side=art==null?0:Math.Min(space,w*.28);
        if(reading){
            var ornament=body.Children.OfType<System.Windows.Shapes.Path>().First();
            ornament.Visibility=h>360?Visibility.Visible:Visibility.Collapsed;
            if(h>360){
                Place(ornament,w/2-80,y+space*.5-12,160,24);
                double inset=Math.Max(0,(space-320)*.5);
                y+=inset;space-=inset*2+44;
            }
        }
        bool tall=h>410&&art!=null;
        double left=24,width=w-48;
        if(art!=null){
            if(tall){
                side=Math.Min(space*.41,190);
                Place(art,(w-side)/2,y,side,side);
                y+=side+4;space-=side+4;
            }else{
                Place(art,24,y+(space-side)/2,side,side);
                left+=side+12;width-=side+12;
            }
        }
        for(int n=0;n<3;n++){
            var row=rows[n+1];var t=CardText(row);
            bool urdu=t.FontFamily==nastaliq,arabic=t.FontFamily==scriptFont;
            // Place the citation in the header to give both scripts a full line.
            if(reading&&!wide&&n==2){
                double end=rows[0].Width+24;
                var title=CardText(rows[0]);
                title.Measure(new Size(double.PositiveInfinity,rows[0].Height));
                double start=Math.Min(24+title.DesiredSize.Width+14,end-125);
                rows[0].Width=start-26;
                Place(row,start,Canvas.GetTop(rows[0]),end-start,rows[0].Height);
                t.FontSize=urdu?19:21;
                t.Margin=new Thickness(0);
                t.TextWrapping=TextWrapping.NoWrap;
                continue;
            }
            double fraction=reading?.50:n==0?.41:n==1?.35:.24;
            double height=wide?space:space*fraction;
            double span=wide?width*(n==0?.36:n==1?.40:.24):width;
            double x=left+(wide?width*(n==0?0:n==1?.36:.76):0);
            if(reading&&h>360&&n==1)y+=44;
            Place(row,x,y,span,height);
            t.FontWeight=n==0&&!arabic&&!urdu?FontWeights.SemiBold:FontWeights.Normal;
            t.FontSize=Math.Min(height*(reading?.64:.78),n==0?(reading&&h<360?45:54):n==1?(reading&&h>360?42:34):26);
            t.MaxWidth=reading&&n<2?span*(wide||h>360?1:1.5):double.PositiveInfinity;
            t.TextWrapping=reading?TextWrapping.Wrap:TextWrapping.NoWrap;
            if(urdu)t.Margin=new Thickness(0);
            else if(arabic){
                double trim=t.FontSize*.10;
                t.Margin=new Thickness(0,-trim,0,-trim);
            }
            if(!wide)y+=height;
        }
    }
    void FaithCard(Card c){
        DateTime now=Now,day=now.Date,date=day.AddDays(Adjustment);
        int year=hijri.GetYear(date),month=hijri.GetMonth(date),number=hijri.GetDayOfMonth(date);
        Action settings=()=> (host??this).OpenSettings(3);
        if(c==Card.Quran||c==Card.Hadith){DailyReading(c);return;}
        if(c==Card.Tasbeeh){TasbeehCard(day);return;}
        if(c==Card.PrayerLog){TrackerCard(day);return;}
        if(c==Card.Hijri){
            FaithRows(HijriText(date),day.ToString("ddd, d MMM yyyy",CultureInfo.InvariantCulture),
                Tr("Umm al-Qura","أم القرى","ام القریٰ")+"  ·  "+Adjustment.ToString("+0;-0;0")+" "+Tr("days","يوم","دن"),number);
            Controls("View",(Action)(()=>MonthDialog(day)),"Edit",settings);return;
        }
        if(c==Card.IslamicEvents){
            var events=Upcoming(day,year);
            var item=events[IndexFor(c,events.Count)];
            FaithRows(item.Value,DaysLeft((item.Key-day).Days)+"  ·  "+CivilDate(item.Key),HijriText(item.Key.AddDays(Adjustment)));
            Controls("Next",(Action)(()=>Advance(c,events.Count)),"View",(Action)(()=>{
                StackPanel panel;var w=FaithWindow(c,out panel);
                foreach(var e in events)panel.Children.Add(Script(e.Value+"   ·   "+CivilDate(e.Key)+"   ·   "+DaysLeft((e.Key-day).Days),17,Faith.language!=0));
                panel.Children.Add(Note(Tr("Estimated dates follow Umm al-Qura and the selected adjustment. Confirm local moon sightings.","التواريخ تقديرية حسب تقويم أم القرى والتعديل المختار. تحقق من رؤية الهلال محليًا.","تاریخیں ام القریٰ اور منتخب تبدیلی کے مطابق تخمینی ہیں۔ مقامی رویت ہلال کی تصدیق کریں۔")));
                w.ShowDialog();
            }));return;
        }
        if(c==Card.Qibla){
            double km;double angle=Bearing(opt.city.latitude,opt.city.longitude,out km);
            FaithRows(km<.01?Tr("At the Kaaba","عند الكعبة","خانہ کعبہ"):angle.ToString("0.0")+"°",
                km.ToString("N0")+" "+Tr("km","كم","کلومیٹر")+"  ·  "+opt.city.name,
                Tr("Clockwise from true north","مع عقارب الساعة من الشمال الحقيقي","حقیقی شمال سے گھڑی کی سمت"),angle);
            Controls("Edit",(Action)LocationDialog);return;
        }
        bool ready=prayerDay==day&&times!=null;
        if(c==Card.Ramadan){
            int length=hijri.GetDaysInMonth(year,9);
            if(month!=9){
                var start=LunarStart(month>9?year+1:year,9);
                FaithRows(DaysLeft((start-day).Days),Tr("Until Ramadan","حتى رمضان","رمضان تک")+"  ·  "+CivilDate(start),
                    Tr("Estimated start","بداية تقديرية","متوقع آغاز"));
            }else{
                string progress=ready?Limit(100*(now-times[0]).TotalMinutes/(times[3]-times[0]).TotalMinutes,0,100).ToString("0")+"% "+Tr("of fast","من الصيام","روزہ مکمل"):Tr("Times pending","بانتظار المواقيت","اوقات کا انتظار");
                FaithRows(Tr("Day ","اليوم ","دن ")+LtrValue(number+" / "+length),progress,DaysLeft(length-number+1)+" · "+Tr("until Eid","حتى العيد","عید تک"));
            }
            Controls("View",(Action)(()=>MonthDialog(day)),"Edit",settings);return;
        }
        if(c==Card.AzanAlerts){
            int nextPrayer=ready?Array.FindIndex(times,v=>v>now):-1;
            FaithRows(Faith.mask==0?Tr("Alerts off","التنبيهات متوقفة","اطلاعات بند"):LtrValue(CountBits(Faith.mask)+" / 5")+"  ·  "+Tr("Enabled","مفعلة","فعال"),
                nextPrayer>=0?PrayerName(nextPrayer)+"  ·  "+TimeLabel(times[nextPrayer]):ready?Tr("Day complete","انتهى اليوم","آج کی نمازیں مکمل"):Tr("Times pending","بانتظار المواقيت","اوقات کا انتظار"),
                String.IsNullOrEmpty(Faith.audio)?Tr("Notification only","إشعار فقط","صرف اطلاع"):Tr("Local audio","صوت محلي","مقامی آڈیو"),Faith.mask);
            Controls("Alerts",settings,"Stop",(Action)(()=> (host??this).StopAzan()));return;
        }
        if(!ready)FaithRows(Tr("Times unavailable","المواقيت غير متوفرة","اوقات دستیاب نہیں"),opt.city.name,Tr("Check location or connection","تحقق من الموقع والاتصال","مقام اور انٹرنیٹ دیکھیں"),-1);
        else{
            bool morning=now<times[0],finished=now>=times[3];
            if(finished&&dawn.Date==day.AddDays(1)){
                FaithRows(UntilTime(now,dawn)+"  "+Tr("to Fajr","حتى الفجر","فجر تک"),
                    Tr("Tomorrow","غدًا","کل")+"  ·  "+TimeLabel(dawn),
                    Tr("Iftar","الإفطار","افطار")+"  "+TimeLabel(times[3])+"  ·  "+opt.city.name,Limit((now-times[0]).TotalMinutes/(times[3]-times[0]).TotalMinutes,0,1));
            }else FaithRows(finished?Tr("Iftar has begun","حان الإفطار","افطار کا وقت ہو گیا"):UntilTime(now,morning?times[0]:times[3])+"  "+(morning?Tr("to Fajr","حتى الفجر","فجر تک"):Tr("to Iftar","حتى الإفطار","افطار تک")),
                Tr("Sehri ends","نهاية السحور","سحری ختم")+"  "+TimeLabel(times[0]),
                Tr("Iftar","الإفطار","افطار")+"  "+TimeLabel(times[3])+"  ·  "+opt.city.name,Limit((now-times[0]).TotalMinutes/(times[3]-times[0]).TotalMinutes,0,1));
        }
        Controls("Edit",(Action)LocationDialog,"Refresh",(Action)(()=>FetchPrayers(Now.Date)));
    }
    static double Bearing(double lat,double lon,out double km){
        const double rad=Math.PI/180;
        double a=lat*rad,b=21.4225*rad,delta=(39.8262-lon)*rad;
        double y=Math.Sin(delta)*Math.Cos(b),x=Math.Cos(a)*Math.Sin(b)-Math.Sin(a)*Math.Cos(b)*Math.Cos(delta);
        km=6371.0088*Math.Atan2(Math.Sqrt(x*x+y*y),Math.Sin(a)*Math.Sin(b)+Math.Cos(a)*Math.Cos(b)*Math.Cos(delta));
        return (Math.Atan2(y,x)/rad+360)%360;
    }
    List<KeyValuePair<DateTime,string>> Upcoming(DateTime day,int year){
        int[] months={1,1,9,10,12,12},dates={1,10,1,1,9,10};
        var labels=Tr("Hijri New Year|Ashura|Ramadan|Eid al-Fitr|Day of Arafah|Eid al-Adha","رأس السنة الهجرية|عاشوراء|رمضان|عيد الفطر|يوم عرفة|عيد الأضحى","ہجری نیا سال|عاشورا|رمضان|عید الفطر|یوم عرفہ|عید الاضحی").Split('|');
        var result=new List<KeyValuePair<DateTime,string>>();
        for(int i=0;i<months.Length;i++){
            var when=LunarStart(year,months[i],dates[i]);
            if(when<day)when=LunarStart(year+1,months[i],dates[i]);
            result.Add(new KeyValuePair<DateTime,string>(when,labels[i]));
        }
        return result.OrderBy(p=>p.Key).ToList();
    }

    void MonthDialog(DateTime day){
        StackPanel panel;var w=FaithWindow(Card.Hijri,out panel);
        var actual=day.AddDays(Adjustment);
        var focus=actual.AddDays(1-hijri.GetDayOfMonth(actual));var first=focus;
        var name=Script("",22,Faith.language!=0);panel.Children.Add(name);
        var grid=new UniformGrid{Columns=7,FlowDirection=Faith.language==0?FlowDirection.LeftToRight:FlowDirection.RightToLeft};
        Action render=()=>{
            int y=hijri.GetYear(focus),m=hijri.GetMonth(focus);
            name.Text=MonthName(m)+" "+y;
            grid.Children.Clear();
            foreach(string s in Tr("Su Mo Tu We Th Fr Sa","أحد إثن ثل أر خم جم سب","اتوار پیر منگل بدھ جمعرات جمعہ ہفتہ").Split(' '))grid.Children.Add(Script(s,13,Faith.language!=0));
            int shift=(int)focus.AddDays(-Adjustment).DayOfWeek;
            for(int i=0;i<shift;i++)grid.Children.Add(new Border());
            for(int n=1;n<=hijri.GetDaysInMonth(y,m);n++){
                var d=LunarStart(y,m,n);
                var t=Script(n+"\n"+d.ToString("d MMM",CultureInfo.InvariantCulture),14,false);t.Margin=new Thickness(0,5,0,5);
                grid.Children.Add(new Border{Background=Paint(d==day?"#8FE5D2":"#FFFFFF"),Margin=new Thickness(1),CornerRadius=new CornerRadius(6),Child=t});
            }
        };
        ToolActions(panel,Tr("Previous","السابق","پچھلا"),(Action)(()=>{if(focus.Year>1901){focus=hijri.AddMonths(focus,-1);render();}}),
            Tr("Today","اليوم","آج"),(Action)(()=>{focus=first;render();}),
            Tr("Next","التالي","اگلا"),(Action)(()=>{if(focus.Year<2077){focus=hijri.AddMonths(focus,1);render();}}));
        panel.Children.Add(grid);render();
        panel.Children.Add(Note(Tr("Dates change at local midnight. Adjust for local moon sightings in F10 → Location.","يتغير التاريخ عند منتصف الليل. يمكن تعديل التقويم من إعدادات الموقع.","تاریخ آدھی رات کو بدلتی ہے۔ مقامی رویت کے مطابق مقام کی ترتیبات میں تبدیلی کریں۔")));
        w.ShowDialog();
    }
    static readonly string[] dhikr={"سُبْحَانَ اللَّهِ","الْحَمْدُ لِلَّهِ","اللَّهُ أَكْبَرُ","لَا إِلَهَ إِلَّا اللَّهُ","أَسْتَغْفِرُ اللَّهَ"};
    int DailyCount(int index,DateTime day){
        string key="dhikr."+index;
        return ReadValue(key+".date")==DayKey(day)?Number(key):0;
    }
    void AddBead(int index,int delta){
        string key="dhikr."+index;
        DateTime day=Now.Date;
        int count=DailyCount(index,day);
        opt.data[key+".date"]=DayKey(day);
        Record(key,Math.Max(0,count+delta).ToString());
    }
    void TasbeehCard(DateTime day){
        int index=Number("dhikrType");
        if(index<0||index>=dhikr.Length)index=0;
        int count=DailyCount(index,day),goal=Number("goal."+index,index==2?34:33);
        FaithRows(count+" / "+goal,dhikr[index],count>=goal?Tr("Goal reached","اكتمل الهدف","ہدف مکمل"):Tr("Daily goal","الهدف اليومي","روزانہ کا ہدف"),Math.Min(1,count/(double)goal));
        Controls("Count",(Action)(()=>AddBead(index,1)),"Undo",(Action)(()=>AddBead(index,-1)),"Edit",(Action)(()=>{
            StackPanel panel;var w=FaithWindow(Card.Tasbeeh,out panel);
            var select=Choice("Dhikr",dhikr,index,i=>{});select.FontFamily=scriptFont;select.FontSize=23;
            panel.Children.Add(select);
            panel.Children.Add(Note(Tr("Daily goal (1–99999)","الهدف اليومي","روزانہ کا ہدف")));
            var field=new TextBox{FlowDirection=FlowDirection.LeftToRight,FontFamily=widgetFont,Text=goal.ToString(),Padding=new Thickness(8)};
            select.SelectionChanged+=(s,e)=>{int i=select.SelectedIndex;field.Text=Number("goal."+i,i==2?34:33).ToString();};
            panel.Children.Add(field);
            ToolActions(panel,Tr("Save","حفظ","محفوظ کریں"),(Action)(()=>{
                int n;
                if(!int.TryParse(field.Text,out n)||n<1||n>99999){field.SelectAll();field.Focus();return;}
                opt.data["goal."+select.SelectedIndex]=n.ToString();
                Record("dhikrType",select.SelectedIndex.ToString());w.Close();
            }),Tr("Reset today","تصفير اليوم","آج کی گنتی مٹائیں"),(Action)(()=>{
                if(MessageBox.Show(w,dhikr[select.SelectedIndex]+" · Reset today?",Title,MessageBoxButton.YesNo)==MessageBoxResult.Yes){
                    AddBead(select.SelectedIndex,-DailyCount(select.SelectedIndex,Now.Date));w.Close();
                }
            }));
            w.ShowDialog();
        }));
    }
    static int CountBits(int mask){return Enumerable.Range(0,5).Count(i=>(mask&(1<<i))!=0);}
    int Logged(DateTime day){return Number("prayer."+DayKey(day))&31;}
    int Streak(DateTime day){
        if(Logged(day)!=31)day=day.AddDays(-1);
        int n=0;
        while(Logged(day.AddDays(-n))==31)n++;
        return n;
    }
    void TrackerCard(DateTime day){
        int week=Enumerable.Range(0,7).Sum(i=>CountBits(Logged(day.AddDays(-i))));
        FaithRows(CountBits(Logged(day))+" / 5",Tr("Last 7 days","آخر ٧ أيام","گزشتہ سات دن")+"  ·  "+LtrValue(week+" / 35"),
            Tr("Streak","أيام متتالية","مسلسل دن")+"  ·  "+Streak(day),Logged(day));
        Controls("Edit",(Action)(()=>{
            StackPanel panel;var w=FaithWindow(Card.PrayerLog,out panel);
            var grid=new UniformGrid{Columns=6,Margin=new Thickness(0,18,0,8)};
            grid.Children.Add(new Border());
            for(int i=0;i<5;i++)grid.Children.Add(Script(PrayerName(i),14,Faith.language!=0));
            for(int i=0;i<7;i++){
                var d=day.AddDays(-i);
                grid.Children.Add(Script(i==0?Tr("Today","اليوم","آج"):d.ToString("dd/MM"),14,i==0&&Faith.language!=0));
                for(int j=0;j<5;j++){
                    int bit=1<<j;
                    var check=new CheckBox{FlowDirection=FlowDirection.LeftToRight,IsChecked=(Logged(d)&bit)!=0,HorizontalAlignment=HorizontalAlignment.Center,
                        VerticalAlignment=VerticalAlignment.Center,ToolTip=d.ToShortDateString()+" · "+PrayerName(j),LayoutTransform=new ScaleTransform(1.35,1.35)};
                    System.Windows.Automation.AutomationProperties.SetName(check,(string)check.ToolTip);
                    check.Click+=(s,e)=>Record("prayer."+DayKey(d),(Logged(d)^bit).ToString());
                    grid.Children.Add(check);
                }
            }
            panel.Children.Add(grid);
            panel.Children.Add(Note(Tr("Saved on this device. A full day counts toward your streak.","محفوظ على هذا الجهاز. يُحتسب اليوم عند إكمال الصلوات الخمس.","ریکارڈ اس آلے پر محفوظ ہے۔ پانچوں نمازوں پر دن شمار ہوتا ہے۔")));
            ToolActions(panel,Tr("Done","تم","مکمل"),(Action)w.Close);w.ShowDialog();
        }));
    }
    void FaithSettings(){
        Group("Islamic Essentials");
        Row("Widget language",Choice("Islamic widget language",new[]{"English","العربية","اردو"},Faith.language,
            i=>{Faith.language=i;SaveView();RefreshSettings();}));
        Row("Hijri date adjustment",Choice("Date adjustment",new[]{"−2","−1","0","+1","+2"},Adjustment+2,
            i=>{Faith.offset=i-2;SaveView();}),"Umm al-Qura estimate. Confirm dates and prayer times locally.");
        Group("Azan reminders");
        int[] lead={0,5,10,15,30};
        Row("Reminder",Choice("Prayer reminder",lead.Select(m=>m==0?"At prayer time":m+" min before").ToArray(),Math.Max(0,Array.IndexOf(lead,Faith.lead)),
            i=>{Faith.lead=lead[i];Save();}),"Uses the main city while Rozora runs, even in the tray. Audio plays at prayer time.");
        for(int i=0;i<5;i++){
            int bit=1<<i;
            Switch(PrayerName(i),(Faith.mask&bit)!=0,on=>{Faith.mask=on?Faith.mask|bit:Faith.mask&~bit;if(!on)StopAzan();SaveView();});
        }
        Row("Azan audio",PanelButton("Choose file…",()=>{
            var pick=new Microsoft.Win32.OpenFileDialog{Title="Choose a local Azan recording",Filter="Audio (*.mp3, *.wav, *.m4a)|*.mp3;*.wav;*.m4a"};
            if(pick.ShowDialog(settingsWindow)==true&&LocalAudio(pick.FileName)){
                StopAzan();Faith.audio=pick.FileName;SaveView();RefreshSettings();
            }
        }),String.IsNullOrEmpty(Faith.audio)?"Silent by default. Select your own local recording.":Path.GetFileName(Faith.audio));
        if(!String.IsNullOrEmpty(Faith.audio)){
            var bar=new StackPanel{Orientation=Orientation.Horizontal};
            ToolActions(bar,"Test",(Action)PlayAzan,"Stop",(Action)StopAzan,"Clear",(Action)(()=>{StopAzan();Faith.audio=null;SaveView();RefreshSettings();}));
            Row("Playback",bar);
        }
    }
    static bool LocalAudio(string file){
        return !String.IsNullOrWhiteSpace(file)&&file.Length>3&&Char.IsLetter(file[0])&&file.Substring(1,2)==@":\"&&
            new[]{".mp3",".wav",".m4a"}.Contains(Path.GetExtension(file).ToLowerInvariant())&&File.Exists(file);
    }
    MediaPlayer azanPlayer;
    void StopAzan(){if(azanPlayer!=null){azanPlayer.Close();azanPlayer=null;}}
    void PlayAzan(){
        StopAzan();
        if(!LocalAudio(Faith.audio)){AudioProblem();return;}
        var player=azanPlayer=new MediaPlayer();
        player.MediaEnded+=(s,e)=>{if(azanPlayer==player)StopAzan();};
        player.MediaFailed+=(s,e)=>{if(azanPlayer==player)AudioProblem();};
        try{player.Open(new Uri(Faith.audio));player.Play();}catch(Exception){AudioProblem();}
    }
    void AudioProblem(){
        StopAzan();
        if(tray!=null)tray.ShowBalloonTip(5000,Title,"Azan audio unavailable. Choose a local file in Location.",Forms.ToolTipIcon.Warning);
    }
    static bool DueAt(DateTime now,DateTime target){return now>=target && now<target.AddMinutes(1);}
    IEnumerable<int> PrayerAlerts(DateTime now){
        if(prayerDay!=now.Date||times==null)yield break;
        for(int i=0;i<5;i++){
            if((Faith.mask&(1<<i))==0)continue;
            if(Faith.lead>0&&DueAt(now,times[i].AddMinutes(-Faith.lead)))yield return i+5;
            if(DueAt(now,times[i]))yield return i;
        }
    }
    string NextPrayerLabel(int index,int mins){
        string span=(mins/60).ToString("00")+":"+(mins%60).ToString("00");
        return PrayerName(index)+Tr(" in "+(mins>=60?mins/60+"h ":"")+mins%60+"m"," بعد "+span," میں "+span+" باقی");
    }
    DateTime dawn,nextDawnCheck;
    async void CheckDawn(DateTime now){
        if(opt.layout!=3||!Enabled("Fasting")||prayerDay!=now.Date||now<times[3]||
            dawn.Date==now.Date.AddDays(1)||DateTime.UtcNow<nextDawnCheck)return;
        int version=locationVersion;
        var tomorrow=now.Date.AddDays(1);
        nextDawnCheck=DateTime.UtcNow.AddMinutes(15);
        try{
            var data=await client.GetStringAsync(PrayerUrl(tomorrow));
            if(version!=locationVersion||disposedCopy)return;
            dawn=ParseSchedule(data,tomorrow)[0];
        }catch(Exception){return;}
        if(Enabled("Fasting"))UpdateCard(Card.Fasting);
    }
    void FaithTick(DateTime now){
        CheckDawn(now);
        if(Faith.mask==0||tray==null)return;
        foreach(var code in PrayerAlerts(now)){
            int i=code%5;
            string key="reminded."+code,stamp=DayKey(now);
            if(ReadValue(key)==stamp)continue;
            opt.data[key]=stamp;Save();
            if(code>=5||Faith.lead==0)tray.ShowBalloonTip(5000,PrayerName(i),opt.city.name+" · "+TimeLabel(times[i]),Forms.ToolTipIcon.Info);
            if(code<5&&!String.IsNullOrEmpty(Faith.audio))PlayAzan();
        }
    }
}
