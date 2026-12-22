using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Clock {
    static bool Https(string s){
        Uri u;
        return Uri.TryCreate(s,UriKind.Absolute,out u) && u.Scheme=="https" && u.UserInfo=="";
    }
    static string DayKey(DateTime d){return d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
    class Appointment {
        public DateTime at;
        public string name,url;
    }
    static Appointment ParseEvent(string line){
        var fields=line.Split('|').Select(s=>s.Trim()).ToArray();
        DateTime at;
        if(fields.Length<2 || fields.Length>3 || fields[1]=="" || fields.Length==3 && !Https(fields[2]) ||
            !DateTime.TryParseExact(fields[0],"yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out at))return null;
        return new Appointment{at=at,name=fields[1],url=fields.Length==3?fields[2]:""};
    }
    string Until(DateTime at){
        var span=at-Now;
        return span.TotalSeconds<=0?"Now":span.TotalDays>=1?(int)span.TotalDays+"d "+span.Hours+"h":span.ToString(@"hh\:mm\:ss");
    }
    int monthOffset;
    void ShowAgenda(Card c){
        bool countdown=c==Card.Countdown;
        var source=countdown?c:Card.Agenda;
        var events=Lines(ReadValue(source.ToString())).Select(ParseEvent).Where(x=>x!=null).OrderBy(x=>x.at).ToArray();
        Action edit=()=>ConfigureText(source,"One per line in "+cityName+" time. Use YYYY-MM-DD HH:mm | Title"+(countdown?"":" | https://meeting-link (optional)")+"\nExample\n"+DayKey(Now.AddDays(1))+" 14:30 | Design review","",s=>Lines(s).All(x=>ParseEvent(x)!=null));
        if(c==Card.Agenda){
            DateTime month=new DateTime(Now.Year,Now.Month,1).AddMonths(monthOffset);
            MatrixHeading(Txt(month.ToString("MMMM yyyy"),28,79,232,35,22,ink,true));
            var daysOfWeek=new[]{"M","T","W","T","F","S","S"};
            for(int i=0;i<7;i++)Label(daysOfWeek[i],28+32*i,113,31,19,16,muted,true,true);
            int offset=((int)month.DayOfWeek+6)%7;
            int cells=((offset+DateTime.DaysInMonth(month.Year,month.Month)+6)/7)*7;
            for(int n=0;n<cells;n++){
                var date=month.AddDays(n-offset);
                bool outside=date.Month!=month.Month;
                int x=28+32*(n%7),y=134+20*(n/7);
                bool today=date==Now.Date&&!outside;
                if(today)Box(x,y,31,20,accent,20);
                bool booked=!outside&&events.Any(a=>a.at.Date==date);
                var day=Label(date.Day.ToString(),x,y,31,20,17,today?(lightInkPalette?"#FFFFFF":"#102032"):booked?gold:outside?muted:ink,booked||today,true);
                if(outside)day.Opacity=.55;
            }
            int row=0;
            foreach(var a in events.Where(a=>a.at.Year==month.Year && a.at.Month==month.Month && (monthOffset!=0||a.at.Date>=Now.Date)).Take(3)){
                Txt(a.at.ToString("ddd d · HH:mm"),274,85+row*55,250,25,18,gold,true);
                Txt(a.name,274,109+row*55,250,28,21,ink).ToolTip=a.name;row++;
            }
            if(row==0)Txt("No appointments",274,120,246,44,23,muted);
            for(int i=0;i<2;i++){
                int delta=i==0?-1:1;
                ActionButton(i==0?"\uE76B":"\uE76C",280+i*50,260,44,44,()=>{
                    monthOffset=Math.Max(-120,Math.Min(120,monthOffset+delta));UpdateCard(c);
                },null,i==0?"Previous month":"Next month",true);
            }
            ActionLink("Edit",420,260,90,44,accent,edit,"Edit appointments");
            return;
        }
        var nextEvent=events.FirstOrDefault(a=>a.at>=Now.AddMinutes(countdown?0:-15));
        if(nextEvent==null){Line(countdown?"Add a milestone":"No upcoming meetings");Line(cityName+" time",1,muted);Controls("Edit events",edit);return;}
        Line(nextEvent.name);Line(Until(nextEvent.at),1,accent,38);
        if(countdown)((Grid)face.Children[face.Children.Count-1]).Tag=nextEvent.at-Now;
        Line(nextEvent.at.ToString("ddd d MMM · HH:mm")+"  ·  "+cityName,2,muted,22);
        if(!countdown && Https(nextEvent.url))Controls("Join ↗",(Action)(()=>Launch(nextEvent.url)),"Edit agenda",edit);
        else Controls("Edit events",edit);
    }
    const string defaultZones="Europe/London\nAmerica/New_York\nAsia/Tokyo";
    static bool ValidZones(string s){
        try{return Lines(s).Length>0 && Lines(s).All(x=>ResolveZone(x)!=null);}catch(Exception){return false;}
    }
    void WorldTimes(){
        var cities=Lines(ReadValue("World",defaultZones));
        var count=(cities.Length+2)/3;
        int i=0;
        foreach(string city in cities.Skip(3*IndexFor(Card.World,count)).Take(3)){
            try{
                var time=TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,ResolveZone(city));
                string delta=(time-Now).TotalHours.ToString("+0.##;-0.##;0",CultureInfo.InvariantCulture)+"h";
                Txt(city.Split('/').Last().Replace('_',' '),30,86+i*54,204,47,24,ink,true);
                Txt(time.ToString(opt.military?"HH:mm":"h:mm tt"),235,86+i*54,145,47,26,time.Hour>=9&&time.Hour<17&&time.DayOfWeek!=DayOfWeek.Saturday&&time.DayOfWeek!=DayOfWeek.Sunday?green:muted,true);
                Txt(time.ToString("ddd")+" "+delta,381,86+i*54,153,47,21,muted);
            }catch(Exception){Line("Unavailable · "+city,i);}
            i++;
        }
        Action edit=()=>ConfigureText(Card.World,"One IANA time zone per line. Green marks weekdays from 9 am to 5 pm.",defaultZones,ValidZones);
        if(count>1)Controls("Time zones",edit,"Next",(Action)(()=>Advance(Card.World,count)));
        else Controls("Time zones",edit);
    }
    void Grow(){
        if(!Enabled("Garden"))return;
        opt.data["growth"]=(Number("growth")+1).ToString();Save();UpdateCard(Card.Garden);
    }
    void Plant(){
        int points=Number("growth"),leaves=Math.Min(10,points+1);
        Box(105,214-leaves*11,6,20+leaves*11,green,3);
        for(int i=0;i<leaves;i++){
            var leaf=new Border{Width=49,Height=21,Background=Paint(i%2==0?green:accent),CornerRadius=new CornerRadius(21,1,21,1),
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(i%2==0?-14:194)};
            Put(leaf,i%2==0?108:59,186-i*11);
        }
        Box(63,218,92,37,gold,12);Box(53,210,112,13,gold,6);
        Txt(points<3?"Seedling":points<9?"Growing":"In bloom",210,99,314,51,32,accent,true);
        Txt(points+" growth points",210,151,315,40,24,ink);
        if(points>=9)Label("✿",79,70,60,52,43,gold,true,true);
        Footnote("Finish tasks or focus sessions to grow.",28,264,506,42,muted);
    }
    void Checklist(Card c){
        bool task=c==Card.Tasks;
        string key=c.ToString();
        var list=Lines(ReadValue(key)).OrderByDescending(x=>x.StartsWith("!")).ToArray();
        Action edit=()=>ConfigureText(c,task?"One task per line. Start important tasks with !. Checks reset daily.":"One habit per line. Keep the same name to preserve its streak.");
        if(list.Length==0){Line(task?"Plan your day":"Start a new habit");Line("Add one item per line",1,muted);Controls("Add items",edit);return;}
        int n=IndexFor(c,list.Length);
        string item=list[n],id=key+"."+item;
        var dates=Lines(ReadValue(id)).ToList();
        string date=DayKey(Now);
        bool done=dates.Contains(date);
        Line((done?"✓  ":"")+item,0,done?green:ink);
        if(task){
            int total=list.Count(x=>ReadValue(key+"."+x)==date);
            Line(total+" of "+list.Length+" completed today",1,muted,24);
            Meter(30,213,496,100.0*total/list.Length,green);
        }else{
            int streak=0;
            while(streak<366 && dates.Contains(DayKey(Now.AddDays(-streak-(done?0:1)))))streak++;
            Line(streak+" day streak",1,accent);
            for(int j=0;j<7;j++){
                var d=Now.AddDays(j-6);
                Label(d.ToString("ddd"),26+71*j,197,67,42,22,dates.Contains(DayKey(d))?green:muted,true,true);
                if(dates.Contains(DayKey(d)))Box(39+71*j,238,42,4,green,2);
            }
        }
        Action toggle=()=>{
            if(done)dates.Remove(date);
            else{
                dates.Add(date);
                if(task && ReadValue("award."+item)!=date){opt.data["award."+item]=date;Grow();}
            }
            Record(id,String.Join("\n",dates.Skip(Math.Max(0,dates.Count-(task?1:366)))));
        };
        if(list.Length>1)Controls(done?"Undo":"Done",toggle,"Next",(Action)(()=>Advance(c,list.Length)),"Edit",edit);
        else Controls(done?"Undo":"Done",toggle,"Edit",edit);
    }
    DateTime breakAt,workStart;
    string project;
    int reminder;
    static readonly string[] breaks={"Look into the distance","Stand up and stretch","Drink some water"};
    int Interval {get{return Math.Max(1,Math.Min(480,Number("Breaks",30)));}}
    void TickOrganize(){
        if(Enabled("Breaks")){
            if(breakAt==default(DateTime))breakAt=DateTime.UtcNow.AddMinutes(Interval);
            if(DateTime.UtcNow>=breakAt){
                if(tray!=null)tray.ShowBalloonTip(5000,"Rozora",breaks[reminder],System.Windows.Forms.ToolTipIcon.Info);
                reminder=(reminder+1)%3;breakAt=DateTime.UtcNow.AddMinutes(Interval);
            }
        }else breakAt=default(DateTime);
        if(project!=null && (!Enabled("Work") || counter%30==0))CommitWork(Enabled("Work"));
        foreach(var c in new[]{Card.Meeting,Card.Countdown,Card.Work,Card.Breaks})UpdateCard(c);
    }
    string WorkKey(string name){return "elapsed."+DayKey(Now)+"."+name;}
    void CommitWork(bool resume){
        if(project==null)return;
        DateTime utc=DateTime.UtcNow;
        var start=TimeZoneInfo.ConvertTimeFromUtc(workStart,copyZone??zone);
        string key="elapsed."+DayKey(start)+"."+project;
        int seconds=(int)(utc-workStart).TotalSeconds;
        if(start.Date!=Now.Date){
            int current=Math.Min(seconds,(int)Now.TimeOfDay.TotalSeconds);
            opt.data[WorkKey(project)]=(Number(WorkKey(project))+current).ToString();seconds-=current;
        }
        opt.data[key]=(Number(key)+Math.Max(0,seconds)).ToString();
        workStart=utc;if(!resume)project=null;Save();
    }
    void Organize(Card c){
        if(c==Card.World){WorldTimes();return;}
        if(c==Card.Tasks || c==Card.Habits){Checklist(c);return;}
        if(c==Card.Garden){Plant();return;}
        if(c==Card.Agenda || c==Card.Meeting || c==Card.Countdown){ShowAgenda(c);return;}
        if(c==Card.Notes){
            var note=Txt(ReadValue("Notes","Write a note…"),30,86,494,154,26,ink);
            note.TextWrapping=TextWrapping.Wrap;note.ToolTip=note.Text;
            Controls("Edit note",(Action)(()=>ConfigureText(c,"Saved on this PC. Avoid storing passwords.")));return;
        }
        if(c==Card.Breaks){
            Line(breaks[reminder]);Line(breakAt==default(DateTime)?Interval+" min":Duration(Math.Max(0,(int)(breakAt-DateTime.UtcNow).TotalSeconds)),1,accent,36);
            Line("Every "+Interval+" minutes",2,muted);
            Controls("Restart",(Action)(()=>{breakAt=DateTime.UtcNow.AddMinutes(Interval);UpdateCard(c);}),"Interval",(Action)(()=>EditValue("Break interval","Minutes from 1 to 480",Interval.ToString(),s=>{breakAt=default(DateTime);Record("Breaks",s);},s=>{int n;return int.TryParse(s,out n)&&n>=1&&n<=480;})));return;
        }
        var projects=Lines(ReadValue("Work","Personal"));
        var name=project??projects.ElementAtOrDefault(IndexFor(c,projects.Length));
        int pending=project==null?0:Math.Max(0,(int)(DateTime.UtcNow-workStart).TotalSeconds);
        Line(name??"Create a project");Line(Duration(Number(WorkKey(name))+pending),1,accent,36);
        Line("Today  ·  "+Duration(projects.Sum(p=>Number(WorkKey(p)))+pending)+" across projects",2,muted,22);
        Action manage=()=>ConfigureText(c,"One project per line","Personal",s=>s.Length>0);
        if(project!=null)Controls("Stop session",(Action)(()=>{CommitWork(false);UpdateCard(c);}));
        else Controls("Start",(Action)(()=>{project=name;workStart=DateTime.UtcNow;UpdateCard(c);}),"Next",(Action)(()=>Advance(c,projects.Length)),"Projects",manage);
    }
}
