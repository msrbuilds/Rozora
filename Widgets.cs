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
            new Extra(Card.MediaPlayer,"Media Player","Control music and video in Windows media sessions","Everyday"),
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
            new Extra(Card.Docker,"Docker monitor","Container state, health, CPU and memory","Developer"),
            new Extra(Card.Uptime,"Website uptime","HTTPS status and response time","Developer"),
            new Extra(Card.Repository,"Repository stats","GitHub stars, forks, releases and open issues","Developer"),
            new Extra(Card.Deployments,"Deployments","Dokploy, Vercel and Netlify builds","Developer"),
            new Extra(Card.ApiCosts,"AI API costs","OpenAI and Anthropic spending in USD","Developer"),
            new Extra(Card.Expiry,"Domain & TLS","Registration and certificate expiry","Developer"),
            new Extra(Card.Incidents,"Service status","OpenAI, Anthropic, GitHub and Cloudflare incidents","Developer"),
            new Extra(Card.Hijri,"Hijri calendar","Browse Islamic months and adjust local dates","Islamic"),
            new Extra(Card.Ramadan,"Ramadan companion","Countdown and fasting progress","Islamic"),
            new Extra(Card.Fasting,"Sehri & Iftar","Fajr and Maghrib countdowns","Islamic"),
            new Extra(Card.Quran,"Quran verse","Daily Arabic with English and Urdu meanings","Islamic"),
            new Extra(Card.Hadith,"Daily Hadith","Referenced Arabic hadith with translations","Islamic"),
            new Extra(Card.Tasbeeh,"Digital Tasbeeh","Count dhikr and set a daily goal","Islamic"),
            new Extra(Card.Qibla,"Qibla direction","True bearing and distance to the Kaaba","Islamic"),
            new Extra(Card.AzanAlerts,"Azan reminders","Choose prayer notifications and local audio","Islamic"),
            new Extra(Card.IslamicEvents,"Islamic events","Upcoming dates and countdowns","Islamic"),
            new Extra(Card.PrayerLog,"Prayer tracker","Daily checklist, streak and weekly progress","Islamic"),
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
    static readonly ControlTemplate galleryFilter=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
      <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>
        <Grid>
          <ToggleButton Focusable='False' ClickMode='Press' Cursor='Hand'
            IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}'>
            <ToggleButton.Template>
              <ControlTemplate TargetType='ToggleButton'>
                <Border x:Name='pill' Background='#282E43' CornerRadius='9'/>
                <ControlTemplate.Triggers>
                  <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='pill' Property='Background' Value='#39435D'/></Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </ToggleButton.Template>
          </ToggleButton>
          <Border x:Name='ring' BorderThickness='1' CornerRadius='9' IsHitTestVisible='False'>
            <DockPanel Margin='12,8'>
              <Path DockPanel.Dock='Right' Stroke='#CDD5EF' StrokeThickness='1.5' Data='M0,0 L5,5 10,0' VerticalAlignment='Center'/>
              <TextBlock Foreground='#F4F7FF' VerticalAlignment='Center' Text='{TemplateBinding SelectionBoxItem}'/>
            </DockPanel>
          </Border>
          <Popup x:Name='PART_Popup' Placement='Bottom' AllowsTransparency='True' IsOpen='{TemplateBinding IsDropDownOpen}'>
            <Border Background='#F4F7FF' CornerRadius='9' Padding='6' Margin='0,4' MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}'>
              <ScrollViewer MaxHeight='330' VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer>
            </Border>
          </Popup>
        </Grid>
        <ControlTemplate.Triggers>
          <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter TargetName='ring' Property='BorderBrush' Value='#71E6CA'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>");
    Window galleryWindow;
    Action syncGallery;
    Clock SampleDashboard(){
        var preview=new Clock(true);
        preview.opt.faith=Faith;preview.SampleTokens();
        preview.today=new Activity{active=28440,apps=new[]{2160,420,180}};
        preview.prayerDay=preview.Now.Date;
        preview.times=Array.ConvertAll(new[]{330,720,925,1020,1110},m=>preview.prayerDay.AddMinutes(m));
        preview.opt.layout=3;preview.opt.freeform=true;preview.opt.cardOpacity=1;
        preview.opt.data["Tasks"]="Review launch plan\nSend release notes";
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
        preview.SampleEveryday();preview.SampleProductivity();preview.SampleDeveloper();
        return preview;
    }
    void Gallery(){
        if(Editing)return;
        if(galleryWindow!=null){
            if(galleryWindow.WindowState==WindowState.Minimized)galleryWindow.WindowState=WindowState.Normal;
            galleryWindow.Activate();return;
        }
        var window=new Window{Title="Rozora  ·  Widget gallery",Icon=Icon,
            Width=Math.Min(1180,SystemParameters.WorkArea.Width-32),Height=Math.Min(850,SystemParameters.WorkArea.Height-32),
            MinWidth=480,MinHeight=380,FontFamily=widgetFont,FontSize=14,
            WindowStartupLocation=IsVisible?WindowStartupLocation.CenterOwner:WindowStartupLocation.CenterScreen,
            Background=Paint("#10121D")};
        if(IsVisible)window.Owner=this;
        #if VERIFY
        window.ShowActivated=false;window.Opacity=0;
        #endif
        var root=new DockPanel{Margin=new Thickness(16),Background=window.Background};
        window.Content=root;
        var header=new StackPanel{Margin=new Thickness(6,4,6,12)};
        DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        var heading=new WrapPanel();
        var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,22,6)};
        brand.Children.Add(new Image{Source=RozoraBrand.Artwork("rozora.svg"),Width=44,Height=44,Margin=new Thickness(0,0,10,0)});
        var words=new StackPanel();
        words.Children.Add(CopyText("Widget gallery",23,"#FAFAFF",true));
        var count=CopyText("",13,"#B3BBD3");
        words.Children.Add(count);brand.Children.Add(words);heading.Children.Add(brand);
        var discover=PanelButton("Discover",null);
        var pinned=PanelButton("On dashboard",null);
        foreach(var tab in new[]{discover,pinned}){
            tab.Padding=new Thickness(17,10,17,10);tab.Margin=new Thickness(0,3,8,6);
            heading.Children.Add(tab);
        }
        var category=new ComboBox{Template=galleryFilter,Width=200,Padding=new Thickness(10,8,10,8),Margin=new Thickness(0,3,12,6)};
        var groups=new[]{"All widgets","On dashboard","Essentials"}.Concat(Extras.Select(x=>x.category).Distinct()).ToArray();
        foreach(var group in groups)category.Items.Add(new ComboBoxItem{Content=group,Padding=new Thickness(8,6,8,6)});
        category.SelectedIndex=0;
        AutomationProperties.SetName(category,"Category");
        heading.Children.Add(category);
        var search=new TextBox{Width=204,Padding=new Thickness(4,7,4,7),FontSize=15,Background=Brushes.Transparent,
            BorderThickness=new Thickness(0),Foreground=Brushes.White,CaretBrush=Brushes.White};
        AutomationProperties.SetName(search,"Search widgets");
        var field=new StackPanel{Orientation=Orientation.Horizontal};
        field.Children.Add(new TextBlock{FontFamily=actionFont,Text="\uE721",FontSize=17,Foreground=Paint("#BCC7E1"),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,5,0)});
        var placeholder=CopyText("Search widgets",14,"#B3BBD3");
        placeholder.IsHitTestVisible=false;placeholder.Margin=new Thickness(7,0,0,0);
        field.Children.Add(new Grid{Children={placeholder,search}});
        var clear=PanelButton("×",()=>{search.Clear();search.Focus();});
        clear.Padding=new Thickness(8,1,8,1);clear.Background=Paint("#BAC8DE");clear.Margin=new Thickness(0,4,5,4);
        AutomationProperties.SetName(clear,"Clear search");field.Children.Add(clear);
        heading.Children.Add(new Border{Background=Paint("#262A3D"),CornerRadius=new CornerRadius(10),Child=field,Margin=new Thickness(0,3,0,6)});
        header.Children.Add(heading);
        var explainer=CopyText("Sample previews   ·   Add or remove widgets to update your dashboard.",13,"#ADB8CD");
        explainer.Margin=new Thickness(0,8,0,0);header.Children.Add(explainer);
        var tiles=new WrapPanel();
        var scroll=new ScrollViewer{Content=tiles,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        root.Children.Add(scroll);
        Action resize=()=>{
            double available=scroll.ViewportWidth>0?scroll.ViewportWidth:window.Width-70;
            int columns=Math.Max(1,(int)(available/322));
            double width=Math.Floor(available/columns)-12;
            foreach(var card in tiles.Children.OfType<Border>()){
                card.Width=width;
                var stack=(StackPanel)card.Child;
                ((FrameworkElement)stack.Children[0]).Height=Math.Min(254,Math.Max(150,(width-24)*.55));
            }
        };
        scroll.ScrollChanged+=(s,e)=>{if(e.ViewportWidthChange!=0)resize();};
        var preview=SampleDashboard();
        var catalog=widgetIds.Select((id,i)=>new Extra((Card)Enum.Parse(typeof(Card),id),widgetTitles[i],"","Essentials")).Concat(Extras).ToArray();
        var cache=new Dictionary<Card,Viewbox>();
        Action display=null;
        display=()=>{
            tiles.Children.Clear();
            var query=search.Text.Trim();
            tiles.FlowDirection=FaithRtl&&category.SelectedIndex>=0&&groups[category.SelectedIndex]=="Islamic"?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
            var matches=catalog.Where(x=>(x.title+" "+x.hint+" "+x.category+(x.id>=Card.Hijri?" "+arabicTitles[(int)x.id-(int)Card.Hijri]+" "+urduTitles[(int)x.id-(int)Card.Hijri]:"")).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            Func<Extra,int,bool> belongs=(x,i)=>i==0 || (i==1?Enabled(x.id.ToString()):x.category==groups[i]);
            for(int i=0;i<groups.Length;i++){
                var option=(ComboBoxItem)category.Items[i];
                var group=i<2?catalog:catalog.Where(x=>x.category==groups[i]).ToArray();
                option.Content=groups[i]+" ("+group.Count(x=>Enabled(x.id.ToString()))+"/"+group.Length+")";
            }
            foreach(var item in matches.Where(x=>belongs(x,category.SelectedIndex))){
                var id=item.id.ToString();
                bool on=Enabled(id);
                var stack=new StackPanel();
                Viewbox sample;
                if(!cache.TryGetValue(item.id,out sample)){
                    preview.opt.added=item.id>Card.Azan?new[]{id}:new string[0];
                    preview.opt.hidden=widgetIds.Where(x=>x!=id).ToArray();
                    preview.Draw(Now);
                    var board=(Canvas)((Viewbox)preview.foregroundLayer).Child;
                    var art=board.Children.OfType<Canvas>().First(x=>x.Tag is Card);
                    board.Children.Remove(art);art.RenderTransform=Transform.Identity;
                    System.Windows.Input.KeyboardNavigation.SetTabNavigation(art,System.Windows.Input.KeyboardNavigationMode.None);
                    sample=new Viewbox{Child=art,IsHitTestVisible=false};
                    cache[item.id]=sample;
                }
                if(sample.Parent is Border)((Border)sample.Parent).Child=null;
                var style=ThemeFor(item.id);bool light=UseDarkText(item.id);
                var tile=new ThemeSurface{style=style,light=light,CornerRadius=new CornerRadius(12),Background=ThemePaint(style,light,FillFor(item.id),FillFor(item.id)==null?preview.WidgetFill:Paint(FillFor(item.id))),Padding=new Thickness(5),Child=sample};
                StyleSurface(tile,item.id);
                if(style==glass)stack.Children.Add(new Border{CornerRadius=new CornerRadius(15),Background=new LinearGradientBrush(ColorOf("#166680"),ColorOf("#75387B"),30),Child=tile});
                else stack.Children.Add(tile);
                var row=new DockPanel{Margin=new Thickness(4,13,4,1)};
                if(item.id>=Card.Hijri)row.FlowDirection=FaithFlow;
                var button=PanelButton(on?"Remove":"+  Add",()=>{
                    if(SetWidgets(new[]{id},!on))display();
                });
                button.IsEnabled=!on || CanHide(new[]{id});
                AutomationProperties.SetName(button,(on?"Remove ":"Add ")+item.title);
                button.Padding=new Thickness(13,8,13,8);button.Background=Paint(on?"#CAD2E5":"#70E5CD");
                DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);
                if(on&&opt.layout==3){
                    var duplicate=PanelButton("⧉",()=>Duplicate(item.id));
                    duplicate.ToolTip="Duplicate "+item.title;
                    AutomationProperties.SetName(duplicate,"Duplicate "+item.title);
                    duplicate.Padding=new Thickness(8,7,8,7);duplicate.Margin=new Thickness(0,0,5,0);
                    DockPanel.SetDock(duplicate,Dock.Right);row.Children.Add(duplicate);
                }
                var description=new StackPanel{Margin=new Thickness(0,0,6,0)};
                var galleryName=CopyText(item.id>=Card.Hijri?FaithTitle(item.id):item.title,16,"#F7F8FF",true);
                if(item.id>=Card.Hijri&&FaithRtl){galleryName.FontFamily=ReadingFont(galleryName.Text);galleryName.FlowDirection=FaithFlow;}
                description.Children.Add(galleryName);
                description.Children.Add(CopyText(item.category+"   ·   "+style,12,on?"#75E5D2":"#B4BFD8"));
                row.Children.Add(description);stack.Children.Add(row);
                if(item.hint!="")stack.ToolTip=item.hint;
                tiles.Children.Add(new Border{Background=Paint("#1C2030"),Padding=new Thickness(11),Margin=new Thickness(6),
                    BorderBrush=Paint(on?"#477D79":"#30374A"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(19),Child=stack});
            }
            int shown=tiles.Children.Count;
            count.Text=(shown==catalog.Length?"":shown+" of ")+catalog.Length+" widgets  ·  "+AllIds.Count(Enabled)+" on dashboard";
            if(shown==0)tiles.Children.Add(CopyText("No matches. Try another word or category.",16,"#D7DCF1"));
            discover.Background=Paint(category.SelectedIndex==0?"#70E5CD":"#BEC8E1");
            pinned.Background=Paint(category.SelectedIndex==1?"#70E5CD":"#BEC8E1");
            placeholder.Visibility=query.Length==0?Visibility.Visible:Visibility.Hidden;
            clear.Visibility=search.Text.Length==0?Visibility.Hidden:Visibility.Visible;
            resize();
        };
        discover.Click+=(s,e)=>category.SelectedIndex=0;
        pinned.Click+=(s,e)=>category.SelectedIndex=1;
        search.TextChanged+=(s,e)=>{display();scroll.ScrollToTop();};
        category.SelectionChanged+=(s,e)=>{display();scroll.ScrollToTop();};
        window.PreviewKeyDown+=(s,e)=>{
            if(e.Key==System.Windows.Input.Key.Escape){window.Close();e.Handled=true;}
            if(e.Key==System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers==System.Windows.Input.ModifierKeys.Control){
                search.Focus();search.SelectAll();e.Handled=true;
            }
        };
        // The dashboard and settings remain usable while this window is open.
        string state=null;
        Action sync=()=>{
            var current=json.Serialize(new{Faith.language,Faith.offset,SharedTheme,opt.look,opt.light,opt.cardTheme,opt.cardThemes,opt.matrixAccent,opt.cardColor,opt.cardColors,opt.opacity,opt.cardOpacity,opt.cardOpacities});
            if(state==current){display();return;}
            state=current;
            cache.Clear();
            preview.opt.light=opt.light;preview.opt.look=opt.look;preview.opt.cardTheme=opt.cardTheme;preview.opt.cardThemes=opt.cardThemes;
            preview.opt.matrixAccent=opt.matrixAccent;
            preview.opt.cardColor=opt.cardColor;preview.opt.cardColors=opt.cardColors;preview.opt.opacity=opt.opacity;
            display();
        };
        window.Activated+=(s,e)=>sync();
        window.Closed+=(s,e)=>{galleryWindow=null;syncGallery=null;preview.Close();};
        syncGallery=sync;sync();galleryWindow=window;window.Show();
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
            var heading=Txt(c>=Card.Hijri?FaithTitle(c):x.title,24,14,508,48,28,ink,true);
            if(c>=Card.Hijri&&Faith.language!=0)heading.FontFamily=ReadingFont(heading.Text);
            HeaderIcon((Grid)heading.Parent,c,Tint(c));
            if(c>=Card.Hijri){body.FlowDirection=FaithFlow;FaithCard(c);}
            else if(c>=Card.Docker)DeveloperCard(c);
            else if(c>=Card.GoogleCalendar)ProductivityCard(c);
            else if(c>=Card.MediaPlayer)EverydayCard(c);
            else if(c==Card.World || c>=Card.Tasks && c<=Card.Work && c!=Card.GitHub || c==Card.Meeting || c==Card.Garden)Organize(c);
            else if(c==Card.Currency || c==Card.GitHub || c==Card.Pulse || c==Card.News || c==Card.Sports || c==Card.Cricket || c==Card.Watch)FeedCard(c);
            else if(c<=Card.Clips || c==Card.Health)MonitorCard(c);
            else Leisure(c);
            if(body.Tag is Card||c>=Card.Hijri)CompactExtra(c,body);
        }finally{face=previous;BeginCard(old);}
        if(focusIndex>=0 && focusIndex<body.Children.Count && body.Children[focusIndex] is Button)
            body.Children[focusIndex].Focus();
    }
    void Line(string text,int n=0,string color=null,int size=26){
        var t=n>=2 && (color==muted||color==accent)?Footnote(text,30,85+n*53,496,50,color):Txt(text,30,85+n*53,496,50,size,color??ink,n==0);t.ToolTip=text;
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
        TickOrganize();TickMonitors();TickLeisure();TickFeeds();TickEveryday();TickProductivity();TickDeveloper();
    }
}
