using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;

partial class Clock {
    // Built-in cards keep their original enum values and settings keys. Copies
    // occupy a separate ID range, so changing their order never renames a card.
    public class Replica {
        public int id;
        public string type;
        public Dictionary<string,string> data=new Dictionary<string,string>();
        public City city;
        public int method=1,school=1;
        public bool military,outlook;
    }
    public class Placement {
        public double x,y,w=410,h=245;
        public bool pinned;
    }
    public class Desktop {
        public List<Cluster> clusters=new List<Cluster>();
        public List<Replica> copies=new List<Replica>();
        public Dictionary<string,Placement> floating=new Dictionary<string,Placement>();
    }
    readonly Dictionary<Card,Clock> copies=new Dictionary<Card,Clock>();
    readonly Dictionary<Card,Window> floats=new Dictionary<Card,Window>();
    Clock host;
    Replica replica;
    bool disposedCopy,clickThrough;
    Canvas copyFrame;
    Card CopyKey {get{return (Card)replica.id;}}
    Window DialogOwner {
        get{
            if(host==null)return settingsWindow??this;
            Window w;
            return host.floats.TryGetValue(CopyKey,out w)?w:host;
        }
    }
    bool VisibleBoard {get{return host==null?IsVisible:host.IsVisible && !host.Editing && !disposedCopy;}}
    static bool IsCopy(Card key){return (int)key>=100;}
    Card Kind(Card key){
        return IsCopy(key)?(Card)Enum.Parse(typeof(Card),opt.desktop.copies.First(d=>d.id==(int)key).type):key;
    }
    bool Floating(Card key){return opt.desktop.floating.ContainsKey(key.ToString());}
    static readonly Card[] middle={Card.Clock,Card.Weather,Card.Azan};
    bool SeparateCenter {get{return Freeform || middle.Any(Floating) || opt.desktop.clusters.Any(g=>g.stack);}}
    IEnumerable<Card> BoardOrder(){
        return cardOrder.Concat(SeparateCenter?middle.Skip(1):Enumerable.Empty<Card>()).Concat(opt.desktop.copies.Select(d=>(Card)d.id));
    }
    IEnumerable<Card> Docked(){
        return Enum.GetValues(typeof(Card)).Cast<Card>().Where(c=>Enabled(c.ToString()))
            .Concat(opt.desktop.copies.Select(d=>(Card)d.id)).Where(c=>!Floating(c)&&!Behind(c));
    }
    void SaveCopy(){
        if(disposedCopy)return;
        replica.city=opt.city;replica.method=opt.method;replica.school=opt.school;
        replica.military=opt.military;replica.outlook=opt.outlook;
        host.Save();
    }
    void Duplicate(Card key){
        var list=opt.desktop.copies;
        if(list.Count>=32){MessageBox.Show("This dashboard already has 32 additional widgets.");return;}
        int id=Enumerable.Range(100,32).First(i=>list.All(item=>item.id!=i));
        var origin=IsCopy(key)?copies[key]:this;
        Card kind=Kind(key);
        var r=new Replica{id=id,type=kind.ToString(),city=origin.opt.city,method=origin.opt.method,school=origin.opt.school,military=origin.opt.military};
        // Start with the visible configuration, leaving unrelated private records behind.
        foreach(string k in new[]{r.type,kind==Card.Meeting?"Agenda":null})
            if(k!=null && origin.opt.data.ContainsKey(k))r.data[k]=origin.opt.data[k];
        ResetHistory();list.Add(r);
        LayoutConfig.columns[id.ToString()]=ColumnOf(key);
        LayoutConfig.sizes[id.ToString()]=SizeOf(key);
        if(opt.look.cards.ContainsKey(key.ToString()))opt.look.cards[id.ToString()]=opt.look.cards[key.ToString()].Clone();
        if(opt.cardThemes.ContainsKey(key.ToString()))opt.cardThemes[id.ToString()]=ThemeFor(key);
        string color=OverrideFor(key);
        if(color!=null)opt.cardColors[id.ToString()]=color;
        if(opt.cardOpacities.ContainsKey(key.ToString()))opt.cardOpacities[id.ToString()]=CardAlpha(key);
        SaveView();RefreshSettings();
    }
    void RemoveCopy(Card key){
        string id=key.ToString();
        ResetHistory();LeaveCluster(key);
        opt.desktop.copies.RemoveAll(r=>r.id==(int)key);
        opt.desktop.floating.Remove(id);opt.positions.Remove(id);
        LayoutConfig.columns.Remove(id);LayoutConfig.sizes.Remove(id);
        opt.look.cards.Remove(id);opt.cardThemes.Remove(id);opt.cardColors.Remove(id);opt.cardOpacities.Remove(id);
        DisposeCopy(key);
        SaveView();RefreshSettings();
    }
    void DisposeCopy(Card key){
        Clock child;
        if(!copies.TryGetValue(key,out child))return;
        child.StopWidgets();child.disposedCopy=true;child.copyFrame=null;
        child.tray=null;child.Close();copies.Remove(key);
    }
    void AddCopyFrames(){
        foreach(var r in opt.desktop.copies){
            var key=(Card)r.id;
            Card kind=Kind(key);
            Clock child;
            if(!copies.TryGetValue(key,out child)){
                child=new Clock(true){host=this,replica=r,tray=tray,today=today};
                child.opt=new Options{layout=3,freeform=true,data=r.data,city=r.city??opt.city,method=r.method,school=r.school,
                    military=r.military,outlook=r.outlook,hidden=widgetIds.Where(i=>i!=r.type).ToArray(),
                    added=kind>Card.Azan?new[]{r.type}:new string[0]};
                child.RestoreLocation();
                copies.Add(key,child);
            }
            child.opt.look=CopyLook(key,kind);
            child.opt.light=opt.light;child.opt.cardColor=FillFor(key);child.opt.opacity=opt.opacity;
            child.opt.matrixAccent=opt.matrixAccent;child.opt.cardTheme=ThemeFor(key);child.opt.cardOpacity=CardAlpha(key);
            BeginCard(key);
            Surface(0,0,556,332,Paint(panelColor));
            child.copyFrame=new Canvas{Width=556,Height=332,Tag=key,ClipToBounds=true};
            face.Children.Add(child.copyFrame);
        }
    }
    void SizeCopy(Card id,Canvas frame,double w,double h){
        frame.Width=w;frame.Height=h;
        var child=copies[id];
        child.Width=Width;child.Height=Height;
        child.Draw(child.Now);
    }
    void FitSingle(Card c,Canvas box,double w,double h){
        if(c!=Card.Azan && !FitCompact(c,box,w,h))AdaptWidget(c,box,w/h);
    }
    void RenderCopy(DateTime now){
        if(copyFrame==null)return;
        var kind=host.Kind(CopyKey);
        double w=copyFrame.Width,h=copyFrame.Height;
        if(middle.Contains(kind))
            DrawSeparateCards(now,new Dictionary<Card,Rect>{{kind,new Rect(0,0,w,h*workHeight/(FreeHeight-179))}});
        var widget=face.Children.OfType<Canvas>().Single(c=>Equals(c.Tag,kind));
        face.Children.Remove(widget);
        FitSingle(kind,widget,w,h);
        copyFrame.Children.Clear();
        PlaceFree(new Border(),widget,new Rect(0,0,w,h));
        copyFrame.Children.Add(widget);
        Content=null;
    }
    string displayBounds;
    void CheckFloatDisplays(){
        if(floats.Count==0)return;
        string bounds=String.Join("|",Forms.Screen.AllScreens.Select(s=>s.WorkingArea.ToString()));
        if(bounds==displayBounds)return;
        displayBounds=bounds;
        foreach(var entry in floats)Reposition(entry.Key,null);
    }
    void Reposition(Card key,Forms.Screen target){
        var p=opt.desktop.floating[key.ToString()];
        var win=floats[key];
        if(target!=null){
            var a=target.WorkingArea;
            p.x=a.Left/dpi+Math.Max(0,(a.Width/dpi-p.w)/2);
            p.y=a.Top/dpi+Math.Max(0,(a.Height/dpi-p.h)/2);
        }
        RecoverPosition(p);
        win.Width=p.w;win.Height=p.h;win.Left=p.x;win.Top=p.y;
    }
    void TickDesktop(){
        if(opt.layout!=3||!IsVisible||Editing)return;
        CheckFloatDisplays();
        foreach(var child in copies.Values.ToArray()){
            if(child.disposedCopy)continue;
            child.today=today;
            child.counter++;
            var now=child.Now;
            child.UpdateTimers();child.TickWidgets();
            if(child.last!=now.ToString("yyyyMMddHHmm"))child.Draw(now);
            child.CheckDawn(now);
            if(child.NeedsSchedule && child.prayerDay!=now.Date && DateTime.UtcNow>=child.retry)child.FetchPrayers(now.Date);
            if((child.WantsWeather||child.Enabled("Sky"))&&!child.busy && DateTime.UtcNow>=child.next)child.Refresh();
            if(child.counter%4==1 && child.Enabled("Spotify"))child.Player();
            if(child.counter%30==1 && (child.Enabled("Codex")||child.Enabled("Claude")||child.Enabled("Grok")))child.CheckLimits();
            if(child.counter%300==1 && child.Enabled("Outlook") && child.opt.outlook)child.Outlook(false);
        }
    }
    Dictionary<Card,Rect> WithFloating(Dictionary<Card,Rect> boxes){
        var slots=boxes==null?new Dictionary<Card,Rect>():new Dictionary<Card,Rect>(boxes);
        foreach(var c in middle){
            Placement p;
            if(opt.desktop.floating.TryGetValue(c.ToString(),out p))
                slots[c]=new Rect(0,0,p.w,p.h*workHeight/(FreeHeight-179));
            else if(!slots.ContainsKey(c))slots[c]=new Rect(0,0,680,400);
        }
        return slots;
    }
    void FloatCard(Card key){
        var screen=ScreenForWindow().WorkingArea;
        double gap=24*(floats.Count%8);
        opt.desktop.floating[key.ToString()]=new Placement{x=screen.X/dpi+50+gap,y=screen.Y/dpi+50+gap,pinned=opt.pinned};
        SaveView();RefreshSettings();
    }
    void DockCard(Card key){
        opt.desktop.floating.Remove(key.ToString());
        SaveView();RefreshSettings();
    }
    void CloseFloat(Card key){
        var window=floats[key];floats.Remove(key);
        window.Close();
    }
    bool floatsOnly;
    double boardOpacity;
    void SetFloatsOnly(bool on){
        if(on==floatsOnly)return;
        if(on){
            if(Editing||awaitingDisplay||opt.layout!=3||floats.Count==0)return;
            boardOpacity=Opacity;
        }
        floatsOnly=on;
        Opacity=on?0:boardOpacity;
        PassClicks(this,on||clickThrough);
        RefreshSettings();
    }
    void SyncWindows(){
        if(floatsOnly && (opt.layout!=3||floats.Count==0))SetFloatsOnly(false);
        foreach(var pair in floats.ToArray()){
            if(opt.layout==3 && IsVisible && !awaitingDisplay){
                if(!pair.Value.IsVisible){
                    if(pair.Value.Owner==null)pair.Value.Owner=this;
                    pair.Value.Show();
                }
            }else pair.Value.Hide();
        }
        if(!IsVisible||opt.layout!=3)foreach(var child in copies.Values)child.StopWidgets();
    }
    void MountWindows(){
        foreach(var key in floats.Keys.ToArray())
            if(!Floating(key)||(!IsCopy(key)&&!Enabled(key.ToString())))CloseFloat(key);
        foreach(var panel in cardLayer.Children.OfType<Border>().ToArray()){
            var key=(Card)panel.Tag;
            Placement p;
            if(!opt.desktop.floating.TryGetValue(key.ToString(),out p))continue;
            var widget=face.Children.OfType<Canvas>().Single(c=>Equals(c.Tag,key));
            cardLayer.Children.Remove(panel);face.Children.Remove(widget);
            Window win;
            if(!floats.TryGetValue(key,out win))win=CreateFloat(key,p);
            var container=(Grid)win.Content;
            var layer=new Canvas{Width=p.w,Height=p.h,ClipToBounds=true,Background=Brushes.Transparent};
            if(IsCopy(key))SizeCopy(key,widget,p.w,p.h);
            else FitSingle(key,widget,p.w,p.h);
            PlaceFree(panel,widget,new Rect(0,0,p.w,p.h));
            panel.Opacity=CardAlpha(key);widget.Opacity=opt.foregroundOpacity;
            layer.Children.Add(panel);layer.Children.Add(widget);
            ((Viewbox)container.Children[0]).Child=layer;
        }
        SyncWindows();
    }
    void RecoverPosition(Placement p){
        var screen=Forms.Screen.FromPoint(new System.Drawing.Point((int)(p.x*dpi),(int)(p.y*dpi))).WorkingArea;
        p.w=Limit(p.w,220,screen.Width/dpi);p.h=Limit(p.h,125,screen.Height/dpi);
        p.x=Limit(p.x,screen.Left/dpi,screen.Right/dpi-p.w);
        p.y=Limit(p.y,screen.Top/dpi,screen.Bottom/dpi-p.h);
    }
    Window CreateFloat(Card key,Placement p){
        RecoverPosition(p);
        var win=new Window{Title="Rozora · "+CardLabel(key),Icon=Icon,ShowInTaskbar=false,ShowActivated=false,
            WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
            Background=Brushes.Transparent,Topmost=p.pinned,Width=p.w,Height=p.h,Left=p.x,Top=p.y};
        #if VERIFY
        win.Opacity=0;
#endif
        floats[key]=win;
        var grid=new Grid();
        win.Content=grid;grid.Children.Add(new Viewbox{Stretch=Stretch.Fill});
        var grip=new Thumb{Width=18,Height=18,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,
            Cursor=Cursors.SizeNWSE,ToolTip="Resize widget",Opacity=.65};
        var icon=new FrameworkElementFactory(typeof(TextBlock));
        icon.SetValue(TextBlock.TextProperty,"◢");icon.SetValue(TextBlock.ForegroundProperty,Paint("#76CABD"));
        grip.Template=new ControlTemplate(typeof(Thumb)){VisualTree=icon};
        grid.Children.Add(grip);
        grip.DragDelta+=(s,e)=>{
            win.Width=Limit(win.Width+e.HorizontalChange,220,3000);
            win.Height=Limit(win.Height+e.VerticalChange,125,2200);
        };
        grip.DragCompleted+=(s,e)=>{p.w=win.Width;p.h=win.Height;SaveView();};
        win.MouseLeftButtonDown+=(s,e)=>{
            if(e.LeftButton!=MouseButtonState.Pressed)return;
            win.DragMove();p.x=win.Left;p.y=win.Top;Save();
        };
        win.MouseRightButtonUp+=(s,e)=>{
            if(Editing)return;
            e.Handled=true;
            var menu=ContextFor(key);
            menu.Placement=PlacementMode.MousePoint;menu.IsOpen=true;
        };
        win.SourceInitialized+=(s,e)=>PassClicks(win,clickThrough);
        win.Closing+=(s,e)=>{
            if(!floats.ContainsKey(key))return;
            e.Cancel=true;
            Dispatcher.BeginInvoke(new Action(()=>{if(floats.ContainsKey(key))DockCard(key);}));
        };
        return win;
    }
    void WindowCommands(ContextMenu menu,Card key){
        WorkspaceMenu(menu,key);
        var keys=key==Card.Clock&&!SeparateCenter?middle.Where(c=>Enabled(c.ToString())).ToArray():new[]{key};
        foreach(var k in keys){
            var id=k;
            var label=keys.Length>1||k!=key?" "+(k==Card.Clock?"clock":CardLabel(k)):" widget";
            if(Floating(id)){
                Command(menu,"Return to dashboard",()=>DockCard(id));
                var p=opt.desktop.floating[id.ToString()];
                var screens=Forms.Screen.AllScreens;
                if(screens.Length>1){
                    var move=new MenuItem{Header="Move to screen"};
                    foreach(var screen in screens){
                        var destination=screen;
                        Command(move,screen.DeviceName.Replace(@"\\.\DISPLAY","Screen "),()=>{Reposition(id,destination);SaveView();});
                    }
                    menu.Items.Add(move);
                }
                Command(menu,"Always on top",()=>{p.pinned=!p.pinned;floats[id].Topmost=p.pinned;Save();},p.pinned);
            }else Command(menu,"Detach"+label,()=>FloatCard(id));
            Command(menu,"Duplicate"+label,()=>Duplicate(id));
        }
        if(Floating(key))FloatingViewCommand(menu);
        Command(menu,"Click-through mode",()=>SetThrough(!clickThrough),clickThrough);
    }
    ContextMenu CopyMenu(Card id){
        var menu=new ContextMenu{FontSize=14};
        var child=copies[id];
        menu.Items.Add(new MenuItem{Header=CardLabel(id),IsEnabled=false});
        if(middle.Contains(Kind(id))||Kind(id)==Card.Day||Kind(id)==Card.Sky||Kind(id)==Card.Hourly||Kind(id)==Card.AirQuality||Kind(id)==Card.Qibla||Kind(id)==Card.Fasting||Kind(id)==Card.Ramadan)
            Command(menu,"Set city for this widget…",child.LocationDialog);
        if(Kind(id)==Card.Clock)Command(menu,"24-hour clock",()=>{child.opt.military=!child.opt.military;child.SaveView();},child.opt.military);
        if(Kind(id)==Card.Outlook)Command(menu,"Stop sync",child.StopMail,false,child.opt.outlook);
        AddOpacity(menu,"Card opacity",CardAlpha(id),v=>opt.cardOpacities[id.ToString()]=v);
        menu.Items.Add(ThemeMenu(id));PersonalMenu(menu,id);
        menu.Items.Add(ColorMenu(id,"Background color"));
        WindowCommands(menu,id);
        if(!Freeform&&!Floating(id))CardLayoutMenu(menu,id);
        Command(menu,"Edit dashboard",StartEdit);
        Command(menu,"Remove this copy",()=>ConfirmRemove(id));
        return menu;
    }

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd,int index,int value);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    static void PassClicks(Window w,bool pass){
        var handle=new WindowInteropHelper(w).Handle;
        if(handle==IntPtr.Zero)return;
        int style=GetWindowLong(handle,-20);
        SetWindowLong(handle,-20,pass?style|0x20:style&~0x20);
    }
    void SetThrough(bool on){
        clickThrough=on;
        PassClicks(this,on||floatsOnly);
        foreach(var w in floats.Values)PassClicks(w,on);
        if(on && tray!=null)tray.ShowBalloonTip(4000,"Rozora · Click-through","Right-click the tray icon to restore mouse input.",Forms.ToolTipIcon.Info);
        RefreshSettings();
    }
    static readonly string[] shortcutLabels={"Show or hide Rozora","Edit dashboard","Toggle click-through","Next profile","Open settings","Widget gallery"};
    static readonly string shortcutKeys="REDPSG";
    readonly HashSet<int> registered=new HashSet<int>();
    HwndSource source;
    void ConnectShortcuts(){
        source=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        source.AddHook(ShortcutMessage);
        BindShortcuts();
    }
    void BindShortcuts(){
        if(source==null||source.IsDisposed)return;
        foreach(var i in registered)UnregisterHotKey(source.Handle,1000+i);
        registered.Clear();
        if(opt.shortcuts)for(int i=0;i<shortcutKeys.Length;i++)
            if(RegisterHotKey(source.Handle,1000+i,0x4003,shortcutKeys[i]))registered.Add(i);
    }
    IntPtr ShortcutMessage(IntPtr hwnd,int message,IntPtr param,IntPtr data,ref bool handled){
        if(message==0x312 && registered.Contains((int)param-1000)){
            int i=(int)param-1000;
            handled=true;
            Dispatcher.BeginInvoke(new Action(()=>Shortcut(i)));
        }
        return IntPtr.Zero;
    }
    void Shortcut(int i){
        if(i==2){if(!Editing)SetThrough(!clickThrough);return;}
        if(!IsEnabled||dragging||awaitingDisplay||settingsWindow!=null&&!settingsWindow.IsEnabled)return;
        if(i==0){
            if(Editing)return;
            if(IsVisible)Hide();else{Show();Activate();}
        }else if(i==1){
            if(Editing)return;
            if(opt.layout!=3)ChangeLayout(3);
            StartEdit();
        }else if(!Editing && i==3 && opt.profiles.Count>0)SwitchProfile(NextProfile());
        else if(!Editing && i==4)OpenSettings(7);
        else if(!Editing && i==5)Gallery();
    }
    void FloatingViewCommand(ContextMenu menu){
        if(opt.layout==3 && floats.Count>0 && !awaitingDisplay)
            Command(menu,floatsOnly?"Show full dashboard":"Show only floating widgets",()=>SetFloatsOnly(!floatsOnly),floatsOnly);
    }
    void DesktopMenu(ContextMenu menu){
        FloatingViewCommand(menu);
        Command(menu,clickThrough?"Restore mouse input":"Click-through mode",()=>SetThrough(!clickThrough),clickThrough);
        Command(menu,"Desktop Freedom…",()=>OpenSettings(7));
        if(opt.profiles.Count>0 && !awaitingDisplay){
            var profiles=new MenuItem{Header="Profile · "+opt.activeProfile};
            foreach(var name in opt.profiles.Keys){var target=name;Command(profiles,target,()=>SwitchProfile(target));}
            menu.Items.Add(profiles);
        }
        if(opt.desktop.floating.Count>0)Command(menu,"Return all widgets to dashboard",DockAll);
    }
    void DockAll(){
        opt.desktop.floating.Clear();SaveView();RefreshSettings();
    }
    void ResetDesktop(){
        foreach(var key in copies.Keys.ToArray())DisposeCopy(key);
        foreach(var key in floats.Keys.ToArray())CloseFloat(key);
    }
    void CloseDesktop(){
        if(source!=null&&!source.IsDisposed){
            foreach(var i in registered)UnregisterHotKey(source.Handle,1000+i);
            source.RemoveHook(ShortcutMessage);
        }
        ResetDesktop();
    }
}
