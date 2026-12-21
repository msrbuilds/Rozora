using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Clock {
    // A wide card has a fixed logical height. Allocate the actual width to columns
    // and rows before the dashboard applies its uniform display scale.
    bool WideCard(Card card,Canvas widget,double aspect){
        const double height=224;
        double w=widget.Width=height*aspect;
        widget.Height=height;
        if(card>Card.Azan){
            var body=surfaces[card];
            body.Width=w;body.Height=height;body.Tag=card;
            CompactExtra(card,body);
        }else if(card==Card.Clock || card==Card.Weather){
            var old=face;var previous=currentCard;
            face=widget;BeginCard(card);
            try{
                widget.Children.Clear();
                if(card==Card.Weather)ForecastContent(Now,w,height);
                else{
                    TimeSection(card,Now,(int)height);
                    var rows=widget.Children.OfType<Grid>().ToArray();
                    if(w<850)ExpandColumns(widget,card);
                    else{
                        double pad=VerticalInset(height),room=height-2*pad;
                        TypeRow(rows[0],20,pad,w*.29-20,room,36);
                        TypeRow(rows[1],w*.29,pad,w*.42,room,128);
                        TypeRow(rows[2],w*.71,pad,w*.29-20,room,34);
                    }
                }
            }finally{face=old;BeginCard(previous);}
        }else if(card==Card.Focus){
            CompactFocus(widget,aspect);
        }else{
            CompactOriginal(card,widget);
            ExpandColumns(widget,card);
            if(w>=800)WideOriginal(card,widget);
        }
        return true;
    }
    // Between the stacked and side-by-side layouts, distribute the extra
    // horizontal room among the existing cells without distorting glyphs.
    static void ExpandColumns(Canvas body,Card card){
        double k=body.Width/556;
        foreach(FrameworkElement e in body.Children){
            if(e.Visibility==Visibility.Collapsed)continue;
            double x=Canvas.GetLeft(e);
            bool puzzle=card==Card.Games && x<18+body.Height-2*VerticalInset(body.Height);
            if(e is Button && e.Width==e.Height && !puzzle){
                Canvas.SetLeft(e,x+body.Width-556);
            }else if(e is Canvas){
                var m=e.RenderTransform.Value;
                if(card==Card.Spectrum){m.M11*=k;m.OffsetX*=k;}
                else m.OffsetX+=100*(k-1);
                e.RenderTransform=new MatrixTransform(m);
            }else if(card==Card.Spotify && (e is Border || e is Grid && x==20 && e.Width==e.Height)){
                Canvas.SetLeft(e,(x+e.Width/2)*k-e.Width/2);
            }else if(puzzle){
                // The puzzle stays square even if the help column gets wider.
                Canvas.SetLeft(e,x+116*(k-1));
            }else{
                Canvas.SetLeft(e,x*k);
                e.Width*=k;
            }
        }
    }
    static void ActionStrip(Button[] buttons,double left,double width,double top,double height,double font){
        if(buttons.Length==0)return;
        double gap=10,available=width-gap*(buttons.Length-1);
        // Use actual glyph widths, including the icon font and semibold text.
        var preferred=buttons.Select(b=>{
            var t=b.Content as TextBlock;
            var label=new TextBlock{Text=t==null?(string)b.Content:t.Text,
                FontFamily=t==null?b.FontFamily:t.FontFamily,FontWeight=t==null?b.FontWeight:t.FontWeight,
                FontSize=font};
            label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            return Math.Max(height*1.35,label.DesiredSize.Width+(t==null?34:16));
        }).ToArray();
        double sum=preferred.Sum();
        double spare=Math.Max(0,available-sum)/buttons.Length;
        for(int i=0;i<buttons.Length;i++){
            double cell=sum>available?preferred[i]*available/sum:preferred[i]+spare;
            FitButton(buttons[i],left,top,cell,height,font);
            left+=cell+gap;
        }
    }
    static void WideOriginal(Card card,Canvas widget){
        double w=widget.Width;
        var rows=widget.Children.OfType<Grid>().ToArray();
        var buttons=widget.Children.OfType<Button>().ToArray();
        var graphics=widget.Children.OfType<Border>().ToArray();
        // Leave long playback labels and paired usage limits on separate rows until they fit.
        if(card==Card.Spotify && w<1060)return;
        if((card==Card.Claude || card==Card.Codex || card==Card.Grok) && rows.Length>=6 && w<1160)return;
        double pad=VerticalInset(widget.Height);
        TypeRow(rows[0],24,pad,w*.5,44,31,TextAlignment.Left);
        TypeRow(rows[1],w*.62,pad,w*.38-24,44,24,TextAlignment.Right);
        if(card==Card.Spotify){
            foreach(var art in graphics)Place(art,22,77,124,124);
            TypeRow(rows[2],22,77,124,124,66);
            ActionHeader(rows[0],buttons,w,pad,44,30);
            TypeRow(rows[3],180,76,w*.44,124,38,TextAlignment.Left);
            TypeRow(rows[4],w*.63,76,w*.37-24,124,29,TextAlignment.Right);
        }else if(card==Card.Activity){
            double group=w*.22;
            for(int i=0;i<2;i++){
                TypeRow(rows[2+i],i*group,72,group,70,52);
                TypeRow(rows[4+i],i*group,143,group,50,28);
            }
            Place(graphics[0],2*group,70,1,120);
            TypeRow(rows[6],2*group+16,73,w-2*group-32,60,27);
            TypeRow(rows[7],2*group+16,137,w-2*group-32,53,24);
        }else if(card==Card.Day){
            TypeRow(rows[2],22,72,w*.24,80,62,TextAlignment.Left);
            TypeRow(rows[3],w*.59,72,w*.41-24,80,36,TextAlignment.Right);
            TypeRow(rows[4],w*.27,72,w*.32,80,30);
            foreach(var bar in graphics)Canvas.SetTop(bar,171);
        }else if(card==Card.Outlook){
            var inline=buttons.Where(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Open in Outlook").ToArray();
            var actions=buttons.Except(inline).ToArray();
            rows[1].Visibility=Visibility.Collapsed;
            ActionHeader(rows[0],actions,w,pad,44,29);
            if(inline.Length==0){
                TypeRow(rows[3],24,76,w*.54-24,126,31,TextAlignment.Left);
                TypeRow(rows[4],w*.54,76,w*.46-24,126,25,TextAlignment.Right);
            }else{
                double cell=(w-28)/inline.Length;
                for(int i=0;i<inline.Length;i++){
                    double x=14+i*cell;
                    TypeRow(rows[i*2+3],x+8,76,cell-70,50,28,TextAlignment.Left);
                    TypeRow(rows[i*2+4],x+8,128,cell-16,66,27,TextAlignment.Left);
                    IconButton(inline[i],x+cell-58,76,42,HeaderTone(rows[0]));
                }
            }
        }else{
            TypeRow(rows.Last(),24,155,w*.55,46,25,TextAlignment.Left);
            TypeRow(rows[1],w*.62,pad,w*.38-88,44,24,TextAlignment.Right);
            Toolbar(buttons,w-24,pad,44,CardText(rows[1]).Foreground);
            if(graphics.Length==0){
                TypeRow(rows[2],24,70,w*.48-24,80,31,TextAlignment.Left);
                TypeRow(rows[3],w*.48,70,w*.52-24,80,26,TextAlignment.Right);
                return;
            }
            bool pair=rows.Length==7;
            double cell=pair?(w-80)/2:w-48;
            for(int i=0;i<(pair?2:1);i++){
                double x=24+i*(cell+32);
                TypeRow(rows[2+i*2],x,70,cell*.47,60,30,TextAlignment.Left);
                TypeRow(rows[3+i*2],x+cell*.47,70,cell*.53,60,26,TextAlignment.Right);
            }
            if(!pair && rows.Length==6)TypeRow(rows[4],w*.28,70,w*.44,60,26);
            foreach(var bar in graphics){
                int column=pair && Canvas.GetTop(bar)>115?1:0;
                Place(bar,24+column*(cell+32),131,cell*bar.Width/(w*508/556),14);
            }
        }
    }
    static void WideExtra(Card card,Canvas body){
        double w=body.Width,span=w-44;
        var title=(Grid)body.Children[0];
        var content=body.Children.Cast<FrameworkElement>().Skip(1).ToArray();
        var rows=content.OfType<Grid>().ToArray();
        var controls=content.OfType<Button>().ToArray();
        var buttons=controls.Where(b=>b.Tag==FooterAction).ToArray();
        var inline=controls.Except(buttons).ToArray();
        var shapes=content.OfType<Border>().ToArray();
        if(card==Card.Agenda || card==Card.Games){
            if(card==Card.Agenda){
                CompactAgenda(body,content,title);
            }else{
                var info=rows.Where(g=>Canvas.GetLeft(g)>270).ToArray();
                var options=inline.Where(b=>Canvas.GetLeft(b)>270).ToArray();
                CompactGame(body,content,title);
                double split=w*.69;
                TypeRow(info[0],240,29,split-252,65,38);
                TypeRow(info[1],240,97,split-252,104,w<1000?23:27);
                Toolbar(options,w-24,86,50,HeaderTone(title));
            }
            return;
        }
        double pad=VerticalInset(body.Height);
        ActionHeader(title,card==Card.Clips?controls:buttons,w,pad,44,30);
        double y=pad+54,height=body.Height-pad-y;
        if(card==Card.Network){
            double group=span*.35;
            for(int i=0;i<6;i++)TypeRow(rows[i],22+i/3*group,y+i%3*height/3,group,height/3,i%3==0?24:30);
            CardText(rows[6]).TextWrapping=TextWrapping.Wrap;
            TypeRow(rows[6],22+2*group,y,span-2*group,height,27);
            return;
        }
        if(card==Card.World){
            var cities=rows.GroupBy(r=>Canvas.GetTop(r)).ToArray();
            double cell=span/Math.Max(1,cities.Length);
            for(int i=0;i<cities.Length;i++){
                var fields=cities[i].ToArray();
                double x=22+i*cell;
                if(fields.Length==1)TypeRow(fields[0],x,y,cell,height,27);
                else{
                    TypeRow(fields[0],x,y,cell,36,26);
                    TypeRow(fields[1],x,y+36,cell,height-70,38);
                    TypeRow(fields[2],x,y+height-34,cell,34,24);
                }
            }
            return;
        }
        if(card==Card.SystemStats){
            double cell=span/3;
            for(int i=0;i<3;i++){
                double x=22+i*cell;
                TypeRow(rows[3*i],x,y,cell*.46,42,28);
                TypeRow(rows[3*i+1],x+cell*.46,y,cell*.54,42,31);
                TypeRow(rows[3*i+2],x,y+42,cell,36,25);
            }
            rows.Last().Visibility=Visibility.Collapsed;
            title.ToolTip=CardText(rows.Last()).Text;
            foreach(var bar in shapes){
                int n=(int)Math.Round((Canvas.GetTop(bar)+bar.Height-140)/68);
                double bw=(cell-32)/48;
                double bh=bar.Height/48*48;
                Place(bar,38+cell*n+(Canvas.GetLeft(bar)-338)/4*bw,y+height-bh,bw*.8,bh);
            }
            return;
        }
        if(card==Card.Health || card==Card.Spectrum){
            if(card==Card.Spectrum){
                var layer=new Canvas{Width=556,Height=332,IsHitTestVisible=false};
                foreach(var bar in shapes){body.Children.Remove(bar);layer.Children.Add(bar);}
                double k=span/475;
                layer.RenderTransform=new MatrixTransform(k,0,0,.61,22-39*k,20);
                body.Children.Add(layer);
                TypeRow(rows[0],22,160,span,41,25);
            }else{
                for(int i=0;i<shapes.Length;i++){
                    double bw=span/shapes.Length,bh=shapes[i].Height*.92;
                    Place(shapes[i],22+i*bw,154-bh,bw*.84,bh);
                }
                TypeRow(rows[0],22,157,span*.4,44,26,TextAlignment.Left);
                TypeRow(rows[1],22+span*.4,157,span*.6,44,24,TextAlignment.Right);
            }
            return;
        }
        if(card==Card.Garden || card==Card.Sky){
            bool moon=card==Card.Sky;
            var art=content.Where(e=>e is Border || (!moon && e is Grid && Canvas.GetLeft(e)<100 && e.Width<100)).ToArray();
            var layer=new Canvas{Width=556,Height=332,IsHitTestVisible=false};
            foreach(var e in art){body.Children.Remove(e);layer.Children.Add(e);}
            double k=moon?.96:.65;
            layer.RenderTransform=new MatrixTransform(k,0,0,k,108-(moon?93:108)*k,139-163*k);
            body.Children.Add(layer);
            var data=rows.Where(g=>!art.Contains(g)).ToArray();
            double mid=196+(w-218)*.48;
            TypeRow(data[0],196,86,mid-212,60,36,TextAlignment.Left);
            TypeRow(data[1],196,146,mid-212,54,26,TextAlignment.Left);
            for(int i=2;i<data.Length;i++){
                double row=height/(data.Length-2);
                CardText(data[i]).TextWrapping=TextWrapping.Wrap;
                TypeRow(data[i],mid,y+(i-2)*row,w-mid-22,row,i==2?30:26,TextAlignment.Right);
            }
            return;
        }
        if(card==Card.Launcher && inline.Length>0){
            ActionStrip(inline,22,span,112,68,30);
            return;
        }
        if(card==Card.Clips){
            TypeRow(rows[0],22,84,span*.63,116,33,TextAlignment.Left);
            TypeRow(rows[1],22+span*.64,84,span*.36,116,27,TextAlignment.Right);
            return;
        }
        if(card==Card.Photos || card==Card.Memories){
            bool split=card==Card.Memories;
            double photoWidth=split?span*.4:span;
            foreach(var photo in shapes)Place(photo,22,y,photoWidth,height);
            foreach(var row in rows){
                bool right=Canvas.GetLeft(row)>200;
                TypeRow(row,right?42+photoWidth:22,y,right?span-photoWidth-20:photoWidth,height,29);
            }
            return;
        }
        if(card==Card.Habits && rows.Length>2){
            double left=span*.36,cell=(span-left)/7;
            TypeRow(rows[0],22,y,left-8,67,34,TextAlignment.Left);
            TypeRow(rows[1],22,144,left-8,56,27,TextAlignment.Left);
            for(int i=0;i<7;i++)TypeRow(rows[i+2],22+left+i*cell,100,cell,71,26);
            foreach(var mark in shapes){
                int n=(int)Math.Round((Canvas.GetLeft(mark)-39)/71);
                Place(mark,22+left+(n+.2)*cell,176,cell*.6,7);
            }
            return;
        }
        if((card==Card.Hourly||card==Card.AirQuality)&&shapes.Length>0){ForecastLayout(rows,shapes,22,y,span,height);return;}
        if(card==Card.GitHub && shapes.Length>0){
            double step=span/28;
            for(int i=0;i<shapes.Length;i++)Place(shapes[i],22+i*step,139,step*.86,26);
            TypeRow(rows[0],22,78,span,58,32,TextAlignment.Left);
            TypeRow(rows[1],22,162,span*.6,39,26,TextAlignment.Left);
            TypeRow(rows[2],22+span*.6,162,span*.4,39,24,TextAlignment.Right);
            return;
        }
        if(shapes.Length>0){
            // Completion meter or sound selector.
            foreach(var bar in shapes)Place(bar,22+(Canvas.GetLeft(bar)-30)*span/496,182,bar.Width*span/496,13);
            TypeRow(rows[0],22,82,span*.55,88,37,TextAlignment.Left);
            TypeRow(rows[1],22+span*.55,82,span*.45,88,29,TextAlignment.Right);
            return;
        }
        if(rows.Length==3 && CardText(rows[0]).TextWrapping==TextWrapping.Wrap){
            TypeRow(rows[0],22,y,span*.58,height,w<1050?28:34,TextAlignment.Left);
            TypeRow(rows[1],22+span*.6,y,span*.4,65,28,TextAlignment.Right);
            TypeRow(rows[2],22+span*.6,y+65,span*.4,height-65,25,TextAlignment.Right);
            return;
        }
        if(rows.Length==1){
            TypeRow(rows[0],22,y,span,height,34,TextAlignment.Left);
        }else for(int i=0;i<rows.Length;i++){
            double cell=span/rows.Length;
            var text=CardText(rows[i]);
            text.TextWrapping=TextWrapping.Wrap;
            TypeRow(rows[i],28+cell*i,y,cell-12,height,text.FontSize>=33?43:i==0?32:28,
                i==0?TextAlignment.Left:i==rows.Length-1?TextAlignment.Right:TextAlignment.Center);
        }
    }
}
