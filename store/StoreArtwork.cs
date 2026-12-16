using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Runs only in the Store verification build. Render the embedded vector at each native size.
static class StoreArtwork {
    static Color ColorOf(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
    static void Save(string path,int width,int height,Action<DrawingContext> draw){
        var visual=new DrawingVisual();
        using(var ctx=visual.RenderOpen()) draw(ctx);
        var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(path))png.Save(file);
    }
    static void Icon(string path,int size){
        Save(path,size,size,c=>c.DrawImage(RozoraBrand.Artwork(size<=32?"tray.svg":"rozora.svg"),new Rect(0,0,size,size)));
    }
    public static void Render(string root){
        string assets=Path.Combine(root,"package","Assets");
        Directory.CreateDirectory(assets);
        foreach(int scale in new[]{100,125,150,200,400}){
            string suffix=scale==100?".png":".scale-"+scale+".png";
            Icon(Path.Combine(assets,"Small"+suffix),44*scale/100);
            Icon(Path.Combine(assets,"Tile"+suffix),(int)Math.Round(1.5*scale));
            Icon(Path.Combine(assets,"StoreLogo"+suffix),(int)Math.Ceiling(.5*scale));
        }
        foreach(int size in new[]{16,20,24,32,40,48,64,96,256})
            Icon(Path.Combine(assets,"Small.targetsize-"+size+"_altform-unplated.png"),size);
        Icon(Path.Combine(root,"AppTile.png"),300);
        Save(Path.Combine(root,"Hero.png"),1920,1080,Hero);
    }
    static void Hero(DrawingContext c){
        var sky=new RadialGradientBrush(ColorOf("#1DB7BA"),ColorOf("#07132B"));
        sky.Center=sky.GradientOrigin=new Point(.5,.42);
        sky.RadiusX=.58;sky.RadiusY=.85;
        sky.GradientStops.Add(new GradientStop(ColorOf("#0B4059"),.54));
        c.DrawRectangle(sky,null,new Rect(0,0,1920,1080));
        var center=new Point(960,460);
        var line=new Pen(new SolidColorBrush(ColorOf("#386CE9E2")),2);
        for(int i=0;i<5;i++){
            double r=292+i*88;
            c.DrawEllipse(null,line,center,r,r);
        }
        for(int i=0;i<60;i++){
            c.PushTransform(new RotateTransform(i*6,960,460));
            bool hour=i%5==0;
            var ink=new SolidColorBrush(ColorOf(i==0?"#FFBF54":hour?"#87F3E0":"#88ACF3FB"));
            c.DrawRoundedRectangle(ink,null,new Rect(hour?956:958,194,hour?8:4,hour?25:11),3,3);
            c.Pop();
        }
        foreach(int i in new[]{-65,55,115,-128}){
            c.PushTransform(new RotateTransform(i,960,460));
            double r=i<0?468:556;
            var dot=new SolidColorBrush(ColorOf(i==55?"#FFBF54":"#58E9D7"));
            c.DrawEllipse(dot,null,new Point(960,460-r),12,12);
            c.Pop();
        }
        c.DrawImage(RozoraBrand.Artwork("rozora.svg"),new Rect(767,267,386,386));
    }
}
