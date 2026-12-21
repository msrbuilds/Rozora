using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;

partial class Clock {
    class Extra {
        public readonly Card id;
        public readonly string title,hint,category;
        public Extra(Card c,string name,string text,string group){id=c;title=name;hint=text;category=group;}
        public static readonly Extra[] catalog={
            new Extra(Card.SystemStats,"System monitor","CPU, memory and GPU history","Utility"),
            new Extra(Card.Network,"Network monitor","Live traffic, latency and speed test","Utility"),
            new Extra(Card.World,"World clocks","Local hours and time differences","Utility"),
            new Extra(Card.Launcher,"Quick launcher","Open pinned apps, folders and websites","Utility"),
            new Extra(Card.Battery,"Battery & devices","PC and supported Bluetooth batteries","Utility"),
            new Extra(Card.Currency,"Currency converter","Exchange rates from ExchangeRate-API","Utility"),
            new Extra(Card.Storage,"Storage monitor","Free space and drive warnings","Utility"),
            new Extra(Card.Clips,"Clipboard manager","Recent text in memory and pinned snippets","Utility"),
            new Extra(Card.Tasks,"Today’s tasks","Priorities and daily progress","Productivity"),
            new Extra(Card.Agenda,"Calendar & agenda","Monthly calendar and local appointments","Productivity"),
            new Extra(Card.Notes,"Sticky notes","Keep a note on your desktop","Productivity"),
            new Extra(Card.Habits,"Habit tracker","Seven days of check-ins and streaks","Productivity"),
            new Extra(Card.Countdown,"Event countdown","Time left until your next milestone","Productivity"),
            new Extra(Card.GitHub,"GitHub activity","Public activity, open issues and pull requests","Productivity"),
            new Extra(Card.Breaks,"Break reminder","Stretch, hydrate and rest your eyes","Productivity"),
            new Extra(Card.Work,"Work sessions","Daily project timers","Productivity"),
            new Extra(Card.Photos,"Photo frame","Slideshow from a local folder","Entertainment"),
            new Extra(Card.Sports,"Live sports","Football and cricket scores from ESPN","Entertainment"),
            new Extra(Card.Spectrum,"Audio visualizer","Frequency bars for Windows playback","Entertainment"),
            new Extra(Card.Ambient,"Ambient sounds","Rain, waves, fire, café and white noise","Entertainment"),
            new Extra(Card.News,"News feed","Headlines from RSS or Atom","Entertainment"),
            new Extra(Card.Watch,"Movie & TV tracker","Watchlist and TVmaze schedule","Entertainment"),
            new Extra(Card.Discovery,"Daily discovery","Daily facts and a trivia challenge","Entertainment"),
            new Extra(Card.Games,"Mini games","Mini Sudoku and sliding numbers","Entertainment"),
            new Extra(Card.Pulse,"Developer Pulse","GitHub builds and deployments","Signature"),
            new Extra(Card.Health,"Internet Health","24 hours of connection checks","Signature"),
            new Extra(Card.Garden,"Desk Garden","Grow a plant with focus sessions and tasks","Signature"),
            new Extra(Card.Meeting,"Meeting Mode","Next appointment and join link","Signature"),
            new Extra(Card.Memories,"On This Day","Photo anniversaries and historical events","Signature"),
            new Extra(Card.Sky,"Sky Watch","Moon phase and local daylight","Signature"),
            new Extra(Card.Cricket,"Cricket Companion","Pakistan fixtures and cricket scorecards","Signature"),
            new Extra(Card.MediaPlayer,"Universal media player","Control music and video in Windows media sessions","Everyday"),
            new Extra(Card.Mixer,"Audio mixer","Adjust per-app volume and mute","Everyday"),
            new Extra(Card.QuickControls,"Quick controls","Speakers, output device, microphone and brightness","Everyday"),
            new Extra(Card.Calculator,"Smart calculator","Arithmetic, percentages, history and unit conversions","Everyday"),
            new Extra(Card.AirQuality,"Air quality","US AQI, PM2.5 and pollution trends","Everyday"),
            new Extra(Card.Hourly,"Hourly weather","24-hour temperature and precipitation forecast","Everyday"),
            new Extra(Card.Processes,"Process monitor","Top processes by CPU and memory","Everyday"),
            new Extra(Card.Search,"Quick search","Find apps, files, folders or search the web","Everyday"),
            new Extra(Card.GoogleCalendar,"Google Calendar","Upcoming events, reminders and meetings","Connected"),
            new Extra(Card.OutlookCalendar,"Outlook Calendar","Microsoft 365 appointments and Teams meetings","Connected"),
            new Extra(Card.Gmail,"Gmail","Priority mail and unread count","Connected"),
            new Extra(Card.Unified,"Unified agenda","Calendar events, tasks and deadlines","Connected"),
            new Extra(Card.Kanban,"Kanban board","Drag tasks between To Do, Doing and Done","Connected"),
            new Extra(Card.Todoist,"Todoist","Today’s priorities and task completion","Connected"),
            new Extra(Card.Notion,"Notion","Databases, tasks and recent pages","Connected"),
        };
    }
    static Extra[] Extras {get{return Extra.catalog;}}
    static IEnumerable<string> AllIds {get{return widgetIds.Concat(Extras.Select(x=>x.id.ToString()));}}
    readonly Dictionary<Card,Canvas> surfaces=new Dictionary<Card,Canvas>();
    readonly Dictionary<Card,int> pagesOf=new Dictionary<Card,int>();
    int IndexFor(Card c,int count){
        int n;
        return count>0 && pagesOf.TryGetValue(c,out n)?n%count:0;
    }
    void Advance(Card c,int count){pagesOf[c]=IndexFor(c,count)+1;UpdateCard(c);}
    string ReadValue(string key,string fallback=""){
        string value;
        return opt.data.TryGetValue(key,out value)&&value!=null?value:fallback;
    }
    int Number(string key,int fallback=0){
        int n;
        return Int32.TryParse(ReadValue(key),out n)?n:fallback;
    }
    void Record(string key,string value){
        opt.data[key]=value;Save();RefreshExtras();
    }
    static string[] Lines(string text){
        return text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
            .Select(x=>x.Trim()).Where(x=>x.Length>0).Distinct().ToArray();
    }
    void EditValue(string title,string hint,string initial,Action<string> apply,Func<string,bool> valid=null){
        var dialog=new Window{Title=title,Owner=DialogOwner,Width=510,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Paint("#F4F7FA"),FontSize=15};
        var body=new StackPanel{Margin=new Thickness(24)};
        dialog.Content=body;
        body.Children.Add(CopyText(title,22,"#102639",true));
        body.Children.Add(Note(hint));
        var input=new TextBox{Text=initial,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=170,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(10),MaxLength=8000};
        AutomationProperties.SetName(input,title);
        body.Children.Add(input);
        var error=Note("");body.Children.Add(error);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var cancel=PanelButton("Cancel",()=>dialog.Close());cancel.IsCancel=true;
        actions.Children.Add(cancel);
        actions.Children.Add(PanelButton("Save",()=>{
            if(valid!=null && !valid(input.Text.Trim())){error.Text="Check the format above and try again.";return;}
            dialog.DialogResult=true;
        }));
        body.Children.Add(actions);
        dialog.Loaded+=(s,e)=>{input.Focus();input.CaretIndex=input.Text.Length;};
        if(dialog.ShowDialog()==true)apply(input.Text.Trim());
    }
    void ConfigureText(Card c,string hint,string initial="",Func<string,bool> valid=null){
        var key=c.ToString();
        EditValue(CardLabel(c),hint,ReadValue(key,initial),value=>{
            pagesOf[c]=0;InvalidateFeed(c);Record(key,value);
        },valid);
    }
    void Example(Card c,string title,string detail,string source){
        feeds[c]=new Feed{updated=DateTime.UtcNow,rows=new List<Story>{new Story(title,detail,source)}};
    }
    void Gallery(){
        var window=new Window{Title="Rozora  ·  Widget gallery",Owner=settingsWindow??this,Width=880,
            Height=Math.Min(740,SystemParameters.WorkArea.Height-40),MinWidth=430,MinHeight=380,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Paint("#F3F6F9")};
        var root=new DockPanel{Margin=new Thickness(22),Background=window.Background};
        window.Content=root;
        var header=new StackPanel();
        DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        var heading=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};
        heading.Children.Add(CopyText("Widget gallery",26,"#102639",true));
        var count=CopyText("",14,"#00665D",true);
        heading.Children.Add(new Border{Child=count,Background=Paint("#D9F2EC"),CornerRadius=new CornerRadius(12),
            Padding=new Thickness(10,3,10,3),Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center});
        header.Children.Add(heading);
        header.Children.Add(CopyText("Previews use sample data. Choose Add to show a widget on your dashboard.",14,"#52687B"));
        var filters=new DockPanel{Margin=new Thickness(0,13,0,16)};
        header.Children.Add(filters);
        var category=new ComboBox{Width=208,Padding=new Thickness(8)};
        var groups=new[]{"All widgets","On dashboard","Essentials"}.Concat(Extras.Select(x=>x.category).Distinct()).ToArray();
        foreach(var group in groups)category.Items.Add(new ComboBoxItem{Content=group});
        category.SelectedIndex=0;
        AutomationProperties.SetName(category,"Category");
        DockPanel.SetDock(category,Dock.Right);filters.Children.Add(category);
        var search=new TextBox{Padding=new Thickness(9),Margin=new Thickness(0,0,12,0),FontSize=15};
        AutomationProperties.SetName(search,"Search widgets");
        var searchLabel=CopyText("Search");searchLabel.VerticalAlignment=VerticalAlignment.Center;searchLabel.Margin=new Thickness(0,0,10,0);
        filters.Children.Add(searchLabel);filters.Children.Add(search);
        var tiles=new WrapPanel();
        var scroll=new ScrollViewer{Content=tiles,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        root.Children.Add(scroll);
        var preview=new Clock(true);
        preview.opt.layout=3;preview.opt.freeform=true;preview.opt.cardOpacity=1;
        preview.opt.data["Tasks"]="Review the launch checklist\nSend release notes";
        preview.opt.data["Notes"]="Pick up the prints after lunch.";
        preview.opt.data["growth"]="5";
        preview.opt.data["Work"]="Design";
        preview.opt.data["Habits"]="Evening walk";
        preview.opt.data["Agenda"]=DayKey(Now.AddDays(1))+" 14:00 | Design review | https://example.org";
        preview.opt.data["Countdown"]=DayKey(Now.AddDays(7))+" 12:00 | Launch day";
        preview.opt.data["Launcher"]="https://github.com\nhttps://example.org";
        preview.down="3.4 MB/s";preview.up="255 KB/s";preview.latency="46 ms  ·  Cloudflare HTTPS";
        preview.devices=new[]{new Metric("Laptop","84%",84),new Metric("Headphones","62%",62)};
        preview.drives=new[]{new Metric("C:","128 / 512 GB free",25),new Metric("D:","640 / 1024 GB free",62.5)};
        preview.systemValues=new[]{"3.70 GHz","32 GB","12 GB"};
        for(int i=0;i<48;i++)for(int j=0;j<3;j++)preview.SampleValue(metrics[j],42+24*Math.Sin(i*.54+j)+11*Math.Cos(i*2.9));
        var dates=Enumerable.Range(0,7).Select(i=>DayKey(preview.Now.AddDays(i))).ToArray();
        preview.weather=new Reading{temperature_2m=22,apparent_temperature=21,relative_humidity_2m=60,is_day=1,weather_code=2};
        preview.observed=preview.Now;
        preview.days=new Forecast{time=dates,weather_code=new[]{2,1,0,3,61,2,0},
            temperature_2m_max=new double[]{24,25,27,22,21,23,26},temperature_2m_min=new double[]{14,16,16,13,11,13,15},
            sunrise=dates.Select(d=>d+"T06:30").ToArray(),sunset=dates.Select(d=>d+"T18:00").ToArray()};
        preview.opt.data["history"]=String.Join("\n",Enumerable.Range(0,48).Select(i=>(DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute-i*30)+","+(i==18?-1:100+i*59%220)));
        preview.Example(Card.News,"A closer look at the night sky","Science","RSS");
        preview.Example(Card.Currency,"280.00 PKR","1 USD","ExchangeRate-API");
        preview.Example(Card.GitHub,"2 open issues  ·  3 open PRs","28 days of contributions","octocat");
        preview.Example(Card.Pulse,"Build Windows app","main  ·  success","GitHub Actions");
        preview.Example(Card.Watch,"Weekend movie night","Personal watchlist","Saved locally");
        preview.Example(Card.Memories,"1969  ·  The first crewed Moon landing","History","Wikipedia");
        preview.Example(Card.Sports,"ARS  2     LIV  1","Full time","ESPN");
        preview.Example(Card.Cricket,"PAK  154/3     NZ  167/6","Pakistan need 14 runs","ESPN  ·  Stand 46");
        preview.SampleEveryday();preview.SampleProductivity();
        var catalog=widgetIds.Select((id,i)=>new Extra((Card)Enum.Parse(typeof(Card),id),widgetTitles[i],"","Essentials")).Concat(Extras).ToArray();
        var cache=new Dictionary<Card,Viewbox>();
        Action display=null;
        display=()=>{
            tiles.Children.Clear();
            var query=search.Text.Trim();
            var matches=catalog.Where(x=>(x.title+" "+x.hint).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            Func<Extra,int,bool> belongs=(x,i)=>i==0 || (i==1?Enabled(x.id.ToString()):x.category==groups[i]);
            for(int i=0;i<groups.Length;i++){
                var option=(ComboBoxItem)category.Items[i];
                var group=i<2?catalog:catalog.Where(x=>x.category==groups[i]).ToArray();
                option.Content=groups[i]+" ("+group.Count(x=>Enabled(x.id.ToString()))+"/"+group.Length+")";
            }
            foreach(var item in matches.Where(x=>belongs(x,category.SelectedIndex))){
                var id=item.id.ToString();
                bool on=Enabled(id);
                var stack=new StackPanel{Width=232};
                Viewbox sample;
                if(!cache.TryGetValue(item.id,out sample)){
                    preview.opt.added=item.id>Card.Azan?new[]{id}:new string[0];
                    preview.opt.hidden=widgetIds.Where(x=>x!=id).ToArray();
                    preview.Draw(Now);
                    var board=(Canvas)((Viewbox)preview.foregroundLayer).Child;
                    var art=board.Children.OfType<Canvas>().First(x=>x.Tag is Card);
                    board.Children.Remove(art);art.RenderTransform=Transform.Identity;
                    System.Windows.Input.KeyboardNavigation.SetTabNavigation(art,System.Windows.Input.KeyboardNavigationMode.None);
                    sample=new Viewbox{Child=art,Height=116,Width=216,IsHitTestVisible=false};
                    cache[item.id]=sample;
                }
                if(sample.Parent is Border)((Border)sample.Parent).Child=null;
                stack.Children.Add(new Border{CornerRadius=new CornerRadius(12),Background=preview.WidgetFill,Padding=new Thickness(5),Child=sample});
                var row=new DockPanel{Margin=new Thickness(0,9,0,0)};
                var button=PanelButton(on?"Remove":"Add",()=>{
                    if(SetWidgets(new[]{id},!on))display();
                });
                button.IsEnabled=!on || CanHide(new[]{id});
                AutomationProperties.SetName(button,(on?"Remove ":"Add ")+item.title);
                button.Padding=new Thickness(8,6,8,6);button.Background=Paint(on?"#E4EAF1":"#B7EEE2");
                DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);
                row.Children.Add(CopyText(item.title,15,"#132639",true));stack.Children.Add(row);
                stack.Children.Add(CopyText(item.hint==""?item.category:item.hint,13,"#476078"));
                tiles.Children.Add(new Border{Background=Brushes.White,Padding=new Thickness(12),Margin=new Thickness(4),CornerRadius=new CornerRadius(15),Child=stack});
            }
            int shown=tiles.Children.Count;
            count.Text=(shown==catalog.Length?"":shown+" of ")+catalog.Length+" widgets  ·  "+AllIds.Count(Enabled)+" on dashboard";
            if(shown==0)tiles.Children.Add(Note("No matches. Try another word or category."));
        };
        search.TextChanged+=(s,e)=>{display();scroll.ScrollToTop();};
        category.SelectionChanged+=(s,e)=>{display();scroll.ScrollToTop();};
        display();window.ShowDialog();preview.Close();
    }
    void RenderExtras(){
        surfaces.Clear();
        foreach(var x in Extras){
            Widget(x.id,()=>{
                Surface(0,0,556,332,Paint(panelColor));
                var body=new Canvas{Width=556,Height=332,ClipToBounds=true};
                Put(body,0,0);surfaces[x.id]=body;
                UpdateCard(x.id);
            });
        }
    }
    void RefreshExtras(){foreach(var c in surfaces.Keys.ToArray())UpdateCard(c);}
    void UpdateCard(Card c){
        Canvas body;
        if(!surfaces.TryGetValue(c,out body))return;
        // Preserve a focused button across timer updates.
        var focused=body.IsKeyboardFocusWithin?System.Windows.Input.Keyboard.FocusedElement as Button:null;
        int focusIndex=focused==null?-1:body.Children.IndexOf(focused);
        var previous=face;var old=currentCard;
        face=body;BeginCard(c);
        try{
            body.Children.Clear();
            var x=Extras[(int)c-11];
            var heading=Txt(x.title,24,14,508,48,28,ink,true);
            HeaderIcon((Grid)heading.Parent,c,Tint(c));
            if(c>=Card.GoogleCalendar)ProductivityCard(c);
            else if(c>=Card.MediaPlayer)EverydayCard(c);
            else if(c==Card.World || c>=Card.Tasks && c<=Card.Work && c!=Card.GitHub || c==Card.Meeting || c==Card.Garden)Organize(c);
            else if(c==Card.Currency || c==Card.GitHub || c==Card.Pulse || c==Card.News || c==Card.Sports || c==Card.Cricket || c==Card.Watch)FeedCard(c);
            else if(c<=Card.Clips || c==Card.Health)MonitorCard(c);
            else Leisure(c);
            if(body.Tag is Card)CompactExtra(c,body);
        }finally{face=previous;BeginCard(old);}
        if(focusIndex>=0 && focusIndex<body.Children.Count && body.Children[focusIndex] is Button)
            body.Children[focusIndex].Focus();
    }
    void Line(string text,int n=0,string color=null,int size=26){
        var t=Txt(text,30,85+n*53,496,50,size,color??ink,n==0);t.ToolTip=text;
    }
    void Controls(params object[] items){
        int count=items.Length/2,w=508/count;
        for(int i=0;i<count;i++){
            var label=(string)items[i*2];
            var action=(Action)items[i*2+1];
            if(label=="Refresh" || label=="Refresh daylight" || label=="Rates ↗" || label=="Edit" || label=="Edit note" || label=="Edit shortcuts" || label=="Time zones" || label=="Edit events" || label=="Edit agenda")ActionLink(label,28+i*w,261,w-10,49,accent,action);
            else ActionButton(label,28+i*w,261,w-10,49,action,i==0?accent:null);
            ((Button)face.Children[face.Children.Count-1]).Tag=FooterAction;
        }
    }
    void TickWidgets(){
        if(opt.layout!=3 || !VisibleBoard || Editing){
            if(!VisibleBoard || opt.layout!=3)StopWidgets();
            return;
        }
        TickOrganize();TickMonitors();TickLeisure();TickFeeds();TickEveryday();TickProductivity();
    }
}
