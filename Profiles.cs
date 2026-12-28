using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Web.Script.Serialization;

partial class Clock {
    // A profile describes the dashboard only. Device, main city, integrations,
    // personal records and startup settings stay on this machine.
    public class Profile {
        public string format,wallpaperFile;
        public bool freeform,light;
        public double opacity,foregroundOpacity,cardOpacity;
        public string cardColor,matrixAccent;
        public Personalization look=new Personalization();
        public string cardTheme=classic;
        public Dictionary<string,string> cardThemes=new Dictionary<string,string>();
        public string[] hidden,added;
        public LayoutOptions dashboard;
        public Dictionary<string,double[]> positions;
        public Dictionary<string,string> cardColors;
        public Dictionary<string,double> cardOpacities;
        public Desktop desktop;
    }
    const string layoutFormat="rozora-layout-1";
    static bool ValidDesktop(Desktop desktop){
        if(desktop==null||desktop.copies==null||desktop.floating==null||desktop.copies.Count>32)return false;
        var ids=new HashSet<string>(AllIds);
        foreach(var r in desktop.copies){
            if(r==null||r.id<100||r.id>=132||!ids.Add(r.id.ToString())||!AllIds.Contains(r.type)||r.data==null)return false;
        }
        if(!ValidClusters(desktop,ids))return false;
        foreach(var pair in desktop.floating){
            var p=pair.Value;
            if(!ids.Contains(pair.Key)||p==null||!(Math.Abs(p.x)<100000 && Math.Abs(p.y)<100000 &&
                p.w>=220 && p.w<=3000 && p.h>=125 && p.h<=2200))return false;
        }
        return true;
    }
    void NormalizeDesktop(){
        if(!ValidDesktop(opt.desktop))opt.desktop=new Desktop();
        if(opt.profiles==null)opt.profiles=new Dictionary<string,Profile>();
        if(String.IsNullOrWhiteSpace(opt.activeProfile))opt.activeProfile="Default";
    }
    Profile CaptureProfile(){
        return new Profile{format=layoutFormat,wallpaperFile=opt.wallpaperFile,look=opt.look,freeform=opt.freeform,light=opt.light,opacity=opt.opacity,
            cardOpacity=opt.cardOpacity,foregroundOpacity=opt.foregroundOpacity,cardColor=opt.cardColor,
            hidden=opt.hidden??new string[0],added=opt.added,dashboard=LayoutConfig,positions=opt.positions,
            matrixAccent=opt.matrixAccent,cardTheme=opt.cardTheme,cardThemes=opt.cardThemes,cardColors=opt.cardColors,cardOpacities=opt.cardOpacities,desktop=opt.desktop};
    }
    static void ValidateLayout(Profile p){
        if(p==null||!ValidLook(p.look)||p.format!=layoutFormat||!ValidDesktop(p.desktop)||p.hidden==null||p.added==null||
            p.dashboard==null||p.dashboard.widths==null||p.dashboard.columns==null||p.dashboard.sizes==null||
            p.positions==null||p.cardOpacities==null||p.cardColors==null)throw new InvalidDataException("Incomplete Rozora layout.");
        var l=p.dashboard;
        var ids=new HashSet<string>(AllIds.Concat(p.desktop.copies.Select(r=>r.id.ToString())));
        if(l.widths.Length<1||l.widths.Length>4||l.widths.Any(v=>v<15||v>100)||l.widths.Sum()!=100||
            l.gap<8||l.gap>48||l.columns.Any(x=>!ids.Contains(x.Key)||x.Value<0||x.Value>=l.widths.Length)||
            l.sizes.Any(x=>!ids.Contains(x.Key)||!cardSizes.Contains(x.Value))||
            p.hidden.Any(id=>!widgetIds.Contains(id))||p.added.Any(id=>!Extras.Any(e=>e.id.ToString()==id))||
            (!widgetIds.Except(p.hidden).Any()&&p.added.Length==0)||
            !styles.Contains(p.cardTheme)||p.cardThemes==null||p.cardThemes.Any(x=>!ids.Contains(x.Key)||!styles.Contains(x.Value))||
            p.matrixAccent!=null&&!ValidColor(p.matrixAccent)||p.cardColors.Any(x=>!ids.Contains(x.Key)||!ValidColor(x.Value))||p.cardColor!=null&&!ValidColor(p.cardColor)||
            p.cardOpacities.Any(x=>!ids.Contains(x.Key)||!(x.Value>=0&&x.Value<=1))||
            !(p.opacity>=0&&p.opacity<=1&&p.cardOpacity>=0&&p.cardOpacity<=1&&p.foregroundOpacity>=.1&&p.foregroundOpacity<=1))
            throw new InvalidDataException("Invalid widget, appearance or column settings.");
        foreach(var entry in p.positions){
            var a=entry.Value;
            if(!ids.Contains(entry.Key)||a==null||a.Length!=4||a.Any(v=>!(v>=0&&v<=workWidth+.001))||
                !Valid(new Rect(a[0],a[1],a[2],a[3])))throw new InvalidDataException("Invalid widget position.");
        }
    }
    Profile Shareable(){
        var p=CaptureProfile();
        p.wallpaperFile=null;
        p.look=json.Deserialize<Personalization>(json.Serialize(opt.look));
        if(p.look.wall=="Image")p.look.wall="Plain";
        p.desktop=new Desktop{clusters=p.desktop.clusters,floating=p.desktop.floating,copies=p.desktop.copies.Select(r=>new Replica{id=r.id,type=r.type}).ToList()};
        ValidateLayout(p);
        return p;
    }
    static Profile ReadLayout(string text){
        if(text.Length>262144)throw new InvalidDataException("Layout is too large.");
        var parser=new JavaScriptSerializer{MaxJsonLength=262144,RecursionLimit=12};
        var p=parser.Deserialize<Profile>(text);
        ValidateLayout(p);
        p.wallpaperFile=null;
        if(p.look.wall=="Image")p.look.wall="Plain";
        // Never accept widget content, paths, URLs or account preferences from a shared file.
        p.desktop.copies=p.desktop.copies.Select(r=>new Replica{id=r.id,type=r.type}).ToList();
        return p;
    }
    void AdoptProfile(Profile p){
        opt.freeform=p.freeform;opt.dashboard=p.dashboard;opt.positions=p.positions;
        opt.hidden=p.hidden;opt.added=p.added;opt.light=p.light;opt.opacity=p.opacity;
        opt.foregroundOpacity=p.foregroundOpacity;opt.cardColor=p.cardColor;opt.cardOpacity=p.cardOpacity;
        opt.wallpaperFile=p.wallpaperFile;opt.look=p.look;opt.matrixAccent=p.matrixAccent;opt.cardTheme=p.cardTheme;opt.cardThemes=p.cardThemes;
        opt.cardColors=p.cardColors;opt.cardOpacities=p.cardOpacities;opt.desktop=p.desktop;
    }
    void LoadProfile(string name,Profile p){
        ValidateLayout(p);
        StopWidgets();ResetDesktop();
        opt.profiles[opt.activeProfile]=CaptureProfile();
        opt.profiles.Remove(name);
        opt.activeProfile=name;ResetHistory();
        AdoptProfile(p);
        if(!Enabled("Outlook"))inbox=new Mail[0];
        foreach(var key in feeds.Keys.Where(k=>!Enabled(k.ToString())).ToArray())feeds.Remove(key);
        if(opt.layout!=3){opt.layout=3;var screen=PreferredDisplay();if(screen!=null)PlaceOn(screen);}
        SetFloatsOnly(false);SetThrough(false);
        SaveView();Transition();RefreshSettings();
        if(boardStarted){
            if(Enabled("Spotify"))Player();
            if(Enabled("Outlook")&&opt.outlook)Outlook(false);
            CheckLimits();
        }
    }
    void SwitchProfile(string name){
        if(Editing || !opt.profiles.ContainsKey(name))return;
        try{LoadProfile(name,opt.profiles[name]);}
        catch(InvalidDataException ex){MessageBox.Show(ex.Message,Title);}
    }
    string NextProfile(){
        var names=opt.profiles.Keys.Concat(new[]{opt.activeProfile}).OrderBy(n=>n,StringComparer.OrdinalIgnoreCase).ToArray();
        return names[(Array.IndexOf(names,opt.activeProfile)+1)%names.Length];
    }
    void ChooseProfileName(string title,Action<string> done){
        EditValue(title,"Choose a unique name, up to 40 characters.","",done,
            value=>value.Length>0&&value.Length<=40&&!value.Any(Char.IsControl)&&
                !opt.profiles.Keys.Concat(new[]{opt.activeProfile}).Contains(value,StringComparer.OrdinalIgnoreCase));
    }
    void ExportLayout(){
        var file=new Microsoft.Win32.SaveFileDialog{Title="Export dashboard layout",FileName="Rozora-layout.json",Filter="Rozora layout (*.json)|*.json"};
        if(file.ShowDialog(settingsWindow)!=true)return;
        try{
            string text=json.Serialize(Shareable());
            if(text.Length>262144)throw new InvalidDataException("Layout is too large.");
            File.WriteAllText(file.FileName,text);
        }catch(Exception ex){MessageBox.Show(settingsWindow,"Could not export the layout. "+ex.Message,Title);}
    }
    void ImportLayout(){
        var file=new Microsoft.Win32.OpenFileDialog{Title="Import dashboard layout",Filter="Rozora layout (*.json)|*.json"};
        if(file.ShowDialog(settingsWindow)!=true)return;
        try{
            if(new FileInfo(file.FileName).Length>262144)throw new InvalidDataException("Layout is too large.");
            var p=ReadLayout(File.ReadAllText(file.FileName));
            var visible=widgetIds.Except(p.hidden).Concat(p.added).Concat(p.desktop.copies.Select(r=>r.type)).Distinct();
            if(MessageBox.Show(settingsWindow,"Create a new profile with these widgets?\n\n"+String.Join(", ",visible)+
                "\n\nEnabled widgets use your local settings and may access connected services.",Title,MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            ChooseProfileName("Import as a new profile",name=>LoadProfile(name,p));
        }catch(Exception ex){MessageBox.Show(settingsWindow,"Could not import the layout. "+ex.Message,Title);}
    }
    void ConfirmRemove(Card id){
        if(MessageBox.Show("Remove this copy and its saved content?",CardLabel(id),MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)
            RemoveCopy(id);
    }
    void FreedomPage(){
        settingsBody.Children.Add(Note("Right-click a dashboard card to stack, group, duplicate or detach it. Select the number on a stack to switch widgets."));
        if(opt.layout!=3)settingsBody.Children.Add(PanelButton("Switch to Dashboard",()=>ChangeLayout(3)));
        WorkspaceSettings();
        TemplateControls();
        Group("Dashboard profiles");
        Row(opt.activeProfile+"  ·  Active",PanelButton("Rename",()=>ChooseProfileName("Rename profile",n=>{UpdateBindings(opt.activeProfile,n);opt.activeProfile=n;Save();RefreshSettings();})),
            "Changes save automatically. Original widget data is shared.");
        foreach(string name in opt.profiles.Keys.OrderBy(n=>n)){
            string key=name;
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            line.Children.Add(PanelButton("Switch",()=>SwitchProfile(key)));
            var remove=PanelButton("Delete",()=>{
                if(MessageBox.Show(settingsWindow,"Delete this profile and its widget copies?",key,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                UpdateBindings(key,null);opt.profiles.Remove(key);Save();RefreshSettings();
            });
            remove.Margin=new Thickness(6,0,0,0);line.Children.Add(remove);
            Row(key,line);
        }
        Row("Start from this layout",PanelButton("New profile…",()=>ChooseProfileName("New dashboard profile",name=>
            {
                try{LoadProfile(name,preferences.Deserialize<Profile>(preferences.Serialize(CaptureProfile())));}
                catch(Exception error){MessageBox.Show(settingsWindow,error.Message,"Could not create profile");}
            })));
        Row("Share layout",PanelButton("Export…",ExportLayout),"Includes placement, colors and visibility. Excludes widget content, accounts and city.");
        Row("Open layout as a new profile",PanelButton("Import…",ImportLayout));
        Group("Desktop controls");
        Switch("Click-through mode",clickThrough,SetThrough,"Pass clicks through all widgets. Restore input from the tray icon.");
        if(opt.layout==3 && floats.Count>0 && !awaitingDisplay)
            Switch("Show only floating widgets",floatsOnly,SetFloatsOnly,"Restore the full dashboard from a widget or the tray icon.");
        if(opt.desktop.floating.Count>0)Row("Floating widgets",PanelButton("Dock all",DockAll));
        foreach(var key in BoardOrder().Where(k=>Floating(k)||IsCopy(k)).ToArray()){
            var id=key;
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            bool floating=Floating(id);
            line.Children.Add(PanelButton(floating?"Dock":"Detach",()=>{if(floating)DockCard(id);else FloatCard(id);}));
            if(IsCopy(id)){
                var remove=PanelButton("Remove",()=>ConfirmRemove(id));remove.Margin=new Thickness(6,0,0,0);
                line.Children.Add(remove);
            }
            Row(CardLabel(id),line);
        }
        Group("Global keyboard shortcuts");
        Switch("Enable shortcuts",opt.shortcuts,on=>{opt.shortcuts=on;BindShortcuts();Save();RefreshSettings();});
        for(int i=0;i<shortcutKeys.Length;i++)
            Row(shortcutLabels[i],CopyText("Ctrl + Alt + "+shortcutKeys[i],14,"#006D64",true),
                opt.shortcuts&&!registered.Contains(i)?"Unavailable on this PC":null);
    }
}
