using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;

partial class Clock {
    void PersonalMenu(ContextMenu menu,Card key){
        var d=Decor(key);
        Action<Action<Decoration>> edit=change=>{
            var next=d.Clone();change(next);opt.look.cards[key.ToString()]=next;SaveView();RefreshSettings();
        };
        var options=new MenuItem{Header="Personalize"};
        var type=new MenuItem{Header="Typeface"};
        foreach(var f in new string[]{null}.Concat(fonts))Command(type,f??"Default",()=>edit(v=>v.font=f),d.font==f);
        options.Items.Add(type);
        var corners=new MenuItem{Header="Corners"};
        foreach(var r in radii)Command(corners,r<0?"Automatic":r==0?"Square":r.ToString(),()=>edit(v=>v.radius=r),d.radius==r);
        options.Items.Add(corners);
        var colors=new MenuItem{Header="Accent"};
        Command(colors,"Theme default",()=>edit(v=>v.accent=null),d.accent==null);
        foreach(var color in new[]{"#65E6CB","#68B6FF","#BB9BFF","#FF849B","#FFCB69","#00665D","#523199"})
            Command(colors,color,()=>edit(v=>v.accent=color),d.accent==color).Icon=Swatch(color);
        Command(colors,"Custom…",()=>Dispatcher.BeginInvoke(new Action(()=>{
            using(var picker=new System.Windows.Forms.ColorDialog{FullOpen=true}){
                picker.Color=System.Drawing.ColorTranslator.FromHtml(d.accent??"#65E6CB");
                if(picker.ShowDialog()==System.Windows.Forms.DialogResult.OK)
                    edit(v=>v.accent=String.Format("#{0:X2}{1:X2}{2:X2}",picker.Color.R,picker.Color.G,picker.Color.B));
            }
        })));
        options.Items.Add(colors);
        if(Kind(key)==Card.Clock){
            var clock=new MenuItem{Header="Clock face"};
            var previews=ClockSamples(key);
            foreach(var f in new string[]{null}.Concat(faces)){
                string title=f??"Use shared face";
                var option=Command(clock,title,()=>edit(v=>v.clock=f),d.clock==f);
                var line=new StackPanel{Orientation=Orientation.Horizontal};
                var sample=previews.FaceTile(f??opt.look.clock,44);
                sample.Width=96;sample.Margin=new Thickness(0,2,12,2);
                line.Children.Add(sample);line.Children.Add(new TextBlock{Text=title,VerticalAlignment=VerticalAlignment.Center});
                option.Header=line;
                System.Windows.Automation.AutomationProperties.SetName(option,title);
            }
            previews.Close();
            options.Items.Add(clock);
        }
        Command(options,"Reset personalization",()=>{opt.look.cards.Remove(key.ToString());SaveView();RefreshSettings();});
        menu.Items.Add(options);
        if(opt.layout==3){
            var sizes=new MenuItem{Header=Floating(key)?"Size":"Size in editor"};
            foreach(var size in sizeNames)Command(sizes,size,()=>ApplySize(key,Array.IndexOf(sizeNames,size)));
            menu.Items.Add(sizes);
        }
    }
    void ChooseWallpaper(){
        var file=new Microsoft.Win32.OpenFileDialog{Title="Choose dashboard wallpaper",Filter="Local picture|*.jpg;*.jpeg;*.png;*.bmp"};
        if(file.ShowDialog(settingsWindow)!=true)return;
        try{
            wallpaperImage=LoadBackground(file.FileName);
            cachedPath=opt.wallpaperFile=file.FileName;
            opt.look.wall="Image";SaveView();RefreshSettings();
        }catch(Exception ex){MessageBox.Show(settingsWindow,"Could not load the picture. "+ex.Message,Title);}
    }
    void StudioControls(){
        var p=opt.look;
        Group("Widget details");

        Switch("Reveal actions on hover",p.hover,b=>{p.hover=b;SaveView();},"Keyboard focus also reveals the icons.");
        Group("Automatic themes");
        Switch("Follow dashboard time",p.auto,b=>{p.auto=b;SaveView();RefreshSettings();},"Choosing a manual theme turns this off. Widget overrides stay in place.");
        foreach(bool day in new[]{true,false}){
            string name=day?"Day":"Night";
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            var hours=Enumerable.Range(0,24).Where(i=>i!=(day?p.evening:p.morning)).ToArray();
            line.Children.Add(Choice(name+" starts",hours.Select(v=>v.ToString("00")+":00").ToArray(),Array.IndexOf(hours,day?p.morning:p.evening),
                i=>{if(day)p.morning=hours[i];else p.evening=hours[i];SaveView();RefreshSettings();}));
            line.Children.Add(Choice(name+" style",styles,Array.IndexOf(styles,day?p.day:p.night),
                i=>{if(day)p.day=styles[i];else p.night=styles[i];SaveView();RefreshSettings();}));
            Row(name+" begins",line);
        }
        Group("Dashboard wallpaper");
        Row("Background",Choice("Background",walls,Array.IndexOf(walls,p.wall),i=>{
            if(walls[i]=="Image"&&opt.wallpaperFile==null){ChooseWallpaper();RefreshSettings();return;}
            p.wall=walls[i];SaveView();RefreshSettings();
        }),"Dashboard opacity controls the wallpaper too.");
        Row("Local picture",PanelButton("Choose image…",ChooseWallpaper),opt.wallpaperFile==null?"Only on this device":Path.GetFileName(opt.wallpaperFile));
        Row("Blur",Choice("Blur",new[]{"Off","Soft","Medium","Strong"},Array.IndexOf(blurLevels,p.blur),i=>{p.blur=blurLevels[i];SaveView();}));
        Group("Share a theme");
        var actions=new StackPanel{Orientation=Orientation.Horizontal};
        actions.Children.Add(PanelButton("Import…",()=>ThemeFile(false)));
        actions.Children.Add(PanelButton("Export…",()=>ThemeFile(true)));
        Row("Appearance only",actions,"Excludes local pictures, copies, accounts and layout.");
    }
    public class ThemeFileData {
        public string format,style,color,matrixColor;
        public bool light;
        public double opacity,foreground,panels;
        public Personalization look;
        public Dictionary<string,string> themes,colors;
        public Dictionary<string,double> alpha;
    }
    static Dictionary<string,T> Originals<T>(Dictionary<string,T> values){
        return values.Where(x=>AllIds.Contains(x.Key)).ToDictionary(x=>x.Key,x=>x.Value);
    }
    string ExportTheme(){
        var look=json.Deserialize<Personalization>(json.Serialize(opt.look));
        look.cards=Originals(look.cards);
        if(look.wall=="Image")look.wall="Plain";
        return json.Serialize(new ThemeFileData{format="rozora-theme-1",style=opt.cardTheme,color=opt.cardColor,
            matrixColor=opt.matrixAccent,light=opt.light,opacity=opt.opacity,foreground=opt.foregroundOpacity,panels=opt.cardOpacity,
            look=look,themes=Originals(opt.cardThemes),colors=Originals(opt.cardColors),alpha=Originals(opt.cardOpacities)});
    }
    static ThemeFileData ReadTheme(string text){
        var t=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=8}.Deserialize<ThemeFileData>(text);
        if(t==null||t.format!="rozora-theme-1"||!styles.Contains(t.style)||!ValidLook(t.look)||t.look.wall=="Image"||
            t.look.cards.Keys.Any(k=>!AllIds.Contains(k))||t.color!=null&&!ValidColor(t.color)||t.matrixColor!=null&&!ValidColor(t.matrixColor)||
            !(t.opacity>=0&&t.opacity<=1&&t.foreground>=.1&&t.foreground<=1&&t.panels>=0&&t.panels<=1)||
            t.themes==null||t.themes.Any(x=>!AllIds.Contains(x.Key)||!styles.Contains(x.Value))||
            t.colors==null||t.colors.Any(x=>!AllIds.Contains(x.Key)||!ValidColor(x.Value))||
            t.alpha==null||t.alpha.Any(x=>!AllIds.Contains(x.Key)||!(x.Value>=0&&x.Value<=1)))
            throw new InvalidDataException("Invalid Rozora theme.");
        return t;
    }
    static void PreserveCopies<T>(Dictionary<string,T> source,Dictionary<string,T> destination){
        foreach(var pair in source)if(!AllIds.Contains(pair.Key))destination[pair.Key]=pair.Value;
    }
    void ApplyTheme(ThemeFileData t){
        PreserveCopies(opt.look.cards,t.look.cards);PreserveCopies(opt.cardColors,t.colors);
        PreserveCopies(opt.cardThemes,t.themes);PreserveCopies(opt.cardOpacities,t.alpha);
        opt.look=t.look;opt.light=t.light;opt.cardTheme=t.style;opt.cardColor=t.color;opt.matrixAccent=t.matrixColor;
        opt.opacity=t.opacity;opt.foregroundOpacity=t.foreground;opt.cardOpacity=t.panels;
        opt.cardThemes=t.themes;opt.cardColors=t.colors;opt.cardOpacities=t.alpha;
    }
    void ThemeFile(bool export){
        Microsoft.Win32.FileDialog file=export?(Microsoft.Win32.FileDialog)new Microsoft.Win32.SaveFileDialog{FileName="Rozora-theme.json"}:new Microsoft.Win32.OpenFileDialog();
        file.Filter="Rozora theme (*.json)|*.json";
        if(file.ShowDialog(settingsWindow)!=true)return;
        try{
            if(export){File.WriteAllText(file.FileName,ExportTheme());return;}
            if(new FileInfo(file.FileName).Length>65536)throw new InvalidDataException("Theme exceeds 64 KB.");
            var t=ReadTheme(File.ReadAllText(file.FileName));
            if(MessageBox.Show(settingsWindow,"Replace the active profile’s appearance with this "+t.style+" theme?",Title,MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            ApplyTheme(t);SaveView();RefreshSettings();
        }catch(Exception ex){MessageBox.Show(settingsWindow,"Could not process the theme. "+ex.Message,Title);}
    }
}
