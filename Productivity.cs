using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class Clock {
    class Entry {
        public string title,detail,url,id;
        public DateTime at;
        public bool allDay,reminded;
        public Entry(string title,string detail,string url="",DateTime at=default(DateTime)){
            this.title=title;this.detail=detail;this.url=url;this.at=at;
        }
        public string Caption(){
            return at==default(DateTime)?detail:at.ToString(allDay?"ddd d · All day":"ddd d · HH:mm")+"  ·  "+detail;
        }
    }
    static readonly Card[] providers={Card.GoogleCalendar,Card.OutlookCalendar,Card.Gmail,Card.Todoist,Card.Notion};
    class InboxData {
        public List<Entry> items=new List<Entry>(),sources=new List<Entry>();
        public string status="",summary="",source="";
        public DateTime due;
        public bool busy,connected;
        public System.Threading.CancellationTokenSource signIn;
        public int generation;
    }
    readonly Dictionary<Card,InboxData> accounts=providers.ToDictionary(c=>c,c=>new InboxData());
    InboxData DataFor(Card c){return (host??this).accounts[c];}
    void SampleProductivity(){
        foreach(var c in providers){
            var data=accounts[c];data.connected=true;
            data.items.Add(new Entry(c==Card.Gmail?"Review the proposal":c==Card.Todoist?"Send project brief":c==Card.Notion?"Launch checklist":c==Card.GoogleCalendar?"Team standup":"Design review",
                c==Card.Gmail?"Studio team":c==Card.Todoist?"P1 · Today":c==Card.Notion?"In progress":CardLabel(c),"https://example.org",
                c==Card.GoogleCalendar?Now.AddMinutes(20):c==Card.OutlookCalendar?Now.AddHours(2):default(DateTime)));
        }
        accounts[Card.Gmail].summary="6 unread";
        opt.data["Kanban"]="0|Review mockups\n1|Write release notes\n2|Plan sprint";
    }
    List<Entry> Timeline(){
        var root=host??this;
        var list=new List<Entry>();
        foreach(var c in new[]{Card.GoogleCalendar,Card.OutlookCalendar,Card.Todoist})
            list.AddRange(root.accounts[c].items.Where(x=>x.at==default(DateTime)||x.allDay&&x.at.Date>=root.Now.Date||x.at>=root.Now));
        foreach(string key in new[]{"Agenda","Countdown"}){
            foreach(var a in Lines(root.ReadValue(key)).Select(ParseEvent).Where(a=>a!=null&&a.at>=root.Now))
                list.Add(new Entry(a.name,key=="Agenda"?"Local":"Deadline",a.url,a.at));
        }
        foreach(string task in Lines(root.ReadValue("Tasks")).Where(t=>root.ReadValue("Tasks."+t)!=DayKey(root.Now)))
            list.Add(new Entry(task.TrimStart('!'),task.StartsWith("!")?"Priority · Today":"Task · Today"));
        foreach(var task in root.BoardItems().Where(t=>t.column==1))list.Add(new Entry(task.name,"Kanban · Doing"));
        return list.OrderBy(i=>i.at==default(DateTime)?root.Now.Date.AddDays(1).AddTicks(-1):i.at).ToList();
    }
    void ProductivityCard(Card c){
        if(c==Card.Kanban){
            var board=BoardItems();
            var active=board.FirstOrDefault(b=>b.column==1)??board.FirstOrDefault(b=>b.column==0);
            Line(active==null?(board.Count==0?"Plan your first task":"All tasks done"):active.name);
            var counts=lanes.Select((name,i)=>board.Count(b=>b.column==i)).ToArray();
            Line(String.Join("    ",lanes.Select((name,i)=>name+" "+counts[i])),1,accent);
            ((Grid)face.Children[face.Children.Count-1]).Tag=counts;
            Line("Drag cards in the board to move them",2,muted,22);
            Controls("Open board",(Action)OpenBoard);return;
        }
        bool unified=c==Card.Unified;
        var data=unified?null:DataFor(c);
        var items=unified?Timeline():data.items;
        int index=IndexFor(c,items.Count);
        var current=items.Count==0?null:items[index];
        if(!unified&&!data.connected){
            Line(data.busy?"Connecting…":"Connect "+CardLabel(c));
            Line(data.status!=""?data.status:"Optional · Set up on this PC",1,muted,23);
            if(data.signIn!=null)Controls("Cancel",(Action)(()=>{
                if(data.signIn==null)return;
                var pending=data.signIn;
                data.generation++;data.busy=false;data.status="";data.signIn=null;
                pending.Cancel();(host??this).RedrawService(c);
            }));
            else if(!data.busy)Controls("Connect",(Action)(()=>ConnectService(c)));
            return;
        }
        Line(current==null?(unified?"Your agenda is clear":data.busy?"Loading…":"No items"):current.title);
        string detail=current==null?(unified?"Add tasks or calendar events":data.summary):current.Caption();
        if(current!=null && (c==Card.GoogleCalendar||c==Card.OutlookCalendar) && current.detail==CardLabel(c) && current.at!=default(DateTime))
            detail=current.at.ToString(current.allDay?"dddd, d MMM  ·  All day":"dddd, d MMM  ·  HH:mm");
        if(!String.IsNullOrWhiteSpace(detail))Line(detail,1,accent,24);
        string count=items.Count<2?"":(index+1)+" of "+items.Count;
        string summary=unified?(host??this).cityName:current==null?"":data.summary;
        string status=String.Join("  ·  ",new[]{count,summary}.Where(s=>!String.IsNullOrWhiteSpace(s)));
        if(!unified && (data.busy||data.status!=""))status=data.status!=""?data.status:"Updating…";
        if(status!="")Line(status,2,muted,22);
        var actions=new List<object>{"View",(Action)(()=>ShowEntries(c))};
        if(current!=null && c==Card.Todoist)actions.AddRange(new object[]{"Done",(Action)(()=>CompleteTask(current))});
        else if(current!=null&&Https(current.url))actions.AddRange(new object[]{"Open",(Action)(()=>Launch(current.url))});
        if(items.Count>1)actions.AddRange(new object[]{"Next",(Action)(()=>Advance(c,items.Count))});
        Controls(actions.ToArray());
    }
    void ShowEntries(Card c){
        StackPanel panel;var w=ToolWindow(c,out panel);
        var root=host??this;
        bool unified=c==Card.Unified;
        var data=unified?null:DataFor(c);
        if(unified){
            panel.Children.Add(Note("Times in "+root.cityName+" · Local tasks, deadlines, active Kanban cards and connected calendars"));
            ToolActions(panel,"Tasks",(Action)(()=>{w.Close();root.ConfigureText(Card.Tasks,"One per line. Prefix priorities with !.");}),
                "Agenda",(Action)(()=>{w.Close();root.ConfigureText(Card.Agenda,"YYYY-MM-DD HH:mm | Title | optional HTTPS link","",s=>Lines(s).All(x=>ParseEvent(x)!=null));}));
        }else{
            panel.Children.Add(Note(data.status+" "+data.summary+" · Connection shared across widget copies"));
            ToolActions(panel,"Refresh",(Action)(()=>{w.Close();root.SyncService(c);}),
                "Disconnect",(Action)(()=>{if(MessageBox.Show(w,"Remove this connection and its cached items from Rozora? Local tasks will stay.","Disconnect "+CardLabel(c),MessageBoxButton.YesNo)==MessageBoxResult.Yes){w.Close();root.DisconnectService(c);}}));
            if(c==Card.Notion){
                var source=new ComboBox{Margin=new Thickness(0,8,0,10),Padding=new Thickness(6)};
                source.Items.Add("Recent pages");
                foreach(var s in data.sources)source.Items.Add(s.title);
                source.SelectedIndex=1+data.sources.FindIndex(s=>s.id==data.source);
                source.SelectionChanged+=(s,e)=>{
                    if(source.SelectedIndex<0||data.busy)return;
                    w.Close();root.SelectSource(source.SelectedIndex==0?"":data.sources[source.SelectedIndex-1].id);
                };
                panel.Children.Add(source);
            }
        }
        var items=unified?Timeline():data.items;
        foreach(var item in items){
            var row=new StackPanel{Margin=new Thickness(0,10,0,0),Background=Brushes.White};
            var block=new StackPanel{Margin=new Thickness(12)};row.Children.Add(block);
            block.Children.Add(CopyText(item.Caption(),13,"#09665B",true));
            block.Children.Add(CopyText(item.title,16,"#132D42",true));
            if(Https(item.url))ToolActions(block,"Open",(Action)(()=>Launch(item.url)));
            if(c==Card.Todoist)ToolActions(block,"Complete",(Action)(()=>{w.Close();CompleteTask(item);}));
            panel.Children.Add(row);
        }
        if(items.Count==0)panel.Children.Add(Note("No items to show."));
        w.ShowDialog();
    }

    static readonly string[] lanes={"To Do","Doing","Done"};
    class BoardTask {public int column;public string name;}
    List<BoardTask> BoardItems(){
        var list=new List<BoardTask>();
        foreach(var line in ReadValue("Kanban").Split('\n')){
            if(line.Length>2&&line[0]>='0'&&line[0]<='2'&&line[1]=='|')
                list.Add(new BoardTask{column=line[0]-'0',name=line.Substring(2)});
        }
        return list;
    }
    void SaveBoard(List<BoardTask> tasks){
        Record("Kanban",String.Join("\n",tasks.Select(t=>t.column+"|"+t.name)));
    }
    void OpenBoard(){
        StackPanel panel;var w=ToolWindow(Card.Kanban,out panel);w.Width=830;w.Height=600;
        var tasks=BoardItems();
        var input=new TextBox{Padding=new Thickness(9),MaxLength=160,Margin=new Thickness(0,12,0,0)};
        System.Windows.Automation.AutomationProperties.SetName(input,"New task");
        panel.Children.Add(input);
        var columns=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,MinHeight=300};
        BoardTask dragging=null;
        Action render=null;
        Action save=()=>{SaveBoard(tasks);render();};
        Action add=()=>{
            string name=input.Text.Trim().Replace("\r"," ").Replace("\n"," ");
            if(name=="")return;
            tasks.Add(new BoardTask{name=name});input.Clear();save();input.Focus();
        };
        var addButton=(Button)ToolActions(panel,"Add task",add).Children[0];
        addButton.Background=Paint("#09665B");addButton.Foreground=Brushes.White;
        panel.Children.Add(Note("Drag a task title to another column or use the arrows. Changes save automatically."));
        input.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;add();}};
        panel.Children.Add(columns);
        render=()=>{
            columns.Children.Clear();
            for(int i=0;i<3;i++){
                int lane=i;
                var col=new StackPanel{Background=Paint(new[]{"#E4EBF2","#DCF1EE","#E6E6F6"}[i]),Margin=new Thickness(4),AllowDrop=true};
                var group=tasks.Where(t=>t.column==lane).ToArray();
                var heading=CopyText(lanes[i]+"  "+group.Length,16,"#13344C",true);
                heading.Margin=new Thickness(12);col.Children.Add(heading);columns.Children.Add(col);
                col.Drop+=(s,e)=>{
                    if(dragging==null)return;
                    dragging.column=lane;e.Effects=DragDropEffects.Move;save();
                };
                foreach(var task in group){
                    var tile=new StackPanel{Margin=new Thickness(10)};
                    var label=CopyText(task.name,15,"#143147",true);label.Cursor=Cursors.SizeAll;
                    Point? start=null;
                    label.MouseLeftButtonDown+=(s,e)=>start=e.GetPosition(label);
                    label.MouseMove+=(s,e)=>{
                        if(start.HasValue&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(label)-start.Value).Length>6){
                            start=null;dragging=task;
                            try{DragDrop.DoDragDrop(label,new DataObject("Rozora.Kanban","task"),DragDropEffects.Move);}
                            finally{dragging=null;}
                        }
                    };
                    label.MouseLeftButtonUp+=(s,e)=>start=null;
                    tile.Children.Add(label);
                    var actions=new List<object>();
                    if(lane>0)actions.AddRange(new object[]{"← "+lanes[lane-1],(Action)(()=>{task.column--;save();})});
                    if(lane<2)actions.AddRange(new object[]{lanes[lane+1]+" →",(Action)(()=>{task.column++;save();})});
                    actions.AddRange(new object[]{"Delete",(Action)(()=>{if(MessageBox.Show(w,"Delete this task?","Kanban",MessageBoxButton.YesNo)==MessageBoxResult.Yes){tasks.Remove(task);save();}})});
                    var controls=ToolActions(tile,actions.ToArray());
                    foreach(Button button in controls.Children){
                        button.FontSize=13;button.Padding=new Thickness(7,5,7,5);
                        if(Equals(button.Content,"Delete")){button.Foreground=Paint("#983D44");button.Background=Brushes.Transparent;}
                    }
                    col.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(9),Margin=new Thickness(6),Child=tile});
                }
            }
        };
        render();w.Loaded+=(s,e)=>input.Focus();w.ShowDialog();
    }
}
