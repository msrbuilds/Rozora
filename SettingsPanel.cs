using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Forms=System.Windows.Forms;

partial class Clock {
    Window settingsWindow;
    ScrollViewer settingsScroll;
    StackPanel settingsBody, settingsGroup;
    int settingsPage;
    readonly Button[] categories=new Button[8];
    static readonly string[] pages={"Widgets","Appearance","Display","Location","General","Updates","Layout","Desktop Freedom"};
    static readonly string[] symbols={"\uECA5","\uE790","\uE7F8","\uE707","\uE713","\uE895","\uE8A9","\uE7F4"};
    static readonly string[] tones={"#16897B","#8C5ED3","#3282E5","#EB7742","#617386","#26955B","#267C99","#006D64"};
    static readonly ControlTemplate pill=(ControlTemplate)XamlReader.Parse(@"
      <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ToggleButton'>
        <Border x:Name='track' Width='40' Height='23' CornerRadius='12' Background='#BCC5CF'>
          <Border x:Name='thumb' Width='19' Height='19' CornerRadius='10' Background='White' Margin='2' HorizontalAlignment='Left'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsChecked' Value='True'>
            <Setter TargetName='track' Property='Background' Value='#008575'/>
            <Setter TargetName='thumb' Property='HorizontalAlignment' Value='Right'/>
          </Trigger>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='track' Property='Opacity' Value='0.8'/></Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='track' Property='BorderBrush' Value='#174F99'/><Setter TargetName='track' Property='BorderThickness' Value='1'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>");
    static readonly ControlTemplate rounded=(ControlTemplate)XamlReader.Parse(@"
      <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
        <Border x:Name='box' Background='{TemplateBinding Background}' CornerRadius='8' Padding='{TemplateBinding Padding}'>
          <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='Background' Value='#D3E7E7'/></Trigger>
          <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#008575'/><Setter TargetName='box' Property='BorderThickness' Value='1'/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>");
    static TextBlock CopyText(string text,double size=14,string color="#172C42",bool bold=false){
        return new TextBlock{Text=text,FontSize=size,Foreground=Paint(color),TextWrapping=TextWrapping.Wrap,
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    }
    static Button PanelButton(string label,Action click){
        var b=new Button{Content=label,Padding=new Thickness(13,7,13,7),Template=rounded,
            Background=Paint("#EBEFF3"),Foreground=Paint("#153249"),FontWeight=FontWeights.SemiBold,Cursor=Cursors.Hand};
        if(click!=null)b.Click+=(sender,e)=>click();
        return b;
    }
    void OpenSettings(){OpenSettings(0);}
    void OpenSettings(int page){
        if(settingsWindow==null){
            var w=settingsWindow=new Window{Title="Rozora Settings",Icon=Icon,Width=840,Height=718,
                MinWidth=630,MinHeight=430,MaxHeight=SystemParameters.WorkArea.Height,
                Background=Paint("#F6F7F9"),FontFamily=new FontFamily("Segoe UI"),FontSize=14,
                WindowStartupLocation=IsVisible?WindowStartupLocation.CenterOwner:WindowStartupLocation.CenterScreen};
            if(IsVisible) w.Owner=this;
            #if VERIFY
            w.ShowActivated=false;w.Opacity=0;
            #endif
            w.Closed+=(s,e)=>{widgetSwitches.Clear();settingsWindow=null;settingsScroll=null;settingsBody=settingsGroup=null;Array.Clear(categories,0,categories.Length);};
            w.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};
            var root=new DockPanel();
            var side=new DockPanel{Width=211,Background=Paint("#E9EEF3")};
            root.Children.Add(side);
            var footer=CopyText("Rozora   ·   v"+ReleaseVersion,13,"#55687D");
            footer.Margin=new Thickness(24,18,0,22); DockPanel.SetDock(footer,Dock.Bottom);side.Children.Add(footer);
            var nav=new StackPanel{Margin=new Thickness(12,0,12,0)};
            side.Children.Add(nav);
            var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(10,26,0,26)};
            brand.Children.Add(new Image{Source=RozoraBrand.Artwork("rozora.svg"),Width=40,Height=40});
            brand.Children.Add(new Image{Source=RozoraBrand.Artwork("wordmark.svg"),Width=104,Height=26,Margin=new Thickness(10,0,0,0)});
            nav.Children.Add(brand);
            for(int i=0;i<pages.Length;i++){
                int idx=i;
                var b=categories[i]=PanelButton(pages[i],()=>SelectPage(idx));
                AutomationProperties.SetName(b,pages[i]);
                b.HorizontalContentAlignment=HorizontalAlignment.Left;
                b.Padding=new Thickness(9,8,9,8);b.Margin=new Thickness(0,2,0,2);
                var line=new StackPanel{Orientation=Orientation.Horizontal};
                var glyph=CopyText(symbols[i],15,"#FFFFFF");
                glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");glyph.HorizontalAlignment=HorizontalAlignment.Center;
                line.Children.Add(new Border{Background=Paint(tones[i]),CornerRadius=new CornerRadius(7),Width=26,Height=26,Child=glyph,Margin=new Thickness(0,0,11,0)});
                line.Children.Add(CopyText(pages[i],15,"#193549",true));b.Content=line;
                if(i==6)nav.Children.Insert(2,b);else nav.Children.Add(b);
            }
            settingsScroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            root.Children.Add(settingsScroll);w.Content=root;
        }
        SelectPage(page);
        if(!settingsWindow.IsVisible) settingsWindow.Show();
        if(settingsWindow.WindowState==WindowState.Minimized) settingsWindow.WindowState=WindowState.Normal;
        settingsWindow.Activate();
    }
    void Group(string title){
        var caption=CopyText(title,14,"#384B60",true);
        caption.Margin=new Thickness(2,20,0,8);settingsBody.Children.Add(caption);
        settingsGroup=new StackPanel();
        settingsBody.Children.Add(new Border{CornerRadius=new CornerRadius(13),Background=Brushes.White,
            BorderBrush=Paint("#E0E5EB"),BorderThickness=new Thickness(1),Padding=new Thickness(16,1,16,1),Child=settingsGroup});
    }
    void Row(string label,FrameworkElement control,string hint=null){
        if(settingsGroup.Children.Count>0)settingsGroup.Children.Add(new Border{Height=1,Background=Paint("#EBEEF2")});
        var line=new DockPanel{Margin=new Thickness(0,settingsPage==0?5:10,0,settingsPage==0?5:10),MinHeight=25};
        DockPanel.SetDock(control,Dock.Right);
        AutomationProperties.SetName(control,label);
        control.VerticalAlignment=VerticalAlignment.Center;line.Children.Add(control);
        var words=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,12,0)};
        words.Children.Add(CopyText(label,14.5));
        if(hint!=null)words.Children.Add(CopyText(hint,12.5,"#576B80"));
        line.Children.Add(words);settingsGroup.Children.Add(line);
    }
    readonly System.Collections.Generic.List<ToggleButton> widgetSwitches=new System.Collections.Generic.List<ToggleButton>();
    void UpdateSwitches(){
        int count=AllIds.Count(Enabled);
        foreach(var control in widgetSwitches){
            bool last=control.IsChecked==true && count==1;
            control.IsEnabled=!last;
            control.Opacity=last ? .6 : 1;
            control.ToolTip=last?"Enable another widget before hiding this one.":null;
            ToolTipService.SetShowOnDisabled(control,true);
        }
    }
    void Switch(string title,bool value,Action<bool> apply,string hint=null){
        var button=new ToggleButton{Template=pill,IsChecked=value,Cursor=Cursors.Hand};
        if(settingsPage==0) widgetSwitches.Add(button);
        button.Click+=(s,e)=>apply(button.IsChecked==true);
        Row(title,button,hint);
    }
    void OpacityRow(string title,double current,int min,Action<double> set){
        var box=new StackPanel{Orientation=Orientation.Horizontal};
        var pct=CopyText(current.ToString("0%"),13);pct.Width=48;pct.TextAlignment=TextAlignment.Right;
        var slider=new Slider{Width=150,Minimum=min,Maximum=100,Value=current*100,TickFrequency=1,
            IsSnapToTickEnabled=true,IsMoveToPointEnabled=true};
        AutomationProperties.SetName(slider,title);
        slider.ValueChanged+=(s,e)=>{
            var v=slider.Value/100;set(v);pct.Text=v.ToString("0%");
            if(opt.desktop.floating.Count>0 || opt.desktop.copies.Count>0 || min==0 && (opt.cardColors.Count>0||opt.cardColor!=null))SaveView();
            else{if(cardFills!=null)ApplyLayers();Save();}
        };
        box.Children.Add(slider);box.Children.Add(pct);Row(title,box);
    }
    void ColorRow(Card? card,string label){
        var actual=card.HasValue?OverrideFor(card.Value):opt.cardColor;
        var name=actual??(card.HasValue?"Shared":"Theme");
        var b=PanelButton(name,null);
        var face=new StackPanel{Orientation=Orientation.Horizontal};
        face.Children.Add(Swatch(actual??opt.cardColor??panelColor));
        face.Children.Add(CopyText("   "+name+"   ▾",13));
        b.Content=face;
        b.Click+=(s,e)=>{
            var palette=ColorMenu(card,label);
            var m=new ContextMenu{PlacementTarget=b,Placement=PlacementMode.Bottom};
            while(palette.Items.Count>0){var item=palette.Items[0];palette.Items.RemoveAt(0);m.Items.Add(item);}
            m.IsOpen=true;
        };
        var controls=new StackPanel{Orientation=Orientation.Horizontal};
        if(card.HasValue && opt.cardOpacities.ContainsKey(card.Value.ToString())){
            string key=card.Value.ToString();
            var reset=PanelButton(CardAlpha(card.Value).ToString("0%")+"  ×",()=>{
                opt.cardOpacities.Remove(key);SaveView();RefreshSettings();
            });
            reset.ToolTip="Restore shared opacity";reset.Margin=new Thickness(0,0,6,0);
            controls.Children.Add(reset);
        }
        controls.Children.Add(b);Row(label,controls);
    }
    void RefreshSettings(){
        if(settingsWindow==null)return;
        var offset=settingsScroll.VerticalOffset;
        SelectPage(settingsPage);settingsScroll.ScrollToVerticalOffset(offset);
    }
    void SelectPage(int page){
        settingsPage=page;
        widgetSwitches.Clear();
        for(int i=0;i<pages.Length;i++)categories[i].Background=i==page?Paint("#C4E6E2"):Brushes.Transparent;
        settingsBody=new StackPanel{Margin=new Thickness(28,23,28,28)};
        settingsScroll.Content=settingsBody;settingsScroll.ScrollToTop();
        settingsBody.Children.Add(CopyText(pages[page],26,"#102639",true));
        if(page==7)FreedomPage();
        else if(page==6)LayoutPage();
        else if(page==0){
            settingsBody.Children.Add(Note(opt.layout==3?"Choose what appears on your dashboard. Keep at least one widget on.":"These switches apply to Dashboard. Smaller clocks have fixed content."));
            if(opt.layout!=3)settingsBody.Children.Add(PanelButton("Switch to Dashboard",()=>ChangeLayout(3)));
            settingsBody.Children.Add(PanelButton("Open widget gallery  ·  "+AllIds.Count()+" widgets",Gallery));
            string[] groups={"Time and focus","Music and productivity","AI usage"};
            int[] first={0,5,8,11};
            for(int g=0;g<3;g++){
                Group(groups[g]);
                for(int i=first[g];i<first[g+1];i++){
                    string id=widgetIds[i];
                    Switch(widgetTitles[i],Enabled(id),on=>{
                        if(!SetWidgets(new[]{id},on,false))RefreshSettings();
                        else UpdateSwitches();
                    });
                }
            }
            if(opt.added.Length>0){
                Group("Added widgets");
                foreach(var x in Extras.Where(x=>Enabled(x.id.ToString())))
                    Switch(x.title,true,on=>SetWidgets(new[]{x.id.ToString()},on),x.hint);
            }
            UpdateSwitches();
            settingsBody.Children.Add(Note("Screen time tracks active app use. AI cards read local reports. Outlook requires a separate sign-in."));
        }else if(page==1){
            Group("Theme");
            Switch("Light theme",opt.light,v=>{opt.light=v;SaveView();RefreshSettings();});
            ClockChoices();
            Group("Card theme");ThemeChoices();StudioControls();
            Group("Opacity");
            if(opt.layout==3) OpacityRow("Dashboard",opt.opacity,0,v=>opt.opacity=v);
            OpacityRow("Cards",opt.cardOpacity,0,v=>opt.cardOpacity=v);
            OpacityRow("Text and icons",opt.foregroundOpacity,10,v=>opt.foregroundOpacity=v);
            settingsBody.Children.Add(Note("Right-click a card to set its own opacity. Select × below to restore shared opacity."));
            Group("Card backgrounds");
            ColorRow(null,"Shared color");
            foreach(Card c in AppearanceCards())ColorRow(c,CardLabel(c));
        }else if(page==2){
            Group("Window");
            var choice=new ComboBox{ItemsSource=names,SelectedIndex=opt.layout,Width=148,Padding=new Thickness(6)};
            choice.SelectionChanged+=(s,e)=>ChangeLayout(choice.SelectedIndex);
            Row("Window style",choice);
            Row("Dashboard layout",PanelButton("Columns and sizes…",()=>SelectPage(6)));
            Switch("Always on top",opt.pinned,v=>{Topmost=opt.pinned=v;Save();});
            Row("Window position",PanelButton("Recenter",()=>MoveTo(PreferredDisplay())));
            Group("Preferred screen");
            foreach(var display in Forms.Screen.AllScreens){
                var screen=display;
                var btn=PanelButton(screen.DeviceName==opt.monitor?"Selected":"Move here",()=>MoveTo(screen));
                Row(screen.DeviceName.Replace(@"\\.\","")+(screen.Primary?"  ·  Primary":""),btn,screen.Bounds.Width+" × "+screen.Bounds.Height);
            }
            settingsBody.Children.Add(Note("Rozora waits in the system tray while the selected screen is disconnected."));
        }else if(page==3){
            Group("City and time");
            Row(opt.city.ToString(),PanelButton("Change…",LocationDialog),opt.city.timezone);
            Switch("24-hour clock",opt.military,v=>{opt.military=v;SaveView();});
            Group("Prayer times");
            Row("Calculation method",PanelButton("Edit…",LocationDialog),methods[Math.Max(0,Array.IndexOf(methodIds,opt.method))]);

            Row("Asr calculation",CopyText(opt.school==1?"Hanafi":"Standard"));
            FaithSettings();
            Group("Forecast");
            Row("Weather by Open-Meteo",TextAction("Refresh","#00665D",14,Refresh));
        }else if(page==4){
            Group("Startup");
#if STORE
            Row("Start with Windows",PanelButton("Startup apps ↗",()=>Launch("ms-settings:startupapps")),"Enable Rozora in Windows Settings.");
#else
            try{
                Switch("Start with Windows",StartsWithWindows(),v=>{
                    try{SetStartup(v);}catch(Exception ex){MessageBox.Show(settingsWindow,ex.Message,Title);RefreshSettings();}
                },"Launch Rozora when you sign in.");
            }catch(Exception){Row("Start with Windows",CopyText("Unavailable"));}
#endif
            Group("Help");
            Row("Setup wizard",PanelButton("Run setup…",()=>{settingsWindow.Close();Configure();}));
            Row("Settings and screenshots",PanelButton("Documentation ↗",()=>Launch("https://rozora.msrbuilds.com/docs/")));
        }else{
            Group("Rozora   ·   v"+ReleaseVersion);
#if STORE
            Row("Microsoft Store",PanelButton("Open Store ↗",OpenStore));
            settingsBody.Children.Add(Note("Microsoft Store manages updates for this edition."));
#else
            Switch("Check daily for updates",opt.autoUpdate,v=>{opt.autoUpdate=v;Save();});
            Row("GitHub Releases",PanelButton("Check for updates…",()=>{settingsWindow.Close();CheckUpdates(true);}));
            settingsBody.Children.Add(Note("Updates require confirmation. Rozora restarts after installation and keeps your settings."));
#endif
        }
    }
    void MoveTo(Forms.Screen screen){
        if(screen!=null){Center(screen);if(settingsWindow!=null)settingsWindow.Activate();}
        RefreshSettings();
    }
    void ChangeLayout(int layout){
        if(layout<0||layout==opt.layout)return;
        opt.layout=layout;
        if(PreferredDisplay()==null)Save();
        MoveTo(PreferredDisplay());
    }
}
