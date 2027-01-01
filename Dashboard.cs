using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Linq;
using System.Globalization;

partial class Clock {
    string panelColor {get{return opt.light?"#F9FCFF":"#162235";}}
    string tile {get{if(Mono)return lightInkPalette?"#DDDDDD":"#353535";if(Dotted)return lightInkPalette?"#DDDCD9":"#242428";return lightInkPalette?"#DFE8F2":"#2A3C52";}}
    string gold {get{if(Mono)return accent;return lightInkPalette?"#92520C":"#FFD08C";}}
    string lavender {get{if(Mono)return accent;return lightInkPalette?"#54449F":"#C5B4FF";}}
    string blue {get{if(Mono)return accent;return lightInkPalette?"#1B5E9B":"#91C6FF";}}
    string green {get{if(Mono)return accent;return lightInkPalette?"#006D40":"#75E5A5";}}
    void Repaint(){ if(opt.layout==3) Draw(Now); }
    void Box(double x,double y,double w,double h,string fill,int radius=26){
        var brush=Paint(fill);
        bool graph=Dotted&&(currentCard==Card.Health||currentCard==Card.Hourly||currentCard==Card.AirQuality||currentCard==Card.GitHub||currentCard==Card.Ambient||currentCard==Card.Spectrum||h==12);
        Put(new Border{Width=w,Height=h,Background=graph?DotFill(brush,currentCard==Card.Spectrum?9:Math.Min(12,Math.Min(h,w))):brush,CornerRadius=new CornerRadius(radius)},x,y);
    }
    const int footerSize=18;
    static readonly DependencyProperty IsFooterProperty=DependencyProperty.RegisterAttached("IsFooter",typeof(bool),typeof(Clock),new PropertyMetadata(false));
    TextBlock Footnote(string str,int x,int y,int width,int height,string color){
        var text=Txt(str,x,y,width,height,footerSize,color);
        text.SetValue(IsFooterProperty,true);
        return text;
    }
    TextBlock Txt(string str,int x,int y,int width,int height,int size,string color,bool bold=false){
        TextBlock text=new TextBlock();
        text.Text=str;text.FontFamily=CardFont;text.FontSize=size;text.Foreground=Paint(color);
        text.FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal;
        text.TextTrimming=TextTrimming.CharacterEllipsis;text.VerticalAlignment=VerticalAlignment.Center;
        Grid grid=Dotted?(Grid)new MatrixGrid(text){signal=Paint(accent)}:new Grid();
        grid.Width=width;grid.Height=height;
        GlassShadow(text);grid.Children.Add(text); Put(grid,x,y);
        return text;
    }
    void ActionButton(string label,int x,int y,int w,int h,Action click,string tone=null,string hint=null,bool icon=false){
        var color=tone??tile;
        var b=new Button{Width=w,Height=h,Content=label,Foreground=Paint(tone==null?ink:lightInkPalette?"#FFFFFF":"#102032"),
            Background=Paint(color),FontFamily=icon?new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"):CardFont,FontSize=icon?28:23,
            FontWeight=FontWeights.SemiBold,BorderThickness=new Thickness(0),Cursor=Cursors.Hand,ToolTip=hint};
        b.SetValue(CardStyleProperty,ThemeFor(currentCard));
        SetActionTemplate(b);
        b.Click+=(s,e)=>click();
        System.Windows.Automation.AutomationProperties.SetName(b,hint??label);
        Put(b,x,y);
    }
    // Keep keyboard activation and the full hit area while drawing just the link text.
    static Button TextAction(string label,string color,double size,Action click,string hint=null,HorizontalAlignment align=HorizontalAlignment.Center){
        var text=new TextBlock{Text=label,FontFamily=widgetFont,FontSize=size,FontWeight=FontWeights.SemiBold,Foreground=Paint(color)};
        var link=new Button{Content=text,Background=Brushes.Transparent,BorderThickness=new Thickness(0),
            Padding=new Thickness(0),Cursor=Cursors.Hand,ToolTip=hint};
        SetActionTemplate(link,align);
        Action decorate=()=>text.TextDecorations=link.IsMouseOver || link.IsKeyboardFocused?TextDecorations.Underline:null;
        link.MouseEnter+=(s,e)=>decorate();link.MouseLeave+=(s,e)=>decorate();
        link.IsKeyboardFocusedChanged+=(s,e)=>decorate();
        link.Click+=(s,e)=>click();
        System.Windows.Automation.AutomationProperties.SetName(link,hint??label);
        return link;
    }
    void ActionLink(string label,int x,int y,int width,int height,string color,Action click,string hint=null,HorizontalAlignment align=HorizontalAlignment.Center){
        var link=TextAction(label,color,21,click,hint,align);
        link.SetValue(CardStyleProperty,ThemeFor(currentCard));
        link.Width=width;link.Height=height;Put(link,x,y);
    }
    static void SetActionTemplate(Button b,HorizontalAlignment align=HorizontalAlignment.Center){
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        if(!double.IsNaN(b.Height))border.SetValue(Border.CornerRadiusProperty,new CornerRadius(Math.Min(18,b.Height*.31)));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty,align);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        border.AppendChild(content);
        var template=new ControlTemplate(typeof(Button)){VisualTree=border};
        if(b.Background!=Brushes.Transparent){
            var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};
            hover.Setters.Add(new Setter(UIElement.OpacityProperty,.86));
            template.Triggers.Add(hover);
            var press=new Trigger{Property=Button.IsPressedProperty,Value=true};
            press.Setters.Add(new Setter(UIElement.OpacityProperty,.68));
            template.Triggers.Add(press);
        }
        b.Template=template;
    }
    void Meter(int x,int y,int w,double pct,string color){
        Box(x,y,w,12,tile,6);
        if(pct>0) Box(x,y,w*Math.Min(pct,100)/100,12,color,6);
    }
    void TitleCard(int x,int y,int h,string title,string tag,string hue){
        Surface(x,y,556,h,Paint(panelColor));
        var heading=Txt(title,x+30,y+17,340,52,29,ink,true);
        HeaderIcon((Grid)heading.Parent,currentCard,hue);
        var status=Label(tag,x+365,y+29,161,38,19,hue,true,true);
        if(currentCard==Card.Activity && status is MatrixGrid)((MatrixGrid)status).heading=true;
    }
    // The button lives in the text layer. Its surface follows shared card opacity
    // independently, including when the clock has its own color or theme.
    void HeaderButton(string label,int x,int width,Action click,string hint,bool icon=false,bool primary=false){
        string style=SharedTheme;
        bool dark=DarkTextOn(opt.cardColor,opt.cardOpacity);
        string tone=dark?"#142339":"#F6FAFF";
        string emphasis=style==matrix?MatrixAccent(dark):(dark?"#00665D":"#71E6CA");
        double radius=style==glass?26:style==matrix?10:16;
        var fill=opt.cardColor==null?WidgetFill:Paint(opt.cardColor);
        var surface=new ThemeSurface{
            toolbar=true,style=style,light=dark,Width=width-8,Height=52,CornerRadius=new CornerRadius(radius),
            Background=ThemePaint(style,dark,opt.cardColor,fill),
            BorderThickness=new Thickness(1),BorderBrush=Paint(dark?"#24152E49":"#26FFFFFF")
        };
        Canvas.SetLeft(surface,x+4);Canvas.SetTop(surface,44);headerFills.Children.Add(surface);
        var color=Paint(primary||style==matrix&&icon?emphasis:tone);
        var text=new TextBlock{Text=label,FontFamily=icon?actionFont:widgetFont,
            FontWeight=icon?FontWeights.Normal:FontWeights.SemiBold,FontSize=icon?26:23,
            TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=color};
        if(style==glass)text.Effect=dark?highlight:softShadow;
        Grid caption=style==matrix&&!icon?(Grid)new MatrixGrid(text,true){heading=true}:new Grid();
        caption.Width=width-8;caption.Height=52;caption.Children.Add(text);
        var button=new Button{Width=width,Height=60,Content=caption,ToolTip=hint=="Widget gallery"&&registered.Contains(5)?hint+"  ·  Ctrl+Alt+G":hint,Cursor=Cursors.Hand,Background=Brushes.Transparent};
        var target=new FrameworkElementFactory(typeof(Grid));
        target.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var overlay=new FrameworkElementFactory(typeof(Border)){Name="Highlight"};
        overlay.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));
        overlay.SetValue(FrameworkElement.MarginProperty,new Thickness(4));
        target.AppendChild(overlay);
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        target.AppendChild(presenter);
        var template=new ControlTemplate(typeof(Button)){VisualTree=target};
        foreach(var prop in new[]{UIElement.IsMouseOverProperty,UIElement.IsKeyboardFocusedProperty,Button.IsPressedProperty}){
            var wash=color.Clone();wash.Opacity=prop==Button.IsPressedProperty?.29:.15;
            var trigger=new Trigger{Property=prop,Value=true};
            trigger.Setters.Add(new Setter(Border.BackgroundProperty,wash,"Highlight"));
            if(prop==UIElement.IsKeyboardFocusedProperty){
                trigger.Setters.Add(new Setter(Border.BorderBrushProperty,color,"Highlight"));
                trigger.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(2),"Highlight"));
            }
            template.Triggers.Add(trigger);
        }
        button.Template=template;
        button.Click+=(s,e)=>click();
        System.Windows.Automation.AutomationProperties.SetName(button,hint);
        Put(button,x,40);
    }
    void Board(){
        resets.Clear();
        var center=face;
        BuildLayers();
        if(HasCenter && !SeparateCenter){center.Tag=Card.Clock;PrepareActions(center);Put(center,630,179);}
        drawingHeader=true;
        lightInkPalette=opt.light;
        var mark=new Image{Source=RozoraBrand.Artwork("rozora.svg"),Width=46,Height=46};
        var nameplate=new Image{Source=RozoraBrand.Artwork("wordmark.svg",ink),Width=124,Height=27};
        System.Windows.Automation.AutomationProperties.SetName(nameplate,Title);
        Put(mark,42,47);
        Put(nameplate,97,56);
        if(!Freeform && ShowAIHeading()) Txt("AI USAGE",1902,41,169,60,28,muted,true);
        if(Editing)EditBar();
        else{
            HeaderButton("\uE945",2082,60,QuickActions,"Quick actions",true);
            HeaderButton("\uECA5",2154,60,Gallery,"Widget gallery",true);
            HeaderButton("Edit",2226,108,StartEdit,"Edit dashboard");
            HeaderButton("\uE713",2346,60,OpenSettings,"Dashboard settings",true);
            HeaderButton("\uE921",2418,60,()=>Hide(),"Hide to tray",true);
        }
        var now=Now;
        string nextText=Tr("Today’s prayers complete","انتهت مواقيت اليوم","آج کے اوقات مکمل ہوئے");
        if(prayerDay!=now.Date) nextText=opt.city.ToString();
        else{
            int index=Array.FindIndex(times,t=>t>now);
            if(index>=0){
                int min=(int)Math.Ceiling((times[index]-now).TotalMinutes);
                nextText=NextPrayerLabel(index,min);
            }
        }
        if(!Editing && WantsPrayer){
            var status=CardText(Label(nextText,630,41,1260,68,34,accent,true,true));
            if(FaithRtl&&HasScript(nextText)){
                status.FlowDirection=FaithFlow;
                status.FontFamily=ReadingFont(nextText);
            }
        }
        drawingHeader=false;
        activeValue=aiValue=appValue=timerValue=null;
        Widget(Card.Spotify,SpotifyCard);
        Widget(Card.Activity,ActivityCard);
        Widget(Card.Outlook,OutlookCard);
        Widget(Card.Codex,()=>LimitsCard(137,"Codex",codex,codexAt,blue,"https://chatgpt.com/codex/settings/usage"));
        Widget(Card.Claude,ClaudeCard);
        Widget(Card.Grok,GrokCard);
        Widget(Card.Day,DayCard);
        Widget(Card.Focus,FocusCard);
        RenderExtras();
        BeginCard(Card.Clock);
        if(host!=null){RenderCopy(now);face=center;UpdateTimers();return;}
        AddCopyFrames();
        if(Freeform){
            var boxes=draft??SavedBoxes();
            FillMissing(boxes);
            DrawSeparateCards(now,WithFloating(boxes));
            MountWindows();
            HideStackPages();ArrangeFree(boxes);
        }
        else {
            if(SeparateCenter)DrawSeparateCards(now,WithFloating(null));
            MountWindows();HideStackPages();ArrangeDashboard();
        }
        ApplyLayers();
        if(Editing)foregroundLayer.Opacity=1;
        face=center;BeginCard(Card.Clock);
        UpdateTimers();
    }
    void DayCard(){
        var now=Now;
        int progress=(int)(now.TimeOfDay.TotalMinutes/14.4);
        TitleCard(1922,1100,266,"Day progress",cityName,accent);
        var percent=Txt(progress+"%",1954,1177,200,68,48,ink,true);
        ((Grid)percent.Parent).Tag=progress;
        Txt((23-now.Hour)+"h "+(59-now.Minute)+"m left",2170,1192,276,46,27,muted);
        Meter(1954,1264,492,progress,accent);
        Footnote("Day "+now.DayOfYear+" of "+(DateTime.IsLeapYear(now.Year)?366:365),1954,1292,490,48,muted);
    }
    void SpotifyCard(){
        TitleCard(42,137,339,"Spotify",playing?"PLAYING":connected?"PAUSED":"PLAYER",green);
        Box(74,228,108,108,tile,17);
        if(cover!=null) Put(new Border{Width=108,Height=108,CornerRadius=new CornerRadius(17),Background=new ImageBrush(cover){Stretch=Stretch.UniformToFill}},74,228);
        // Keep the artwork slot in the same position when a cover arrives asynchronously.
        var fallback=Label("♫",74,228,108,108,57,green,true,true);
        if(cover!=null)fallback.Visibility=Visibility.Collapsed;
        Txt(song,203,234,367,52,29,ink,true).ToolTip=song;
        Txt(artist,203,286,367,42,23,muted);
        ActionButton("\uE892",74,373,70,64,()=>Player("prev"),null,"Previous track",true);
        ActionButton(playing?"\uE769":"\uE768",160,367,80,76,()=>Player("play"),green,playing?"Pause Spotify":"Play Spotify",true);
        ActionButton("\uE893",256,373,70,64,()=>Player("next"),null,"Next track",true);
        ActionButton("Open Spotify",366,374,200,62,()=>Launch("spotify:"));
    }
    TextBlock activeValue,aiValue,appValue,timerValue;
    void ActivityCard(){
        TitleCard(42,500,378,"Screen time","TODAY",Dotted?accent:blue);
        activeValue=Txt("",74,583,240,78,47,ink,true);
        aiValue=Txt("",325,583,245,78,47,accent,true);
        MatrixHeading(Txt("Active use",74,665,240,39,24,muted));
        MatrixHeading(Txt("AI app time",325,665,230,39,24,muted));
        Rule(74,725,492,1);
        appValue=Txt("",74,745,493,49,22,ink,true);
        MatrixHeading(appValue);
        Footnote("Local tracking  ·  Idle after 60 seconds",74,803,495,43,muted);
    }
    void OutlookCard(){
        TitleCard(42,902,464,"Outlook","PRIORITY",blue);
        Txt("Flagged or high-priority unread",74,979,498,40,23,muted);
        if(inbox.Length==0){
            Txt(mailState,74,1064,494,53,25,ink,true);
            Txt("Only message headers are requested.",74,1120,494,46,22,muted);
        }
        for(int i=0;i<inbox.Length;i++){
            var msg=inbox[i];
            int y=1026+i*84;
            Txt(msg.sender,74,y,410,38,23,blue,true);
            Txt(msg.subject,74,y+36,418,38,22,ink).ToolTip=msg.subject;
            ActionButton("↗",506,y+12,58,50,()=>OpenMail(msg.link),null,"Open in Outlook");
        }
        bool signIn=!opt.outlook || mailState.StartsWith("Could");
        if(signIn)ActionButton(mailBusy?"Checking…":opt.outlook?"Reconnect":"Connect Outlook",74,1290,222,53,()=>Outlook(true),blue);
        else ActionLink(mailBusy?"Checking…":"Refresh",74,1290,222,53,blue,()=>Outlook(false),null,HorizontalAlignment.Left);
        if(opt.outlook) ActionButton("Stop sync",312,1290,177,53,StopMail);
        ActionButton("↗",508,1290,58,53,()=>Launch("ms-outlook:"),null,"Open Outlook");
    }
    void LimitsCard(int y,string name,Usage[] values,DateTime stamp,string color,string url){
        TitleCard(1922,y,315,name,name=="Claude"?"CODE":"PLAN USAGE",color);
        var valid=values.Where(q=>q.Until>Now).Take(2).ToArray();
        if(valid.Length==0){
            Txt("Awaiting usage report",1954,y+98,495,47,30,ink,true);
            Txt("Updates after a "+name+" reply",1954,y+151,495,46,23,muted);
        }
        for(int i=0;i<valid.Length;i++){
            var v=valid[i];
            int top=y+80+76*i;
            Txt((v.label=="7d"?"Weekly":v.label)+"   "+v.used.ToString("0.#")+"% used",1954,top,235,43,24,ink,true);
            ResetClock(top,v.Until);
            Meter(1954,top+50,492,v.used,color);
        }
        if(name=="Codex" && valid.Length==1 && creditText!=null)
            Txt(creditText,1954,y+167,490,49,25,muted);
        Footnote(stamp==DateTime.MinValue?"Local reports":stamp.ToString("'Reported' d MMM HH:mm"),1954,y+242,286,48,muted);
        ActionLink("View usage ↗",2244,y+242,202,48,blue,()=>Launch(url),null,HorizontalAlignment.Right);
    }
    DateTime end;
    int remaining=1500;
    bool running,rest;
    void FocusCard(){
        Surface(630,1100,1260,266,Paint(panelColor));
        MatrixHeading(Txt(rest?"SHORT BREAK":"FOCUS TIMER",683,1134,500,42,23,accent,true));
        timerValue=Txt("",677,1170,430,123,88,ink,true);
        Footnote(today.focus+" focus sessions today",685,1291,470,44,muted);
        ActionButton(running?"Pause":"Start",1145,1191,193,78,ToggleTimer,accent);
        ActionButton("Reset",1355,1191,180,78,ResetTimer);
        ActionButton(rest?"25 min focus":"5 min break",1552,1191,279,78,SwitchTimer);
    }
    void ToggleTimer(){
        if(!running) end=DateTime.UtcNow.AddSeconds(remaining);
        running=!running; Repaint();
    }
    void ResetTimer(){running=false; remaining=rest?300:1500; Repaint();}
    void SwitchTimer(){rest=!rest;ResetTimer();}
    void UpdateTimers(){
        TickResets();
        if(running){
            remaining=(int)Math.Ceiling((end-DateTime.UtcNow).TotalSeconds);
            if(remaining<=0){
                running=false;
                if(!rest){today.focus++;Grow();}
                rest=!rest; remaining=rest?300:1500;
                if(tray!=null) tray.ShowBalloonTip(5000,Title,rest?"Focus complete. Take a break.":"Break complete.",System.Windows.Forms.ToolTipIcon.Info);
                Repaint(); return;
            }
        }
        if(timerValue!=null) timerValue.Text=TimeSpan.FromSeconds(remaining).ToString(@"mm\:ss");
        if(activeValue==null) return;
        activeValue.Text=Duration(today.active);
        aiValue.Text=Duration(today.apps.Sum());
        var gap=appValue.Parent is MatrixGrid?" · ":appValue.TextAlignment==TextAlignment.Center?"  ·  ":"   ·   ";
        appValue.Text="Codex "+Duration(today.apps[0])+gap+"Claude "+Duration(today.apps[1])+gap+"Grok "+Duration(today.apps[2]);
    }
}
