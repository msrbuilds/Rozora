using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Clock {
    // Draw at a stable design size so the instruments scale with the card and display DPI.
    static Point DialPoint(double degrees,double radius){
        double a=degrees*Math.PI/180;
        return new Point(80+radius*Math.Sin(a),80-radius*Math.Cos(a));
    }
    Image FaithArt(Card card,double value){
        var art=new DrawingGroup();
        var tone=Paint(Tint(card));
        var warm=Paint(gold);
        var fine=new Pen(tone,2);
        var heavy=new Pen(tone,4){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        Point center=new Point(80,80);
        using(var dc=art.Open()){
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,160,160));
            var glow=ColorOf(Tint(card));
            glow.A=44;
            dc.DrawEllipse(new RadialGradientBrush(glow,Color.FromArgb(0,glow.R,glow.G,glow.B)),null,center,80,80);
            if(card==Card.Qibla){
                for(int i=0;i<48;i++)
                    dc.DrawLine(i%12==0?heavy:fine,DialPoint(i*7.5,69),DialPoint(i*7.5,i%12==0?56:64));
                dc.DrawGeometry(warm,null,Geometry.Parse("M74,14 L80,3 86,14 Z"));
                dc.PushTransform(new RotateTransform(value,80,80));
                dc.DrawGeometry(tone,null,Geometry.Parse("M80,21 L96,80 80,73 64,80 Z"));
                dc.PushOpacity(.36);
                dc.DrawGeometry(tone,null,Geometry.Parse("M80,139 L96,80 80,87 64,80 Z"));
                dc.Pop();dc.Pop();
                dc.DrawEllipse(warm,null,center,4,4);
            }else if(card==Card.Tasbeeh){
                for(int i=0;i<33;i++){
                    bool filled=i<Math.Round(value*33);
                    dc.PushOpacity(filled?1:.35);
                    dc.DrawEllipse(filled?tone:null,fine,DialPoint(12+i*10.5,64),4,4);
                    dc.Pop();
                }
                dc.DrawEllipse(warm,null,new Point(80,16),6,6);
                for(int i=0;i<8;i++){
                    dc.PushTransform(new RotateTransform(i*45,80,80));
                    dc.DrawGeometry(null,fine,Geometry.Parse("M80,80 Q60,60 80,40 Q100,60 80,80"));
                    dc.Pop();
                }
                dc.DrawEllipse(warm,null,center,7,7);
            }else if(card==Card.PrayerLog){
                for(int i=0;i<5;i++){
                    bool done=((int)value&(1<<i))!=0;
                    dc.PushTransform(new RotateTransform(i*72,80,80));
                    dc.PushOpacity(done?.92:.23);
                    dc.DrawGeometry(done?tone:null,heavy,Geometry.Parse("M80,68 Q43,45 80,10 Q117,45 80,68 Z"));
                    dc.Pop();dc.Pop();
                }
                dc.DrawEllipse(warm,null,center,7,7);
            }else if(card==Card.Hijri){
                dc.DrawRoundedRectangle(null,heavy,new Rect(21,29,118,110),16,16);
                dc.DrawLine(heavy,new Point(22,55),new Point(138,55));
                for(int i=0;i<2;i++)dc.DrawLine(new Pen(warm,7),new Point(50+i*60,19),new Point(50+i*60,41));
                var date=new FormattedText(value.ToString(),System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),56,tone,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(date,new Point(80-date.Width/2,93-date.Height/2));
            }else if(card==Card.Fasting){
                dc.DrawGeometry(null,fine,Geometry.Parse("M14,99 A66,66 0 0 1 146,99"));
                var sun=DialPoint((value-.5)*180,66);
                sun.Y+=19;
                if(value>=0)dc.DrawEllipse(warm,null,sun,12,12);
                for(int i=0;i<3;i++)dc.DrawLine(heavy,new Point(15+20*i,102+14*i),new Point(145-20*i,102+14*i));
            }else if(card==Card.AzanAlerts){
                dc.DrawGeometry(null,heavy,Geometry.Parse("M65,132 L65,70 56,57 104,57 95,70 95,132 M64,47 Q64,33 80,18 Q96,33 96,47 Z M80,83 L80,101 M43,132 H117"));
                for(int i=0;i<2;i++){
                    dc.PushOpacity(value>0?1:.28);
                    dc.DrawGeometry(null,heavy,Geometry.Parse("M45,37 Q23,54 45,71 M30,22 Q-2,54 30,86"));
                    dc.Pop();dc.PushTransform(new ScaleTransform(-1,1,80,80));
                }
                dc.Pop();dc.Pop();
            }else if(card==Card.Ramadan){
                dc.DrawGeometry(warm,null,Geometry.Parse("M82,15 A63,63 0 1 0 144,95 A56,56 0 0 1 82,15 Z"));
                dc.DrawGeometry(tone,null,Geometry.Parse("M108,24 L113,43 132,49 113,54 108,74 102,54 84,49 102,43 Z M67,62 L71,72 81,76 71,80 67,90 63,80 53,76 63,72 Z"));
            }else{
                // Eight-point star and suspended lantern.
                for(int i=0;i<2;i++){
                    dc.PushTransform(new RotateTransform(i*45,80,80));
                    dc.DrawRoundedRectangle(null,fine,new Rect(29,29,102,102),4,4);
                    dc.Pop();
                }
                dc.DrawGeometry(warm,null,Geometry.Parse("M80,39 L102,63 H58 Z M60,69 H100 L94,102 H66 Z M63,109 H97 L80,121 Z"));
            }
        }
        art.Freeze();
        return new Image{FlowDirection=FlowDirection.LeftToRight,Source=new DrawingImage(art),IsHitTestVisible=false};
    }
}
