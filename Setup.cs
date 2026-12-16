using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;

partial class Clock {
    static readonly string[] widgetIds={"Clock","Weather","Azan","Focus","Day","Spotify","Activity","Outlook","Codex","Claude","Grok"};
    static readonly string[] widgetTitles={"Clock and date","Weather and forecast","Azan times","Focus timer","Day progress","Spotify player","Screen time","Priority Outlook mail","Codex usage","Claude usage","Grok Bot usage"};
    bool Enabled(string id){return opt.hidden==null || Array.IndexOf(opt.hidden,id)<0;}
    bool WantsWeather {get{return opt.layout!=3 || Enabled("Weather");}}
    bool WantsPrayer {get{return opt.layout==3 && Enabled("Azan");}}
    bool HasCenter {get{return Enabled("Clock") || Enabled("Weather") || Enabled("Azan");}}
    static TextBlock Note(string text){
        return new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Foreground=Paint("#40576B"),Margin=new Thickness(0,9,0,10)};
    }
    void SetupPages(Window dialog,StackPanel city,StackPanel actions,Button next,Button search){
        dialog.Title="Set up Rozora";
        dialog.Width=570;
        dialog.Height=718;
        var shell=new DockPanel{Margin=new Thickness(26,18,26,22)};
        var scroll=(ScrollViewer)dialog.Content;
        scroll.Content=null;
        dialog.Content=shell;
        city.Margin=new Thickness(0);
        city.Children.Remove(actions);
        var header=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,16)};
        header.Children.Add(new Image{Source=RozoraBrand.Artwork("rozora.svg"),Width=45,Height=45});
        header.Children.Add(new Image{Source=RozoraBrand.Artwork("wordmark.svg"),Width=118,Height=27,Margin=new Thickness(10,0,0,0)});
        var step=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(32,0,0,0),Foreground=Paint("#09665B"),FontWeight=FontWeights.SemiBold};
        header.Children.Add(step);
        DockPanel.SetDock(header,Dock.Top);shell.Children.Add(header);
        DockPanel.SetDock(actions,Dock.Bottom);shell.Children.Add(actions);
        shell.Children.Add(scroll);
        var back=new Button{Content="Back",Width=85,Margin=new Thickness(0,0,10,0)};
        actions.Children.Insert(0,back);
        city.Children.Add(Note("Search uses Open-Meteo. Weather and prayer widgets share city coordinates with their providers."));
        var screen=new StackPanel();
        screen.Children.Add(new TextBlock{Text="Choose your screen",FontSize=24,FontWeight=FontWeights.SemiBold});
        screen.Children.Add(Note("Choose where Rozora should open. You can change this from the tray menu at any time."));
        var choices=new ListBox{Padding=new Thickness(8),MinHeight=76,FontSize=17};
        System.Windows.Automation.AutomationProperties.SetName(choices,"Preferred screen");
        screen.Children.Add(choices);
        screen.Children.Add(Note("On one screen the taskbar stays accessible. If your chosen screen is disconnected, Rozora waits in the system tray."));
        var widgets=new StackPanel();
        widgets.Children.Add(new TextBlock{Text="Choose your widgets",FontSize=24,FontWeight=FontWeights.SemiBold});
        widgets.Children.Add(Note("Pick at least one. You can run setup again from Settings."));
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        var boxes=new CheckBox[widgetIds.Length];
        for(int i=0;i<boxes.Length;i++){
            var box=new CheckBox{Content=widgetTitles[i],IsChecked=Enabled(widgetIds[i]),Margin=new Thickness(2,10,4,10)};
            boxes[i]=box;grid.Children.Add(box);
        }
        widgets.Children.Add(grid);
        widgets.Children.Add(Note("Screen time counts active seconds and AI app use. AI usage cards read local reports. Outlook requires a separate sign-in."));
        var auto=new CheckBox{Content="Check GitHub for updates daily",IsChecked=opt.autoUpdate,Margin=new Thickness(2,12,0,0)};
        widgets.Children.Add(auto);
        widgets.Children.Add(Note("Updates require your approval. Your preferences stay on this PC."));
        var pages=new[]{city,screen,widgets};
        int page=0;
        Action validate=()=>{
            if(page==1) next.IsEnabled=choices.SelectedItem!=null;
            if(page==2) next.IsEnabled=boxes.Any(b=>b.IsChecked==true);
        };
        foreach(var box in boxes){box.Checked+=(s,e)=>validate(); box.Unchecked+=(s,e)=>validate();}
        choices.SelectionChanged+=(s,e)=>validate();
        Action<int> show=index=>{
            page=index;
            if(page==1){
                var preferred=FirstDisplay(Forms.Screen.AllScreens);
                var selected=choices.SelectedValue as string??opt.monitor??(preferred==null?null:preferred.DeviceName);
                choices.Items.Clear();
                foreach(var d in Forms.Screen.AllScreens){
                    var entry=new ListBoxItem{Content=d.DeviceName.Replace(@"\\.\","")+(d.Primary?"  ·  Primary":"")+"     "+d.Bounds.Width+" × "+d.Bounds.Height,Tag=d.DeviceName,Padding=new Thickness(8)};
                    choices.Items.Add(entry);
                }
                choices.SelectedValuePath="Tag";
                choices.SelectedValue=selected;
                if(choices.SelectedIndex<0 && choices.Items.Count>0) choices.SelectedIndex=0;
            }
            step.Text="STEP "+(page+1)+" OF 3";
            back.Visibility=page==0?Visibility.Collapsed:Visibility.Visible;
            next.Content=page==2?"Open dashboard":"Next";
            search.IsDefault=page==0;
            next.IsDefault=page!=0;
            scroll.Content=pages[page];scroll.ScrollToTop();
            validate();
        };
        back.Click+=(s,e)=>show(page-1);
        next.Click+=(s,e)=>{
            if(page<2){show(page+1);return;}
            var display=choices.SelectedValue as string;
            if(!Forms.Screen.AllScreens.Any(d=>d.DeviceName==display)){show(1);return;}
            opt.monitor=display;opt.layout=3;opt.x=opt.y=-99999;
            opt.hidden=widgetIds.Where((id,i)=>boxes[i].IsChecked!=true).ToArray();
            opt.autoUpdate=auto.IsChecked==true;
            dialog.DialogResult=true;
        };
        show(0);
    }
    void Configure(){
        if(!EditLocation(true)) return;
        var screen=PreferredDisplay();
        if(screen==null){SetWaiting(true); Hide();return;}
        Center(screen);
        if(Enabled("Spotify")) Player();
        if(Enabled("Outlook") && opt.outlook) Outlook(false);
    }
    // Collapse empty slots without changing the size of text or controls.
    void Widget(Card card,int originalTop,int height,ref int top,Action draw){
        if(!Enabled(card.ToString())) return;
        BeginCard(card);
        int start=face.Children.Count,fill=cardLayer.Children.Count;
        draw();
        for(int i=start;i<face.Children.Count;i++){
            var child=face.Children[i];
            Canvas.SetTop(child,Canvas.GetTop(child)+top-originalTop);
        }
        for(int i=fill;i<cardLayer.Children.Count;i++){
            var child=cardLayer.Children[i];
            Canvas.SetTop(child,Canvas.GetTop(child)+top-originalTop);
        }
        top+=height+23;
    }
}
