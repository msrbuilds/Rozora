using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;

partial class Clock {
    enum Card { Clock, Spotify, Activity, Outlook, Focus, Codex, Claude, Grok, Day, Weather, Azan,
        SystemStats, Network, World, Launcher, Battery, Currency, Storage, Clips, Tasks, Agenda, Notes, Habits, Countdown, GitHub, Breaks, Work, Photos, Sports, Spectrum, Ambient, News, Watch, Discovery, Games, Pulse, Health, Garden, Meeting, Memories, Sky, Cricket,
        MediaPlayer, Mixer, QuickControls, Calculator, AirQuality, Hourly, Processes, Search,
        GoogleCalendar, OutlookCalendar, Gmail, Unified, Kanban, Todoist, Notion,
        Docker, Uptime, Repository, Deployments, ApiCosts, Expiry, Incidents, Hijri, Ramadan, Fasting, Quran, Hadith, Tasbeeh, Qibla, AzanAlerts, IslamicEvents, PrayerLog }
    static readonly string[] cardNames=new[]{"Clock, weather and Azan","Spotify","Screen time","Outlook",
        "Focus timer","Codex","Claude","Grok Bot","Day progress","Weather and forecast","Azan times"}.Concat(Extras.Select(x=>x.title)).ToArray();
    FrameworkElement backdrop, cardFills, foregroundLayer;
    Canvas cardLayer,headerFills;
    Card currentCard;
    bool lightInkPalette;
    string dashboardColor { get { return opt.light?"#E8F0F6":"#0B1220"; } }
    static bool ValidColor(string value){
        return value!=null && System.Text.RegularExpressions.Regex.IsMatch(value,"^#[0-9a-fA-F]{6}$");
    }
    string OverrideFor(Card card){
        string value;
        return opt.cardColors.TryGetValue(card.ToString(),out value) && ValidColor(value)?value:null;
    }
    string FillFor(Card card){return OverrideFor(card)??opt.cardColor;}
    bool UseDarkText(Card card){
        return DarkTextOn(FillFor(card),CardAlpha(card));
    }
    bool DarkTextOn(string hex,double opacity){
        if(hex==null) return opt.light;
        var c=ColorOf(hex);
        if(opt.layout==3){
            // Estimate the visible color where a translucent card overlaps the dashboard.
            var bg=ColorOf(dashboardColor);
            double a=opacity, b=(1-a)*opt.opacity;
            if(a+b==0) return opt.light;
            c=Color.FromRgb((byte)((a*c.R+b*bg.R)/(a+b)),(byte)((a*c.G+b*bg.G)/(a+b)),
                (byte)((a*c.B+b*bg.B)/(a+b)));
        }
        return .2126*c.ScR+.7152*c.ScG+.0722*c.ScB>.20;
    }
    void BeginCard(Card card){
        currentCard=card;
        lightInkPalette=UseDarkText(card);
    }
    void ApplyLayers(){
        if(backdrop!=null) backdrop.Opacity=opt.opacity;
        if(cardLayer==null) cardFills.Opacity=CardAlpha(Card.Clock);
        else foreach(Border b in cardLayer.Children) b.Opacity=CardAlpha((Card)b.Tag);
        if(headerFills!=null)foreach(Border b in headerFills.Children)b.Opacity=opt.cardOpacity;
        foregroundLayer.Opacity=Editing?1:opt.foregroundOpacity;
    }
    void Surface(int x,int y,int w,int h,Brush brush,int radius=26){
        var fill=FillFor(currentCard);
        var style=ThemeFor(currentCard);
        var panel=new ThemeSurface{style=style,light=lightInkPalette,Width=w,Height=h,CornerRadius=new CornerRadius(style==glass?radius*1.35:radius),
            Tag=currentCard,Background=ThemePaint(style,lightInkPalette,fill,fill!=null?Paint(fill):brush is LinearGradientBrush?brush:WidgetFill),
            BorderThickness=new Thickness(1.2),BorderBrush=Paint(lightInkPalette?"#15152E49":"#1AFFFFFF")};
        StyleSurface(panel,currentCard);
        Canvas.SetLeft(panel,x); Canvas.SetTop(panel,y);
        cardLayer.Children.Add(panel);
    }
    void BuildLayers(){
        var layers=new Grid();
        BeginCard(Card.Clock);
        if(opt.layout==3){
            backdrop=DashboardBackdrop();
            layers.Children.Add(backdrop);
            face=new Canvas{Width=2520,Height=1418};
            cardLayer=new Canvas{Width=face.Width,Height=face.Height};
            headerFills=new Canvas();
            cardFills=new Viewbox{Child=new Grid{Children={cardLayer,headerFills}},IsHitTestVisible=false};
            foregroundLayer=new Viewbox{Child=face};
            if(HasCenter && !SeparateCenter) Surface(630,179,1260,900,new LinearGradientBrush(ColorOf(opt.light?"#FCFEFF":"#121F34"),
                ColorOf(opt.light?"#D6F2EF":"#103C45"),42),36);
            lightInkPalette=opt.light;
        }else{
            backdrop=null;
            cardLayer=headerFills=null;
            string color=FillFor(Card.Clock);
            var style=ThemeFor(Card.Clock);
            cardFills=new ThemeSurface{Tag=Card.Clock,style=style,light=lightInkPalette,IsHitTestVisible=false,CornerRadius=new CornerRadius(24),
                Background=ThemePaint(style,lightInkPalette,color,color==null?new LinearGradientBrush(ColorOf(opt.light?"#FCFEFF":"#111829"),
                ColorOf(opt.light?"#DBF4F2":"#153C47"),28):Paint(color))};
            StyleSurface((ThemeSurface)cardFills,Card.Clock);
            foregroundLayer=face;
        }
        layers.Children.Add(cardFills);
        layers.Children.Add(foregroundLayer);
        ApplyLayers();
        Content=layers;
    }
    void AddOpacity(ContextMenu menu,string title,double initial,Action<double> change,int minimum=0){
        var panel=new StackPanel{Margin=new Thickness(0,4,0,4)};
        var caption=new TextBlock {Text=title+"   "+initial.ToString("0%")};
        var slider=new Slider {Minimum=minimum,Maximum=100,Value=initial*100,
            Width=248,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true};
        System.Windows.Automation.AutomationProperties.SetName(slider,title);
        slider.ValueChanged+=(sender,e)=>{
            double value=slider.Value/100;
            change(value);
            caption.Text=title+"   "+value.ToString("0%");
            if((host!=null || opt.desktop.floating.Count>0) || opt.layout==3 && minimum==0 && (opt.cardColors.Count>0 || opt.cardColor!=null))
                Draw(Now);
            else ApplyLayers();
            Save();
        };
        panel.Children.Add(caption);panel.Children.Add(slider);
        menu.Items.Add(new MenuItem{Header=panel,StaysOpenOnClick=true});
    }
    void SetCardColor(Card? card,string hex){
        if(!card.HasValue) opt.cardColor=hex;
        else if(hex==null) opt.cardColors.Remove(card.Value.ToString());
        else opt.cardColors[card.Value.ToString()]=hex;
        Draw(Now); Save(); RefreshSettings();
    }
    class PickerOwner:Forms.IWin32Window { public IntPtr Handle {get;set;} }
    void PickColor(Card? card,bool matrixColor=false){
        using(var picker=new Forms.ColorDialog()){
            picker.FullOpen=true;
            picker.Color=System.Drawing.ColorTranslator.FromHtml(matrixColor?MatrixAccent(opt.light):(card.HasValue?FillFor(card.Value):opt.cardColor)??panelColor);
            var owner=new PickerOwner{Handle=new System.Windows.Interop.WindowInteropHelper(settingsWindow??DialogOwner).Handle};
            if(picker.ShowDialog(owner)!=Forms.DialogResult.OK)return;
            var color=String.Format("#{0:X2}{1:X2}{2:X2}",picker.Color.R,picker.Color.G,picker.Color.B);
            if(matrixColor)SetMatrixAccent(color);else SetCardColor(card,color);
        }
    }
    MenuItem ColorMenu(Card? card,string label){
        string selected=card.HasValue?OverrideFor(card.Value):opt.cardColor;
        string fallback=card.HasValue?opt.cardColor??panelColor:panelColor;
        var colors=new MenuItem{Header=label,Icon=Swatch(selected??fallback)};
        Action<string,string> option=(name,hex)=>{
            var row=new MenuItem{Header=name,Icon=Swatch(hex??fallback),IsChecked=hex==selected};
            row.Click+=(s,e)=>SetCardColor(card,hex);
            colors.Items.Add(row);
        };
        option(card.HasValue?"Use shared color":"Theme default",null);
        option("Midnight","#101728"); option("Graphite","#232529"); option("Black","#000000");
        option("Deep teal","#083C40"); option("Plum","#392344"); option("Ivory","#FFF6DF");
        option("Ice blue","#DCEFFF"); option("White","#FFFFFF");
        var custom=new MenuItem{Header="Custom color…"};
        custom.Click+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>PickColor(card)));
        colors.Items.Add(custom);
        return colors;
    }
    Card? CardAtPointer(){
        if(cardLayer==null) return Card.Clock;
        var point=System.Windows.Input.Mouse.GetPosition(cardLayer);
        foreach(Border b in cardLayer.Children){
            if(new Rect(Canvas.GetLeft(b),Canvas.GetTop(b),b.Width,b.Height).Contains(point)) return (Card)b.Tag;
        }
        return null;
    }
    void AppearanceMenu(ContextMenu menu,Card? selected){
        menu.Items.Add(new Separator());
        if(selected.HasValue) menu.Items.Add(ColorMenu(selected,cardNames[(int)selected.Value]+" color"));
        if(opt.layout==3) AddOpacity(menu,"Dashboard opacity",opt.opacity,v=>opt.opacity=v);
        AddOpacity(menu,"Card opacity",opt.cardOpacity,v=>opt.cardOpacity=v);
        AddOpacity(menu,"Foreground opacity",opt.foregroundOpacity,v=>opt.foregroundOpacity=v,10);
        menu.Items.Add(ThemeMenu(null));
        var colors=new MenuItem{Header="Card background colors"};
        colors.Items.Add(ColorMenu(null,"Shared color"));
        colors.Items.Add(new Separator());
        foreach(Card card in AppearanceCards()) colors.Items.Add(ColorMenu(card,CardLabel(card)));
        menu.Items.Add(colors);
        menu.Items.Add(new Separator());
    }
    Border Swatch(string hex){
        return new Border{Width=16,Height=16,Background=Paint(hex),BorderBrush=Brushes.Gray,
            BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(3)};
    }
}
