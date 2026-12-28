using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;

partial class Clock {
    const double workWidth=2436,workHeight=1239;
    Dictionary<Card,Rect> draft;
    readonly Stack<Dictionary<Card,Rect>> history=new Stack<Dictionary<Card,Rect>>();
    bool dragging;
    bool Editing { get{return draft!=null;} }
    bool Freeform { get{return opt.layout==3 && (Editing||opt.freeform);} }
    string CardLabel(Card c){if(IsCopy(c))return CardLabel(Kind(c))+" · "+(int)c;
        return SeparateCenter && c==Card.Clock?"Clock and date":cardNames[(int)c];}
    IEnumerable<Card> AppearanceCards(){return Freeform?Enum.GetValues(typeof(Card)).Cast<Card>():cardOrder;}
    static Rect BoundsOf(Border b){return new Rect(Canvas.GetLeft(b),Canvas.GetTop(b),b.Width,b.Height);}
    static bool Valid(Rect r){
        return r.Width>=1 && r.Height>=1 && r.Left>=0 && r.Top>=0 && r.Right<=workWidth+.001 && r.Bottom<=workHeight+.001;
    }
    static bool Overlap(Rect a,Rect b){
        var shared=Rect.Intersect(a,b);
        return shared.Width>.01 && shared.Height>.01;
    }
    static bool Fits(Dictionary<Card,Rect> boxes,Card key,Rect next){
        return Valid(next)&&!boxes.Any(p=>p.Key!=key && Overlap(next,p.Value));
    }
    static double Limit(double v,double min,double max){return Math.Max(min,Math.Min(v,max));}
    static Rect SnapRect(Rect start,double dx,double dy,int x,int y,bool snap){
        Func<double,double> grid=v=>snap?Math.Round(v/12)*12:v;
        if(x==0 && y==0)return new Rect(Limit(grid(start.X+dx),0,workWidth-start.Width),
            Limit(grid(start.Y+dy),0,workHeight-start.Height),start.Width,start.Height);
        double mw=Math.Min(310,start.Width),mh=Math.Min(135,start.Height);
        var left=x<0?Limit(grid(start.Left+dx),0,start.Right-mw):start.Left;
        var top=y<0?Limit(grid(start.Top+dy),0,start.Bottom-mh):start.Top;
        var right=x>0?Limit(grid(start.Right+dx),left+mw,workWidth):start.Right;
        var bottom=y>0?Limit(grid(start.Bottom+dy),top+mh,workHeight):start.Bottom;
        return new Rect(left,top,right-left,bottom-top);
    }
    Dictionary<Card,Rect> SavedBoxes(){
        var boxes=new Dictionary<Card,Rect>();
        foreach(Card card in Docked()){
            double[] a;
            if(!opt.positions.TryGetValue(card.ToString(),out a)||a==null||a.Length!=4||
                !(a[2]>0&&a[3]>0))continue;
            var r=new Rect(a[0],a[1],a[2],a[3]);
            if(Fits(boxes,card,r))boxes.Add(card,r);
        }
        return boxes;
    }
    Dictionary<Card,Rect> InitialBoxes(){
        var boxes=new Dictionary<Card,Rect>();
        var h=Math.Max(1,cardLayer.Height-179);
        foreach(Border b in cardLayer.Children){
            Card card=(Card)b.Tag;
            var r=BoundsOf(b);
            r=new Rect(Math.Max(0,r.X-42),Math.Max(0,(r.Y-137)*workHeight/h),r.Width,r.Height*workHeight/h);
            if(card!=Card.Clock || SeparateCenter)boxes[card]=r;
            else{
                var center=new[]{Card.Clock,Card.Weather,Card.Azan}.Where(c=>Enabled(c.ToString())).ToArray();
                Func<Card,double> weight=c=>c==Card.Clock?400:c==Card.Weather?320:180;
                double gap=Math.Min(14,r.Height/12),y=r.Y;
                foreach(var c in center){
                    double height=(r.Height-gap*(center.Length-1))*weight(c)/center.Sum(weight);
                    boxes[c]=new Rect(r.X,y,r.Width,height);
                    y+=height+gap;
                }
            }
        }
        return boxes;
    }
    // Re-enabled widgets first try their saved slot, then an open space.
    void FillMissing(Dictionary<Card,Rect> boxes){
        foreach(Card c in Docked()){
            if(boxes.ContainsKey(c))continue;
            var xs=boxes.Values.Select(r=>r.Right+10).Concat(new[]{0.0}).OrderBy(v=>v).ToArray();
            var ys=boxes.Values.Select(r=>r.Bottom+10).Concat(new[]{0.0}).OrderBy(v=>v).ToArray();
            foreach(var size in new[]{new Size(540,300),new Size(360,200),new Size(310,135)}){
                var slot=(from y in ys from x in xs select new Rect(new Point(x,y),size)).FirstOrDefault(r=>Fits(boxes,c,r));
                if(slot.Width>0){boxes[c]=slot;break;}
            }
            if(boxes.ContainsKey(c))continue;
            // No gap left: divide the largest available tile along its longer axis.
            var pair=boxes.OrderByDescending(p=>p.Value.Width*p.Value.Height).First();
            var old=pair.Value;
            if(old.Width>old.Height*1.65){
                old.Width=(old.Width-10)/2;boxes[pair.Key]=old;old.X+=old.Width+10;
            }else{
                old.Height=(old.Height-10)/2;boxes[pair.Key]=old;old.Y+=old.Height+10;
            }
            boxes[c]=old;
        }
    }
    void StartEdit(){
        if(Editing||opt.layout!=3||cardLayer==null||awaitingDisplay)return;
        SetFloatsOnly(false);SetThrough(false);
        if(settingsWindow!=null)settingsWindow.Close();
        if(galleryWindow!=null)galleryWindow.Close();
        if(!IsVisible && tray!=null)Show();
        draft=opt.freeform?SavedBoxes():InitialBoxes();
        FillMissing(draft);
        redo.Clear();history.Clear();Draw(Now);Activate();
    }
    void FinishEdit(bool commit){
        if(!Editing)return;
        dragging=false;
        if(commit){
            RememberLayout();
            foreach(var p in draft){
                var r=p.Value;
                foreach(var member in Pages(p.Key))opt.positions[member.ToString()]=new[]{r.X,r.Y,r.Width,r.Height};
            }
            opt.freeform=true;
        }
        draft=null;redo.Clear();history.Clear();
        if(commit)Save();
        Draw(Now);
    }
    void UndoEdit(){
        if(history.Count==0||dragging)return;
        redo.Push(draft);draft=history.Pop();Draw(Now);
    }
    Card? SwapTarget(Card card,Point point){
        foreach(var p in draft)if(p.Key!=card&&p.Value.Contains(point))return p.Key;
        return null;
    }
    bool DropCard(Card card,Rect next,bool move,Point? pointer=null){
        var original=draft[card];
        if(next==original||Locked(card))return false;
        if(Grouped(card))return TransformGroup(card,next);
        var changes=new Dictionary<Card,Rect>(draft);
        if(Fits(draft,card,next))changes[card]=next;
        else{
            if(!move)return false;
            var center=new Point(next.X+next.Width/2,next.Y+next.Height/2);
            var swap=SwapTarget(card,pointer??center);
            if(!swap.HasValue||Grouped(swap.Value))return false;
            changes[card]=draft[swap.Value];changes[swap.Value]=original;
        }
        redo.Clear();history.Push(draft);draft=changes;return true;
    }
    void EditBar(){
        Label("Drag to move or swap  ·  Pull corners to resize  ·  Alt for fine placement",365,38,1360,66,28,ink,true,true);
        HeaderButton("Redo",1856,138,RedoEdit,"Redo last change");
        HeaderButton("Undo",2006,138,UndoEdit,"Undo last change");
        HeaderButton("Cancel",2156,164,()=>FinishEdit(false),"Cancel");
        HeaderButton("Done",2332,146,()=>FinishEdit(true),"Done",false,true);
    }
    // Store coordinates on a reference screen. Map them to the available display on every draw.
    void ArrangeFree(Dictionary<Card,Rect> boxes){
        boardScroll=null;
        double height=FreeHeight;
        double sy=(height-179)/workHeight;
        face.Height=cardLayer.Height=height;

        var widgets=face.Children.OfType<Canvas>().Where(c=>c.Tag is Card).ToDictionary(c=>(Card)c.Tag);
        foreach(Border panel in cardLayer.Children){
            var card=(Card)panel.Tag;
            var r=boxes[card];
            var widget=widgets[card];
            var bounds=new Rect(42+r.X,137+r.Y*sy,r.Width,r.Height*sy);
            if(IsCopy(card))SizeCopy(card,widget,bounds.Width,bounds.Height);
            else if(card!=Card.Azan && !FitCompact(card,widget,bounds.Width,bounds.Height))
                AdaptWidget(card,widget,bounds.Width/bounds.Height);
            PlaceFree(panel,widget,bounds);
            if(Editing&&!Locked(card))EditHandles(face,panel,widget,card,sy);
            WorkspaceMarker(card,bounds);
        }

    }
    static void PlaceFree(Border panel,Canvas widget,Rect r){
        Canvas.SetLeft(panel,r.X);Canvas.SetTop(panel,r.Y);
        panel.Width=r.Width;panel.Height=r.Height;
        if(!RadiusSet(panel))panel.CornerRadius=new CornerRadius(Math.Min(30,r.Height/8));
        double scale=Math.Min(r.Width/widget.Width,r.Height/widget.Height);
        widget.RenderTransform=new ScaleTransform(scale,scale);
        Canvas.SetLeft(widget,r.X+(r.Width-widget.Width*scale)/2);
        Canvas.SetTop(widget,r.Y+(r.Height-widget.Height*scale)/2);
    }
    void EditHandles(Canvas board,Border panel,Canvas widget,Card card,double sy){
        widget.IsHitTestVisible=false;
        var shell=new Grid{Tag=card,Width=panel.Width,Height=panel.Height};
        var frame=new Border{BorderBrush=Paint("#28BDA6"),BorderThickness=new Thickness(3),
            CornerRadius=panel.CornerRadius,Background=Paint("#1100AD94"),IsHitTestVisible=false};
        shell.Children.Add(frame);
        Canvas.SetLeft(shell,Canvas.GetLeft(panel));Canvas.SetTop(shell,Canvas.GetTop(panel));
        board.Children.Add(shell);
        Panel.SetZIndex(shell,10);
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            int x=i,y=j;
            bool move=x==0&&y==0;
            var handle=new Thumb{Cursor=move?Cursors.SizeAll:x==0?Cursors.SizeNS:y==0?Cursors.SizeWE:x==y?Cursors.SizeNWSE:Cursors.SizeNESW,
                Background=move?Brushes.Transparent:Paint("#47E5CB"),Focusable=false};
            var dot=new FrameworkElementFactory(typeof(Border));
            dot.SetValue(Border.BackgroundProperty,handle.Background);
            if(!move){
                handle.Width=x==0?46:22;handle.Height=y==0?46:22;
                handle.HorizontalAlignment=x<0?HorizontalAlignment.Left:x>0?HorizontalAlignment.Right:HorizontalAlignment.Center;
                handle.VerticalAlignment=y<0?VerticalAlignment.Top:y>0?VerticalAlignment.Bottom:VerticalAlignment.Center;
                dot.SetValue(Border.BorderBrushProperty,Paint("#084F51"));dot.SetValue(Border.BorderThicknessProperty,new Thickness(2));
                dot.SetValue(Border.CornerRadiusProperty,new CornerRadius(10));
            }
            handle.Template=new ControlTemplate(typeof(Thumb)){VisualTree=dot};
            AutomationProperties.SetName(handle,(move?"Move ":"Resize ")+CardLabel(card));
            if(move)shell.Children.Insert(0,handle);else shell.Children.Add(handle);
            Point anchor=new Point(),pointer=new Point();Rect from=Rect.Empty,proposed=Rect.Empty;
            Border target=null;
            handle.DragStarted+=(s,e)=>{
                dragging=true;anchor=Mouse.GetPosition(board);proposed=from=draft[card];
                Panel.SetZIndex(shell,100);
            };
            handle.DragDelta+=(s,e)=>{
                if(!dragging||!Editing)return;
                var mouse=Mouse.GetPosition(board);
                var delta=mouse-anchor;
                pointer=new Point(mouse.X-42,(mouse.Y-137)/sy);
                proposed=SnapRect(from,delta.X,delta.Y/sy,x,y,!Keyboard.Modifiers.HasFlag(ModifierKeys.Alt));
                proposed=Guided(board,card,proposed,x,y,sy);
                var preview=new Rect(42+proposed.X,137+proposed.Y*sy,proposed.Width,proposed.Height*sy);
                PlaceFree(panel,widget,preview);
                Canvas.SetLeft(shell,preview.X);Canvas.SetTop(shell,preview.Y);
                shell.Width=preview.Width;shell.Height=preview.Height;
                bool valid=Fits(draft,card,proposed);
                if(Grouped(card)){
                    var group=GroupChange(card,proposed);
                    valid=group!=null;
                    foreach(var peer in ActiveMembers(ClusterOf(card)).Where(k=>k!=card&&draft.ContainsKey(k))){
                        var r=(group??draft)[peer];
                        var bounds=new Rect(42+r.X,137+r.Y*sy,r.Width,r.Height*sy);
                        var background=cardLayer.Children.OfType<Border>().Single(b=>Equals(b.Tag,peer));
                        var content=board.Children.OfType<Canvas>().Single(b=>Equals(b.Tag,peer));
                        var outline=board.Children.OfType<Grid>().Single(b=>Equals(b.Tag,peer));
                        PlaceFree(background,content,bounds);
                        Canvas.SetLeft(outline,bounds.X);Canvas.SetTop(outline,bounds.Y);
                        outline.Width=bounds.Width;outline.Height=bounds.Height;
                    }
                }
                Card? swap=!valid && move&&!Grouped(card)?SwapTarget(card,pointer):null;
                if(target!=null){target.BorderThickness=new Thickness(0);target=null;}
                if(swap.HasValue&&Grouped(swap.Value))swap=null;
                if(swap.HasValue){
                    target=cardLayer.Children.OfType<Border>().Single(b=>(Card)b.Tag==swap.Value);
                    target.BorderBrush=Paint("#FFBD4D");target.BorderThickness=new Thickness(8);
                }
                frame.BorderBrush=Paint(valid?"#28BDA6":swap.HasValue?"#FFBD4D":"#FF715C");
            };
            handle.DragCompleted+=(s,e)=>{
                if(!dragging||!Editing)return;
                dragging=false;
                if(!e.Canceled)DropCard(card,proposed,move,pointer);
                Draw(Now);
            };
        }
    }
}
