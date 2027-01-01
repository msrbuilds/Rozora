using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Clock {
    // Render into isolated canvases so browsing never changes a live card or its profile.
    Clock ClockSamples(Card key){
        var sample=new Clock(true);
        sample.opt.light=opt.light;
        sample.opt.military=IsCopy(key)?copies[key].opt.military:opt.military;
        sample.opt.cardTheme=ThemeFor(key);
        sample.opt.matrixAccent=opt.matrixAccent;
        sample.opt.cardColor=FillFor(key);
        sample.opt.cardOpacity=1;
        sample.opt.look.cards["Clock"]=Decor(key).Clone();
        sample.BeginCard(Card.Clock);
        return sample;
    }
    FrameworkElement FaceTile(string mode,double height){
        var time=new DateTime(2026,1,1,10,08,0);
        opt.look.cards["Clock"].clock=mode;
        face=new Canvas{Width=480,Height=mode=="Analog"?300:190};
        if(!CustomTime(time,0,0,face.Width,face.Height)){
            var digits=CardText(Label("10:08",0,0,480,190,156,ink,true,true));
            if(!opt.military)digits.Inlines.Add(new System.Windows.Documents.Run(" AM"){Foreground=Paint(accent),FontSize=38});
        }
        var style=ThemeFor(Card.Clock);
        var tile=new ThemeSurface{style=style,light=lightInkPalette,CornerRadius=new CornerRadius(8),
            Background=ThemePaint(style,lightInkPalette,opt.cardColor,opt.cardColor==null?WidgetFill:Paint(opt.cardColor)),
            Padding=new Thickness(6),Child=new Viewbox{Child=face}};
        var frame=new Border{Height=height,CornerRadius=new CornerRadius(8),Child=tile,IsHitTestVisible=false};
        if(style==glass)frame.Background=new LinearGradientBrush(ColorOf("#116594"),ColorOf("#AF5684"),25);
        return frame;
    }
    static UniformGrid PreviewGrid(int columns,double minWidth){
        var grid=new UniformGrid{Columns=columns,Margin=new Thickness(-3,8,-3,8)};
        grid.SizeChanged+=(s,e)=>{
            int count=e.NewSize.Width<minWidth?(columns+1)/2:columns;
            if(grid.Columns!=count)grid.Columns=count;
        };
        return grid;
    }
    void ClockChoices(){
        Group("Clock face");
        var strip=PreviewGrid(5,450);
        var sample=ClockSamples(Card.Clock);
        foreach(var mode in faces){
            var chosen=opt.look.clock==mode;
            var stack=new StackPanel();
            stack.Children.Add(sample.FaceTile(mode,72));
            var label=CopyText(mode,12.5,chosen?"#00665D":"#163049",true);
            label.HorizontalAlignment=HorizontalAlignment.Center;
            label.Margin=new Thickness(0,5,0,1);stack.Children.Add(label);
            var button=PanelButton(mode,()=>{opt.look.clock=mode;SaveView();RefreshSettings();});
            button.Content=stack;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            button.Margin=new Thickness(3);button.Padding=new Thickness(4);
            button.Background=Paint(chosen?"#BCEFE5":"#F3F6F9");
            AutomationProperties.SetName(button,mode+" clock"+(chosen?", selected":""));
            strip.Children.Add(button);
        }
        sample.Close();
        settingsGroup.Children.Add(strip);
        if(Decor(Card.Clock).clock!=null)
            Row("This clock uses "+FaceName,PanelButton("Use shared face",()=>{
                Decor(Card.Clock).clock=null;SaveView();RefreshSettings();
            }),"The selection above applies to clocks using the shared face.");
    }
    static BitmapSource TemplateImage(Clock sample,int index){
        var profile=TemplateProfile(index,sample.FaithRtl);
        sample.Width=1120;sample.Height=630;
        sample.opt.hidden=profile.hidden;sample.opt.added=profile.added;
        sample.opt.cardOpacity=profile.cardOpacity;sample.opt.cardTheme=profile.cardTheme;
        sample.opt.look=profile.look;sample.opt.positions=profile.positions;
        sample.Draw(sample.Now);
        return RenderWorkspace(sample);
    }
    static BitmapSource RenderWorkspace(Clock sample){
        var board=(FrameworkElement)sample.Content;
        var size=new Size(sample.Width,sample.Height);
        board.Measure(size);board.Arrange(new Rect(size));board.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(board);bitmap.Freeze();
        return bitmap;
    }
    static Image TemplatePicture(BitmapSource source){
        var image=new Image{Source=source,Stretch=Stretch.Uniform,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        return image;
    }
    void TemplateControls(){
        Group("Start from a template");
        var note=CopyText("Select a dashboard to enlarge it. Previews use sample data.",13,"#576B80");
        note.Margin=new Thickness(0,12,0,0);settingsGroup.Children.Add(note);
        var grid=PreviewGrid(2,390);
        var sample=SampleDashboard();
        sample.opt.military=opt.military;
        foreach(int index in Enumerable.Range(0,sets.Length)){
            var source=TemplateImage(sample,index);
            var name=templateNames[index];
            var stack=new StackPanel();
            stack.Children.Add(TemplatePicture(source));
            var caption=new DockPanel{Margin=new Thickness(5,6,5,3)};
            var count=CopyText(sets[index].Length+" widgets",12,"#53667B");
            DockPanel.SetDock(count,Dock.Right);caption.Children.Add(count);
            caption.Children.Add(CopyText(name,14,"#163049",true));stack.Children.Add(caption);
            var button=PanelButton(name,()=>ShowTemplate(index,source));
            button.Content=stack;button.Padding=new Thickness(5);button.Margin=new Thickness(3);
            button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            button.Background=Paint("#F1F5F8");
            button.ToolTip="Preview "+name;
            AutomationProperties.SetName(button,"Preview "+name+" dashboard");
            grid.Children.Add(button);
        }
        sample.Close();settingsGroup.Children.Add(grid);
    }
    Window TemplateWindow(int index,BitmapSource source){
        string name=templateNames[index];
        var area=SystemParameters.WorkArea;
        var dialog=new Window{Title=name+" dashboard preview",Icon=Icon,Owner=settingsWindow,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=Math.Min(1050,area.Width*.92),
            Height=Math.Min(770,area.Height*.92),MinWidth=420,MinHeight=350,Background=Paint("#F6F7F9")};
        var body=new DockPanel{Margin=new Thickness(20)};
        dialog.Content=body;
        var heading=CopyText(name,23,"#102639",true);
        heading.Margin=new Thickness(0,0,0,12);DockPanel.SetDock(heading,Dock.Top);body.Children.Add(heading);
        var footer=new StackPanel{Margin=new Thickness(0,12,0,0)};
        DockPanel.SetDock(footer,Dock.Bottom);body.Children.Add(footer);
        footer.Children.Add(CopyText(String.Join("  ·  ",sets[index].Select(c=>c==Card.Clock?"Clock":cardNames[(int)c])),14,"#163049",true));
        footer.Children.Add(CopyText("Sample data shown. A new profile uses your existing data and connections.",13,"#53667B"));
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        var back=PanelButton("Back",()=>dialog.Close());back.IsCancel=true;actions.Children.Add(back);
        var create=PanelButton("Create profile…",()=>dialog.DialogResult=true);
        create.Margin=new Thickness(8,0,0,0);create.Background=Paint("#BCEFE5");
        actions.Children.Add(create);footer.Children.Add(actions);
        body.Children.Add(TemplatePicture(source));
        return dialog;
    }
    void ShowTemplate(int index,BitmapSource source){
        if(TemplateWindow(index,source).ShowDialog()==true)
            ChooseProfileName("New "+templateNames[index]+" profile",n=>LoadProfile(n,TemplateProfile(index,FaithRtl)));
    }
}
