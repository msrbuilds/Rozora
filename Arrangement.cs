using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Clock {
    static readonly string[] sizeNames={"Small","Medium","Large","Wide"};
    static readonly Size[] footprints={new Size(360,204),new Size(552,312),new Size(792,456),new Size(1104,252)};
    static Rect SizeSlot(Dictionary<Card,Rect> boxes,Card key,Size size){
        var old=boxes[key];
        var xs=boxes.Values.Select(b=>b.Right+12).Concat(new[]{0,old.X,workWidth-size.Width});
        var ys=boxes.Values.Select(b=>b.Bottom+12).Concat(new[]{0,old.Y,workHeight-size.Height});
        return (from x in xs.Distinct() from y in ys.Distinct()
                let box=new Rect(new Point(x,y),size)
                where Fits(boxes,key,box)
                orderby (box.Location-old.Location).LengthSquared select box).FirstOrDefault();
    }
    void ApplySize(Card key,int index){
        var size=footprints[index];
        if(Floating(key)){
            var p=opt.desktop.floating[key.ToString()];
            p.w=size.Width;p.h=size.Height;
            Reposition(key,null);SaveView();return;
        }
        if(key==Card.Clock&&!SeparateCenter&&!Enabled("Clock"))key=middle.First(c=>Enabled(c.ToString()));
        StartEdit();
        if(!Editing||!draft.ContainsKey(key))return;
        var next=SizeSlot(draft,key,size);
        if(next.Width==0){
            MessageBox.Show(this,"There isn’t room for this size. Move or shrink another widget first.",Title);
            return;
        }
        DropCard(key,next,false);Draw(Now);
    }
    static double[] Marks(Rect r,bool horizontal){
        return horizontal?new[]{r.Left,r.Left+r.Width/2,r.Right}:new[]{r.Top,r.Top+r.Height/2,r.Bottom};
    }
    static Rect AlignAxis(Rect r,IEnumerable<Rect> peers,bool horizontal,int handle,bool moving,out double? guide){
        guide=null;
        double best=7;
        var points=Marks(r,horizontal);
        if(!moving&&handle==0)return r;
        foreach(var peer in peers){
            var other=Marks(peer,horizontal);
            for(int i=0;i<3;i++){
                if(!moving&&i!=handle+1)continue;
                double diff=other[i]-points[i];
                if(Math.Abs(diff)>=Math.Abs(best))continue;
                best=diff;guide=other[i];
            }
        }
        if(!guide.HasValue)return r;
        var next=r;
        if(horizontal){
            if(moving||handle<0)next.X+=best;
            if(!moving)next.Width=Math.Max(0,r.Width+best*handle);
        }else{
            if(moving||handle<0)next.Y+=best;
            if(!moving)next.Height=Math.Max(0,r.Height+best*handle);
        }
        if(Valid(next)&&next.Width>=Math.Min(r.Width,310)&&next.Height>=Math.Min(r.Height,135))return next;
        guide=null;return r;
    }
    static void Guide(Canvas board,double? point,bool vertical,double sy){
        if(!point.HasValue)return;
        var line=new Border{Tag="AlignmentGuide",Background=Paint("#78EBFF"),IsHitTestVisible=false,
            Width=vertical?2:workWidth,Height=vertical?workHeight*sy:2};
        Canvas.SetLeft(line,42+(vertical?point.Value:0));Canvas.SetTop(line,137+(vertical?0:point.Value*sy));
        Panel.SetZIndex(line,110);board.Children.Add(line);
    }
    Rect Guided(Canvas board,Card key,Rect r,int x,int y,double sy){
        foreach(var line in board.Children.OfType<Border>().Where(item=>Equals(item.Tag,"AlignmentGuide")).ToArray())board.Children.Remove(line);
        if(System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Alt))return r;
        var peers=draft.Where(p=>p.Key!=key).Select(p=>p.Value).ToArray();
        double? a,b;
        bool move=x==0&&y==0;
        var next=AlignAxis(r,peers,true,x,move,out a);
        next=AlignAxis(next,peers,false,y,move,out b);
        if(!Fits(draft,key,next)&&Fits(draft,key,r))return r;
        Guide(board,a,true,sy);Guide(board,b,false,sy);
        return next;
    }
    static readonly string[] templateNames={"Productivity","Developer","Gaming","Minimal"};
    static readonly Card[][] sets={
        new[]{Card.Clock,Card.Focus,Card.Tasks,Card.Kanban,Card.Notes,Card.Day},
        new[]{Card.Clock,Card.Repository,Card.Docker,Card.Deployments,Card.Uptime,Card.SystemStats},
        new[]{Card.Clock,Card.SystemStats,Card.Network,Card.Mixer,Card.MediaPlayer,Card.Games},
        new[]{Card.Clock,Card.Weather,Card.Focus}
    };
    static Profile TemplateProfile(int index){
        var cards=sets[index];
        var ids=cards.Select(c=>c.ToString()).ToArray();
        var p=new Profile{format=layoutFormat,freeform=true,opacity=1,foregroundOpacity=1,cardOpacity=.92,
            dashboard=new LayoutOptions(),desktop=new Desktop(),hidden=widgetIds.Except(ids).ToArray(),
            added=ids.Except(widgetIds).ToArray(),positions=new Dictionary<string,double[]>(),
            cardColors=new Dictionary<string,string>(),cardOpacities=new Dictionary<string,double>(),
            cardTheme=new[]{classic,"Solid","Neon","Minimal"}[index]};
        p.look.clock=new[]{"Flip",matrix,"Digital","Minimalist"}[index];
        p.look.wall=new[]{"Ocean","Plain","Aurora","Plain"}[index];
        for(int i=0;i<cards.Length;i++){
            p.positions[ids[i]]=cards.Length==3?
                (i==0?new[]{0d,0d,1452d,1236d}:new[]{1476d,(i-1)*630d,960d,606d}):
                new[]{(i%3)*816d,(i/3)*630d,792d,606d};
        }
        return p;
    }
    void TemplateControls(){
        Group("Start from a template");
        settingsGroup.Children.Add(CopyText("Create a separate profile. Widgets use your existing data and connections.",13));
        foreach(var index in Enumerable.Range(0,sets.Length)){
            string name=templateNames[index];
            Row(name,PanelButton("Create…",()=>ChooseProfileName("New "+name+" profile",n=>LoadProfile(n,TemplateProfile(index)))),
                String.Join(" · ",sets[index].Select(c=>c==Card.Clock?"Clock":cardNames[(int)c])));
        }
    }
}
