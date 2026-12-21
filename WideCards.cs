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
                TimeSection(card,Now,(int)height);
                if(card==Card.Weather)WideForecast(widget);
                else{
                    var rows=widget.Children.OfType<Grid>().ToArray();
                    if(w<850)ExpandColumns(widget,card);
                    else{
                        TypeRow(rows[0],20,8,w*.29-20,208,36);
                        TypeRow(rows[1],w*.29,6,w*.42,212,138);
                        TypeRow(rows[2],w*.71,8,w*.29-20,208,34);
                    }
                }
            }finally{face=old;BeginCard(previous);}
        }else if(card==Card.Focus){
            if(w<800){
                CompactFocus(widget,aspect);
                widget.Width=widget.Height*aspect;
                var fields=widget.Children.OfType<Grid>().ToArray();
                foreach(var field in fields)field.Width=widget.Width;
                var buttons=widget.Children.OfType<Button>().ToArray();
                double span=widget.Width-40;
                for(int i=0;i<3;i++)FitButton(buttons[i],20+i*span*.3,widget.Height-49,span*(i==2?.4:.3)-6,38,18);
            }else{
                var rows=widget.Children.OfType<Grid>().ToArray();
                TypeRow(rows[0],14,6,w*.40-28,45,28);
                TypeRow(rows[1],14,47,w*.40-28,119,88);
                TypeRow(rows[2],14,168,w*.40-28,46,27);
                ActionStrip(widget.Children.OfType<Button>().ToArray(),w*.42,w*.56,75,74,31);
            }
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
            if(e is Canvas){
                var m=e.RenderTransform.Value;
                if(card==Card.Spectrum){m.M11*=k;m.OffsetX*=k;}
                else m.OffsetX+=100*(k-1);
                e.RenderTransform=new MatrixTransform(m);
            }else if(card==Card.Spotify && (e is Border || e is Grid && x==20 && e.Width==e.Height)){
                Canvas.SetLeft(e,(x+e.Width/2)*k-e.Width/2);
            }else if(card==Card.Games && x<224){
                // The puzzle stays square even if the help column gets wider.
                Canvas.SetLeft(e,x+116*(k-1));
            }else{
                Canvas.SetLeft(e,x*k);
                e.Width*=k;
            }
        }
    }
    static void WideForecast(Canvas body){
        double w=body.Width;
        double cell=(w-32)/7;
        foreach(FrameworkElement e in body.Children){
            double x=Canvas.GetLeft(e),y=Canvas.GetTop(e);
            if(e is Border){Place(e,16,y,w-32,e.Height);continue;}
            if(y<56){
                if(e is Grid){
                    if(x>400)TypeRow((Grid)e,w-250,0,232,55,26,TextAlignment.Right);
                    else TypeRow((Grid)e,x,0,w-x-256,55,32,TextAlignment.Left);
                }
                continue;
            }
            int day=Math.Max(0,Math.Min(6,(int)((x-5)/78)));
            double left=16+cell*day;
            if(e is Grid)Place(e,left,y,cell,e.Height);
            else Canvas.SetLeft(e,left+(cell-e.Width)/2);
        }
    }
    static void ActionStrip(Button[] buttons,double left,double width,double top,double height,double font,bool compact=false){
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
            double cell=sum>available?preferred[i]*available/sum:preferred[i]+(compact&&sum<available*.55?Math.Min(spare,height*.85):spare);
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
        TypeRow(rows[0],24,6,w*.5,48,34,TextAlignment.Left);
        TypeRow(rows[1],w*.62,8,w*.38-24,44,24,TextAlignment.Right);
        if(card==Card.Spotify){
            foreach(var art in graphics)Place(art,22,65,136,136);
            TypeRow(rows[2],22,65,136,136,66);
            double start=Math.Max(450,w*.57);
            TypeRow(rows[3],180,68,start-200,65,38,TextAlignment.Left);
            TypeRow(rows[4],180,130,start-200,57,29,TextAlignment.Left);
            double part=(w-start-20)*.17;
            for(int i=0;i<3;i++)FitButton(buttons[i],start+i*part,100,part-8,60,28);
            FitButton(buttons[3],start+3*part,100,w-start-3*part-20,60,27);
        }else if(card==Card.Activity){
            double group=w*.22;
            for(int i=0;i<2;i++){
                TypeRow(rows[2+i],i*group,67,group,74,52);
                TypeRow(rows[4+i],i*group,143,group,50,28);
            }
            Place(graphics[0],2*group,70,1,120);
            TypeRow(rows[6],2*group+16,73,w-2*group-32,60,27);
            TypeRow(rows[7],2*group+16,137,w-2*group-32,53,24);
        }else if(card==Card.Day){
            TypeRow(rows[2],22,61,w*.24,86,62,TextAlignment.Left);
            TypeRow(rows[3],w*.59,63,w*.41-24,82,36,TextAlignment.Right);
            TypeRow(rows[4],w*.27,64,w*.32,80,30);
            foreach(var bar in graphics)Canvas.SetTop(bar,171);
        }else if(card==Card.Outlook){
            var inline=buttons.Where(b=>Canvas.GetTop(b)<170).ToArray();
            var actions=buttons.Except(inline).ToArray();
            double right=Math.Min(w*.62,620);
            rows[1].Visibility=Visibility.Collapsed;
            ActionStrip(actions,w-right-18,right,10,52,26);
            if(inline.Length==0){
                TypeRow(rows[3],24,76,w*.54-24,126,31,TextAlignment.Left);
                TypeRow(rows[4],w*.54,76,w*.46-24,126,25,TextAlignment.Right);
            }else{
                double cell=(w-28)/inline.Length;
                for(int i=0;i<inline.Length;i++){
                    double x=14+i*cell;
                    TypeRow(rows[i*2+3],x+8,76,cell-70,50,28,TextAlignment.Left);
                    TypeRow(rows[i*2+4],x+8,128,cell-16,66,27,TextAlignment.Left);
                    FitButton(inline[i],x+cell-58,76,48,45,25);
                }
            }
        }else{
            // Keep the report and link at opposite ends of the footer.
            TypeRow(rows.Last(),24,165,w*.55,50,25,TextAlignment.Left);
            FitButton(buttons[0],w-230,165,206,50,27);
            if(graphics.Length==0){
                TypeRow(rows[2],24,60,w*.48-24,92,31,TextAlignment.Left);
                TypeRow(rows[3],w*.48,60,w*.52-24,92,26,TextAlignment.Right);
                return;
            }
            bool pair=rows.Length==7;
            double cell=pair?(w-80)/2:w-48;
            for(int i=0;i<(pair?2:1);i++){
                double x=24+i*(cell+32);
                TypeRow(rows[2+i*2],x,57,cell*.47,68,30,TextAlignment.Left);
                TypeRow(rows[3+i*2],x+cell*.47,57,cell*.53,68,26,TextAlignment.Right);
            }
            if(!pair && rows.Length==6)TypeRow(rows[4],w*.28,58,w*.44,65,26);
            foreach(var bar in graphics){
                int column=pair && Canvas.GetTop(bar)>115?1:0;
                Place(bar,24+column*(cell+32),131,cell*bar.Width/(w*520/556),14);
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
                CompactAgenda(body,content,title,buttons);
            }else{
                var info=rows.Where(g=>Canvas.GetLeft(g)>270).ToArray();
                var options=inline.Where(b=>Canvas.GetLeft(b)>270).ToArray();
                CompactGame(body,content,title);
                double split=w*.69;
                TypeRow(info[0],240,29,split-252,65,38);
                TypeRow(info[1],240,97,split-252,104,w<1000?23:27);
                for(int i=0;i<options.Length;i++)FitButton(options[i],split,46+i*76,w-split-26,58,28);
            }
            return;
        }
        double actionWidth=Math.Min(span*.56,buttons.Length*184);
        TypeRow(title,24,12,span-actionWidth-12,50,30,TextAlignment.Left);
        if(buttons.Length>0){
            ActionStrip(buttons,w-22-actionWidth,actionWidth,11,50,25);
        }
        const double y=82,height=128;
        if(card==Card.Network){
            double group=span*.35;
            for(int i=0;i<6;i++)TypeRow(rows[i],22+i/3*group,76+i%3*48,group,48,i%3==0?25:34);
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
                    TypeRow(fields[0],x,y,cell,37,28);
                    TypeRow(fields[1],x,119,cell,56,40);
                    TypeRow(fields[2],x,175,cell,36,25);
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
                TypeRow(rows[3*i+2],x,124,cell,36,26);
            }
            rows.Last().Visibility=Visibility.Collapsed;
            title.ToolTip=CardText(rows.Last()).Text;
            foreach(var bar in shapes){
                int n=(int)Math.Round((Canvas.GetTop(bar)+bar.Height-140)/68);
                double bw=(cell-32)/48;
                double bh=bar.Height/48*48;
                Place(bar,38+cell*n+(Canvas.GetLeft(bar)-338)/4*bw,207-bh,bw*.8,bh);
            }
            return;
        }
        if(card==Card.Health || card==Card.Spectrum){
            if(card==Card.Spectrum){
                var layer=new Canvas{Width=556,Height=332,IsHitTestVisible=false};
                foreach(var bar in shapes){body.Children.Remove(bar);layer.Children.Add(bar);}
                double k=span/475;
                layer.RenderTransform=new MatrixTransform(k,0,0,.7,22-39*k,17);
                body.Children.Add(layer);
                TypeRow(rows[0],22,175,span,42,26);
            }else{
                for(int i=0;i<shapes.Length;i++){
                    double bw=span/shapes.Length,bh=shapes[i].Height;
                    Place(shapes[i],22+i*bw,165-bh,bw*.84,bh);
                }
                TypeRow(rows[0],22,168,span*.4,48,26,TextAlignment.Left);
                TypeRow(rows[1],22+span*.4,168,span*.6,48,24,TextAlignment.Right);
            }
            return;
        }
        if(card==Card.Garden || card==Card.Sky){
            bool moon=card==Card.Sky;
            var art=content.Where(e=>e is Border || (!moon && e is Grid && Canvas.GetLeft(e)<100 && e.Width<100)).ToArray();
            var layer=new Canvas{Width=556,Height=332,IsHitTestVisible=false};
            foreach(var e in art){body.Children.Remove(e);layer.Children.Add(e);}
            double k=moon?1:.7;
            layer.RenderTransform=new MatrixTransform(k,0,0,k,108-(moon?93:108)*k,145-163*k);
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
            double right=Math.Min(span*.46,470);
            ActionStrip(inline,w-right-22,right,114,62,27);
            TypeRow(rows[0],22,84,span-right-20,68,33,TextAlignment.Left);
            TypeRow(rows[1],22,152,span-right-20,55,27,TextAlignment.Left);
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
            TypeRow(rows[1],22,149,left-8,53,27,TextAlignment.Left);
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
            TypeRow(rows[1],22,168,span*.6,46,26,TextAlignment.Left);
            TypeRow(rows[2],22+span*.6,168,span*.4,46,24,TextAlignment.Right);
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
            TypeRow(rows[2],22+span*.6,147,span*.4,58,25,TextAlignment.Right);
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
