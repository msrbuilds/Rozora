using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class Clock {
    // Layout in a 556-unit column. The outer dashboard owns the final uniform scale.
    // Match the Azan banner on shallow cards and cap the inset on taller layouts.
    static double VerticalInset(double height){return Math.Min(32,height*.10);}
    static readonly object FooterAction=new object();
    double DisplayScale {get{return Width>0?Width/2520:2.0/3;}}
    bool FitCompact(Card card,Canvas widget,double width,double height){
        double aspect=width/height;
        if(aspect>556.0/224){
            bool wide=WideCard(card,widget,aspect);
            TokenStrip(card,widget);
            return wide;
        }
        if(card==Card.Focus)return false;
        if(card==Card.Weather && width*DisplayScale>=540 && height*DisplayScale>=245)return false;
        widget.Width=556;
        widget.Height=Limit(556/aspect,224,640);
        if(card>Card.Azan){
            var body=surfaces[card];
            body.Tag=card;
            body.Height=widget.Height;
            CompactExtra(card,body);
        }else if(card==Card.Clock || card==Card.Weather){
            var old=face;var previous=currentCard;
            face=widget;BeginCard(card);
            try{
                face.Children.Clear();
                TimeSection(card,Now,(int)widget.Height);
            }finally{face=old;BeginCard(previous);}
        }else CompactOriginal(card,widget);
        TokenStrip(card,widget);
        return true;
    }
    static void Place(FrameworkElement e,double x,double y,double width,double height){
        Canvas.SetLeft(e,x);Canvas.SetTop(e,y);
        e.Width=width;e.Height=height;
    }
    static TextBlock CardText(Grid grid){
        var child=grid.Children[0];
        return (child is Viewbox?(TextBlock)((Viewbox)child).Child:(TextBlock)child);
    }
    static void TypeRow(Grid grid,double x,double y,double width,double height,double font,TextAlignment align=TextAlignment.Center){
        Place(grid,x,y,width,height);
        SizeBadge(grid);
        var text=CardText(grid);
        text.FontSize=Math.Min((bool)text.GetValue(IsFooterProperty)?footerSize:font,height*.72);
        text.TextAlignment=align;
        var box=grid.Children[0] as Viewbox;
        if(box!=null)box.HorizontalAlignment=align==TextAlignment.Center?HorizontalAlignment.Center:
            align==TextAlignment.Right?HorizontalAlignment.Right:HorizontalAlignment.Left;
        else if(text.TextWrapping==TextWrapping.NoWrap && text.Text.Length>0){
            // Allow a small adjustment for longer localized values before trimming.
            text.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            if(text.DesiredSize.Width>width){
                var inset=text.Margin.Left+text.Margin.Right;
                text.FontSize*=Math.Max(.82,(width-inset-2)/Math.Max(1,text.DesiredSize.Width-inset));
                if(text.ToolTip==null)text.ToolTip=text.Text;
            }
        }
    }
    static void FitButton(Button b,double x,double y,double width,double height,double font){
        Place(b,x,y,width,height);
        b.Padding=new Thickness(0);
        var link=b.Content as TextBlock;
        var label=link??new TextBlock{Text=(string)b.Content,FontFamily=b.FontFamily,FontWeight=b.FontWeight};
        label.FontSize=Math.Min(font,height*.74);
        label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        double size=label.FontSize*Math.Min(1,(width-10)/Math.Max(1,label.DesiredSize.Width));
        if(link!=null)link.FontSize=size;
        else{
            b.FontSize=size;
            SetActionTemplate(b);
        }
    }
    static void DayRing(Grid value,Brush track,Brush color){
        var group=new DrawingGroup();
        double angle=(int)value.Tag*Math.PI/50;
        using(var dc=group.Open()){
            if(value is MatrixGrid){
                var inactive=color.Clone();inactive.Opacity=.19;
                for(int i=0;i<40;i++){
                    double a=i*Math.PI/20;
                    dc.DrawEllipse(a<angle?color:inactive,null,new Point(50+46*Math.Sin(a),50-46*Math.Cos(a)),2.92,2.92);
                }
            }else{
                dc.DrawEllipse(null,new Pen(track,8),new Point(50,50),46,46);
                if(angle>0){
                    var arc=new StreamGeometry();
                    using(var g=arc.Open()){
                        g.BeginFigure(new Point(50,4),false,false);
                        g.ArcTo(new Point(50+46*Math.Sin(angle),50-46*Math.Cos(angle)),new Size(46,46),0,angle>Math.PI,SweepDirection.Clockwise,true,false);
                    }
                    dc.DrawGeometry(null,new Pen(color,8){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},arc);
                }
            }
        }
        value.Background=new DrawingBrush(group);
    }
    static void CompactOriginal(Card card,Canvas widget){
        double h=widget.Height;
        var rows=widget.Children.OfType<Grid>().ToArray();
        var buttons=widget.Children.OfType<Button>().ToArray();
        var shapes=widget.Children.OfType<Border>().ToArray();
        double header=Limit(h*.15,38,48),pad=VerticalInset(h);
        TypeRow(rows[0],24,pad,316,header,26,TextAlignment.Left);
        TypeRow(rows[1],342,pad,190,header,21,TextAlignment.Right);
        double top=header+pad+5,foot=IsUsageCard(card)?TokenHeight(h):Limit(h*.15,40,50);
        double space=h-top-foot-pad;
        if(card==Card.Spotify || card==Card.Outlook){
            var commands=card==Card.Spotify?buttons:buttons.Where(b=>Canvas.GetTop(b)>=380).ToArray();
            rows[1].Visibility=Visibility.Collapsed;
            rows[0].ToolTip=CardText(rows[1]).Text;
            ActionHeader(rows[0],commands,556,pad,44,27);
            top=pad+52;space=h-top-pad;
        }
        if(card==Card.Spotify){
            double art=Math.Min(162,space-10);
            double y=top+(space-art)/2-4;
            foreach(var shape in shapes)Place(shape,20,y,art,art);
            TypeRow(rows[2],20,y,art,art,art*.53);
            if(shapes.Length>1)rows[2].Visibility=Visibility.Collapsed;
            double x=art+34;
            double line=Math.Min(68,space*.46);
            TypeRow(rows[3],x,top+space/2-line-4,538-x,line,37,TextAlignment.Left);
            TypeRow(rows[4],x,top+space/2-4,538-x,line,29,TextAlignment.Left);
        }else if(card==Card.Activity){
            double mid=top+(h-pad-top)*.53;
            for(int i=0;i<2;i++){
                if(widget.Width==556)Inset(widget,24+i*260,top+4,248,mid-top-5,CardText(rows[i+2]).Foreground,.075);
                TypeRow(rows[i+2],24+i*260,top+4,248,(mid-top)*.56,54);
                TypeRow(rows[i+4],24+i*260,top+(mid-top)*.57,248,(mid-top)*.38,25);
            }
            Place(shapes[0],24,mid+4,508,1);
            if(widget.Width==556)shapes[0].Visibility=Visibility.Collapsed;
            TypeRow(rows[6],12,mid+6,532,(h-mid-pad-6)*.52,23);
            TypeRow(rows[7],12,mid+6+(h-mid-pad-6)*.52,532,(h-mid-pad-6)*.42,23);
        }else if(card==Card.Day){
            if(widget.Width==556){
                double side=Math.Min(h-top-pad,216),cy=(h+top-pad)/2;
                foreach(var bar in shapes)bar.Visibility=Visibility.Collapsed;
                TypeRow(rows[2],28,cy-side/2,side,side,side*.29);
                DayRing(rows[2],shapes[0].Background,CardText(rows[1]).Foreground);
                double x=side+56;
                TypeRow(rows[3],x,cy-56,534-x,60,37,TextAlignment.Left);
                TypeRow(rows[4],x,cy+4,534-x,44,25,TextAlignment.Left);
                return;
            }
            TypeRow(rows[2],16,top,210,space*.75,58);
            TypeRow(rows[3],227,top,313,space*.75,32);
            foreach(var bar in shapes)Place(bar,18,top+space*.82,bar.Width*520/492,13);
            TypeRow(rows[4],16,h-foot-pad,524,foot,27);
        }else if(card==Card.Outlook){
            var links=buttons.Where(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Open in Outlook").ToArray();
            rows[2].Visibility=Visibility.Collapsed;
            rows[0].ToolTip=CardText(rows[2]).Text;
            double area=space;
            if(links.Length==0){
                TypeRow(rows[3],24,top,508,area*.56,33,TextAlignment.Left);
                TypeRow(rows[4],24,top+area*.56,508,area*.44,24,TextAlignment.Left);
            }else{
                double row=area/links.Length;
                for(int i=0;i<links.Length;i++){
                    double y=top+i*row;
                    var sender=rows[3+2*i];var subject=rows[4+2*i];
                    if(row<60){
                        TypeRow(sender,24,y,148,row,24,TextAlignment.Left);
                        TypeRow(subject,180,y,302,row,24,TextAlignment.Left);
                    }else{
                        TypeRow(sender,24,y,452,row*.47,25,TextAlignment.Left);
                        TypeRow(subject,24,y+row*.47,452,row*.5,26,TextAlignment.Left);
                    }
                    double side=Math.Min(row-4,42);
                    IconButton(links[i],532-side,y+(row-side)/2,side,CardText(sender).Foreground);
                }
            }
        }else{
            // Each limit row has a value, optional reset countdown and meter.
            bool single=card==Card.Grok || rows.Length==5 && shapes.Length>0;
            double rowHeight=space/(single?1:2);
            bool stacked=rowHeight>=154 && shapes.Length>0;
            foreach(var grid in rows.Skip(2).Take(rows.Length-3)){
                double oldY=Canvas.GetTop(grid);
                bool right=Canvas.GetLeft(grid)>200;
                bool full=grid.Width>400;
                double y=top+(oldY>=145?rowHeight:0);
                if(card==Card.Grok && full){
                    TypeRow(grid,16,top+(oldY<130?0:space*.5),524,space*.5,27);
                }else if(full)TypeRow(grid,16,y,524,rowHeight,27);
                else if(stacked){
                    double middle=y+rowHeight*.43;
                    TypeRow(grid,16,right?middle:middle-65,524,right?52:65,right?29:38);
                }else TypeRow(grid,right?263:24,y,right?269:239,rowHeight*.74,right?24:27,right?TextAlignment.Right:TextAlignment.Left);
            }
            foreach(var bar in shapes){
                double y=top+(Canvas.GetTop(bar)>=180?rowHeight:0);
                Place(bar,24,y+rowHeight*(stacked?.82:.76),bar.Width*508/492,Limit(rowHeight*.16,8,13));
            }
            TypeRow(rows.Last(),24,h-foot-pad,316,foot,23,TextAlignment.Left);
            TypeRow(rows[1],310,pad,166,header,21,TextAlignment.Right);
            Toolbar(buttons,532,pad,42,CardText(rows[1]).Foreground);
        }
    }
    bool CompactCenter(DateTime now){
        double w=face.Width*face.RenderTransform.Value.M11*DisplayScale;
        if(w>=540)return false;
        // Column presets share one surface. Reclaim the rows of any hidden sections.
        var active=new[]{Card.Clock,Card.Weather,Card.Azan}.Where(c=>Enabled(c.ToString())).ToArray();
        if(active.Length==0)return false;
        int unit=active.Sum(c=>c==Card.Clock?3:c==Card.Weather?4:2);
        double scale=face.Width/556;
        int height=(int)(face.Height/scale);
        int y=0;
        foreach(var c in active){
            int section=height*(c==Card.Clock?3:c==Card.Weather?4:2)/unit;
            var outer=face;face=new Canvas{Width=556,Height=section};
            TimeSection(c,now,section);
            face.RenderTransform=new ScaleTransform(scale,scale);
            var part=face;face=outer;Put(part,0,y*scale);
            y+=section;
        }
        return true;
    }
    void TimeSection(Card card,DateTime now,int h){
        if(card==Card.Clock){
            double edge=VerticalInset(h),room=h-2*edge;
            var city=Label(cityHeading,24,edge,508,room*.20,25,accent,true,true);
            city.Cursor=Cursors.Hand;city.MouseLeftButtonUp+=(s,e)=>LocationDialog();
            var time=now.ToString(opt.military?"HH:mm":"h:mm",CultureInfo.InvariantCulture);
            if(!CustomTime(now,20,edge+room*.24,516,room*.52)){
            var digits=CardText(Label(time,20,edge+room*.20,516,room*.60,Math.Min(172,room*.50),ink,true,true));
            if(!opt.military)digits.Inlines.Add(new System.Windows.Documents.Run("  "+now.ToString("tt",CultureInfo.InvariantCulture)){
                Foreground=Paint(accent),FontSize=Limit(h*.19,24,40)
            });}
            Label(now.ToString("dddd, d MMMM yyyy",CultureInfo.InvariantCulture),24,edge+room*.80,508,room*.20,27,muted,false,true);
            return;
        }
        if(card==Card.Azan){PrayerContent(now,556,h);return;}
        ForecastContent(now,556,h);
    }
    void ForecastContent(DateTime now,double w,double h){
        bool side=w/h>=3.45;
        bool list=!side && h>=455;
        double pad=side?26:22, split=side?Math.Min(w*.34,480):w;
        double edge=VerticalInset(h),usable=h-2*edge;
        double head=side?usable:Math.Min(170,usable*.41);
        string glyph;
        string condition=Condition(out glyph);
        string update=weather==null?"":(failed?"Last data  ":"As of  ")+observed.ToString("HH:mm");
        string detail=weather==null?"":"Feels like "+weather.apparent_temperature.ToString("0")+"°  ·  "+weather.relative_humidity_2m+"% humidity";
        double icon=Math.Min(side?75:90,head*.56);
        double valueWidth=side?split-2*pad-icon-8:Math.Min(200,head*1.45);
        var location=Label(cityName,pad,edge,side?split-2*pad:w*.46,head*.26,side?23:25,ink,true);
        if(location is MatrixGrid)((MatrixGrid)location).heading=true;
        var value=Label(weather==null?"—":weather.temperature_2m.ToString("0")+"°C",pad,edge+head*.26,valueWidth,head*(side?.45:.65),Math.Min(80,head*.55),ink,true);
        value.ToolTip=detail+"  "+update;
        double x=side?split-pad-icon:w-pad-icon;
        WeatherIcon(glyph,(int)x,(int)(edge+head*(side?.47:.5)-icon/2),(int)icon);
        double caption=side?pad:pad+valueWidth+8;
        double available=side?split-2*pad:x-caption-5;
        Label(condition,caption,edge+head*(side?.74:.13),available,head*(side?.24:.33),side?24:28,ink,true).ToolTip=detail+"  "+update;
        if(!side)Label(update,caption,edge+head*.50,available,head*.28,21,failed?gold:muted);
        else ((Viewbox)Label(update,split*.44,edge,split*.56-pad,head*.26,19,failed?gold:muted).Children[0]).HorizontalAlignment=HorizontalAlignment.Right;
        if(side)Rule((int)split,(int)edge,1,(int)usable);
        else Rule((int)pad,(int)(edge+head),(int)(w-pad*2),1);
        double left=side?split+14:12, top=side?edge:edge+head+6;
        double cell=(w-left-12)/7,row=(h-top-edge)/(list?7:1);
        for(int i=0;i<7;i++){
            var date=now.Date.AddDays(i);
            int j=days==null?-1:Array.IndexOf(days.time,DayKey(date));
            double cx=left+cell*(i+.5),y=top+(list?i*row:0);
            if(i==0)Put(new Border{Background=Paint(accent),Opacity=.095,Width=list?w-24:cell-4,Height=row,CornerRadius=new CornerRadius(14)},list?12:cx-cell/2+2,y);
            Label(i==0?"Today":date.ToString(list?"ddd d":"ddd"),list?26:cx-cell/2,y,list?145:cell,list?row:row*.24,side?21:24,i==0?accent:muted,true,!list);
            if(j<0){Label("—",list?360:cx-cell/2,list?y:y+row*.35,list?120:cell,list?row:row*.4,23,muted,false,true);continue;}
            string symbol;
            var summary=Describe(days.weather_code[j],true,out symbol);
            int size=(int)Math.Min(48,row*(list?.74:.29));
            WeatherIcon(symbol,(int)((list?225:cx)-size*.5),(int)(y+row*(list?.5:.38)-size*.5),size);
            face.Children[face.Children.Count-1].SetValue(ToolTipProperty,summary);
            Label(days.temperature_2m_max[j].ToString("0")+"°",list?300:cx-cell/2,list?y:y+row*.52,list?105:cell,list?row:row*.24,side?27:29,ink,true,true);
            Label(days.temperature_2m_min[j].ToString("0")+"°",list?423:cx-cell/2,list?y:y+row*.75,list?105:cell,list?row:row*.23,side?22:24,muted,false,true);
        }
    }
    static void CompactExtra(Card card,Canvas body){
        if(card>=Card.Hijri){FitFaith(card,body);return;}
        if(body.Width>=800){
            WideExtra(card,body);
            return;
        }
        CompactExtraContent(card,body);
        if(body.Width>556)ExpandColumns(body,card);
    }
    // Keep numeric readouts aligned even when names or device labels are long.
    static void MetricRows(Card card,Grid[] rows,Brush tint,double top,double space){
        double step=Math.Min(card==Card.Mixer?74:104,space/rows.Length);
        double start=top+(space-step*rows.Length)/2;
        for(int i=0;i<rows.Length;i++){
            var row=rows[i];double y=start+i*step;
            if(!(row.Tag is Metric)){
                TypeRow(row,24,y,508,step,24,TextAlignment.Left);
                continue;
            }
            var data=(Metric)row.Tag;
            var text=CardText(row);
            var color=data.warning?text.Foreground:tint;
            bool meter=data.level>=0 && step>=45;
            double strip=meter?Math.Min(15,step*.22):0;
            double size=Math.Min(step*.59,step>=70?32:26);
            Place(row,24,y,508,step);
            text.Text=data.name;text.TextAlignment=TextAlignment.Left;
            text.FontSize=size;
            double right=data.value==""?0:card==Card.Storage?400:card==Card.Processes?174:140;
            text.Margin=new Thickness(0,0,right,strip);
            var amount=new TextBlock{Text=data.value,HorizontalAlignment=HorizontalAlignment.Right,
                VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,
                MaxWidth=right,Margin=new Thickness(0,0,0,strip),Foreground=color,FontFamily=text.FontFamily,
                FontWeight=FontWeights.SemiBold,FontSize=card==Card.Storage?Math.Min(size,25):size};
            if(row is MatrixGrid && right>0){
                var readout=new MatrixGrid(amount){Width=right,HorizontalAlignment=HorizontalAlignment.Right};
                amount.TextAlignment=TextAlignment.Right;readout.Children.Add(amount);row.Children.Add(readout);
            }else row.Children.Add(amount);
            if(!meter)continue;
            double height=Math.Min(9,strip*.60);
            for(int j=0;j<2;j++){
                var bar=new Border{VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,strip*.34),
                    Height=height,Background=row is MatrixGrid?DotFill(color,height):color,Opacity=j==0?.16:1,CornerRadius=new CornerRadius(height/2)};
                if(j==1){
                    if(row is MatrixGrid){bar.Width=508*Limit(data.level/100,0,1);bar.HorizontalAlignment=HorizontalAlignment.Left;}
                    else bar.RenderTransform=new ScaleTransform(Limit(data.level/100,0,1),1);
                    bar.ToolTip=card==Card.Storage?data.level.ToString("0")+"% free":data.value;
                }
                row.Children.Add(bar);
            }
        }
    }
    static void Inset(Canvas owner,double x,double y,double width,double height,Brush brush,double opacity){
        var panel=new Border{Background=brush,Opacity=opacity,IsHitTestVisible=false,CornerRadius=new CornerRadius(15)};
        Place(panel,x,y,width,height);
        Panel.SetZIndex(panel,-1);
        owner.Children.Add(panel);
    }
    static void ShadeRow(Grid row,Brush color,double opacity,double radius=12){
        var background=new Border{CornerRadius=new CornerRadius(radius),Background=color,Opacity=opacity,IsHitTestVisible=false};
        Panel.SetZIndex(background,-1);row.Children.Add(background);
    }
    static void CompactExtraContent(Card card,Canvas body){
        double h=body.Height;
        var title=(Grid)body.Children[0];
        var content=body.Children.Cast<FrameworkElement>().Skip(1).ToArray();
        var footer=content.OfType<Button>().Where(b=>b.Tag==FooterAction).ToArray();
        double head=Limit(.15*h,44,48),pad=VerticalInset(h);
        double top=head+pad+9,bottom=h-pad,space=bottom-top;
        if(card==Card.Agenda){CompactAgenda(body,content,title);return;}
        if(card==Card.Games){CompactGame(body,content,title);return;}
        var actions=card==Card.Clips?content.OfType<Button>().ToArray():footer;
        ActionHeader(title,actions,556,pad,head,26);
        var rows=content.OfType<Grid>().ToArray();
        var hue=HeaderTone(title);
        if(rows.Any(g=>g.Tag is Metric)){
            MetricRows(card,rows,hue,top,space);return;
        }
        if(card==Card.Kanban && rows.Length==3){
            var counts=(int[])rows[1].Tag;
            double band=Math.Min(102,space*.51),line=Math.Min(64,space-band-6);
            double y=top+(space-band-line-6)/2;
            TypeRow(rows[0],24,y,508,line,36,TextAlignment.Left);
            rows[2].Visibility=Visibility.Collapsed;
            Place(rows[1],24,y+line+6,508,band);
            CardText(rows[1]).Visibility=Visibility.Collapsed;
            var lanesGrid=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
            rows[1].Children.Add(lanesGrid);
            for(int i=0;i<3;i++){
                var color=i==0?CardText(rows[2]).Foreground:i==1?hue:CardText(rows[1]).Foreground;
                var lane=new Grid{Margin=new Thickness(i==0?0:5,0,i==2?0:5,0)};
                ShadeRow(lane,color,.12);
                lane.Children.Add(new TextBlock{Text=lanes[i]+"  "+counts[i],FontFamily=CardText(rows[0]).FontFamily,FontSize=23,
                    FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center,
                    VerticalAlignment=VerticalAlignment.Center,Foreground=color});
                lanesGrid.Children.Add(lane);
            }
            return;
        }
        if(card==Card.Countdown && rows.Length==3 && rows[1].Tag is TimeSpan){
            var remaining=(TimeSpan)rows[1].Tag;
            if(remaining.TotalSeconds>0){
                double room=h-pad-top,caption=Math.Min(50,room*.24);
                TypeRow(rows[0],24,top,508,caption,34,TextAlignment.Left);
                TypeRow(rows[2],24,h-pad-caption*.78,508,caption*.78,22,TextAlignment.Left);
                double height=Math.Min(180,room-2*caption);
                double y=top+caption+(room-1.78*caption-height)/2;
                bool days=remaining.TotalDays>=1;
                var numbers=days?new[]{remaining.Days,remaining.Hours,remaining.Minutes}:new[]{remaining.Hours,remaining.Minutes,remaining.Seconds};
                var units=days?new[]{"day","hour","min"}:new[]{"hour","min","sec"};
                var clock=rows[1];
                Place(clock,24,y,508,height);
                var original=CardText(clock);
                original.Visibility=Visibility.Collapsed;
                var strip=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
                clock.Children.Add(strip);
                for(int i=0;i<3;i++){
                    var cell=new Grid();
                    cell.Children.Add(new Border{Background=original.Foreground,Opacity=.095,CornerRadius=new CornerRadius(14)});
                    var digit=new TextBlock{Text=numbers[i].ToString(i==0?"0":"00"),FontFamily=original.FontFamily,FontWeight=FontWeights.SemiBold,FontSize=Math.Min(68,height*.48),Foreground=CardText(rows[0]).Foreground};
                    var number=new Viewbox{Child=digit,StretchDirection=StretchDirection.DownOnly};
                    Grid digits=clock is MatrixGrid?(Grid)new MatrixGrid(digit,true):new Grid();
                    digits.Margin=new Thickness(6,0,6,height*.28);digits.Children.Add(number);cell.Children.Add(digits);
                    cell.Children.Add(new TextBlock{Text=units[i]+(numbers[i]!=1 && (units[i]=="day" || units[i]=="hour")?"s":""),FontFamily=original.FontFamily,Foreground=CardText(rows[2]).Foreground,FontSize=Math.Min(24,height*.24),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,height*.06)});
                    cell.Margin=new Thickness(i==0?0:6,0,i==2?0:6,0);
                    strip.Children.Add(cell);
                }
                return;
            }
        }
        if(card==Card.Network){
            NetworkRows(rows,20,top,516,space);
            return;
        }
        if(card==Card.MediaPlayer || card==Card.Search || card==Card.Calculator){
            double band=Math.Min(185,space),y=top+(space-band)/2;
            double art=card==Card.MediaPlayer?Math.Min(148,band*.8):0;
            double left=art>0?art+42:24;
            if(art>0){
                Inset(body,24,y+(band-art)/2,art,art,hue,.15);
                var note=new TextBlock{Text="♫",Foreground=hue,FontFamily=widgetFont,FontSize=art*.54,TextAlignment=TextAlignment.Center};
                Place(note,24,y+band/2-art*.39,art,art*.78);body.Children.Add(note);
            }
            for(int i=0;i<rows.Length;i++){
                double rowHeight=band*(i==0?.4:.3);
                TypeRow(rows[i],left,y,532-left,rowHeight,i==0?40:i==1?27:24,TextAlignment.Left);
                y+=rowHeight;
            }
            return;
        }
        if(card>=Card.GoogleCalendar && rows.Length>=2){
            double band=Math.Min(space,rows.Length==2?138:175),y=top+(space-band)/2;
            double more=Math.Min(46,band*.29);
            double primary=band-more*(rows.Length-1);
            Inset(body,24,y+5,6,band-10,hue,.85);
            for(int i=0;i<rows.Length;i++){
                var label=CardText(rows[i]);
                double line=i==0?primary:more;
                if(i==0 && primary>85)label.TextWrapping=TextWrapping.Wrap;
                TypeRow(rows[i],48,y,484,line,i==0?39:i==1?28:24,TextAlignment.Left);
                y+=line;
            }
            return;
        }
        var inline=content.OfType<Button>().Where(b=>b.Tag!=FooterAction).ToArray();
        if(card==Card.Spectrum || card==Card.Garden || card==Card.Sky){
            // Scale each illustration as one object, including the live spectrum bars.
            var art=content.Where(e=>e is Border || (card==Card.Garden && e is Grid && Canvas.GetLeft(e)<100 && e.Width<100)).ToArray();
            var layer=new Canvas{Width=556,Height=332,IsHitTestVisible=false};
            foreach(var e in art){body.Children.Remove(e);layer.Children.Add(e);}
            double sx=1,sy=1,dx=0,dy=0;
            if(card==Card.Spectrum){
                if(Equals(CardText(rows[0]).Tag,true)){
                    dy=top+space*.37-222;
                    TypeRow(rows[0],24,top+space*.43,508,space*.32,28);
                }else{
                    sy=(space-36)/126;dy=top-96*sy;
                    TypeRow(rows[0],24,bottom-36,508,36,24,TextAlignment.Left);
                }
            }else{
                bool sky=card==Card.Sky;
                double area=footer.Length>0?space:space*.77;
                sx=sy=Math.Min(1.14,area/(sky?126:188));
                dx=100-(sky?93:108)*sx;
                dy=top+area/2-(sky?164:163)*sy;
                var labels=rows.Where(r=>!art.Contains(r)).ToArray();
                int labelCount=sky && footer.Length==0?3:2;
                for(int i=0;i<labelCount;i++)
                    TypeRow(labels[i],202,top+area*i/labelCount,330,area/labelCount,i==0?34:25,TextAlignment.Left);
                if(labels.Length>labelCount)TypeRow(labels[labelCount],10,top+area,536,space-area,26);
            }
            layer.RenderTransform=new MatrixTransform(sx,0,0,sy,dx,dy);
            Canvas.SetLeft(layer,0);Canvas.SetTop(layer,0);body.Children.Add(layer);
            return;
        }
        if((card==Card.Work||card==Card.Breaks||card==Card.Meeting) && rows.Length==3){
            double total=Math.Min(238,space),y=top+(space-total)/2;
            TypeRow(rows[0],24,y,508,total*.29,30,TextAlignment.Left);
            TypeRow(rows[1],22,y+total*.29,512,total*.45,65,TextAlignment.Left);
            CardText(rows[1]).FontWeight=FontWeights.SemiBold;
            TypeRow(rows[2],24,y+total*.74,508,total*.26,24,TextAlignment.Left);
            return;
        }
        if(card==Card.SystemStats){
            SystemRows(rows,20,top,516,space);
            return;
        }
        if(card==Card.World){
            double row=space/3;
            foreach(var grid in rows){
                double x=Canvas.GetLeft(grid);
                int n=(int)((Canvas.GetTop(grid)-80)/54);
                if(grid.Width>400)TypeRow(grid,14,top+n*row,528,row,27);
                else if(x<200)TypeRow(grid,24,top+n*row,185,row,28,TextAlignment.Left);
                else if(x<370)TypeRow(grid,210,top+n*row,172,row,31);
                else TypeRow(grid,384,top+n*row,148,row,24,TextAlignment.Right);
            }
            return;
        }
        if(card==Card.Photos || card==Card.Memories){
            bool both=card==Card.Memories;
            foreach(var photo in content.OfType<Border>())Place(photo,14,top,both?182:528,space);
            foreach(var grid in rows){
                bool right=Canvas.GetLeft(grid)>200;
                TypeRow(grid,right?216:24,top,right?316:both?172:508,space,right?26:28,right?TextAlignment.Left:TextAlignment.Center);
                if(!right)ShadeRow(grid,hue,.075);
            }
            return;
        }
        if(card==Card.Launcher && inline.Length>0){
            double step=Math.Min(78,space/inline.Length);
            double start=top+(space-step*inline.Length)/2;
            for(int i=0;i<inline.Length;i++)FitButton(inline[i],24,start+step*i,508,step-5,27);
            return;
        }
        var graphics=content.OfType<Border>().ToArray();
        if(card==Card.Health){
            if(Equals(CardText(rows[1]).Tag,true)){
                double y=top+space/2;
                foreach(var b in graphics)b.Visibility=Visibility.Collapsed;
                TypeRow(rows[0],24,y-60,508,60,34,TextAlignment.Left);
                TypeRow(rows[1],24,y,508,50,24,TextAlignment.Left);
                return;
            }
            TypeRow(rows[0],24,top,508,space*.25,34,TextAlignment.Left);
            foreach(var bar in graphics){
                double bh=bar.Height/80*space*.45;
                Place(bar,Canvas.GetLeft(bar),top+space*.72-bh,bar.Width,bh);
            }
            TypeRow(rows[1],24,top+space*.74,508,space*.25,24,TextAlignment.Left);
            return;
        }
        if((card==Card.Hourly||card==Card.AirQuality)&&graphics.Length>0){ForecastLayout(rows,graphics,24,top,508,space);return;}
        if(card==Card.Habits && rows.Length>2){
            for(int i=0;i<7;i++){
                var day=rows[2+i];
                double height=Math.Min(space*.29,58);
                TypeRow(day,24+i*73,top+space*.8-height/2,68,height,23);
                ShadeRow(day,i==6?hue:CardText(day).Foreground,i==6?.19:.075);
            }
            foreach(var mark in graphics){
                int n=(int)Math.Round((Canvas.GetLeft(mark)-39)/71);
                Place(mark,36+n*73,top+space*.95,44,4);
            }
            space*=.65;
        }else if(card==Card.GitHub && graphics.Length>0){
            TypeRow(rows[0],24,top,508,space*.33,32,TextAlignment.Left);
            for(int j=0;j<graphics.Length;j++)Place(graphics[j],24+j*18.25,top+space*.40,15,Math.Min(32,space*.18));
            TypeRow(rows[1],24,top+space*.62,296,space*.36,22,TextAlignment.Left);
            TypeRow(rows[2],324,top+space*.62,208,space*.36,22,TextAlignment.Right);
            return;
        }else if(graphics.Length>0){
            foreach(var bar in graphics)Place(bar,Canvas.GetLeft(bar),top+space*.86,bar.Width,Math.Min(14,space*.09));
            space*=.8;
        }
        // Text-heavy cards use the available lines rather than fixed vertical offsets.
        bool story=rows.Length==3 && CardText(rows[0]).TextWrapping==TextWrapping.Wrap;
        if(story && card==Card.Currency){
            var amount=CardText(rows[0]);
            amount.TextWrapping=TextWrapping.NoWrap;
            string detail=CardText(rows[1]).Text;
            string[] parts=detail.Split('·');
            string source=CardText(rows[2]).Text;
            if(parts.Length>1 && source.Contains("·")){
                CardText(rows[1]).Text=parts[0].Trim()+"  =";
                CardText(rows[2]).Text=parts[1].Trim()+"  ·  "+source.Substring(0,source.LastIndexOf('·')).Trim();
                CardText(rows[2]).ToolTip=source;
            }else CardText(rows[1]).Text=detail+"  =";
            double unit=Math.Min(42,space*.26),value=Math.Min(88,space-2*unit);
            double y=top+(space-value-2*unit)*.5;
            TypeRow(rows[1],25,y,506,unit,26,TextAlignment.Left);
            TypeRow(rows[0],23,y+unit,510,value,62,TextAlignment.Left);
            TypeRow(rows[2],25,y+unit+value,506,unit,22,TextAlignment.Left);
            return;
        }
        if(story && (card==Card.Sports || card==Card.Cricket)){
            double group=Math.Min(185,space),y=top+(space-group)/2;
            TypeRow(rows[0],24,y,508,group*.47,40);
            ShadeRow(rows[0],hue,.09);
            TypeRow(rows[1],24,y+group*.49,508,group*.265,25);
            TypeRow(rows[2],24,y+group*.755,508,group*.245,22);
            return;
        }
        if(story){
            if(space<150 || card==Card.News){
                double info=Limit(space*.33,32,44),article=Math.Min(174,space-info);
                top+=(space-article-info)/2;
                TypeRow(rows[0],24,top,508,article,Math.Min(article*.36,32),TextAlignment.Left);
                var headline=CardText(rows[0]);
                headline.Measure(new Size(508,double.PositiveInfinity));
                if(headline.DesiredSize.Height>article)headline.FontSize=Math.Max(21,headline.FontSize*.88);
                TypeRow(rows[1],24,top+article,220,info,22,TextAlignment.Left);
                TypeRow(rows[2],250,top+article,282,info,22,TextAlignment.Right);
                return;
            }
            double summary=Limit(space*.22,30,44);
            double offset=Math.Max(0,(space-2*summary-108)/2);
            top+=offset;space-=2*offset;
            double storyHeight=space-2*summary;
            // Reserve two readable lines for a headline in a shallow slot.
            TypeRow(rows[0],24,top,508,storyHeight,Limit(storyHeight*.36,22,35),TextAlignment.Left);
            TypeRow(rows[1],24,top+storyHeight,508,summary,27,TextAlignment.Left);
            TypeRow(rows[2],24,top+storyHeight+summary,508,summary,24,TextAlignment.Left);
            return;
        }
        int count=card==Card.Habits?Math.Min(2,rows.Length):rows.Length;
        if(count==0)return;
        // Keep related labels together when a square card has spare vertical space.
        double stepHeight=count==1?space:Math.Min(space/count,count==2?74:60);
        double groupTop=top+(space-count*stepHeight)/2;
        for(int i=0;i<count;i++){
            var text=CardText(rows[i]);
            double size=text.FontSize>=33?43:i==0?35:i==1?26:23;
            if(count==1)size=card==Card.Notes?31:34;
            if(space/count>72 && count>1)size+=i==0?7:2;
            if(stepHeight>=68 && count==2 && card!=Card.Clips)text.TextWrapping=TextWrapping.Wrap;
            TypeRow(rows[i],25,groupTop+i*stepHeight,506,stepHeight,size,TextAlignment.Left);
        }
    }
    static void CompactAgenda(Canvas body,FrameworkElement[] content,Grid title){
        double h=body.Height;
        title.Visibility=Visibility.Collapsed;
        var month=(Grid)content[0];
        var appointments=content.OfType<Grid>().Where(g=>Canvas.GetLeft(g)>260).ToArray();
        var actions=content.OfType<Button>().ToArray();
        bool empty=appointments.Length==1,wide=body.Width>=800;
        bool split=wide || (!empty && h<422) || h<314;
        double width=wide?body.Width:556;
        double inset=18, gridWidth=split?(wide?width*.49:284):width-2*inset;
        double head=Limit(h*.145,36,60);
        double margin=VerticalInset(h);
        double gridBottom=split?h-margin:empty?h-margin-46:h*.65;
        var dates=content.Where(e=>e!=month && !(e is Button) && Canvas.GetLeft(e)<=260).ToArray();
        int weeks=1+(int)((dates.Max(e=>Canvas.GetTop(e))-134)/20);
        double line=(gridBottom-head-margin-4)/(weeks+1),cell=gridWidth/7;
        TypeRow(month,inset+5,margin,width-2*inset-200,head,Math.Min(32,head*.66),TextAlignment.Left);
        double size=Math.Min(48,head);
        Toolbar(actions,width-inset,margin,size,CardText(month).Foreground);
        foreach(var e in dates){
            int col=(int)((Canvas.GetLeft(e)-28)/32);
            int row=Canvas.GetTop(e)<130?0:1+(int)((Canvas.GetTop(e)-134)/20);
            double x=inset+col*cell,y=head+margin+4+row*line;
            if(e is Grid)TypeRow((Grid)e,x,y,cell,line,Math.Min(row==0?21:27,line*.73));
            else{
                double diameter=Math.Min(46,Math.Min(cell,line)-1);
                Place(e,x+(cell-diameter)/2,y+(line-diameter)/2,diameter,diameter);
                ((Border)e).CornerRadius=new CornerRadius(diameter/2);
            }
        }
        double left=split?inset+gridWidth+14:inset+6;
        double start=split?head+margin+4:gridBottom+5,area=h-start-margin;
        double available=width-left-inset;
        if(empty){TypeRow(appointments[0],left,start,available,area,23);return;}
        int entries=appointments.Length/2;
        double rowHeight=area/entries;
        for(int i=0;i<entries;i++){
            var when=appointments[2*i];var what=appointments[2*i+1];
            double y=start+i*rowHeight;
            if(split && rowHeight>=65 && !wide){
                TypeRow(when,left,y,available,rowHeight*.47,21,TextAlignment.Left);
                TypeRow(what,left,y+rowHeight*.47,available,rowHeight*.53,25,TextAlignment.Left);
            }else{
                double stamp=Math.Min(210,available*.42);
                if(stamp<148){
                    var label=CardText(when);
                    label.ToolTip=CardText(what).ToolTip=label.Text+"  "+CardText(what).Text;
                    label.Text=label.Text.Split('·').Last().Trim();
                    stamp=70;
                }
                TypeRow(when,left,y,stamp,rowHeight,22,TextAlignment.Left);
                TypeRow(what,left+stamp+6,y,available-stamp-6,rowHeight,25,TextAlignment.Left);
            }
        }
    }
    static void CompactGame(Canvas body,FrameworkElement[] content,Grid title){
        double h=body.Height;
        bool tall=h>412;
        double edge=VerticalInset(h),room=h-2*edge;
        double side=Math.Min(tall?344:270,room-(tall?102:0));
        double left=tall?(556-side)/2:18,top=tall?edge+50:(h-side)/2;
        double x=tall?18:left+side+20,w=556-x-18;
        title.Visibility=Visibility.Collapsed;
        foreach(var e in content){
            double oldX=Canvas.GetLeft(e),oldY=Canvas.GetTop(e);
            if(oldX<270){
                double scale=side/218;
                double px=left+(oldX-28)*scale,py=top+(oldY-87)*scale;
                if(e is Button)FitButton((Button)e,px,py,e.Width*scale,e.Height*scale,31*scale);
                else TypeRow((Grid)e,px,py,e.Width*scale,e.Height*scale,31*scale);
            }else if(e is Button){
                int n=oldY<250?0:1;
                IconButton((Button)e,x+w/2-49+n*54,h-edge-44,44,HeaderTone(title));
            }else if(oldY<120)TypeRow((Grid)e,x,edge,w,46,30);
            else if(tall){
                double space=room-side-102;
                if(space<35)e.Visibility=Visibility.Collapsed;
                else TypeRow((Grid)e,x,top+side,w,space,24);
            }else TypeRow((Grid)e,x,edge+46,w,room-96,23);
        }
    }
}
