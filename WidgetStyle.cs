using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Clock {
    static readonly FontFamily widgetFont=new FontFamily("Segoe UI Variable Text, Segoe UI");
    // Draw on a 24-unit grid. The same stroke and inset are used at every scale.
    static string Symbol(Card c){
        switch(c){
            case Card.Qibla:return "M12 2A10 10 0 1 1 11.99 2 M16 7L14 14L7 17L10 10Z";
            case Card.Quran:case Card.Hadith:return "M12 6Q7 3 2 5V19Q7 17 12 20Q17 17 22 19V5Q17 3 12 6V20";
            case Card.Tasbeeh:return "M12 2A8 8 0 1 1 11.99 2 M12 18V22 M9 22L12 18L15 22";
            case Card.PrayerLog:return "M3 12L9 18L21 5";
            case Card.Hijri:case Card.IslamicEvents:case Card.AzanAlerts:case Card.Ramadan:case Card.Fasting:
            case Card.Azan:return "M20 15A9 9 0 0 1 9 3A9.5 9.5 0 1 0 20 15Z M17 3V9 M14 6H20";
            case Card.SystemStats:return "M4 18V11 M10 18V5 M16 18V8 M22 18V3";
            case Card.Network:return "M2 8Q12 -1 22 8 M5 12Q12 5 19 12 M8 16Q12 12 16 16 M12 20V19";
            case Card.Spotify:case Card.Ambient:return "M9 17V6L20 3V14 M9 17A3.5 3 0 1 1 2 17A3.5 3 0 1 1 9 17 M20 14A3.5 3 0 1 1 13 14A3.5 3 0 1 1 20 14";
            case Card.Day:case Card.Activity:case Card.World:return "M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M12 6V12L16 14";
            case Card.Outlook:case Card.Gmail:return "M5 4H19Q22 4 22 7V17Q22 20 19 20H5Q2 20 2 17V7Q2 4 5 4Z M3 6L12 13L21 6";
            case Card.Docker:return "M3 4H21V12H3Z M3 12H21V20H3Z M7 8H9 M7 16H9";
            case Card.Expiry:return "M5 10H19V21H5Z M8 10V7A4 4 0 0 1 16 7V10 M12 14V17";
            case Card.ApiCosts:return "M12 2V22 M18 7Q18 5 12 5Q6 5 6 9Q6 12 12 12Q18 12 18 15Q18 19 12 19Q6 19 6 17";
            case Card.GoogleCalendar:case Card.OutlookCalendar:case Card.Agenda:return "M5 5H19Q21 5 21 7V19Q21 21 19 21H5Q3 21 3 19V7Q3 5 5 5Z M7 2V7 M17 2V7 M3 10H21 M8 15H10 M14 15H16";
            case Card.Unified:return "M3 5H5 M3 12H5 M3 19H5 M10 5H21 M10 12H21 M10 19H17";
            case Card.Kanban:return "M3 4H7V19H3Z M10 4H14V13H10Z M17 4H21V16H17Z";
            case Card.Tasks:case Card.Todoist:case Card.Habits:return "M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M8 12L11 15L16 9";
            case Card.Repository:case Card.Deployments:case Card.GitHub:case Card.Pulse:return "M6 8V16 M6 14Q18 14 18 8 M9 5A3 3 0 1 1 3 5A3 3 0 1 1 9 5 M9 19A3 3 0 1 1 3 19A3 3 0 1 1 9 19 M21 5A3 3 0 1 1 15 5A3 3 0 1 1 21 5";
            case Card.Codex:return "M8 6L2 12L8 18 M16 6L22 12L16 18 M14 3L10 21";
            case Card.Claude:return "M12 2V22 M2 12H22 M5 5L19 19 M19 5L5 19 M3 8L21 16 M16 3L8 21";
            case Card.Grok:return "M20 9A9 9 0 1 1 15 4 M21 3L9 15 M14 5L21 3L19 10";
            case Card.Launcher:return "M3 3H10V10H3Z M14 3H21V10H14Z M3 14H10V21H3Z M14 14H21V21H14Z";
            case Card.MediaPlayer:case Card.Watch:return "M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M10 8L16 12L10 16Z";
            case Card.QuickControls:case Card.Mixer:return "M3 7H6 M12 7H21 M3 17H12 M18 17H21 M12 7A3 3 0 1 1 6 7A3 3 0 1 1 12 7 M18 17A3 3 0 1 1 12 17A3 3 0 1 1 18 17";
            case Card.Search:return "M17 10A7 7 0 1 1 3 10A7 7 0 1 1 17 10 M15 15L21 21";
            case Card.Uptime:case Card.Incidents:case Card.Processes:case Card.Health:return "M2 12H7L10 4L14 20L17 12H22";
            case Card.Battery:return "M2 6H19V18H2Z M22 10V14 M6 10V14 M10 10V14";
            case Card.AirQuality:return "M3 7H12A2.5 2.5 0 1 0 9.5 4.5 M2 12H18A3 3 0 1 0 15 9 M5 17H13A2.5 2.5 0 1 1 10.5 19.5";
            case Card.Hourly:return "M17 18H6A4 4 0 0 1 6 10A6 6 0 0 1 18 10A4 4 0 0 1 17 18Z";
            case Card.Sky:return "M20 15A9 9 0 0 1 9 3A9.5 9.5 0 1 0 20 15Z";
            case Card.Garden:return "M12 21V14Q3 14 3 6Q12 6 12 14 M12 16Q12 3 21 3Q21 12 12 12 M6 21H18";
            case Card.Breaks:return "M4 9H17V14Q17 21 10 21Q4 21 4 14Z M17 10H19A3 3 0 1 1 17 16 M8 3V5 M13 3V5";
            case Card.Storage:return "M3 14L6 5H18L21 14V19H3Z M3 14H21 M16 16.5H17";
            case Card.Meeting:return "M3 6H15V18H3Z M15 10L21 7V17L15 14";
            case Card.Countdown:case Card.Work:return "M20 14A8 8 0 1 1 4 14A8 8 0 1 1 20 14 M9 2H15 M12 2V6 M12 14L15 10 M18 8L20 6";
            case Card.Currency:return "M3 8H21L16 3 M21 16H3L8 21";
            case Card.Calculator:return "M4 3H20V21H4Z M8 7H16 M8 12H9 M15 12H16 M8 17H9 M15 17H16";
            case Card.Spectrum:return "M3 10V14 M7 5V19 M12 2V22 M17 7V17 M21 10V14";
            case Card.Photos:case Card.Memories:return "M3 4H21V20H3Z M3 17L9 11L13 15L16 12L21 17 M15 8H16";
            case Card.Cricket:case Card.Sports:return "M21 12A9 9 0 1 1 3 12A9 9 0 1 1 21 12 M3 12H21 M12 3V21 M6 5Q12 12 6 19 M18 5Q12 12 18 19";
            case Card.Discovery:return "M12 2L15 9L22 12L15 15L12 22L9 15L2 12L9 9Z";
            default:return "M5 3H15L20 8V21H5Z M14 3V9H20 M9 13H16 M9 17H14";
        }
    }
    static readonly Dictionary<Card,Geometry> icons=new Dictionary<Card,Geometry>();
    string Tint(Card c){
        if(CustomAccent!=null || ThemeFor(currentCard)=="Monochrome" || ThemeFor(currentCard)=="Neon")return accent;
        switch(c){
            case Card.Hadith:case Card.Ramadan:return lavender;
            case Card.Quran:case Card.Fasting:case Card.IslamicEvents:return gold;
            case Card.AzanAlerts:case Card.Qibla:return blue;
            case Card.PrayerLog:return green;
            case Card.Todoist:case Card.Gmail:case Card.Breaks:return lightInkPalette?"#AB3546":"#FF989D";
            case Card.GoogleCalendar:case Card.OutlookCalendar:case Card.Network:case Card.Weather:case Card.Hourly:return blue;
            case Card.Kanban:case Card.GitHub:case Card.Work:case Card.MediaPlayer:case Card.Spectrum:return lavender;
            case Card.Notion:return ink;
            case Card.Day:case Card.Notes:case Card.Sky:case Card.Calculator:return gold;
            case Card.Spotify:case Card.Garden:case Card.Habits:return green;
            default:return accent;
        }
    }
    void HeaderIcon(Grid header,Card card,string color){
        if(header is MatrixGrid){((MatrixGrid)header).heading=true;color=accent;}
        if(ThemeFor(card)==glass)color=lightInkPalette?"#08334B":"#F1FBFF";
        Geometry g;
        if(!icons.TryGetValue(card,out g)){
            g=Geometry.Parse(Symbol(card));g.Freeze();icons[card]=g;
        }
        var line=new System.Windows.Shapes.Path{Data=g,Stroke=Paint(color),StrokeThickness=1.85,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
        var canvas=new Canvas{Width=24,Height=24,Children={line},FlowDirection=FlowDirection.LeftToRight};
        var wash=Paint(color);wash.Opacity=ThemeFor(card)==glass?.18:.13;
        var badge=new Border{Background=wash,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,
            IsHitTestVisible=false,Child=new Viewbox{Child=canvas}};
        header.Children.Add(badge);
        SizeBadge(header);
    }
    static void SizeBadge(Grid header){
        var badge=header.Children.Count==2?header.Children[1] as Border:null;
        if(badge==null)return;
        double side=Math.Min(44,header.Height*.91);
        badge.Width=badge.Height=side;badge.Padding=new Thickness(side*.17);
        badge.CornerRadius=new CornerRadius(side*.30);
        CardText(header).Margin=new Thickness(side+12,0,0,0);
    }
    static readonly FontFamily actionFont=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    static string ActionGlyph(string label){
        switch(label){
            case "Retry":case "Refresh":case "Refresh daylight":case "Checking…":return "\uE72C";
            case "Start":case "Play":case "Start visualizer":return "\uE768";
            case "Pause":return "\uE769";
            case "Stop":case "Stop session":case "Stop visualizer":case "Stop sync":return "\uE71A";
            case "Reset":case "Restart":case "Undo":return "\uE7A7";
            case "5 min break":return "\uE916";
            case "25 min focus":case "Interval":case "24 hours":return "\uE917";
            case "Set up":case "Edit":case "Edit note":case "Edit shortcuts":case "Edit agenda":case "Edit events":return "\uE70F";
            case "Count":case "New puzzle":case "Add items":return "\uE710";
            case "Next":case "Next sound":return "\uE76C";
            case "Prev":return "\uE76B";
            case "Details":case "View":case "Watchlist":case "Projects":case "Top 3":case "Open board":return "\uE8FD";
            case "Connect":case "Reconnect":case "Connect Outlook":return "\uE77B";
            case "Cancel":return "\uE711";
            case "Clear":case "Stop & clear":return "\uE74D";
            case "Start capture":return "\uE7C8";
            case "Done":return "\uE73E";
            case "Copy":return "\uE8C8";
            case "Pin locally":return "\uE718";
            case "Unpin":return "\uE77A";
            case "Source":case "Display":return "\uE7F4";
            case "Mute":return "\uE74F";
            case "Unmute":return "\uE767";
            case "Alerts":return "\uEA8F";
            case "Choose folder":case "Folder":case "Files":return "\uE8B7";
            case "Apps":case "Sliding tiles":case "Mini Sudoku":return "\uECA5";
            case "Web":case "Time zones":return "\uE774";
            case "City":case "Main city":return "\uE707";
            case "By CPU":case "By RAM":case "Cricket":case "Football":case "Convert":return "\uE8AB";
            case "Adjust":case "Mix":return "\uE9E9";
            case "Calculate":return "\uE8EF";
            case "Reveal":return "\uE7B3";
            case "Question":return "\uE897";
            case "Check latency":return "\uE701";
            case "Speed test":return "\uE9D9";
            case "Pakistan ↗":return "\uE787";
            case "Join ↗":return "\uE714";
            case "View usage ↗":return "\uE9D2";
            case "Open Spotify":return "\uE8D6";
            default:return label.Length==1 && label[0]>=0xE000?label:"\uE8A7";
        }
    }
    // Keep the original command, keyboard binding and automation name. Only the visual changes.
    static void IconButton(Button b,double x,double y,double side,Brush color){
        string label=b.Content is TextBlock?((TextBlock)b.Content).Text:(string)b.Content;
        string name=System.Windows.Automation.AutomationProperties.GetName(b);
        if(String.IsNullOrEmpty(name))name=label;
        if(label=="By CPU")name="Sorted by CPU. Switch to RAM";
        if(label=="By RAM")name="Sorted by RAM. Switch to CPU";
        if(label=="Source")name="Switch media source";
        if(label=="5 min break" || label=="25 min focus")name="Switch to "+label;
        System.Windows.Automation.AutomationProperties.SetName(b,name);
        var hint=b.ToolTip as string;
        if(!String.IsNullOrEmpty(hint) && hint!=name && !hint.StartsWith(name+"\n"))name+="\n"+hint;
        b.ToolTip=name;
        ToolTipService.SetInitialShowDelay(b,250);
        ToolTipService.SetShowOnDisabled(b,true);
        Place(b,x,y,side,side);
        b.Padding=new Thickness(0);
        b.Background=Brushes.Transparent;
        b.Foreground=color;
        var frame=new FrameworkElementFactory(typeof(Border));
        frame.Name="Frame";
        string style=(string)b.GetValue(CardStyleProperty);
        frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(side*(style==matrix?.18:style==glass?.5:.32)));
        var wash=color.Clone();wash.Opacity=.09;
        if(style==glass){
            frame.SetValue(Border.BorderBrushProperty,Paint("#57FFFFFF"));
            frame.SetValue(Border.BorderThicknessProperty,new Thickness(1.2));
            frame.SetValue(Border.BackgroundProperty,new LinearGradientBrush(ColorOf("#44FFFFFF"),ColorOf("#19092542"),72));
        }else frame.SetValue(Border.BackgroundProperty,wash);
        var glyph=new FrameworkElementFactory(typeof(TextBlock));
        glyph.SetValue(TextBlock.TextProperty,ActionGlyph(label=="Next"&&b.FlowDirection==FlowDirection.RightToLeft?"Prev":label));
        glyph.SetValue(TextBlock.FontFamilyProperty,actionFont);
        glyph.SetValue(TextBlock.FontWeightProperty,FontWeights.Normal);
        glyph.SetValue(TextBlock.FontSizeProperty,side*.54);
        glyph.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        glyph.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        frame.AppendChild(glyph);
        var template=new ControlTemplate(typeof(Button)){VisualTree=frame};
        foreach(var prop in new[]{UIElement.IsMouseOverProperty,UIElement.IsKeyboardFocusedProperty,Button.IsPressedProperty}){
            var highlight=color.Clone();highlight.Opacity=prop==Button.IsPressedProperty?.36:.21;
            var trigger=new Trigger{Property=prop,Value=true};
            trigger.Setters.Add(new Setter(Border.BackgroundProperty,highlight,"Frame"));
            template.Triggers.Add(trigger);
        }
        var hidden=new Trigger{Property=HideIconsProperty,Value=true};
        hidden.Setters.Add(new Setter(UIElement.OpacityProperty,0d,"Frame"));
        template.Triggers.Add(hidden);
        b.Template=template;
    }
    static double Toolbar(Button[] buttons,double right,double y,double side,Brush color){
        for(int i=buttons.Length-1;i>=0;i--){
            right-=side;
            IconButton(buttons[i],right,y,side,color);
            right-=8;
        }
        return right;
    }
    static Brush HeaderTone(Grid title){
        var badge=title.Children.OfType<Border>().FirstOrDefault();
        if(badge==null)return CardText(title).Foreground;
        var hue=badge.Background.Clone();hue.Opacity=1;return hue;
    }
    static void ActionHeader(Grid title,Button[] buttons,double width,double pad,double height,double font){
        double end=Toolbar(buttons,width-24,pad,height,HeaderTone(title));
        TypeRow(title,24,pad,end-28,height,font,TextAlignment.Left);
    }
    static Brush SurfaceBrush(bool light){
        var fill=new LinearGradientBrush(ColorOf(light?"#FFFFFF":"#1C293C"),ColorOf(light?"#F5F8FC":"#111D2E"),68);
        fill.Freeze();return fill;
    }
    static readonly Brush lightSurface=SurfaceBrush(true),darkSurface=SurfaceBrush(false);
    Brush WidgetFill {get{return opt.light?lightSurface:darkSurface;}}
}
