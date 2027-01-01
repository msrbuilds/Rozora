using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using Forms=System.Windows.Forms;

partial class Clock {
    public class Cluster {
        public List<string> members=new List<string>();
        public bool stack,locked;
        public int page,seconds;
    }
    static bool ValidClusters(Desktop d,HashSet<string> ids){
        var seen=new HashSet<string>();
        return d.clusters!=null && d.clusters.All(g=>g!=null && g.members!=null && g.members.Count>=2 &&
            g.members.All(k=>ids.Contains(k)&&seen.Add(k)) && g.page>=0 && g.page<g.members.Count &&
            (g.seconds==0||g.seconds==10||g.seconds==30||g.seconds==60));
    }
    Cluster ClusterOf(Card c){return opt.desktop.clusters.FirstOrDefault(g=>g.members.Contains(c.ToString()));}
    bool Grouped(Card c){var g=ClusterOf(c);return g!=null&&!g.stack;}
    bool Locked(Card c){return Grouped(c)&&ClusterOf(c).locked;}
    Card[] ActiveMembers(Cluster g){
        return g.members.Select(k=>(Card)Enum.Parse(typeof(Card),k)).Where(c=>!Floating(c)&&(IsCopy(c)||Enabled(c.ToString()))).ToArray();
    }
    IEnumerable<Card> Pages(Card c){
        var g=ClusterOf(c);
        return g!=null&&g.stack?ActiveMembers(g):new[]{c};
    }
    bool Behind(Card c){
        var g=ClusterOf(c);
        if(g==null||!g.stack||Floating(c))return false;
        var pages=ActiveMembers(g);
        return pages.Length>0 && pages[g.page%pages.Length]!=c;
    }
    Card StackAnchor(Card card){
        var g=ClusterOf(card);
        return g!=null&&g.stack?(Card)Enum.Parse(typeof(Card),g.members[0]):card;
    }
    double ColumnRatio(Card card,Canvas box){
        var g=ClusterOf(card);
        return g!=null&&g.stack ? .56 : box.Height/box.Width;
    }
    void WorkspaceMarker(Card card,Rect bounds){
        var g=ClusterOf(card);
        if(g==null||bounds.Width<130||bounds.Height<76)return;
        var pages=ActiveMembers(g);
        if(g.stack&&pages.Length<2)return;
        if(!g.stack&&!Editing)return;
        var label=g.stack?(g.page%pages.Length+1)+" / "+pages.Length+"  ›":(g.locked?"Locked ":"Group ")+(opt.desktop.clusters.Where(x=>!x.stack).ToList().IndexOf(g)+1);
        var pill=new Border{Background=Paint("#EB19273E"),CornerRadius=new CornerRadius(13),Padding=new Thickness(10,2,10,3),
            Child=new TextBlock{Text=label,Foreground=Paint("#92F2DF"),FontSize=18,FontWeight=FontWeights.SemiBold},IsHitTestVisible=false};
        if(g.stack&&!Editing){
            pill.IsHitTestVisible=true;
            pill.ToolTip="Next widget · Right-click the card for rotation settings";
            pill.Cursor=System.Windows.Input.Cursors.Hand;
            pill.MouseLeftButtonUp+=(s,e)=>{
                e.Handled=true;g.page=(g.page+1)%pages.Length;rotationTicks.Remove(g);SaveView();Transition();
            };
        }
        pill.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
        Canvas.SetLeft(pill,bounds.Right-pill.DesiredSize.Width-16);Canvas.SetTop(pill,bounds.Bottom-pill.DesiredSize.Height-3);
        Panel.SetZIndex(pill,11);face.Children.Add(pill);
    }
    void HideStackPages(){
        if(!opt.desktop.clusters.Any(g=>g.stack))return;
        foreach(var b in cardLayer.Children.OfType<Border>().Where(b=>Behind((Card)b.Tag)).ToArray())cardLayer.Children.Remove(b);
        foreach(var v in face.Children.OfType<Canvas>().Where(v=>v.Tag is Card&&Behind((Card)v.Tag)).ToArray())face.Children.Remove(v);
    }
    void LeaveCluster(Card c){
        var g=ClusterOf(c);
        if(g==null)return;
        g.members.Remove(c.ToString());g.page=0;
        if(g.members.Count<2)opt.desktop.clusters.Remove(g);
    }
    void LinkCards(Card a,Card b,bool stack){
        if(!Freeform){
            StartEdit();if(!Editing)return;
            FinishEdit(true);
            // The implicit switch to free placement and linking are a single undo step.

        }else RememberLayout();
        var boxes=SavedBoxes();FillMissing(boxes);
        if(!boxes.ContainsKey(a)||!boxes.ContainsKey(b)||ClusterOf(b)!=null||a==b)return;
        var g=ClusterOf(a);
        if(g==null){
            g=new Cluster{stack=stack};g.members.Add(a.ToString());opt.desktop.clusters.Add(g);
        }
        g.members.Add(b.ToString());
        foreach(var p in boxes){
            var r=stack&&p.Key==b?boxes[a]:p.Value;
            opt.positions[p.Key.ToString()]=new[]{r.X,r.Y,r.Width,r.Height};
        }
        SaveView();
    }
    void WorkspaceMenu(ContextMenu menu,Card c){
        if(Floating(c)||opt.layout!=3)return;
        if(!SeparateCenter&&c==Card.Clock&&!Enabled("Clock"))c=middle.FirstOrDefault(k=>Enabled(k.ToString()));
        var g=ClusterOf(c);
        foreach(var stack in new[]{true,false}){
            if(g!=null&&g.stack!=stack)continue;
            var sub=new MenuItem{Header=stack?"Widget stack":"Widget group"};
            menu.Items.Add(sub);
            if(g!=null){
                if(stack){
                    var pages=ActiveMembers(g);
                    foreach(var member in pages){
                        var page=member;
                        Command(sub,"Show "+CardLabel(page),()=>{g.page=Array.IndexOf(pages,page);SaveView();Transition();},page==c);
                    }
                    var rotation=new MenuItem{Header="Auto-rotate"};sub.Items.Add(rotation);
                    foreach(int n in new[]{0,10,30,60}){
                        int seconds=n;
                        Command(rotation,n==0?"Off":n+" seconds",()=>{g.seconds=seconds;rotationTicks.Remove(g);Save();},g.seconds==n);
                    }
                }else Command(sub,"Lock group",()=>{g.locked=!g.locked;SaveView();},g.locked);
                Command(sub,stack?"Unstack all":"Ungroup",()=>{RememberLayout();opt.desktop.clusters.Remove(g);SaveView();});
                Command(sub,"Remove this widget from "+(stack?"stack":"group"),()=>{RememberLayout();LeaveCluster(c);SaveView();});
            }
            var add=new MenuItem{Header=stack?"Stack with…":"Group with…"};
            foreach(var candidate in Docked().Where(k=>k!=c&&ClusterOf(k)==null).OrderBy(CardLabel)){
                var target=candidate;
                Command(add,CardLabel(target),()=>LinkCards(c,target,stack));
            }
            add.IsEnabled=add.Items.Count>0;sub.Items.Add(add);
        }
    }
    readonly Dictionary<Cluster,int> rotationTicks=new Dictionary<Cluster,int>();
    void RotateStacks(){
        bool changed=false;
        foreach(var g in opt.desktop.clusters.Where(x=>x.stack&&x.seconds>0)){
            int elapsed;rotationTicks.TryGetValue(g,out elapsed);
            if(++elapsed<g.seconds){rotationTicks[g]=elapsed;continue;}
            rotationTicks[g]=0;
            var count=ActiveMembers(g).Length;
            if(count>1){g.page=(g.page+1)%count;changed=true;}
        }
        if(changed){Draw(Now);Transition();}
    }

    readonly Stack<Dictionary<Card,Rect>> redo=new Stack<Dictionary<Card,Rect>>();
    void RedoEdit(){
        if(redo.Count==0||dragging)return;
        history.Push(draft);draft=redo.Pop();Draw(Now);
    }
    Dictionary<Card,Rect> GroupChange(Card card,Rect next){
        var original=draft[card];
        var changes=new Dictionary<Card,Rect>(draft);
        double sx=next.Width/original.Width,sy=next.Height/original.Height;
        var group=ActiveMembers(ClusterOf(card)).Where(draft.ContainsKey).ToArray();
        foreach(var id in group)changes.Remove(id);
        foreach(var id in group){
            var r=draft[id];
            var scaled=new Rect(next.X+(r.X-original.X)*sx,next.Y+(r.Y-original.Y)*sy,r.Width*sx,r.Height*sy);
            if(scaled.Width<Math.Min(310,r.Width)||scaled.Height<Math.Min(135,r.Height)||!Fits(changes,id,scaled))return null;
            changes[id]=scaled;
        }
        return changes;
    }
    bool TransformGroup(Card card,Rect next){
        var changes=GroupChange(card,next);
        if(changes==null)return false;
        history.Push(draft);redo.Clear();draft=changes;return true;
    }
    // Snapshots contain geometry and membership only, never credentials or widget data.
    public class LayoutState {
        public bool freeform;
        public LayoutOptions layout;
        public Dictionary<string,double[]> positions;
        public List<Cluster> clusters;
    }
    readonly List<string> past=new List<string>(),future=new List<string>();
    string SnapshotLayout(){
        return json.Serialize(new LayoutState{layout=LayoutConfig,positions=opt.positions,freeform=opt.freeform,clusters=opt.desktop.clusters});
    }
    void ResetHistory(){past.Clear();future.Clear();rotationTicks.Clear();}
    void RememberLayout(){
        past.Add(SnapshotLayout());if(past.Count>20)past.RemoveAt(0);future.Clear();
    }
    void RestoreLayout(bool forward){
        var src=forward?future:past;
        if(Editing||src.Count==0)return;
        var state=json.Deserialize<LayoutState>(src.Last());
        (forward?past:future).Add(SnapshotLayout());src.RemoveAt(src.Count-1);
        opt.dashboard=state.layout;opt.positions=state.positions;opt.freeform=state.freeform;opt.desktop.clusters=state.clusters;
        rotationTicks.Clear();SaveView();RefreshSettings();Transition();
    }

    public class WorkspaceOptions {
        public string rules="",actions="";
        public bool automatic,animate=true;
        public int system,usage,minutes;
        public Dictionary<string,string> screens=new Dictionary<string,string>();
    }
    WorkspaceOptions Space {get{return opt.workspace??(opt.workspace=new WorkspaceOptions());}}
    void Transition(){
        if(Space.animate&&SystemParameters.ClientAreaAnimation&&IsVisible&&!floatsOnly)
            BeginAnimation(OpacityProperty,new DoubleAnimation(.68*Opacity,Opacity,TimeSpan.FromMilliseconds(180)){FillBehavior=FillBehavior.Stop});
    }
    void QuickActions(){
        var menu=new ContextMenu{FontSize=14};
        foreach(var line in Lines(Space.actions).Concat(Lines(ReadValue("Launcher"))).Distinct()){
            var pair=line.Split(new[]{'|'},2);
            string path=pair.Last().Trim();
            if(!Https(path)&&!LocalTarget(path))continue;
            var item=Command(menu,pair.Length==2?pair[0].Trim():path,()=>{
                if(Https(path)||LocalTarget(path))Launch(path);
            });
            item.ToolTip=path;
        }
        Command(menu,"Edit quick actions…",()=>EditValue("Quick actions","One per line. Use Name | target with an HTTPS URL, local folder or full .exe path. Quick launcher pins also appear here.",Space.actions,
            v=>{Space.actions=v;Save();},v=>Lines(v).All(line=>{
                var pair=line.Split('|');return pair.Length==2&&pair[0].Trim().Length>0&&(Https(pair[1].Trim())||LocalTarget(pair[1].Trim()));
            })));
        Command(menu,"Next profile",()=>SwitchProfile(NextProfile()),false,opt.profiles.Count>0);
        Command(menu,"Undo layout",()=>RestoreLayout(false),false,past.Count>0);
        Command(menu,"Redo layout",()=>RestoreLayout(true),false,future.Count>0);
        Command(menu,"Smart workspaces…",()=>OpenSettings(7));
        menu.IsOpen=true;
    }
    static int RuleMinute(string token){
        DateTime time;
        return DateTime.TryParseExact(token,"HH:mm",System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,out time)?time.Hour*60+time.Minute:-1;
    }
    string ProfileTarget(DateTime now,string app){
        int latest=-1;
        string result=null;
        foreach(var line in Lines(Space.rules)){
            var pair=line.Split(new[]{'|'},2);
            if(pair.Length!=2)continue;
            string trigger=pair[0].Trim(),name=pair[1].Trim();
            if(name!=opt.activeProfile&&!opt.profiles.ContainsKey(name))continue;
            if(trigger.Equals(app,StringComparison.OrdinalIgnoreCase))return name;
            int t=RuleMinute(trigger);
            if(t<0)continue;
            if(t>now.Hour*60+now.Minute)t-=1440;
            if(t+1440>latest){latest=t+1440;result=name;}
        }
        return result;
    }
    string lastTarget,returnProfile;
    void AutoProfile(DateTime now){
        if(!Space.automatic||settingsWindow!=null||galleryWindow!=null||!IsEnabled||awaitingDisplay)return;
        uint pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
        string app;
        try{using(var p=Process.GetProcessById((int)pid))app=p.ProcessName+".exe";}
        catch(ArgumentException){return;}catch(InvalidOperationException){return;}catch(System.ComponentModel.Win32Exception){return;}
        if(app.Equals("rozora.exe",StringComparison.OrdinalIgnoreCase))return;
        var target=ProfileTarget(now,app);
        if(target!=null&&ProfileTarget(now,"")==null&&returnProfile==null)returnProfile=opt.activeProfile;
        if(target==null&&returnProfile!=null){target=returnProfile;returnProfile=null;}
        if(target==lastTarget)return;
        lastTarget=target;
        if(target!=null&&target!=opt.activeProfile)SwitchProfile(target);
    }
    readonly HashSet<string> raised=new HashSet<string>();
    void Threshold(string name,double value,int limit){
        if(limit<=0||value<limit-2){raised.Remove(name);return;}
        if(value>=limit&&raised.Add(name)&&tray!=null)
            tray.ShowBalloonTip(5000,"Rozora · "+name,value.ToString("0.#")+"% used",Forms.ToolTipIcon.Info);
    }
    readonly Dictionary<string,DateTime> notified=new Dictionary<string,DateTime>();
    void Alerts(){
        if(Space.minutes>0&&tray!=null){
            var now=Now;
            foreach(var key in notified.Where(p=>p.Value<now).Select(p=>p.Key).ToArray())notified.Remove(key);
            foreach(var item in Timeline().Where(i=>!i.allDay&&i.at>now&&i.at<=now.AddMinutes(Space.minutes))){
                string key=item.at.Ticks+"|"+item.title;
                if(notified.ContainsKey(key))continue;
                notified[key]=item.at;
                tray.ShowBalloonTip(5000,"Rozora · "+item.at.ToString("HH:mm"),item.title,Forms.ToolTipIcon.Info);
            }
        }
        foreach(var key in metrics){
            List<double> series;
            if(Enabled("SystemStats")&&samples.TryGetValue(key,out series)&&series.Count>0)
                Threshold(key,series.Last(),Space.system);
        }
        foreach(var source in new[]{"Claude","Codex"}){
            if(!Enabled(source))continue;
            foreach(var item in (source=="Claude"?claude:codex)??new Usage[0])
                if(item.reset>DateTimeOffset.UtcNow.ToUnixTimeSeconds())Threshold(source+" "+item.label,item.used,Space.usage);
        }
    }
    void AlertSetting(string title,int current,Action<int> change){
        var levels=new[]{0,60,70,80,90,95,100};
        Row(title,Choice(title,levels.Select(n=>n==0?"Off":n+"%").ToArray(),Math.Max(0,Array.IndexOf(levels,current)),
            i=>{change(levels[i]);raised.Clear();Save();}));
    }
    void UpdateBindings(string oldName,string newName){
        var rules=new List<string>();
        foreach(var line in Lines(Space.rules)){
            var pair=line.Split(new[]{'|'},2);
            if(pair.Length!=2||pair[1].Trim()!=oldName)rules.Add(line);
            else if(newName!=null)rules.Add(pair[0].Trim()+" | "+newName);
        }
        Space.rules=String.Join(Environment.NewLine,rules);
        foreach(var key in Space.screens.Where(x=>x.Value==oldName).Select(x=>x.Key).ToArray()){
            if(newName==null){CloseCompanion(key);Space.screens.Remove(key);}
            else Space.screens[key]=newName;
        }
        lastTarget=returnProfile=null;
    }
    void WorkspaceSettings(){
        Group("Smart workspaces");
        Switch("Automatic profiles",Space.automatic,b=>{Space.automatic=b;returnProfile=null;lastTarget=null;Save();},"Active apps override the dashboard city’s schedule.");
        Row("Profile rules",PanelButton("Edit rules…",()=>EditValue("Profile rules",
            "One per line. Example 08:00 | Work or Code.exe | Developer. Use exact profile names. Add an evening rule to switch back.",
            Space.rules,v=>{Space.rules=v;lastTarget=null;Save();},v=>Lines(v).All(line=>{
                var parts=line.Split(new[]{'|'},2);
                return parts.Length==2&&(RuleMinute(parts[0].Trim())>=0||parts[0].Trim().EndsWith(".exe",StringComparison.OrdinalIgnoreCase))&&
                    (parts[1].Trim()==opt.activeProfile||opt.profiles.ContainsKey(parts[1].Trim()));
            }))));
        Switch("Fade between views",Space.animate,b=>{Space.animate=b;Save();Transition();});
        Row("Quick actions",PanelButton("Open menu",QuickActions),"Use the lightning button on the dashboard for shortcuts and layout history.");
        Row("Community layouts",PanelButton("Browse…",BrowseLayouts),"Preview downloaded Rozora JSON files. Export a layout below to share it.");
        ScreenSettings();
        Group("Smart alerts");
        int[] minutes={0,5,10,15,30};
        Row("Events and deadlines",Choice("Event reminder",minutes.Select(n=>n==0?"Off":n+" min before").ToArray(),
            Math.Max(0,Array.IndexOf(minutes,Space.minutes)),i=>{Space.minutes=minutes[i];Save();}));
        AlertSetting("CPU, RAM and GPU",Space.system,n=>Space.system=n);
        AlertSetting("Codex and Claude plan usage",Space.usage,n=>Space.usage=n);
        settingsGroup.Children.Add(Note("Enable the corresponding widgets to receive Windows alerts when usage reaches the threshold."));
    }
    void WorkspaceTick(DateTime now){
        if(opt.layout!=3){CloseCompanions();return;}
        if(Editing||!boardStarted)return;
        if(IsVisible&&!IsMouseCaptureWithin&&!floatsOnly)RotateStacks();
        if(companion)return;
        if(counter%3==0){AutoProfile(now);Alerts();SyncCompanions();}
        foreach(var w in companions.Values.ToArray()){
            if(!w.IsVisible)continue;
            w.counter++;w.today=today;w.UpdateTimers();w.TickWidgets();w.TickDesktop();w.RotateStacks();
            var local=w.Now;
            if(w.last!=local.ToString("yyyyMMddHHmm"))w.Draw(local);
            w.CheckDawn(local);
            if(w.NeedsSchedule&&w.prayerDay!=local.Date&&DateTime.UtcNow>=w.retry)w.FetchPrayers(local.Date);
            if((w.WantsWeather||w.Enabled("Sky"))&&!w.busy&&DateTime.UtcNow>=w.next)w.Refresh();
            if(w.counter%4==0&&w.Enabled("Spotify"))w.Player();
            if(w.counter%30==0)w.CheckLimits();
            if(w.counter%300==0&&w.opt.outlook&&w.Enabled("Outlook"))w.Outlook(false);
        }
    }

    bool companion;
    readonly Dictionary<string,Clock> companions=new Dictionary<string,Clock>();
    void ScreenSettings(){
        Group("Additional dashboards");
        settingsGroup.Children.Add(Note("Connect another display and choose a profile for a live read-only view. Floating cards are docked in this view. Re-select a profile to reload its settings."));
        foreach(var screen in Forms.Screen.AllScreens.Where(s=>s.DeviceName!=placedOn)){
            string device=screen.DeviceName,current;
            Space.screens.TryGetValue(device,out current);
            var choices=new[]{"Off"}.Concat(opt.profiles.Keys.Concat(new[]{opt.activeProfile}).OrderBy(s=>s)).ToArray();
            Row(device.Replace(@"\\.\DISPLAY","Display "),Choice(device,choices,Math.Max(0,Array.IndexOf(choices,current)),i=>{
                CloseCompanion(device);
                if(i==0)Space.screens.Remove(device);else Space.screens[device]=choices[i];
                Save();SyncCompanions();
            }));
        }
    }
    void CloseCompanion(string device){
        Clock child;
        if(!companions.TryGetValue(device,out child))return;
        companions.Remove(device);child.disposedCopy=true;child.StopWidgets();child.CloseDesktop();child.Close();
    }
    void CloseCompanions(){foreach(var key in companions.Keys.ToArray())CloseCompanion(key);}
    void SyncCompanions(){
        if(opt.layout!=3||!IsVisible||awaitingDisplay||floatsOnly){CloseCompanions();return;}
        var screens=Forms.Screen.AllScreens.Where(s=>s.DeviceName!=placedOn).ToDictionary(s=>s.DeviceName);
        foreach(var device in companions.Keys.ToArray())
            if(!screens.ContainsKey(device)||!Space.screens.ContainsKey(device)||companions[device].placedArea!=DisplayArea(screens[device]))CloseCompanion(device);
        foreach(var pair in Space.screens.ToArray()){
            if(!screens.ContainsKey(pair.Key))continue;
            Profile profile;
            if(pair.Value==opt.activeProfile)profile=CaptureProfile();
            else if(!opt.profiles.TryGetValue(pair.Value,out profile)){CloseCompanion(pair.Key);continue;}
            if(companions.ContainsKey(pair.Key))continue;
            try{
                var copy=preferences.Deserialize<Profile>(preferences.Serialize(profile));
                ValidateLayout(copy);copy.desktop.floating.Clear();
                var child=new Clock(true){companion=true,Opacity=Opacity,dpi=dpi,today=today,ShowActivated=false,IsHitTestVisible=false,Focusable=false};
                child.opt=new Options{layout=3,city=opt.city,school=opt.school,method=opt.method,military=opt.military,
                    outlook=opt.outlook,data=new Dictionary<string,string>(opt.data),monitor=pair.Key};
                child.opt.faith=Faith;child.AdoptProfile(copy);child.RestoreLocation();child.PlaceOn(screens[pair.Key]);
                companions.Add(pair.Key,child);
                child.Show();PassClicks(child,true);
                if(child.Enabled("Outlook")&&child.opt.outlook)child.Outlook(false);
                if(child.Enabled("Codex")||child.Enabled("Claude")||child.Enabled("Grok"))child.CheckLimits();
            }catch(Exception ex){
                CloseCompanion(pair.Key);Space.screens.Remove(pair.Key);
                MessageBox.Show(ex.Message,"Unable to open additional dashboard");
            }
        }
    }
    void BrowseLayouts(){
        var picker=new Microsoft.Win32.OpenFileDialog{Title="Choose community layouts to preview",Filter="Rozora layouts (*.json)|*.json",Multiselect=true};
        if(picker.ShowDialog(settingsWindow)!=true)return;
        var dialog=new Window{Title="Community layouts",Owner=settingsWindow,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Width=Math.Min(820,SystemParameters.WorkArea.Width-40),Height=Math.Min(700,SystemParameters.WorkArea.Height-40)};
        var body=new StackPanel{Margin=new Thickness(18)};
        dialog.Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        body.Children.Add(Note("Sample data · Import creates a new profile. Enabled widgets can use your connected services. Floating cards are shown docked."));
        Profile selected=null;
        foreach(string path in picker.FileNames){
            string file=path;
            var panel=new StackPanel{Margin=new Thickness(0,16,0,0)};
            body.Children.Add(panel);
            var button=PanelButton("Preview   "+Path.GetFileName(file),()=>{
                try{
                    if(new FileInfo(file).Length>262144)throw new InvalidDataException("Layout is too large.");
                    string data=File.ReadAllText(file);
                    var p=ReadLayout(data);
                    var sample=SampleDashboard();
                    sample.AdoptProfile(ReadLayout(data));sample.opt.desktop.floating.Clear();
                    sample.Width=1120;sample.Height=630;sample.Draw(sample.Now);
                    var picture=TemplatePicture(RenderWorkspace(sample));
                    sample.ResetDesktop();
                    panel.Children.Clear();panel.Children.Add(picture);
                    panel.Children.Add(PanelButton("Import   "+Path.GetFileName(file),()=>{selected=p;dialog.DialogResult=true;}));
                }catch(Exception ex){MessageBox.Show(dialog,ex.Message,"Cannot preview layout");}
            });
            panel.Children.Add(button);
        }
        if(dialog.ShowDialog()==true)ChooseProfileName("Import community layout",name=>LoadProfile(name,selected));
    }
}
