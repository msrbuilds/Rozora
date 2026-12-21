using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class Clock {
    // Layout in a 556-unit column. The outer dashboard owns the final uniform scale.
    static readonly object FooterAction=new object();
    double DisplayScale {get{return Width>0?Width/2520:2.0/3;}}
    bool FitCompact(Card card,Canvas widget,double width,double height){
        double aspect=width/height;
        if(aspect>556.0/224)return WideCard(card,widget,aspect);
        if(card==Card.Focus)return false;
        bool small=width*DisplayScale<540 || height*DisplayScale<245;
        if(!small && card<=Card.Azan && aspect>=1.4 && aspect<=2.15)return false;
        if(!small && (card==Card.Clock || card==Card.Weather))return false;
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
        text.FontSize=Math.Min(font,height*.72);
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
    static void Actions(Button[] buttons,double bottom,double height,double font){
        if(buttons.Length==0)return;
        ActionStrip(buttons,24,508,bottom-height,height,font,true);
    }
    static void CompactOriginal(Card card,Canvas widget){
        double h=widget.Height;
        var rows=widget.Children.OfType<Grid>().ToArray();
        var buttons=widget.Children.OfType<Button>().ToArray();
        var shapes=widget.Children.OfType<Border>().ToArray();
        double header=Limit(h*.19,44,68);
        TypeRow(rows[0],22,8,316,header-4,30,TextAlignment.Left);
        TypeRow(rows[1],342,8,192,header-4,21,TextAlignment.Right);
        double top=header+7,foot=Limit(h*.17,40,60);
        double space=h-top-foot-8;
        if(card==Card.Spotify){
            double art=Math.Min(158,space-38);
            double y=top+(space-art)/2-4;
            foreach(var shape in shapes)Place(shape,20,y,art,art);
            TypeRow(rows[2],20,y,art,art,art*.53);
            if(shapes.Length>1)rows[2].Visibility=Visibility.Collapsed;
            double x=art+34;
            double line=Math.Min(68,space*.46);
            TypeRow(rows[3],x,top+space/2-line-4,538-x,line,37,TextAlignment.Left);
            TypeRow(rows[4],x,top+space/2-4,538-x,line,29,TextAlignment.Left);
            double size=Limit(foot,44,60);
            for(int i=0;i<3;i++)FitButton(buttons[i],22+i*87,h-size-12,74,size,30);
            FitButton(buttons[3],289,h-size-12,245,size,28);
        }else if(card==Card.Activity){
            double mid=top+(h-top)*.48;
            for(int i=0;i<2;i++){
                TypeRow(rows[i+2],14+i*264,top,264,(mid-top)*.58,50);
                TypeRow(rows[i+4],14+i*264,top+(mid-top)*.58,264,(mid-top)*.42,27);
            }
            Place(shapes[0],18,mid+4,520,1);
            TypeRow(rows[6],12,mid+6,532,(h-mid-10)*.52,23);
            TypeRow(rows[7],12,mid+6+(h-mid-10)*.52,532,(h-mid-10)*.42,23);
        }else if(card==Card.Day){
            TypeRow(rows[2],16,top,210,space*.75,58);
            TypeRow(rows[3],227,top,313,space*.75,32);
            foreach(var bar in shapes)Place(bar,18,top+space*.82,bar.Width*520/492,13);
            TypeRow(rows[4],16,h-foot-6,524,foot,27);
        }else if(card==Card.Outlook){
            var links=buttons.Where(b=>Canvas.GetTop(b)<380).ToArray();
            rows[2].Visibility=Visibility.Collapsed;
            rows[0].ToolTip=CardText(rows[2]).Text;
            double area=space-12;
            if(links.Length==0){
                TypeRow(rows[3],14,top,528,area*.56,30);
                TypeRow(rows[4],14,top+area*.56,528,area*.44,24);
            }else{
                double row=area/links.Length;
                for(int i=0;i<links.Length;i++){
                    double y=top+i*row;
                    var sender=rows[3+2*i];var subject=rows[4+2*i];
                    if(row<60){
                        TypeRow(sender,15,y,156,row,24,TextAlignment.Left);
                        TypeRow(subject,180,y,302,row,24,TextAlignment.Left);
                    }else{
                        TypeRow(sender,18,y,460,row*.47,25,TextAlignment.Left);
                        TypeRow(subject,18,y+row*.47,460,row*.5,26,TextAlignment.Left);
                    }
                    FitButton(links[i],490,y+(row-Math.Min(row-3,46))/2,48,Math.Min(row-3,46),25);
                }
            }
            Actions(buttons.Skip(links.Length).ToArray(),h-10,foot,26);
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
                }else TypeRow(grid,right?261:18,y,right?277:243,rowHeight*.74,right?24:26,right?TextAlignment.Right:TextAlignment.Left);
            }
            foreach(var bar in shapes){
                double y=top+(Canvas.GetTop(bar)>=180?rowHeight:0);
                Place(bar,18,y+rowHeight*(stacked?.82:.76),bar.Width*520/492,Limit(rowHeight*.16,8,13));
            }
            TypeRow(rows.Last(),18,h-foot-6,322,foot,25,TextAlignment.Left);
            FitButton(buttons[0],347,h-foot-6,191,foot,26);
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
            var city=Label(cityHeading,12,3,532,h*.21,Math.Min(34,h*.16),accent,true,true);
            city.Cursor=Cursors.Hand;city.MouseLeftButtonUp+=(s,e)=>LocationDialog();
            var time=now.ToString(opt.military?"HH:mm":"h:mm",CultureInfo.InvariantCulture);
            var digits=CardText(Label(time,10,h*.19,536,h*.58,Math.Min(172,h*.49),ink,true,true));
            if(!opt.military)digits.Inlines.Add(new System.Windows.Documents.Run("  "+now.ToString("tt",CultureInfo.InvariantCulture)){
                Foreground=Paint(accent),FontSize=Limit(h*.19,24,40)
            });
            Label(now.ToString("dddd, d MMMM yyyy",CultureInfo.InvariantCulture),10,h*.74,536,h*.24,32,ink,false,true);
            return;
        }
        if(card==Card.Azan){PrayerContent(now,556,h);return;}
        string glyph;
        var condition=Condition(out glyph);
        int header=Math.Min(76,h/4);
        int icon=Math.Min(48,header-6);
        WeatherIcon(glyph,16,(header-icon)/2,icon);
        string temp=weather==null?"":weather.temperature_2m.ToString("0")+"°C  ";
        var label=Label(temp+condition,25+icon,0,342,header,31,ink,true);
        if(weather!=null)label.ToolTip="Feels like "+weather.apparent_temperature.ToString("0")+"°C  ·  Humidity "+weather.relative_humidity_2m+"%";
        Label(weather==null?cityName:(failed?"Last ":"As of ")+observed.ToString("HH:mm"),405,0,139,header,22,muted,false,true);
        Rule(14,header,528,1);
        bool stacked=h>=358;
        double row=(h-header-6)/(stacked?7.0:1);
        for(int i=0;i<7;i++){
            var d=now.Date.AddDays(i);
            int j=days==null?-1:Array.IndexOf(days.time,DayKey(d));
            int x=stacked?20:5+i*78;
            double y=header+3+(stacked?row*i:0);
            Label(i==0?"Today":d.ToString(stacked?"ddd d":"ddd"),x,y,stacked?140:78,stacked?row:row*.23,stacked?29:24,i==0?accent:ink,true,!stacked);
            if(j<0){Label("—",stacked?350:x,stacked?y:y+row*.35,78,stacked?row:row*.4,26,muted,false,true);continue;}
            string symbol;
            var summary=Describe(days.weather_code[j],true,out symbol);
            int side=(int)Math.Min(48,row*(stacked?.77:.29));
            WeatherIcon(symbol,stacked?217:x+(78-side)/2,(int)(stacked?y+(row-side)/2:y+row*.22),side);
            face.Children[face.Children.Count-1].SetValue(ToolTipProperty,summary);
            Label(days.temperature_2m_max[j].ToString("0")+"°",stacked?310:x,stacked?y:y+row*.52,stacked?100:78,stacked?row:row*.24,30,ink,true,true);
            Label(days.temperature_2m_min[j].ToString("0")+"°",stacked?430:x,stacked?y:y+row*.76,stacked?100:78,stacked?row:row*.23,27,muted,false,true);
        }
    }
    static void CompactExtra(Card card,Canvas body){
        if(body.Width>=800){
            WideExtra(card,body);
            return;
        }
        CompactExtraContent(card,body);
        if(body.Width>556)ExpandColumns(body,card);
    }
    static void CompactExtraContent(Card card,Canvas body){
        double h=body.Height;
        var title=(Grid)body.Children[0];
        var content=body.Children.Cast<FrameworkElement>().Skip(1).ToArray();
        var footer=content.OfType<Button>().Where(b=>b.Tag==FooterAction).ToArray();
        double head=Limit(.16*h,38,52),button=Limit(h*.17,40,56);
        double pad=Limit(.05*h,10,20);
        double top=head+pad+5,bottom=h-(footer.Length>0?button+pad+6:pad);
        double space=bottom-top;
        TypeRow(title,24,pad,508,head,29,TextAlignment.Left);
        if(card==Card.Agenda){CompactAgenda(body,content,title,footer);return;}
        if(card==Card.Games){CompactGame(body,content,title);return;}
        Actions(footer,h-pad,button,Limit(button*.55,23,26));
        var rows=content.OfType<Grid>().ToArray();
        if(card==Card.Network){NetworkRows(rows,20,top,516,space);return;}
        var inline=content.OfType<Button>().Where(b=>b.Tag!=FooterAction).ToArray();
        if(card==Card.Spectrum || card==Card.Garden || card==Card.Sky){
            // Scale each illustration as one object, including the live spectrum bars.
            var art=content.Where(e=>e is Border || (card==Card.Garden && e is Grid && Canvas.GetLeft(e)<100 && e.Width<100)).ToArray();
            var layer=new Canvas{Width=556,Height=332,IsHitTestVisible=false};
            foreach(var e in art){body.Children.Remove(e);layer.Children.Add(e);}
            double sx=1,sy=1,dx=0,dy=0;
            if(card==Card.Spectrum){
                sy=(space-36)/126;dy=top-96*sy;
                TypeRow(rows[0],12,bottom-36,532,36,25);
            }else{
                bool sky=card==Card.Sky;
                double area=footer.Length>0?space:space*.77;
                sx=sy=Math.Min(1.14,area/(sky?126:188));
                dx=100-(sky?93:108)*sx;
                dy=top+area/2-(sky?164:163)*sy;
                var labels=rows.Where(r=>!art.Contains(r)).ToArray();
                int labelCount=sky && footer.Length==0?3:2;
                for(int i=0;i<labelCount;i++)
                    TypeRow(labels[i],192,top+area*i/labelCount,352,area/labelCount,i==0?34:26);
                if(labels.Length>labelCount)TypeRow(labels[labelCount],10,top+area,536,space-area,26);
            }
            layer.RenderTransform=new MatrixTransform(sx,0,0,sy,dx,dy);
            Canvas.SetLeft(layer,0);Canvas.SetTop(layer,0);body.Children.Add(layer);
            return;
        }
        if(card==Card.World || card==Card.SystemStats){
            bool world=card==Card.World;
            bool footnote=!world&&h>=275;
            double row=(space-(footnote?38:0))/3;
            foreach(var grid in rows){
                double x=Canvas.GetLeft(grid),y=Canvas.GetTop(grid);
                if(!world && y>270){
                    if(footnote)TypeRow(grid,10,bottom-38,536,38,25);
                    else {title.ToolTip=CardText(grid).Text;grid.Visibility=Visibility.Collapsed;}
                    continue;
                }
                int n=(int)((y-80)/(world?54:68));
                if(grid.Width>400)TypeRow(grid,14,top+n*row,528,row,27);
                else if(world){
                    if(x<200)TypeRow(grid,16,top+n*row,196,row,29,TextAlignment.Left);
                    else if(x<370)TypeRow(grid,214,top+n*row,168,row,29);
                    else TypeRow(grid,384,top+n*row,156,row,24,TextAlignment.Right);
                }else if(x<90)TypeRow(grid,14,top+n*row,70,row,26);
                else if(x<180)TypeRow(grid,86,top+n*row,88,row,29);
                else TypeRow(grid,178,top+n*row,150,row,26);
            }
            foreach(var bar in content.OfType<Border>()){
                double end=Canvas.GetTop(bar)+bar.Height;
                int n=(int)Math.Round((end-140)/68);
                double height=bar.Height/48*row*.7;
                Place(bar,Canvas.GetLeft(bar),top+row*(n+.85)-height,bar.Width,height);
            }
            return;
        }
        if(card==Card.Photos || card==Card.Memories){
            bool both=card==Card.Memories;
            foreach(var photo in content.OfType<Border>())Place(photo,14,top,both?182:528,space);
            foreach(var grid in rows){
                bool right=Canvas.GetLeft(grid)>200;
                TypeRow(grid,right?207:14,top,right?335:both?182:528,space,right?26:28);
            }
            return;
        }
        if(card==Card.Launcher && inline.Length>0){
            double step=Math.Min(78,space/inline.Length);
            double start=top+(space-step*inline.Length)/2;
            for(int i=0;i<inline.Length;i++)FitButton(inline[i],24,start+step*i,508,step-5,27);
            return;
        }
        if(card==Card.Clips){
            double bh=Math.Min(button,space*.34);
            Actions(inline,bottom,bh,26);
            space-=bh+4;bottom=top+space;
        }
        var graphics=content.OfType<Border>().ToArray();
        if(card==Card.Health){
            TypeRow(rows[0],14,top,528,space*.25,31);
            foreach(var bar in graphics){
                double bh=bar.Height/80*space*.45;
                Place(bar,Canvas.GetLeft(bar),top+space*.72-bh,bar.Width,bh);
            }
            TypeRow(rows[1],10,top+space*.74,536,space*.25,25);
            return;
        }
        if((card==Card.Hourly||card==Card.AirQuality)&&graphics.Length>0){ForecastLayout(rows,graphics,14,top,528,space);return;}
        if(card==Card.Habits && rows.Length>2){
            for(int i=0;i<7;i++)TypeRow(rows[2+i],12+i*76,top+space*.66,76,space*.29,25);
            foreach(var mark in graphics){
                int n=(int)Math.Round((Canvas.GetLeft(mark)-39)/71);
                Place(mark,27+n*76,top+space*.95,46,4);
            }
            space*=.65;
        }else if(card==Card.GitHub && graphics.Length>0){
            TypeRow(rows[0],12,top,532,space*.33,30);
            foreach(var mark in graphics)Place(mark,Canvas.GetLeft(mark)+10,top+space*.35,mark.Width,space*.15);
            TypeRow(rows[1],12,top+space*.51,532,space*.24,24);
            TypeRow(rows[2],12,top+space*.75,532,space*.25,23);
            return;
        }else if(graphics.Length>0){
            foreach(var bar in graphics)Place(bar,Canvas.GetLeft(bar),top+space*.86,bar.Width,Math.Min(14,space*.09));
            space*=.8;
        }
        // Text-heavy cards use the available lines rather than fixed vertical offsets.
        bool story=rows.Length==3 && CardText(rows[0]).TextWrapping==TextWrapping.Wrap;
        if(story){
            if(space<150){
                double info=Limit(space*.33,32,44),article=space-info;
                TypeRow(rows[0],24,top,508,article,Math.Min(article*.36,32),TextAlignment.Left);
                TypeRow(rows[1],24,top+article,220,info,22,TextAlignment.Left);
                TypeRow(rows[2],250,top+article,282,info,22,TextAlignment.Right);
                return;
            }
            double summary=Limit(space*.22,30,70);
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
        double stepHeight=count==1?space:Math.Min(space/count,96);
        double groupTop=top+(space-count*stepHeight)/2;
        for(int i=0;i<count;i++){
            var text=CardText(rows[i]);
            double size=text.FontSize>=33?43:i==0?35:i==1?26:23;
            if(count==1)size=card==Card.Notes?30:34;
            if(stepHeight>92 && count>1)size+=i==0?6:4;
            if(stepHeight>=80 && (count==2 || card==Card.Meeting || card==Card.Countdown))text.TextWrapping=TextWrapping.Wrap;
            TypeRow(rows[i],25,groupTop+i*stepHeight,506,stepHeight,size,TextAlignment.Left);
        }
    }
    static void CompactAgenda(Canvas body,FrameworkElement[] content,Grid title,Button[] buttons){
        double h=body.Height;
        bool tall=h>=420;
        var month=(Grid)content[0];
        title.Visibility=Visibility.Collapsed;
        bool wide=body.Width>=800;
        double w=tall?516:wide?Math.Min(body.Width*.43,570)-28:268,x=tall?20:wide?14:12;
        double gridHeight=tall?h*.59:h-10;
        double line=(gridHeight-42)/7;
        TypeRow(month,x,4,w,40,28);
        var appointments=content.OfType<Grid>().Where(g=>g!=month && Canvas.GetLeft(g)>260).ToArray();
        foreach(var e in content){
            if(e==month || e is Button || Canvas.GetLeft(e)>260)continue;
            int col=(int)((Canvas.GetLeft(e)-28)/32);
            int row=Canvas.GetTop(e)<130?0:1+(int)((Canvas.GetTop(e)-134)/20);
            double left=x+col*w/7,y=46+row*line;
            if(e is Grid)TypeRow((Grid)e,left,y,w/7,line,Math.Min(26,line*.82));
            else Place(e,left,y,w/7,line);
        }
        if(wide){
            double side=w+28,width=body.Width-side-24;
            ActionStrip(buttons,side+8,width-8,158,50,26);
            if(appointments.Length==1)TypeRow(appointments[0],side,8,width,140,30);
            else for(int i=0;i<appointments.Length;i++){
                double row=140.0/(appointments.Length/2);
                TypeRow(appointments[i],side+(i%2==0?6:width*.45),8+i/2*row,
                    width*(i%2==0?.42:.55),row,i%2==0?24:28,TextAlignment.Left);
            }
            return;
        }
        double start=tall?gridHeight+7:12;
        double area=h-start-(tall?67:108);
        if(tall)Actions(buttons,h-10,48,27);
        else{
            FitButton(buttons[0],296,h-101,129,42,23);
            FitButton(buttons[1],433,h-101,109,42,23);
            FitButton(buttons[2],296,h-52,246,42,25);
        }
        int entries=Math.Max(1,appointments.Length/2);
        if(!tall && entries>1 && area/entries<63){
            // In a short card show time and title together. Keep full dates on hover.
            for(int i=0;i<entries;i++){
                var when=appointments[2*i];var what=appointments[2*i+1];
                var stamp=CardText(when);
                var caption=CardText(what);
                string full=stamp.Text+"  "+caption.Text;
                stamp.Text=stamp.Text.Split('·').Last().Trim();
                stamp.ToolTip=caption.ToolTip=full;
                double y=start+i*area/entries;
                TypeRow(when,288,y,76,area/entries,23);
                TypeRow(what,370,y,174,area/entries,24,TextAlignment.Left);
            }
            return;
        }
        for(int i=0;i<appointments.Length;i++){
            if(appointments.Length==1)TypeRow(appointments[i],tall?12:296,start,tall?532:246,area,26);
            else if(tall){
                double row=area/entries;
                TypeRow(appointments[i],i%2==0?14:247,start+(i/2)*row,i%2==0?228:295,row,25,TextAlignment.Left);
            }else{
                double row=area/appointments.Length;
                TypeRow(appointments[i],292,start+i*row,252,row,i%2==0?23:26);
            }
        }
    }
    static void CompactGame(Canvas body,FrameworkElement[] content,Grid title){
        double h=body.Height;
        bool tall=h>412;
        double side=Math.Min(tall?344:270,h-(tall?126:16));
        double left=tall?(556-side)/2:12,top=tall?53:(h-side)/2;
        double x=tall?12:left+side+14,w=556-x-12;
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
                if(tall)FitButton((Button)e,14+n*268,h-60,260,48,27);
                else FitButton((Button)e,x,h-105+n*51,w,44,26);
            }else if(oldY<120)TypeRow((Grid)e,x,3,w,46,32);
            else if(tall){
                double space=h-side-120;
                if(space<35)e.Visibility=Visibility.Collapsed;
                else TypeRow((Grid)e,x,top+side,w,space,24);
            }else TypeRow((Grid)e,x,47,w,h-155,23);
        }
    }
}
