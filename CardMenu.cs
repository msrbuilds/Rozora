using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

partial class Clock {
    double CardAlpha(Card card){
        double value;
        return opt.cardOpacities.TryGetValue(card.ToString(),out value) && value>=0 && value<=1 ? value : opt.cardOpacity;
    }
    void SaveView(){
        if(!awaitingDisplay) Draw(Now);
        Save();
    }
    void StopMail(){
        if(mailBusy) return;
        opt.outlook=false; inbox=new Mail[0]; mailState="Connect your Microsoft account";
        Save(); Repaint();
    }
    string[] CardWidgets(Card card){
        return card==Card.Clock && !SeparateCenter ? new[]{"Clock","Weather","Azan"} : new[]{card.ToString()};
    }
    bool CanHide(string[] ids){return AllIds.Any(id=>Enabled(id) && !ids.Contains(id));}
    bool SetWidgets(string[] ids,bool visible,bool refreshPanel=true){
        if(!visible && !CanHide(ids)) return false;
        opt.hidden=widgetIds.Where(id=>ids.Contains(id)?!visible:!Enabled(id)).ToArray();
        opt.added=Extras.Select(x=>x.id.ToString()).Where(id=>ids.Contains(id)?visible:Enabled(id)).ToArray();
        if(!Enabled("Spectrum"))StopSpectrum();
        if(!Enabled("Ambient"))StopAmbient();
        if(!Enabled("Clips"))ClearClips();
        if(!Enabled("Work"))CommitWork(false);
        foreach(var key in feeds.Keys.Where(c=>!Enabled(c.ToString())).ToArray())feeds.Remove(key);
        if(!Enabled("Outlook")) inbox=new Mail[0];
        SaveView();
        if(boardStarted && visible){
            if(ids.Contains("Spotify")) Player();
            if(ids.Contains("Outlook") && opt.outlook) Outlook(false);
            if(ids.Any(id=>id=="Claude" || id=="Codex" || id=="Grok")) CheckLimits();
        }
        if(refreshPanel)RefreshSettings();
        return true;
    }
    static MenuItem Command(ItemsControl parent,string title,Action run,bool check=false,bool enabled=true){
        var item=new MenuItem{Header=title,IsChecked=check,IsEnabled=enabled};
        item.Click+=(s,e)=>run();
        parent.Items.Add(item);
        return item;
    }
    void ShowContext(){
        if(Editing)return;
        var menu=ContextFor(CardAtPointer());
        menu.Closed+=(s,e)=>{if(settingsPage==1)RefreshSettings();};
        menu.Placement=PlacementMode.MousePoint;
        menu.IsOpen=true;
    }
    ContextMenu ContextFor(Card? selected){
        var menu=new ContextMenu{FontSize=14};
        if(!selected.HasValue){
            AddOpacity(menu,"Dashboard opacity",opt.opacity,v=>opt.opacity=v);
            var hidden=widgetIds.Where(id=>!Enabled(id)).ToArray();
            if(hidden.Length>0){
                var show=new MenuItem{Header="Show widget"};
                foreach(var id in hidden){
                    var key=id;
                    Command(show,widgetTitles[Array.IndexOf(widgetIds,id)],()=>SetWidgets(new[]{key},true));
                }
                menu.Items.Add(show);
            }
            DesktopMenu(menu);
            Command(menu,"Edit dashboard",StartEdit);
            Command(menu,"Widget gallery…",Gallery);
            Command(menu,"Manage widgets…",OpenSettings);
            Command(menu,"Dashboard layout…",()=>OpenSettings(6));
            Command(menu,"Appearance…",()=>OpenSettings(1));
            return menu;
        }
        var card=selected.Value;
        if(IsCopy(card))return CopyMenu(card);
        var ids=CardWidgets(card);
        menu.Items.Add(new MenuItem{Header=CardLabel(card),IsEnabled=false,FontWeight=FontWeights.SemiBold});
        if(card==Card.Clock || card==Card.Weather || card==Card.Azan){
            Command(menu,"Location and Azan settings…",()=>Dispatcher.BeginInvoke(new Action(LocationDialog)));
            if(card==Card.Clock && (opt.layout!=3 || Enabled("Clock"))) Command(menu,"24-hour clock",()=>{opt.military=!opt.military;SaveView();RefreshSettings();},opt.military);
            if(WantsWeather && (!Freeform || card==Card.Weather)) Command(menu,"Refresh weather",Refresh,false,!busy);
            if(opt.layout==3 && !SeparateCenter){
                foreach(var id in ids){
                    var key=id;
                    Command(menu,widgetTitles[Array.IndexOf(widgetIds,id)],()=>SetWidgets(new[]{key},!Enabled(key)),
                        Enabled(id),!Enabled(id)||CanHide(new[]{id}));
                }
            }
        }else if(card==Card.Spotify){
            Command(menu,"Open Spotify",()=>Launch("spotify:"));
            Command(menu,playing?"Pause":"Play",()=>Player("play"),false,connected);
        }else if(card==Card.Focus){
            Command(menu,running?"Pause":"Start",ToggleTimer);
            Command(menu,"Reset timer",ResetTimer);
            Command(menu,rest?"25 min focus":"5 min break",SwitchTimer);
        }else if(card==Card.Outlook){
            bool connect=!opt.outlook||mailState.StartsWith("Could");
            Command(menu,connect?"Connect Outlook":"Refresh inbox",()=>Outlook(connect),false,!mailBusy);
            if(opt.outlook) Command(menu,"Stop sync",StopMail,false,!mailBusy);
        }else if(card==Card.Day || card==Card.Activity){
            Command(menu,"Change city and time zone…",()=>Dispatcher.BeginInvoke(new Action(LocationDialog)));
        }else if(card==Card.AirQuality||card==Card.Hourly){
            Command(menu,"Change dashboard city…",()=>Dispatcher.BeginInvoke(new Action(LocationDialog)));
            Command(menu,"Refresh forecast",()=>LoadForecast(card,true));
        }else if(card>Card.Azan)Command(menu,"Widget gallery…",Gallery);
        else Command(menu,"Refresh usage",CheckLimits,false,!checking);

        menu.Items.Add(new Separator());
        AddOpacity(menu,"Card opacity",CardAlpha(card),v=>opt.cardOpacities[card.ToString()]=v);
        Command(menu,"Use shared opacity",()=>{opt.cardOpacities.Remove(card.ToString());SaveView();RefreshSettings();},
            !opt.cardOpacities.ContainsKey(card.ToString()));
        menu.Items.Add(ThemeMenu(card));PersonalMenu(menu,card);
        menu.Items.Add(ColorMenu(card,"Background color"));
        menu.Items.Add(new Separator());
        if(opt.layout==3){
            WindowCommands(menu,card);
            if(!Freeform)CardLayoutMenu(menu,card);
            Command(menu,"Edit dashboard",StartEdit);
            bool canHide=CanHide(ids);
            Command(menu,"Hide this card",()=>SetWidgets(ids,false),false,canHide);
            if(!canHide) Command(menu,"Choose another widget first…",OpenSettings);
        }else{
            Command(menu,"Settings…",()=>OpenSettings(2));
            Command(menu,"Hide to tray",Hide);
        }
        return menu;
    }
}
