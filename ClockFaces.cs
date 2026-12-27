using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Clock {
    string FaceName {get{return Decor(Card.Clock).clock??opt.look.clock;}}
    // Keep the surrounding date, city and hit targets in the existing responsive layout.
    bool CustomTime(DateTime now,double x,double y,double w,double h,bool showPeriod=true){
        string mode=FaceName;
        if(mode=="Digital")return false;
        string time=now.ToString(opt.military?"HH:mm":"hh:mm",CultureInfo.InvariantCulture);
        string suffix=showPeriod&&!opt.military?" "+now.ToString("tt",CultureInfo.InvariantCulture):"";
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        if(mode=="Analog"){
            var visual=new DrawingGroup();
            using(var dc=visual.Open()){
                var center=new Point(100,100);
                dc.DrawEllipse(Paint(tile),null,center,99,99);
                Func<double,double,Point> at=(n,r)=>new Point(100+r*Math.Sin(n*Math.PI/30),100-r*Math.Cos(n*Math.PI/30));
                Action<double,double,double,double,Brush> hand=(n,a,b,width,color)=>{
                    var pen=new Pen(color,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                    dc.DrawLine(pen,at(n,a),at(n,b));
                };
                for(int i=0;i<60;i++)hand(i,i%5==0?78:88,90,i%5==0?5:1.5,Paint(i%15==0?accent:muted));
                hand(now.Hour*5+now.Minute/12d,-6,46,10,Paint(ink));
                hand(now.Minute,-10,68,6,Paint(accent));
                dc.DrawEllipse(Paint(ink),null,center,6,6);
            }
            var dial=new Grid{Width=200,Height=200};
            dial.Children.Add(new Image{Source=new DrawingImage(visual)});
            if(suffix.Length>0)dial.Children.Add(new TextBlock{Text=suffix.Trim(),FontFamily=CardFont,FontSize=16,
                Foreground=Paint(muted),HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,130,0,0)});
            row.Children.Add(dial);
        }else if(mode=="Flip"){
            foreach(char digit in time){
                var part=new Grid{Width=digit==':'?42:112,Height=164,Margin=new Thickness(4)};
                if(digit!=':')part.Children.Add(new Border{CornerRadius=new CornerRadius(16),Background=Paint(tile)});
                part.Children.Add(new TextBlock{Text=digit.ToString(),FontFamily=CardFont,FontSize=125,
                    FontWeight=FontWeights.SemiBold,Foreground=Paint(digit==':'?accent:ink),
                    HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
                if(digit!=':')part.Children.Add(new Border{Height=3,Background=Paint("#78000000")});
                row.Children.Add(part);
            }
        }else{
            var value=new TextBlock{Text=time,FontFamily=CardFont,FontSize=148,Foreground=Paint(ink),FontWeight=FontWeights.Light};
            if(mode==matrix){
                var dots=new MatrixGrid(value,true){Width=500,Height=156,signal=Paint(accent)};
                dots.Children.Add(value);row.Children.Add(dots);
            }else row.Children.Add(value);
        }
        if(mode!="Analog"&&suffix.Length>0)row.Children.Add(new TextBlock{Text=suffix,FontFamily=CardFont,FontSize=38,
            Margin=new Thickness(6,0,0,16),VerticalAlignment=VerticalAlignment.Bottom,Foreground=Paint(accent)});
        var box=new Viewbox{Width=w,Height=h,Child=row};
        System.Windows.Automation.AutomationProperties.SetName(box,time+suffix);
        Put(box,x,y);return true;
    }
}
