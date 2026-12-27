using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

partial class Clock {
    public class Decoration {
        public string font,accent,clock;
        public int radius=-1;
        public Decoration Clone(){return (Decoration)MemberwiseClone();}
    }
    public class Personalization {
        public bool hover,auto;
        public int morning=7,evening=19,blur;
        public string day="Minimal",night="Neon",clock="Digital",wall="Plain";
        public Dictionary<string,Decoration> cards=new Dictionary<string,Decoration>();
        public string At(int hour,string manual){
            if(!auto)return manual;
            bool daytime=morning<evening?hour>=morning&&hour<evening:hour>=morning||hour<evening;
            return daytime?day:night;
        }
    }
    static readonly string[] fonts={"Segoe UI","Bahnschrift","Georgia","Consolas","Trebuchet MS"};
    static readonly string[] faces={"Digital","Flip","Analog","Minimalist","Dot Matrix"};
    static readonly string[] walls={"Plain","Aurora","Sunset","Ocean","Image"};
    static readonly int[] radii={-1,0,10,20,32,48};
    static readonly int[] blurLevels={0,8,18,32};
    static bool ValidLook(Personalization p){
        if(p==null||!faces.Contains(p.clock)||!walls.Contains(p.wall)||!blurLevels.Contains(p.blur)||
           !styles.Contains(p.day)||!styles.Contains(p.night)||p.morning<0||p.evening<0||p.morning>=24||
           p.evening>=24||p.morning==p.evening||p.cards==null||p.cards.Count>96)return false;
        foreach(var pair in p.cards){
            var d=pair.Value;
            if(!AllIds.Contains(pair.Key)&&!Enumerable.Range(100,32).Any(n=>n.ToString()==pair.Key))return false;
            if(d==null||!radii.Contains(d.radius)||d.font!=null&&!fonts.Contains(d.font)||
               d.accent!=null&&!ValidColor(d.accent)||d.clock!=null&&!faces.Contains(d.clock))return false;
        }
        return true;
    }
    Personalization CopyLook(Card key,Card kind){
        var p=new Personalization{hover=opt.look.hover,clock=opt.look.clock};
        p.cards[kind.ToString()]=Decor(key);
        return p;
    }
    static readonly Decoration defaults=new Decoration();
    Decoration Decor(Card key){
        Decoration d;
        return opt.look.cards.Count>0&&opt.look.cards.TryGetValue(key.ToString(),out d)?d:defaults;
    }
    int themeHour;
    string SharedTheme {get{return opt.look.At(themeHour,opt.cardTheme);}}
    string CustomAccent {get{return drawingHeader?null:Decor(currentCard).accent;}}
    FontFamily CardFont {get{
        var font=drawingHeader?null:Decor(currentCard).font;
        return font==null?widgetFont:new FontFamily(font);
    }}
    bool Mono {get{return ThemeFor(currentCard)=="Monochrome";}}
    string CardAccent(){
        if(CustomAccent!=null)return CustomAccent;
        if(Dotted)return MatrixAccent(lightInkPalette);
        if(Mono)return lightInkPalette?"#282828":"#FAFAFA";
        if(ThemeFor(currentCard)=="Neon")return lightInkPalette?"#6212BE":"#55F9FF";
        return lightInkPalette?"#00665D":"#71E6CA";
    }
    static bool RadiusSet(Border b){var t=b as ThemeSurface;return t!=null&&t.fixedRadius;}
    void StyleSurface(ThemeSurface b,Card key){
        int radius=Decor(key).radius;
        b.fixedRadius=radius>=0;
        if(b.fixedRadius)b.CornerRadius=new CornerRadius(radius);
        if(b.style=="Minimal")b.BorderThickness=new Thickness(0);
        if(b.style=="Neon"){
            b.BorderThickness=new Thickness(2);
            b.BorderBrush=new LinearGradientBrush(ColorOf(Decor(key).accent??(b.light?"#602ADF":"#53F8FF")),ColorOf("#E447FF"),35);
        }
    }
    // Only action icons fade. Their hit targets and tab order remain available.
    static readonly DependencyProperty HideIconsProperty=DependencyProperty.RegisterAttached(
        "HideIcons",typeof(bool),typeof(Clock),new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.Inherits));
    void PrepareActions(Canvas widget){
        if(!opt.look.hover)return;
        widget.Background=Brushes.Transparent;
        Action update=()=>widget.SetValue(HideIconsProperty,!widget.IsMouseOver&&!widget.IsKeyboardFocusWithin&&!widget.AreAnyTouchesOver);
        widget.MouseEnter+=(s,e)=>update();widget.MouseLeave+=(s,e)=>update();
        widget.IsKeyboardFocusWithinChanged+=(s,e)=>update();
        widget.TouchEnter+=(s,e)=>update();widget.TouchLeave+=(s,e)=>update();
        update();
    }
    BitmapImage wallpaperImage;
    string cachedPath;
    static BitmapImage LoadBackground(string path){
        if(String.IsNullOrWhiteSpace(path)||!Path.IsPathRooted(path)||path.StartsWith(@"\\")||new FileInfo(path).Length>33554432)
            throw new InvalidDataException("Choose a local image up to 32 MB.");
        var image=new BitmapImage();
        using(var stream=File.OpenRead(path)){
            image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
            image.DecodePixelWidth=2048;image.StreamSource=stream;image.EndInit();
        }
        image.Freeze();return image;
    }
    FrameworkElement DashboardBackdrop(){
        var p=opt.look;
        var baseLayer=new Grid{ClipToBounds=true,Background=Paint(dashboardColor),IsHitTestVisible=false};
        if(p.wall=="Plain")return baseLayer;
        Brush fill;
        if(p.wall=="Image"){
            if(opt.wallpaperFile==null)return baseLayer;
            if(cachedPath!=opt.wallpaperFile){
                cachedPath=opt.wallpaperFile;
                try{wallpaperImage=LoadBackground(cachedPath);}catch(Exception){wallpaperImage=null;}
            }
            if(wallpaperImage==null)return baseLayer;
            fill=new ImageBrush(wallpaperImage){Stretch=Stretch.UniformToFill};
        }else{
            var colors=p.wall=="Sunset"?new[]{"#872747","#D65B4D","#46204D"}:
                p.wall=="Ocean"?new[]{"#145875","#0B203F","#008585"}:new[]{"#092D49","#65309B","#0C837D"};
            fill=new LinearGradientBrush(ColorOf(colors[0]),ColorOf(colors[2]),32){
                GradientStops={new GradientStop(ColorOf(colors[1]),.55)}};
        }
        var art=new Border{Background=fill,Margin=new Thickness(-p.blur),Opacity=opt.light?.38:.8};
        if(p.blur>0)art.Effect=new System.Windows.Media.Effects.BlurEffect{Radius=p.blur};
        baseLayer.Children.Add(art);
        return baseLayer;
    }
}
