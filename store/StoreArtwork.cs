using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Runs only in the Store verification build. Render the embedded vector at each native size.
static class StoreArtwork {
    static Color ColorOf(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
    public static void Save(string path,int width,int height,Action<DrawingContext> draw){
        var visual=new DrawingVisual();
        using(var ctx=visual.RenderOpen()) draw(ctx);
        var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(path))png.Save(file);
    }
    static void Icon(string path,int size){
        Save(path,size,size,c=>c.DrawImage(RozoraBrand.Artwork(size<=32?"tray.svg":"rozora.svg"),new Rect(0,0,size,size)));
    }
    public static void Render(string root){
        string assets=Path.Combine(root,"package","Assets");
        Directory.CreateDirectory(assets);
        foreach(int scale in new[]{100,125,150,200,400}){
            string suffix=scale==100?".png":".scale-"+scale+".png";
            Icon(Path.Combine(assets,"Small"+suffix),44*scale/100);
            Icon(Path.Combine(assets,"Tile"+suffix),(int)Math.Round(1.5*scale));
            Icon(Path.Combine(assets,"StoreLogo"+suffix),(int)Math.Ceiling(.5*scale));
        }
        foreach(int size in new[]{16,20,24,32,40,48,64,96,256})
            Icon(Path.Combine(assets,"Small.targetsize-"+size+"_altform-unplated.png"),size);
        Icon(Path.Combine(root,"AppTile.png"),300);
        Save(Path.Combine(root,"Hero.png"),1920,1080,Hero);
        Clock.ListingScreens(root);
    }
    static Brush Ink(string hex){return new SolidColorBrush(ColorOf(hex));}
    // Flowing wallpaper, drawn at native resolution for both listing and web.
    static readonly string[] colors={"#46F0D2","#89B7FF","#FFBA91","#65E6FC","#B6A0FF","#72ECCD","#FF99AB","#8DDDFB"};
    public static DrawingBrush Paper(int page){
        var art=new DrawingGroup();
        using(var c=art.Open()){
            c.PushClip(new RectangleGeometry(new Rect(0,0,1920,1080)));
            var bg=new LinearGradientBrush(ColorOf("#080F23"),ColorOf("#192550"),32);
            bg.GradientStops.Add(new GradientStop(ColorOf("#102141"),.48));
            c.DrawRectangle(bg,null,new Rect(0,0,1920,1080));
            string[] tones={colors[page%colors.Length],"#6964F8",colors[(page+2)%colors.Length]};
            for(int j=0;j<3;j++){
                double baseline=465+150*j+40*Math.Sin(page);
                for(int i=0;i<=58;i++){
                    double f=i/58d;
                    var path=new StreamGeometry();
                    using(var a=path.Open()){
                        a.BeginFigure(new Point(-50,baseline+450*f),false,false);
                        a.BezierTo(new Point(580,baseline-445+1400*f),new Point(950,baseline+685-460*f),new Point(1970,baseline-550+545*f),true,false);
                    }
                    var b=new LinearGradientBrush(ColorOf(tones[(j+1)%3]),ColorOf(tones[j]),5);
                    b.Opacity=.035+.44*Math.Pow(1-f,5);
                    c.DrawGeometry(null,new Pen(b,22),path);
                    if(i%5==0){
                        var line=Ink(tones[j]);line.Opacity=i==0?.48:.12;
                        c.DrawGeometry(null,new Pen(line,i==0?2:1),path);
                    }
                }
            }
            c.DrawRectangle(new LinearGradientBrush(ColorOf("#5D060D21"),ColorOf("#000C1A33"),0),null,new Rect(0,0,1920,1080));
            c.Pop();
        }
        var paper=new DrawingBrush(art);paper.Freeze();return paper;
    }
    // Store super hero artwork must remain text-free. Keep the lower third clear.
    static void Hero(DrawingContext c){
        c.DrawRectangle(Paper(0),null,new Rect(0,0,1920,1080));
        foreach(int n in new[]{-1,1,0}){
            c.PushTransform(new TranslateTransform(960+n*405,n==0?390:444));
            c.PushTransform(new RotateTransform(n*12));
            double r=n==0?254:208;
            for(int i=18;i>0;i--)c.DrawRoundedRectangle(Ink("#0600071D"),null,new Rect(-r-i,19-r-i,2*r+i*2,2*r+i*2),r*.26+i,r*.26+i);
            var fill=new LinearGradientBrush(ColorOf(n<0?"#235B7C":n>0?"#141621":"#BBB4FFF8"),ColorOf(n<0?"#0C1932":n>0?"#03050F":"#48205089"),55);
            if(n==0)fill.GradientStops.Add(new GradientStop(ColorOf("#645654C4"),.56));
            c.DrawRoundedRectangle(fill,new Pen(Ink(n==0?"#C3F3FFFF":"#4457BADE"),3),new Rect(-r,-r,2*r,2*r),r*.26,r*.26);
            if(n==0){
                c.DrawRoundedRectangle(null,new Pen(Ink("#38FFFFFF"),9),new Rect(-r+6,-r+6,2*r-12,2*r-12),r*.25,r*.25);
                c.DrawImage(RozoraBrand.Artwork("rozora.svg"),new Rect(-160,-160,320,320));
            }else for(int i=0;i<60;i++){
                c.PushTransform(new RotateTransform(i*6));
                var hue=Ink(i<42?(n<0?"#77F7D9":"#FF6084"):"#38435A");
                if(n>0)for(int j=0;j<4;j++)c.DrawEllipse(hue,null,new Point(0,-152+j*11),4.5,4.5);
                else c.DrawRoundedRectangle(hue,null,new Rect(-4,-152,8,i%5==0?42:22),4,4);
                c.Pop();
            }
            c.Pop();c.Pop();
        }
    }
    static void Type(DrawingContext c,string text,double x,double y,double size,string color,bool bold=false){
        var t=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal),
            size,Ink(color),1);
        if(t.Width+x>1900)throw new InvalidOperationException("Banner text overflow "+text);
        c.DrawText(t,new Point(x,y));
    }
    public static void Banner(string file,int page,FrameworkElement root,string title,string detail,string[] labels){
        Save(file,1920,1080,c=>{
            c.DrawRectangle(Paper(page),null,new Rect(0,0,1920,1080));
            c.DrawImage(RozoraBrand.Artwork("rozora.svg"),new Rect(96,69,66,66));
            c.DrawImage(RozoraBrand.Artwork("wordmark.svg","#FFFFFF"),new Rect(176,82,179,39));
            Type(c,(page+1).ToString("00")+"   /   10",1645,80,30,colors[page%colors.Length],true);
            Type(c,title,91,166,88,"#FFFFFF",true);
            Type(c,detail,98,292,37,"#D6E4F6");
            for(int i=0;i<3;i++){
                var box=new Rect(96+i*586,425,556,420);
                for(int k=14;k>0;k--)c.DrawRoundedRectangle(Ink("#0801081E"),null,new Rect(box.X-k,box.Y+16-k,556+2*k,420+2*k),27+k,27+k);
                var crop=new Rect((42+i*822)*1920d/2520,137*1920d/2520,792*1920d/2520,597*1920d/2520);
                var card=new VisualBrush(root){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=crop,Stretch=Stretch.Fill};
                c.DrawRoundedRectangle(card,new Pen(Ink("#52D0F5FF"),1.5),box,17,17);
                c.DrawRoundedRectangle(Ink(colors[page%colors.Length]),null,new Rect(box.X+4,905,36,6),3,3);
                Type(c,labels[i],box.X+59,877,40,"#FFFFFF",true);
            }
        });
    }
}

// Only synthetic data goes into release artwork. Render the same live WPF controls
// used by the dashboard so every screen follows the current widget layouts.
partial class Clock {
    DateTime? listingTime;
    internal static void ListingScreens(string root){
        var pages=new[]{
            "Styles|One space, three widgets.|Switch between your clock, tasks and notes, or let them rotate automatically.|Widget stacks,Quick actions,Custom themes|SystemStats Clock Activity Network Weather MediaPlayer",
            "Daily|Start with your day.|See prayer and fasting times alongside the Hijri date and Qibla direction.|Hijri calendar,Prayer times,Qibla direction|Hijri Azan Qibla Clock Weather Fasting",
            "Planning|Plan the next move.|See meetings and deadlines together. Move tasks across your own Kanban board.|Unified agenda,Kanban board,Gmail|Unified Kanban Gmail GoogleCalendar OutlookCalendar Todoist Notion",
            "Hardware|See what’s working hard.|Watch CPU, RAM and GPU usage, compare network speeds and spot busy apps.|System monitor,Network monitor,Top processes|SystemStats Network Processes Battery Storage Health",
            "Developer|From commit to deployment.|Follow repositories, containers and deployments alongside uptime and service health.|Repository stats,Docker monitor,Deployments|Repository Docker Deployments Uptime Expiry Incidents GitHub",
            "AI|Keep an eye on AI usage.|See local token totals, plan limits and reset times. Track API costs separately.|Codex,Claude,Grok Bot|Codex Claude Grok ApiCosts Activity Pulse",
            "Focus|Make room for focus.|Set a timer, control your music and grow a desk garden as you finish tasks.|Focus timer,Media Player,Desk Garden|Focus MediaPlayer Garden Habits Mixer Countdown",
            "Layout|Arrange it your way.|Move and resize grouped cards together. Lock a group to keep it in place.|Clock and date,Sticky notes,Day progress|Clock Notes Day Tasks Agenda Work",
            "Leisure|Take a break.|Check the score, catch up on headlines or play a quick puzzle.|Live sports,News feed,Mini games|Sports News Games Cricket Watch Ambient",
            "Tools|Keep everyday tools close.|Convert currencies, adjust your speakers and launch the apps you use most.|Currency converter,Quick controls,Quick launcher|Currency QuickControls Launcher Calculator Search Breaks"
        };
        string screens=Path.Combine(root,"screens"),promos=Path.Combine(root,"banners");
        Directory.CreateDirectory(screens);Directory.CreateDirectory(promos);
        for(int p=0;p<pages.Length;p++){
            var data=pages[p].Split('|');
            string name=(p+1).ToString("00")+"-"+data[0]+".png";
            var w=new Clock(true);
            try{
                w.ListingLayout(p,data[4].Split(' '));
                w.RenderBoard(Path.Combine(screens,name));
                StoreArtwork.Banner(Path.Combine(promos,name),p,(FrameworkElement)w.Content,data[1],data[2],data[3].Split(','));
            }finally{w.Close();}
        }
    }
    void ListingLayout(int page,string[] ids){
        Width=1920;Height=1080;
        opt=new Options{layout=3,freeform=true,cardOpacity=1,opacity=.10,foregroundOpacity=1,military=true,
            hidden=widgetIds.Except(ids).ToArray(),added=ids.Except(widgetIds).ToArray()};
        if(page==0||page==1||page==7)listingTime=Now.Date.AddHours(10).AddMinutes(24);
        ThemeSampleData();SampleEveryday();SampleProductivity();SampleDeveloper();
        observed=codexAt=claudeAt=Now.AddMinutes(-3);
        long epoch=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        codex=new[]{new Usage{label="5h",used=21,reset=epoch+9100},new Usage{label="7d",used=32,reset=epoch+223200}};
        claude=new[]{new Usage{label="5h",used=46,reset=epoch+7200},new Usage{label="7d",used=25,reset=epoch+356400}};
        grok=new DesktopReport{At=observed,Percent=18,Reset=Now.AddDays(3),Expires=Now.AddDays(1)};
        today=new Activity{active=28440,apps=new[]{2160,420,180},focus=3};
        opt.data["speedDown"]="321.45 Mbps";opt.data["speedUp"]="108.21 Mbps";opt.data["speedAt"]="13:20";
        down="2.7 MB/s";up="1.3 MB/s";latency="20 ms  ·  Cloudflare HTTPS";
        opt.data["Tasks"]="Review the new dashboard\nPlan Friday’s launch";
        opt.data["Notes"]="Pick up the prints after lunch.";
        opt.data["Habits"]="Morning walk";opt.data["growth"]="12";
        opt.data["Countdown"]=DayKey(Now.AddDays(3))+" 12:00 | Launch day";
        devices=new[]{new Metric("Laptop","95%",95),new Metric("Headphones","64%",64)};
        drives=new[]{new Metric("C:","235 / 512 GB free",46),new Metric("D:","700 / 1024 GB free",68)};
        systemValues=new[]{"3.37 GHz","32 GB","11.7 GB"};
        for(int i=0;i<48;i++)for(int j=0;j<3;j++)SampleValue(metrics[j],new[]{26,68,41}[j]+10*Math.Sin(i*.3+j)+4*Math.Sin(i*1.7));
        opt.data["Work"]="Design";
        opt.data["Launcher"]="https://github.com\nhttps://rozora.msrbuilds.com";
        opt.data["Agenda"]=DayKey(Now.AddDays(1))+" 14:00 | Design review | https://example.org";
        opt.data["history"]=String.Join("\n",Enumerable.Range(0,48).Select(i=>(DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute-i*30)+","+(60+i*59%180)));
        Example(Card.Sports,"ARS  2     LIV  1","Full time","ESPN");
        Example(Card.Cricket,"PAK  154/3     NZ  167/6","Pakistan need 14 runs","ESPN");
        Example(Card.News,"A closer look at the night sky","Science","RSS");
        Example(Card.Watch,"Weekend movie night","Personal watchlist","Saved locally");
        Example(Card.Currency,"280.00 PKR","1 USD","ExchangeRate-API");
        Example(Card.GitHub,"2 open issues  ·  3 open PRs","28 days of contributions","octocat");
        CurrentStory(Card.GitHub).heat=Enumerable.Range(0,28).Select(i=>i%4).ToArray();
        Example(Card.Pulse,"Build Windows app","main · success","GitHub Actions");
        opt.cardTheme=new[]{glass,glass,classic,matrix,classic,classic,glass,classic,classic,glass}[page];
        opt.light=page==2;
        if(page==0)opt.look.clock="Flip";
        if(page==1)opt.look.clock="Analog";
        if(page==7)opt.look.clock="Minimalist";
        if(page==3)opt.matrixAccent="#66E6CA";
        for(int i=0;i<ids.Length;i++){
            int count=i<3?3:ids.Length-3;
            double step=2466d/count;
            var style=page==0?new[]{classic,glass,matrix}[i%3]:opt.cardTheme;
            opt.cardThemes[ids[i]]=style;
            if(style==glass)opt.cardOpacities[ids[i]]=.78;
            opt.positions[ids[i]]=new[]{(i<3?i:i-3)*step,i<3?0d:627d,step-30,597d};
        }
        if(page==0){
            opt.added=opt.added.Concat(new[]{"Tasks","Notes"}).ToArray();
            opt.desktop.clusters.Add(new Cluster{stack=true,seconds=30,members={"Clock","Tasks","Notes"}});
            opt.positions["Tasks"]=opt.positions["Notes"]=opt.positions["Clock"];
        }
        if(page==7){
            opt.desktop.clusters.Add(new Cluster{members={"Notes","Tasks"}});
            opt.desktop.clusters.Add(new Cluster{locked=true,members={"Agenda","Work"}});
            draft=SavedBoxes();
        }
        Draw(Now);RefreshExtras();
        Require(cardLayer.Children.Count==ids.Length,"Listing widget count");
        ((Grid)Content).Background=StoreArtwork.Paper(page);
    }
}
