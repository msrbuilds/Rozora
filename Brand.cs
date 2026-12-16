using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;

static class RozoraBrand {
    static Color ColorFor(string value){return (Color)ColorConverter.ConvertFromString(value);}
    static readonly Dictionary<string,DrawingImage> cache=new Dictionary<string,DrawingImage>();
    // The bundled artwork uses filled paths and two-stop or three-stop linear gradients.
    public static DrawingImage Artwork(string resource,string ink=null){
        string key=resource+ink;
        if(cache.ContainsKey(key)) return cache[key];
        var doc=new XmlDocument {XmlResolver=null};
        using(var stream=typeof(RozoraBrand).Assembly.GetManifestResourceStream(resource))
            doc.Load(stream);
        var colors=new Dictionary<string,Brush>();
        foreach(XmlElement el in doc.GetElementsByTagName("linearGradient")){
            var gradient=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(
                XmlConvert.ToDouble(el.GetAttribute("x2")),XmlConvert.ToDouble(el.GetAttribute("y2")))};
            foreach(XmlElement stop in el.GetElementsByTagName("stop"))
                gradient.GradientStops.Add(new GradientStop(ColorFor(stop.GetAttribute("stop-color")),XmlConvert.ToDouble(stop.GetAttribute("offset"))));
            colors["url(#"+el.GetAttribute("id")+")"]=gradient;
        }
        var group=new DrawingGroup();
        using(var ctx=group.Open()){
            ctx.DrawRectangle(Brushes.Transparent,null,Rect.Parse(doc.DocumentElement.GetAttribute("viewBox")));
            foreach(XmlElement path in doc.GetElementsByTagName("path")){
                string fill=path.GetAttribute("fill");
                Brush brush;
                if(!colors.TryGetValue(fill,out brush))
                    brush=new SolidColorBrush(ColorFor(fill=="#102438" && ink!=null?ink:fill));
                ctx.DrawGeometry(brush,null,Geometry.Parse(path.GetAttribute("d")));
            }
        }
        var image=new DrawingImage(group);
        image.Freeze();
        return cache[key]=image;
    }
}
