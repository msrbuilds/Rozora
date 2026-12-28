using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;


partial class Clock {
    static readonly DependencyProperty CardStyleProperty=DependencyProperty.RegisterAttached("CardStyle",typeof(string),typeof(Clock));
    static Brush DotFill(Brush color,double pitch){
        pitch=Math.Max(2,pitch);
        var dot=new GeometryDrawing(color,null,new EllipseGeometry(new Point(.5,.5),.406,.406));
        return new DrawingBrush(dot){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,pitch,pitch),ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,1,1)};
    }
    static void MatrixHeading(TextBlock title){
        var row=title.Parent as MatrixGrid;
        if(row!=null)row.heading=true;
    }
    const string classic="Classic",glass="Liquid Glass",matrix="Dot Matrix";
    static readonly string[] styles={classic,glass,matrix,"Minimal","Neon","Solid","Monochrome"};
    bool drawingHeader;
    string ThemeFor(Card card){
        if(drawingHeader)return SharedTheme;
        string value;
        return opt.cardThemes.Count!=0 && opt.cardThemes.TryGetValue(card.ToString(),out value)?value:SharedTheme;
    }
    bool Dotted {get{return ThemeFor(currentCard)==matrix;}}
    void GlassShadow(TextBlock text){
        if(ThemeFor(currentCard)==glass)text.Effect=lightInkPalette?highlight:text.FontSize>=36?deepShadow:softShadow;
    }
    static System.Windows.Media.Effects.DropShadowEffect Shadow(double radius,double depth,double opacity,bool white=false){
        var shadow=new System.Windows.Media.Effects.DropShadowEffect{Color=white?Colors.White:Colors.Black,BlurRadius=radius,ShadowDepth=depth,Opacity=opacity,Direction=270};
        shadow.Freeze();return shadow;
    }
    static readonly System.Windows.Media.Effects.DropShadowEffect deepShadow=Shadow(7,2.5,.66),softShadow=Shadow(4,1.5,.58),highlight=Shadow(3,1,.46,true);
    void SetCardTheme(Card? card,string style){
        Transition();
        if(!card.HasValue){opt.cardTheme=style;opt.look.auto=false;}
        else if(style==null)opt.cardThemes.Remove(card.ToString());
        else opt.cardThemes[card.ToString()]=style;
        SaveView();RefreshSettings();
    }
    MenuItem ThemeMenu(Card? card){
        var menu=new MenuItem{Header="Card theme"};
        foreach(string choice in (card.HasValue?new string[]{null}.Concat(styles):styles)){
            var item=new MenuItem{Header=choice??"Use shared theme",IsChecked=card.HasValue?
                (opt.cardThemes.ContainsKey(card.ToString())?ThemeFor(card.Value)==choice:choice==null):SharedTheme==choice};
            item.Click+=(s,e)=>SetCardTheme(card,choice);
            menu.Items.Add(item);
        }
        return menu;
    }
    // All decoration belongs to the existing background layer, independent of the text opacity.
    sealed class ThemeSurface:Border {
        public string style;
        public bool toolbar,fixedRadius;
        public double GlassRadius {get{return fixedRadius?CornerRadius.TopLeft:toolbar?ActualHeight*.5:Math.Min(Math.Min(ActualWidth,ActualHeight)*.17,CornerRadius.TopLeft*1.55);}}
        public bool light;
        // The broad reflections and narrow specular edge are independent of the user's tint.
        // In particular, smoked glass still reflects light when the tint is pure black.
        static readonly Brush sky=Glow(.24,-.35,.93,.99,"#4BB0DDFF");
        static readonly Brush bounce=Glow(.83,1.35,.83,.92,"#438E9BFF");
        static readonly Brush edgeLight=Ramp(.04,.05,.94,.94,
            "#FAFFFFFF","#96CBEAFF","#19B5D0EF","#375070AC","#5FD3D8FF","#EEFFFFFF");
        static readonly Brush softEdge=Ramp(.01,.01,1,.97,
            "#C0C4EAFF","#446FB2EF","#15549AE8","#259A6DDF","#578996F0","#BAA2F4FF");
        static readonly Brush innerLight=Ramp(.09,.86,.97,.1,
            "#79C9F7FF","#20558CD3","#00233A5E","#17616DE9","#8FCBBEFF");
        static Brush Glow(double x,double y,double rx,double ry,string hex){
            var color=ColorOf(hex);
            var brush=new RadialGradientBrush{Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=rx,RadiusY=ry};
            brush.GradientStops.Add(new GradientStop(color,0));
            color.A=(byte)(color.A*.36);
            brush.GradientStops.Add(new GradientStop(color,.56));
            color.A=0;
            brush.GradientStops.Add(new GradientStop(color,1));
            brush.Freeze();return brush;
        }
        static Brush Ramp(double x,double y,double endX,double endY,params string[] colors){
            var brush=new LinearGradientBrush{StartPoint=new Point(x,y),EndPoint=new Point(endX,endY)};
            for(int i=0;i<colors.Length;i++)brush.GradientStops.Add(new GradientStop(ColorOf(colors[i]),i/(colors.Length-1d)));
            brush.Freeze();return brush;
        }
        static void Edge(DrawingContext dc,Brush brush,Rect rect,double r,double inset,double thickness){
            rect.Inflate(-inset,-inset);
            if(rect.IsEmpty)return;
            double radius=Math.Max(0,r-inset);
            dc.DrawRoundedRectangle(null,new Pen(brush,thickness),rect,radius,radius);
        }
        // The foreground canvas receives input. Watch the containing window so the
        // background never needs to take focus or intercept a widget's hit targets.
        Window owner;
        readonly TranslateTransform glintPosition=new TranslateTransform(-1000,-1000);
        ImageBrush wallpaper;
        public void SetWallpaper(ImageSource image){
            if(image==null&&wallpaper==null)return;
            wallpaper=image==null?null:new ImageBrush(image){Stretch=Stretch.Fill};
            InvalidateVisual();
        }
        public void SetWallpaperOpacity(double alpha){if(wallpaper!=null)wallpaper.Opacity=alpha;}
        public ThemeSurface(){
            Loaded+=(s,e)=>{
                if(style!=glass || (!toolbar && !(Tag is Card)))return;
                GlassFeed.Attach(this);
                if(owner!=null || !SystemParameters.ClientAreaAnimation)return;
                owner=Window.GetWindow(this);
                if(owner==null)return;
                owner.PreviewMouseMove+=FollowLight;
                owner.MouseLeave+=HideLight;
                owner.Deactivated+=HideLight;
            };
            Unloaded+=(s,e)=>{
                if(style==glass && (toolbar || Tag is Card))GlassFeed.Detach(this);
                if(owner==null)return;
                owner.PreviewMouseMove-=FollowLight;
                owner.MouseLeave-=HideLight;
                owner.Deactivated-=HideLight;
                owner=null;
            };
        }
        void HideLight(object sender,EventArgs e){
            if(glintPosition.X!=-1000){glintPosition.X=-1000;glintPosition.Y=-1000;}
        }
        void FollowLight(object sender,System.Windows.Input.MouseEventArgs e){
            if(IsLoaded && IsVisible)PositionLight(e.GetPosition(this));
        }
        public void PositionLight(Point p){
            if(p.X< -160 || p.Y< -160 || p.X>ActualWidth+160 || p.Y>ActualHeight+160){
                HideLight(this,EventArgs.Empty);return;
            }
            if(Math.Abs(p.X-glintPosition.X)+Math.Abs(p.Y-glintPosition.Y)<2)return;
            glintPosition.X=p.X;glintPosition.Y=p.Y;
        }
        Brush Spotlight(double radius,string color){
            var c=ColorOf(color);
            var b=new RadialGradientBrush{MappingMode=BrushMappingMode.Absolute,RadiusX=radius,RadiusY=radius,
                Center=new Point(),GradientOrigin=new Point(),Transform=glintPosition};
            b.GradientStops.Add(new GradientStop(c,0));
            c.A=(byte)(c.A*.3);
            b.GradientStops.Add(new GradientStop(c,.55));
            c.A=0;b.GradientStops.Add(new GradientStop(c,1));
            return b;
        }
        static readonly Brush flare=Glow(.085,-.02,.23,.18,"#36E6FAFF");
        static readonly Brush returnFlare=Glow(.96,1.04,.27,.21,"#368BCFFF");
        void Glass(DrawingContext dc,Rect rect,double r,bool light){
            double line=Limit(r*.034,1.05,1.65);
            if(light)dc.PushOpacity(.56);
            dc.DrawRoundedRectangle(sky,null,rect,r,r);
            dc.DrawRoundedRectangle(bounce,null,rect,r,r);
            dc.DrawRoundedRectangle(flare,null,rect,r,r);
            dc.DrawRoundedRectangle(returnFlare,null,rect,r,r);
            // Fade the bevel into the face instead of stacking solid borders.
            for(int i=0;i<14;i++){
                double t=i/14d;
                dc.PushOpacity(.48*Math.Pow(1-t,3));
                Edge(dc,softEdge,rect,r,(i+.75)*line,line*1.45);
                dc.Pop();
            }
            Edge(dc,innerLight,rect,r,line*2.4,line*1.5);
            Edge(dc,edgeLight,rect,r,line*.5,line);
            if(toolbar || Tag is Card){
                dc.DrawRoundedRectangle(Spotlight(160,"#17C8E9FF"),null,rect,r,r);
                Edge(dc,Spotlight(136,"#D9F6FFFF"),rect,r,line*.65,line*1.3);
            }
            if(light)dc.Pop();
        }
        protected override void OnRender(DrawingContext dc){
            if(style!=glass&&style!=matrix){base.OnRender(dc);return;}
            double w=ActualWidth,h=ActualHeight,r=CornerRadius.TopLeft;
            if(w<10||h<10)return;
            if(style==glass)r=GlassRadius;
            if(wallpaper!=null)dc.DrawRoundedRectangle(wallpaper,null,new Rect(0,0,w,h),r,r);
            dc.DrawRoundedRectangle(Background,null,new Rect(0,0,w,h),r,r);
            if(style==glass){
                Glass(dc,new Rect(0,0,w,h),r,light);
            }else{
                if(toolbar)return;
                var dots=light?Brushes.Black:Brushes.White;
                double pitch=Math.Min(8,Math.Min(w,h)/28);
                dc.PushOpacity(.085);
                for(int j=0;j<7;j++)for(int i=0;i<16;i++){
                    double radius=pitch*.32*(1-i/16.0)*(1-j/7.0);
                    dc.DrawEllipse(dots,null,new Point(w-(i+2.7)*pitch,h-(j+2.7)*pitch),radius,radius);
                }
                dc.Pop();
            }
        }
    }
    static Brush ThemePaint(string style,bool light,string tint,Brush original){
        if(style=="Minimal")return Paint(tint??(light?"#FFFFFF":"#13151B"));
        if(style=="Solid")return Paint(tint??(light?"#D7E9FA":"#20364D"));
        if(style=="Monochrome")return Paint(tint??(light?"#F7F7F7":"#191919"));
        if(style=="Neon")return new LinearGradientBrush(ColorOf(tint??(light?"#E4FFFF":"#071526")),ColorOf(tint??(light?"#EFE7FF":"#271045")),40);
        if(style==matrix)return Paint(tint??(light?"#F9F8F3":"#060608"));
        if(style!=glass)return original;
        Color c=ColorOf(tint??(light?"#EBF6FF":"#142033"));
        var brush=new LinearGradientBrush{StartPoint=new Point(.3,0),EndPoint=new Point(.5,1)};
        // Mix the tint with diffuse illumination. Use less absorption on very dark cards.
        double strength=light?.86:tint==null?.49:.56;
        int alpha=light?195:128;
        Action<double,int,byte,byte,byte> stop=(offset,a,red,g,b)=>{
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(alpha+a),
                (byte)(c.R*strength+red*(1-strength)),(byte)(c.G*strength+g*(1-strength)),
                (byte)(c.B*strength+b*(1-strength))),offset));
        };
        stop(0,18,215,235,255);
        stop(.34,0,149,171,201);
        stop(.76,-8,106,132,175);
        stop(1,9,163,187,219);
        brush.Freeze();return brush;
    }
    // A seven-row LED alphabet for values. Keep the TextBlock's measurement, bindings and accessible text.
    sealed class MatrixGrid:Grid {
        readonly TextBlock value;
        readonly bool centered;
        static readonly DependencyProperty display=DependencyProperty.Register("Display",typeof(string),typeof(MatrixGrid),new FrameworkPropertyMetadata("",FrameworkPropertyMetadataOptions.AffectsRender));
        public MatrixGrid(TextBlock text,bool center=false){
            value=text;centered=center;
            SetBinding(display,new System.Windows.Data.Binding("Text"){Source=text,Mode=System.Windows.Data.BindingMode.OneWay});
        }
        static readonly int[][] glyphs={
            new[]{14,17,17,17,17,17,14},new[]{4,12,4,4,4,4,14},
            new[]{14,17,1,2,4,8,31},new[]{30,1,1,14,1,1,30},
            new[]{2,6,10,18,31,2,2},new[]{31,16,16,30,1,1,30},
            new[]{14,16,16,30,17,17,14},new[]{31,1,2,4,8,8,8},
            new[]{14,17,17,14,17,17,14},new[]{14,17,17,15,1,1,14},
            new[]{0,0,1,0,1,0,0},new[]{6,9,6,0,0,0,0},new[]{0,0,0,31,0,0,0},
            new[]{17,18,2,4,8,9,17},new[]{0,0,0,0,0,0,1},
            new[]{14,17,16,16,16,17,14},new[]{14,17,17,31,17,17,17},
            new[]{30,17,17,30,16,16,16},new[]{17,27,21,21,17,17,17},
            new[]{16,16,22,25,17,17,17},
            new[]{0,0,26,21,21,21,21},
            new[]{30,17,17,30,17,17,30},
            new[]{30,17,17,17,17,17,30},
            new[]{31,16,16,30,16,16,31},
            new[]{31,16,16,30,16,16,16},
            new[]{14,17,16,23,17,17,14},
            new[]{17,17,17,31,17,17,17},
            new[]{7,2,2,2,2,2,7},
            new[]{7,2,2,2,2,18,12},
            new[]{17,18,20,24,20,18,17},
            new[]{16,16,16,16,16,16,31},
            new[]{17,25,25,21,19,19,17},
            new[]{14,17,17,17,17,17,14},
            new[]{14,17,17,17,21,18,13},
            new[]{30,17,17,30,20,18,17},
            new[]{15,16,16,14,1,1,30},
            new[]{31,4,4,4,4,4,4},
            new[]{17,17,17,17,17,17,14},
            new[]{17,17,17,17,17,10,4},
            new[]{17,17,17,21,21,21,10},
            new[]{17,17,10,4,10,17,17},
            new[]{17,17,10,4,4,4,4},
            new[]{31,1,2,4,8,16,31},
            new[]{12,18,20,8,21,18,13},
            new[]{1,1,2,4,8,16,16},
            new[]{4,4,31,4,4,0,0},
            new[]{4,15,20,14,5,30,4},
            new[]{1,1,2,0,0,0,0},
            new[]{0,0,0,0,0,1,2},
            new[]{0,0,0,1,0,0,0},
            new[]{0,0,31,0,31,0,0}
        };
        const string letters="0123456789:°-%.CAPMhmBDEFGHIJKLNOQRSTUVWXYZ&/+$’,·=";
        static int Cells(char c){return c==' '||c=='’'||c==','?2:c==':'||c=='.'||c=='·'?1:c=='I'?3:5;}
        public bool heading;
        public bool rendered;
        static readonly Geometry[] lit=Glyphs(true),unlit=Glyphs(false),compact=Glyphs(true,true);
        static Geometry[] Glyphs(bool active,bool dense=false){
            var shapes=new Geometry[letters.Length];
            for(int k=0;k<letters.Length;k++){
                int n=Cells(letters[k]);
                var group=new GeometryGroup();
                for(int j=0;j<7;j++)for(int i=0;i<n;i++){
                    if(((glyphs[k][j]&(1<<(n-1-i)))!=0)!=active)continue;
                    double radius=active?.425:.32;
                    if(dense)group.Children.Add(new RectangleGeometry(new Rect(i+.02,j+.02,.96,.96),.18,.18));
                    else group.Children.Add(new EllipseGeometry(new Point(i+.5,j+.5),radius,radius));
                }
                group.Freeze();shapes[k]=group;
            }
            return shapes;
        }
        static bool Numeric(string s){
            if(s.Length>16||!s.Any(Char.IsDigit))return false;
            // User content can include numbers. Only render values and short measurement units.
            foreach(var token in s.Split(new[]{' ','·'},StringSplitOptions.RemoveEmptyEntries)){
                string unit=new string(token.Where(Char.IsLetter).ToArray());
                if(unit.Length>0 && Array.IndexOf(units,unit.ToUpperInvariant())<0)return false;
            }
            return true;
        }
        static readonly string[] units={"H","M","S","AM","PM","C","F","MS","MIN","D","GB","MB","KB","TB","GHZ","MHZ","MBPS","GBPS","KBS","MBS","USD","PKR","EUR","GBP","AQI","DAYS"};
        protected override void OnRender(DrawingContext dc){
            base.OnRender(dc);
            rendered=false;
            string raw=value.Text.Trim();
            string s=raw.ToUpperInvariant();
            if(!heading && raw.All(c=>c==' '||letters.IndexOf(c)>=0))s=raw;
            var m=value.Margin;
            double width=ActualWidth-m.Left-m.Right,height=ActualHeight-m.Top-m.Bottom;
            if(value.Visibility!=Visibility.Visible||s.Length==0||s.Length>(heading?48:26)||
               (!heading&&(!Numeric(s)||value.FontSize<21))||
               s.Any(c=>c!=' '&&letters.IndexOf(c)<0)){
                value.Opacity=1;return;
            }
            int cells=s.Sum(c=>Cells(c)+1)-1;
            double step=Math.Min(Math.Min(height/8.45,value.FontSize*(heading?.126:.116)),width/cells);
            if(step<(heading?1.58:Math.Max(2.35,value.FontSize*.079))){
                value.Opacity=1;return;
            }
            value.Opacity=0;rendered=true;
            double x=m.Left+(value.TextAlignment==TextAlignment.Right?width-cells*step:centered||value.TextAlignment==TextAlignment.Center?(width-cells*step)/2:0);
            double y=m.Top+(height-step*7)/2;
            foreach(char c in s){
                int k=letters.IndexOf(c);
                if(k>=0){
                    dc.PushTransform(new MatrixTransform(step,0,0,step,x,y));
                    if(step>=4){
                        dc.PushOpacity(.105);dc.DrawGeometry(value.Foreground,null,unlit[k]);dc.Pop();
                    }
                    dc.DrawGeometry(c==':'&&signal!=null?signal:value.Foreground,null,step<3.85?compact[k]:lit[k]);
                    dc.Pop();
                }
                x+=step*(Cells(c)+1);
            }
        }
        public Brush signal;
    }

    string MatrixAccent(bool light){return opt.matrixAccent??(light?"#BD1531":"#FF5266");}
    void SetMatrixAccent(string color){
        opt.matrixAccent=color;SaveView();RefreshSettings();
        if(syncGallery!=null)syncGallery();
    }
    void ThemeChoices(){
        var strip=PreviewGrid(4,470);
        foreach(var style in styles){
            var content=new StackPanel();
            var preview=new Grid{Height=64};
            if(style==glass)preview.Children.Add(new Border{Background=new LinearGradientBrush(ColorOf("#116594"),ColorOf("#AF5684"),25),CornerRadius=new CornerRadius(12)});
            preview.Children.Add(new ThemeSurface{CornerRadius=new CornerRadius(12),style=style,light=opt.light,Background=ThemePaint(style,opt.light,null,WidgetFill)});
            TextBlock value=new TextBlock();
            value.Text="10:34";value.FontSize=35;value.FontWeight=FontWeights.SemiBold;value.Foreground=opt.light?Paint("#132339"):Brushes.White;
            if(style==glass)value.Effect=opt.light?highlight:softShadow;
            value.HorizontalAlignment=HorizontalAlignment.Center;value.VerticalAlignment=VerticalAlignment.Center;
            Grid block=style==matrix?(Grid)new MatrixGrid(value,true){signal=Paint(MatrixAccent(opt.light))}:new Grid();
            block.Children.Add(value);block.Width=96;block.Height=52;
            preview.Children.Add(new Viewbox{Child=block,Margin=new Thickness(4),StretchDirection=System.Windows.Controls.StretchDirection.DownOnly});
            content.Children.Add(preview);
            var caption=CopyText(style,13,"#163049",true);
            caption.HorizontalAlignment=HorizontalAlignment.Center;caption.Margin=new Thickness(0,6,0,1);content.Children.Add(caption);
            var b=new Button{Content=content,Margin=new Thickness(3),Padding=new Thickness(4),HorizontalContentAlignment=HorizontalAlignment.Stretch,
                BorderThickness=new Thickness(2),BorderBrush=SharedTheme==style?Paint("#088579"):Brushes.Transparent,
                Background=SharedTheme==style?Paint("#DDF7F2"):Brushes.White};
            System.Windows.Automation.AutomationProperties.SetName(b,style+(SharedTheme==style?", selected":""));
            b.Click+=(s,e)=>SetCardTheme(null,style);
            strip.Children.Add(b);
        }
        settingsGroup.Children.Add(strip);
        var colors=new StackPanel{Orientation=Orientation.Horizontal};
        var pick=PanelButton("",()=>PickColor(null,true));
        var face=new StackPanel{Orientation=Orientation.Horizontal};
        face.Children.Add(Swatch(MatrixAccent(opt.light)));
        face.Children.Add(CopyText("  "+MatrixAccent(opt.light)));
        pick.Content=face;System.Windows.Automation.AutomationProperties.SetName(pick,"Choose Dot Matrix accent");
        colors.Children.Add(pick);
        var reset=PanelButton("Reset",()=>SetMatrixAccent(null));
        reset.Margin=new Thickness(6,0,0,0);reset.IsEnabled=opt.matrixAccent!=null;colors.Children.Add(reset);
        Row("Dot Matrix accent",colors,"Applies to every Dot Matrix widget.");
        Switch("Live wallpaper glass",opt.liveGlass,v=>{opt.liveGlass=v;SaveView();},"Blur and refract the wallpaper behind Liquid Glass cards. Turn off to reduce GPU and CPU use.");
        settingsBody.Children.Add(Note("Right-click a card to override its theme. Lower Dashboard opacity to reveal the wallpaper. Live glass uses only the wallpaper layer and falls back to the translucent tint when unavailable."));
    }
}
