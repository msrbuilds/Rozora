using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

class Verify {
    [STAThread] static int Main(string[] args){
#if !STORE
        if(args.Length==1 && args[0]=="--feeds")return Clock.VerifyFeeds();
        if(args.Length==1 && args[0]=="--github")return Clock.VerifyGitHub();
        if(args.Length==2) return Clock.VerifyRestart(args);
#endif
        try{
            new Application();
            #if STORE
            if(args.Length==1 && args[0]=="--artwork"){StoreArtwork.Render(AppDomain.CurrentDomain.BaseDirectory);return 0;}
            #endif
            if(args.Length==1 && args[0]=="--speed-test")Clock.VerifyNetworkSpeed();
            else if(args.Length==1 && args[0]=="--system-test")Clock.VerifySystem();
            else if(args.Length==1 && args[0]=="--freedom")Clock.VerifyFreedom(true);
            else if(args.Length==1 && args[0]=="--media-live")Clock.VerifyLiveMedia();
            else if(args.Length==1 && args[0]=="--everyday-live")Clock.VerifyEverydayLive();
            else if(args.Length==1 && args[0]=="--developer-live")Clock.VerifyDeveloperLive();
            else if(args.Length==1 && args[0]=="--theme-catalog")Clock.VerifyThemeCatalog();
            else if(args.Length==1 && args[0]=="--glass-live")Clock.VerifyGlassLive();
            else if(args.Length==1 && args[0]=="--tokens-live")Clock.VerifyLocalTokens();
            else if(args.Length==1 && args[0]=="--personal")Clock.VerifyPersonalization();
            else if(args.Length==1 && args[0]=="--themes")Clock.VerifyThemes();
            else if(args.Length==1 && args[0]=="--workspace")Clock.VerifyWorkspace();
            else if(args.Length==1&&args[0]=="--islamic")Clock.VerifyIslamic();
            else Clock.VerifyRelease();
            return 0;
        }
        catch(Exception ex){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"failure.txt"),ex.ToString());return 1;}
    }
}
partial class Clock {
    static void Require(bool value,string test){
        if(!value) throw new Exception(test);
    }
    static void Press(Button b){
        Require(b.IsEnabled,"Button disabled "+b.Content);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    static void ExerciseWizard(Window w){
        w.Opacity=0; w.ShowActivated=false;
        w.ContentRendered+=(s,e)=>{
            var shell=(DockPanel)w.Content;
            var buttons=(StackPanel)shell.Children[1];
            var next=(Button)buttons.Children[2];
            var body=(ScrollViewer)shell.Children[2];
            for(int i=0;i<3;i++){
                shell.UpdateLayout();
                var image=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                var visual=new System.Windows.Media.DrawingVisual();
                using(var dc=visual.RenderOpen()){
                    dc.DrawRectangle(w.Background,null,new Rect(0,0,w.ActualWidth,w.ActualHeight));
                    dc.DrawRectangle(new System.Windows.Media.VisualBrush(shell),null,new Rect(26,18,shell.ActualWidth,shell.ActualHeight));
                }
                image.Render(visual);
                var png=new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(image));
                using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"step"+i+".png"))) png.Save(f);
                if(i==1){Press((Button)buttons.Children[0]);Press(next);}
                if(i==2){
                    var grid=(System.Windows.Controls.Primitives.UniformGrid)((StackPanel)body.Content).Children[2];
                    foreach(CheckBox check in grid.Children) check.IsChecked=false;
                    Require(!next.IsEnabled,"Empty dashboard");
                    ((CheckBox)grid.Children[0]).IsChecked=true;
                }
                Press(next);
            }
        };
    }
#if !STORE
    internal static int VerifyRestart(string[] args){
        if(args[0]=="--complete-update"){CompleteUpdate(args[1]);return 0;}
        if(args[0]!="--updated") return 1;
        var root=AppDomain.CurrentDomain.BaseDirectory;
        if(!packageFiles.All(name=>File.Exists(Path.Combine(root,name))))return 1;
        File.WriteAllText(Path.Combine(root,"restart.ok"),args[1]);
        return 0;
    }
#endif
    void VerifySettings(string dist){
        Require(SettingsShortcut(System.Windows.Input.Key.System,System.Windows.Input.Key.F10,System.Windows.Input.ModifierKeys.None),"System F10");
        Require(!SettingsShortcut(System.Windows.Input.Key.System,System.Windows.Input.Key.F10,System.Windows.Input.ModifierKeys.Shift),"Preserve Shift+F10");
        Require(!SettingsShortcut(System.Windows.Input.Key.System,System.Windows.Input.Key.F4,System.Windows.Input.ModifierKeys.Alt),"Preserve Alt+F4");
        var dashboard=(Canvas)((Viewbox)foregroundLayer).Child;
        Press(dashboard.Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Dashboard settings"));
        Require(settingsWindow!=null && widgetSwitches.Count==11,"Gear opens all widget switches");
        var keyEvent=new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
            PresentationSource.FromVisual(settingsWindow),Environment.TickCount,System.Windows.Input.Key.F10){
            RoutedEvent=System.Windows.Input.Keyboard.PreviewKeyDownEvent};
        settingsWindow.Close();
        dashboard.RaiseEvent(keyEvent);
        Require(keyEvent.Handled && settingsWindow!=null && settingsPage==0,"F10 opens Widgets from dashboard");
        for(int i=0;i<categories.Length;i++){
            Press(categories[i]);
            Require(settingsPage==i,"Sidebar navigation");
            settingsWindow.UpdateLayout();
            CapturePanel(Path.Combine(dist,"panel"+i+".png"));
        }
        OpenSettings();
        var group=settingsBody.Children.OfType<Border>().First();
        var row=(DockPanel)((StackPanel)group.Child).Children[0];
        var toggle=(System.Windows.Controls.Primitives.ToggleButton)row.Children[0];
        toggle.IsChecked=false;
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(!Enabled("Clock") && HasCenter,"Switch only hides clock");
        foreach(Card c in AppearanceCards()){
            var menu=ContextFor(c);
            var entries=menu.Items.OfType<MenuItem>().ToArray();
            Require(!entries.Any(x=>Equals(x.Header,"Start with Windows")),"Card menu scope");
            if(c!=Card.Spotify) continue;
            var panel=entries.Select(x=>x.Header).OfType<StackPanel>().Single();
            panel.Children.OfType<Slider>().Single().Value=42;
            Require(CardAlpha(c)==.42 && CardAlpha(Card.Activity)==opt.cardOpacity,"Opacity scope");
            Require(json.Deserialize<Options>(File.ReadAllText(settings)).cardOpacities["Spotify"]==.42,"Persistent opacity");
            entries.Single(x=>Equals(x.Header,"Use shared opacity")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Require(CardAlpha(c)==opt.cardOpacity,"Opacity reset");
            entries.Single(x=>Equals(x.Header,"Hide this card")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Require(!Enabled("Spotify") && cardLayer.Children.Count==8,"Hide card");
        }
        var show=ContextFor(null).Items.OfType<MenuItem>().Single(x=>Equals(x.Header,"Show widget"));
        show.Items.OfType<MenuItem>().Single(x=>Equals(x.Header,"Spotify player")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Require(Enabled("Spotify") && cardLayer.Children.Count==9,"Restore card");
        Require(SetWidgets(CardWidgets(Card.Clock),false) && !HasCenter,"Hide center");
        Require(SetWidgets(widgetIds.Where(id=>id!="Spotify").ToArray(),false),"Only Spotify");
        Require(!widgetSwitches[Array.IndexOf(widgetIds,"Spotify")].IsEnabled,"Protect last switch");
        Require(!SetWidgets(widgetIds,false),"Prevent empty dashboard");
        SetWidgets(widgetIds,true);
        settingsWindow.Close();
    }
    void RenderBoard(string path){
        var view=(FrameworkElement)Content;
        view.Measure(new Size(Width,Height));view.Arrange(new Rect(0,0,Width,Height));view.UpdateLayout();
        var image=new RenderTargetBitmap((int)Width,(int)Height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        image.Render(view);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(image));
        using(var stream=File.Create(path))png.Save(stream);
    }
    void VerifyLayouts(string dist){
        Preview(dist);
        Width=1280;Height=720;
        ThemeSampleData();
        var widths=new[]{25,50,25};
        SetWidth(widths,0,90);
        Require(widths.SequenceEqual(new[]{70,15,15}),"Column width limits");
        for(int i=0;i<splits.Length;i++){
            Preset(i);
            if(i==2 || i==5) RenderBoard(Path.Combine(dist,"preset"+i+".png"));
            Require(cardLayer.Children.Count==9,"All cards in preset");
            var panels=cardLayer.Children.OfType<Border>().ToArray();
            foreach(var b in panels){
                var r=BoundsOf(b);
                Require(r.X>=0 && r.Right<=2520 && r.Bottom<=cardLayer.Height,"Within columns");
                Require(!panels.Any(obj=>obj!=b&&Overlap(r,BoundsOf(obj))),"Column overlap");
            }
            StartEdit();
            Require(draft.Count==11 && draft.All(p=>Fits(draft,p.Key,p.Value)),"Seed "+i);
            FinishEdit(false);
            Require(!opt.freeform,"Cancel freeform");
        }
        Preset(0);
        RenderBoard(Path.Combine(dist,"classic.png"));
        var menu=ContextFor(Card.Spotify);
        menu.Measure(new Size(1000,1500));
        int x=(int)Math.Ceiling(menu.DesiredSize.Width),y=(int)Math.Ceiling(menu.DesiredSize.Height);
        menu.Arrange(new Rect(0,0,x,y));menu.UpdateLayout();
        var shot=new RenderTargetBitmap(x*2,y*2,192,192,System.Windows.Media.PixelFormats.Pbgra32);
        shot.Render(menu);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(shot));
        using(var stream=File.Create(Path.Combine(dist,"card-menu.png")))encoder.Save(stream);
        var board=(Canvas)((Viewbox)foregroundLayer).Child;
        Press(board.Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Edit dashboard"));
        Require(Editing && cardLayer.Children.Count==11,"Edit button");
        RenderBoard(Path.Combine(dist,"editor.png"));
        foreach(Card card in draft.Keys.ToArray()){
            var before=draft[card];
            var resized=SnapRect(before,-36,-24,1,1,false);
            Require(DropCard(card,resized,false),"Resize "+card);
            UndoEdit();
            Require(draft[card]==before,"Undo "+card);
        }
        var original=draft[Card.Spotify];
        var other=draft[Card.Claude];
        Require(!DropCard(Card.Spotify,other,false),"Reject overlapping resize");
        var wide=draft[Card.Clock];
        var edge=SnapRect(wide,2500,0,0,0,false);
        Require(DropCard(Card.Clock,edge,true,new Point(other.Left+5,other.Top+5)) && draft[Card.Clock]==other,"Pointer swap");
        UndoEdit();
        Require(DropCard(Card.Spotify,other,true) && draft[Card.Claude]==original,"Swap");
        UndoEdit();
        Require(draft[Card.Spotify]==original,"Undo swap");
        var small=SnapRect(original,-90,-50,1,1,true);
        Require(DropCard(Card.Spotify,small,false),"Resize");
        FinishEdit(true);
        var saved=json.Deserialize<Options>(File.ReadAllText(settings));
        Require(saved.freeform && saved.positions.Count==11,"Persist freeform");
        opt=saved;
        StartEdit();Require(draft[Card.Spotify]==small,"Load size");
        FinishEdit(false);
        SetWidgets(new[]{"Clock"},false);
        Require(cardLayer.Children.Count==10 && Enabled("Weather"),"Separate center widgets");
        SetWidgets(new[]{"Clock"},true);
        Height=960; Width=768;Draw(Now);
        RenderBoard(Path.Combine(dist,"portrait.png"));
        Width=1280;Height=720;Draw(Now);
        RenderBoard(Path.Combine(dist,"custom.png"));
        Preset(0);
        Require(!opt.freeform && opt.positions.Count==11,"Keep custom layout");
    }
    internal static int VerifyGitHub(){
        var report=new System.Collections.Generic.List<string>();
        int failures=0;
        foreach(string name in new[]{"msrbuilds","wpacademy"}){
            try{
                var rows=GitStories(false,name,false).GetAwaiter().GetResult();
                var summary=rows.First();
                report.Add(summary.title+" | "+summary.detail+" | active days "+summary.heat.Count(n=>n>0));
                Require(summary.heat.Length==28 && summary.detail.Contains("public org event")==(name=="msrbuilds"),"Wrong activity source");
                Require(summary.source==name && summary.title.Contains(" open issue") && summary.title.Contains(" open PR"),"Missing issue or PR counts");
                Require(rows.Skip(1).All(r=>r.detail.StartsWith("Open issue")?r.url.Contains("/issues/"):r.detail.StartsWith("Open PR") && r.url.Contains("/pull/")),"Wrong GitHub item link");
                if(!summary.title.StartsWith("0 open issue"))Require(rows[1].detail.StartsWith("Open issue"),"Issue missing from Next");
                if(name=="msrbuilds")
                    Require(rows.Skip(1).All(r=>r.url.StartsWith("https://github.com/msrbuilds/",StringComparison.OrdinalIgnoreCase)),"Item outside organization");
            }catch(Exception ex){report.Add(name+" "+ex.GetBaseException().Message);failures++;}
        }
        File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"github.log"),report);
        return failures;
    }
    internal static int VerifyFeeds(){
        // Explicit network smoke test with public examples and no account credentials.
        var report=new System.Collections.Generic.List<string>();
        int failures=0;
        foreach(var card in new[]{Card.Currency,Card.News,Card.Sports,Card.Cricket,Card.Watch,Card.Memories,Card.GitHub,Card.Pulse}){
            try{
                string input=card==Card.GitHub?"octocat":card==Card.Pulse?"dotnet/runtime":DefaultInput(card);
                var rows=LoadFeed(card,input,DateTime.UtcNow,false).GetAwaiter().GetResult();
                Require(rows.Any(r=>!String.IsNullOrWhiteSpace(r.title)),"Empty response");
                if(card==Card.Watch)Require(rows.Any(r=>r.source.StartsWith("Apple")) && rows.Any(r=>r.source.StartsWith("TVmaze")),"Movie or TV source missing");
                report.Add(card+" "+rows.Count+" items"+(card==Card.GitHub?" "+rows.First().detail:""));
            }catch(Exception ex){report.Add(card+" "+ex.GetBaseException().Message);failures++;}
        }
        File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"feeds.log"),report);
        return failures;
    }
    void VerifyActionLinks(string dist){
        var original=opt;
        SampleTokens();
        opt=new Options{layout=3,cardOpacity=1,hidden=widgetIds.Where(id=>id!="Codex" && id!="Claude" && id!="Grok").ToArray()};
        Draw(Now);
        var board=(Canvas)((Viewbox)foregroundLayer).Child;
        var stack=new StackPanel{Background=Paint(dashboardColor)};
        foreach(var card in new[]{Card.Codex,Card.Claude,Card.Grok}){
            var canvas=board.Children.OfType<Canvas>().Single(x=>Equals(x.Tag,card));
            var strip=canvas.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
            Require(strip.Children.Count==(card==Card.Grok?1:4),"Token strip "+card);
            var link=canvas.Children.OfType<Button>().Single();
            link.ApplyTemplate();
            Require(link.Template.FindName("Frame",link) is Border && link.Focusable && link.ToolTip!=null && Canvas.GetTop(link)<60,"Usage toolbar "+card);
            board.Children.Remove(canvas);canvas.RenderTransform=System.Windows.Media.Transform.Identity;
            stack.Children.Add(new Border{Child=canvas,Background=WidgetFill,CornerRadius=new CornerRadius(26),Margin=new Thickness(8)});
        }
        stack.Measure(new Size(572,1000));stack.Arrange(new Rect(stack.DesiredSize));stack.UpdateLayout();
        var bmp=new RenderTargetBitmap(572,(int)stack.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(stack);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(Path.Combine(dist,"usage-links.png")))png.Save(file);
        opt=original;Draw(Now);
    }
    void VerifyCompactFocus(string dist){
        var original=opt;
        opt=new Options{layout=3,cardOpacity=1,hidden=widgetIds.Where(s=>s!="Focus").ToArray()};
        foreach(var size in new[]{new Size(488,265),new Size(310,135),new Size(275,275),new Size(480,155)}){
            foreach(bool onBreak in new[]{false,true}){
                rest=onBreak;running=false;remaining=rest?300:1500;
                Draw(Now);
                var board=(Canvas)((Viewbox)foregroundLayer).Child;
                var widget=board.Children.OfType<Canvas>().Single(x=>x.Tag is Card);
                board.Children.Remove(widget);widget.RenderTransform=System.Windows.Media.Transform.Identity;
                AdaptWidget(Card.Focus,widget,size.Width/size.Height);
                var view=new Border{Background=WidgetFill,CornerRadius=new CornerRadius(22),Child=new Viewbox{Child=widget}};
                view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();
                var buttons=widget.Children.OfType<Button>().ToArray();
                var rows=widget.Children.OfType<Grid>().ToArray();
                Require(rows.Length==3 && rows.Skip(1).All(row=>CardText(row).TextAlignment==TextAlignment.Center && Canvas.GetLeft(row)+row.Width/2==widget.Width/2),"Centered timer reading");
                Require(Canvas.GetLeft(rows[0])+rows[0].Width<=Canvas.GetLeft(buttons[0]),"Timer title clears controls");
                foreach(var b in buttons){
                    Require(Canvas.GetTop(b)+b.Height<=Canvas.GetTop(rows[1]) && b.Width==b.Height && b.ToolTip!=null,"Timer toolbar "+b.Content);
                }
                var bitmap=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(view);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                using(var file=File.Create(Path.Combine(dist,(rest?"break-":"focus-")+size.Width+"x"+size.Height+".png")))png.Save(file);
            }
        }
        rest=false;remaining=1500;opt=original;Draw(Now);
    }
    void VerifyWidgets(string dist){
        var original=opt;
        opt=new Options{layout=3,cardOpacity=1};
        Require(AllIds.Distinct().Count()==74 && AllIds.Count(Enabled)==11,"Existing layout stays unchanged");
        Require(Extras.All(x=>cardNames[(int)x.id]==x.title),"Catalog order");
        foreach(var x in Extras){
            opt.hidden=widgetIds;opt.added=new[]{x.id.ToString()};Draw(Now);
            Require(cardLayer.Children.Count==1 && surfaces[x.id].Children.Count>1,"Solo "+x.id);
            ContextFor(x.id);
            Require(!SetWidgets(opt.added,false),"Keep only widget "+x.id);
        }
        SetWidgets(AllIds.ToArray(),true);
        for(int i=0;i<splits.Length;i++){
            Preset(i);
            Require(cardLayer.Children.Count==AllIds.Count()-2 && cardLayer.Children.Cast<Border>().All(b=>b.Height>0),"Full preset "+i);
            StartEdit();
            Require(draft.Count==74 && draft.All(p=>Fits(draft,p.Key,p.Value)),"Full edit "+i);
            FinishEdit(false);
        }
        Preset(5);
        opt.data["Tasks"]="! Review release\nWrite notes";
        opt.data["Habits"]="Evening walk";
        opt.data["Agenda"]=DayKey(Now.AddDays(1))+" 10:00 | Design review | https://example.org";
        opt.data["Notes"]="Check the launch checklist and send the updated mockups.";
        opt.data["growth"]="6";
        opt.hidden=widgetIds;
        opt.added=new[]{"World","Tasks","Agenda","Notes","Habits","Games","Garden","Sky","Ambient","Meeting","Discovery","Work"};
        opt.dashboard.widths=new[]{25,25,25,25};
        for(int k=0;k<opt.added.Length;k++)opt.dashboard.columns[opt.added[k]]=k%4;
        Draw(Now);
        Press(surfaces[Card.Tasks].Children.OfType<Button>().First());
        Require(Number("growth")==7,"Garden credit");
        Press(surfaces[Card.Tasks].Children.OfType<Button>().First());
        Press(surfaces[Card.Tasks].Children.OfType<Button>().First());
        Require(Number("growth")==7,"No duplicate growth");
        Require(ParseEvent(ReadValue("Agenda"))!=null && ParseEvent("bad")==null,"Agenda parsing");
        Require(Headlines("<rss><channel><item><title>A</title><link>https://example.org</link></item><item><title>B</title><link>file:///a</link></item></channel></rss>","https://example.org").Count()==1,"Feed links");
        Require(ValidInput(Card.Currency,"1 USD PKR") && !ValidInput(Card.Currency,"1 ../ USD"),"Rates");
        for(int i=0;i<5;i++)using(var sound=Landscape(i))Require(sound.Length==44+22050*24,"Audio "+i);
        days.sunrise=days.time.Select(d=>d+"T06:54").ToArray();
        days.sunset=days.time.Select(d=>d+"T17:03").ToArray();
        UpdateCard(Card.Sky);
        RenderBoard(Path.Combine(dist,"widgets.png"));
        var saved=json.Deserialize<Options>(File.ReadAllText(settings));
        Require(saved.added.Length==12 && saved.data["growth"]=="7","Persist widgets");
        Shortcut(5);
        var gallery=galleryWindow;
        Require(gallery!=null&&gallery.IsVisible&&settingsWindow==null,"Independent gallery shortcut");
        Gallery();Require(galleryWindow==gallery,"Reuse gallery");
        try{
                SetMatrixAccent("#65E3C4");
                var root=(DockPanel)gallery.Content;
                var tiles=(WrapPanel)((ScrollViewer)root.Children[1]).Content;
                var heading=(WrapPanel)((StackPanel)root.Children[0]).Children[0];
                var count=(TextBlock)((StackPanel)((StackPanel)heading.Children[0]).Children[1]).Children[1];
                Require(tiles.Children.Count==74 && count.Text=="74 widgets  ·  12 on dashboard","Gallery count");
                var dropdown=heading.Children.OfType<ComboBox>().Single();
                var search=(TextBox)((Grid)((StackPanel)heading.Children.OfType<Border>().Single().Child).Children[1]).Children[1];
                Func<int,string> option=i=>(string)((ComboBoxItem)dropdown.Items[i]).Content;
                Require(Enumerable.Range(0,dropdown.Items.Count).Select(option).SequenceEqual(new[]{
                    "All widgets (12/74)","On dashboard (12/74)","Essentials (0/11)","Utility (1/8)","Productivity (5/8)","Entertainment (3/8)","Signature (3/7)","Everyday (0/8)","Connected (0/7)","Developer (0/7)","Islamic (0/10)"}),"Category counts");
                search.Text="garden";
                Require(option(0)=="All widgets (12/74)" && option(2)=="Essentials (0/11)" && option(6)=="Signature (3/7)","Search category counts");
                Press((Button)heading.Children[2]);
                Require(tiles.Children.Count==1 && count.Text=="1 of 74 widgets  ·  12 on dashboard","Gallery search");
                var row=(DockPanel)((StackPanel)((Border)tiles.Children[0]).Child).Children[1];
                Press((Button)row.Children[0]);
                Require(!Enabled("Garden") && count.Text.EndsWith("11 on dashboard"),"Gallery remove");
                Require(dropdown.SelectedIndex==1 && option(1)=="On dashboard (11/74)" && option(6)=="Signature (2/7)","Live dashboard category count");
                search.Text="no matching widget";
                Require(count.Text.StartsWith("0 of 74 widgets"),"Empty search count");
                search.Text="";
                Require(option(1)=="On dashboard (11/74)" && tiles.Children.Count==11,"Restore category counts");
                dropdown.SelectedIndex=6;
                Require(tiles.Children.Count==7 && count.Text=="7 of 74 widgets  ·  11 on dashboard","Signature category");
                search.Text="garden";
                Press((Button)((DockPanel)((StackPanel)((Border)tiles.Children[0]).Child).Children[1]).Children[0]);
                Require(option(6)=="Signature (3/7)" && dropdown.SelectedIndex==6,"Restore active category count");
                search.Text="";
                root.UpdateLayout();
                var shot=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                var canvas=new System.Windows.Media.DrawingVisual();
                using(var dc=canvas.RenderOpen()){
                    var rect=new Rect(0,0,shot.PixelWidth,shot.PixelHeight);
                    dc.DrawRectangle(gallery.Background,null,rect);
                    dc.DrawRectangle(new System.Windows.Media.VisualBrush(root),null,rect);
                }
                shot.Render(canvas);
                var png=new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(shot));
                using(var output=File.Create(Path.Combine(dist,"gallery.png")))png.Save(output);
        }finally{gallery.Close();}
        Require(galleryWindow==null,"Close gallery");
        SetMatrixAccent(null);
        opt=original;Draw(Now);
    }
    void VerifyWidePrayer(string dist){
        opt=new Options{layout=3,freeform=true,cardOpacity=1,hidden=widgetIds.Where(x=>x!="Azan").ToArray()};
        Width=2520;Height=1418;
        opt.positions["Azan"]=new[]{0d,0d,1256d,174d};
        Draw(Now);
        var board=(Canvas)((Viewbox)foregroundLayer).Child;
        var card=board.Children.OfType<Canvas>().Single(x=>Equals(x.Tag,Card.Azan));
        var names=card.Children.OfType<Grid>().Where(g=>prayers.Contains(CardText(g).Text)).ToArray();
        int next=Array.FindIndex(times,t=>t>Now);
        if(next>=0)Require(card.Children.OfType<Grid>().Any(g=>CardText(g).Text.StartsWith(prayers[next]+" in ")),"Next prayer countdown");
        var elements=card.Children.Cast<FrameworkElement>();
        Require(elements.All(e=>Canvas.GetTop(e)>=card.Height*.09 && Canvas.GetTop(e)+e.Height<=card.Height*.91),"Azan vertical insets");
        Require(names.Length==5 && card.Width*((System.Windows.Media.ScaleTransform)card.RenderTransform).ScaleX>1250,"Wide prayer card fills slot");
        Require(Canvas.GetLeft(names.First())<card.Width*.04 && Canvas.GetLeft(names.Last())+names.Last().Width>card.Width*.96,"Prayers span both edges");
        board.Children.Remove(card);card.RenderTransform=System.Windows.Media.Transform.Identity;
        var view=new Border{Background=WidgetFill,CornerRadius=new CornerRadius(20),Child=new Viewbox{Child=card}};
        var size=new Size(1256,174);
        view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();
        var bmp=new RenderTargetBitmap(1256,174,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(view);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(Path.Combine(dist,"wide-azan.png")))png.Save(file);
    }
    // Opt-in live test. The normal layout suite never transfers speed test data.
    internal static void VerifyNetworkSpeed(){
        var w=new Clock(true);
        w.opt=new Options{layout=3,freeform=true,hidden=widgetIds,added=new[]{"Network"}};
        w.Width=2520;w.Height=1418;
        w.opt.positions["Network"]=new[]{0d,0d,572d,270d};
        w.Draw(w.Now);
        var body=w.surfaces[Card.Network];
        Action<string> click=name=>Press(body.Children.OfType<Button>().Single(b=>Equals(b.Content,name)));
        var frame=new DispatcherFrame();
        Exception failure=null;
        w.Dispatcher.InvokeAsync(new Action(async ()=>{
            try{
                w.opt.data["speedDown"]="42 Mbps";
                click("Speed test");click("Cancel");
                while(w.speedRun!=null)await System.Threading.Tasks.Task.Delay(50);
                Require(w.speedStatus==null && w.ReadValue("speedDown")=="42 Mbps","Cancel keeps prior result");
                var duration=System.Diagnostics.Stopwatch.StartNew();
                click("Speed test");
                while(w.speedRun!=null)await System.Threading.Tasks.Task.Delay(50);
                Require(w.ReadValue("speedAt")!="" && w.ReadValue("speedUp")!="",w.speedStatus);
                Require(duration.Elapsed.TotalSeconds>=2*SpeedSeconds,"Sustained test duration");
                var saved=json.Deserialize<Options>(File.ReadAllText(settings));
                Require(saved.data["speedDown"]==w.ReadValue("speedDown"),"Saved speed");
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"speed.log"),w.ReadValue("speedDown")+" down, "+w.ReadValue("speedUp")+" up in "+duration.Elapsed);
            }catch(Exception ex){failure=ex;}
            finally{frame.Continue=false;}
        }));
        Dispatcher.PushFrame(frame);
        w.Close();
        if(failure!=null)throw failure;
    }
    internal static void VerifySystem(){
        var clock=new Clock(true);
        var values=clock.ReadSystem();
        var specs=clock.systemSpecs.Value;
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"system.log"),
            values[3]+" MHz, "+specs.Ram+" RAM, "+specs.GpuName+" "+specs.Video+" VRAM, "+values[2]+"% engine");
        clock.Close();
    }
    internal static void VerifyLiveMedia(){
        var w=new Clock(true);
        try{
            var frame=new DispatcherFrame();
            var read=w.RefreshTransport("");
            read.ContinueWith(t=>w.Dispatcher.BeginInvoke(new Action(()=>frame.Continue=false)));
            Dispatcher.PushFrame(frame);
            read.GetAwaiter().GetResult();
            Require(w.sessionCount>0 && w.isPlaying,"Expected a playing media session");
            Require(!String.IsNullOrWhiteSpace(w.track) && w.track!=w.sourceApp,"Missing media title");
            Require(!String.IsNullOrWhiteSpace(w.sourceApp),"Missing media source");
        }finally{w.Close();}
    }
    internal static void VerifyEverydayLive(){
        // Explicit, read-only integration smoke test. Do not log private titles, paths or app names.
        var w=new Clock(true);
        var output=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"everyday-live.txt");
        File.WriteAllText(output,"");
        Action<string> log=s=>File.AppendAllText(output,s+Environment.NewLine);
        var probe=System.Threading.Tasks.Task.Run(async()=>{
            var audio=Sound.Read(true,true);
            log("Outputs "+audio.outputs.Count+" master "+(audio.master!=null)+" input "+(audio.mic!=null)+" apps "+audio.apps.Count);
            log("Brightness controls "+DisplayLevel.Levels().Count);
            log("Process sample "+ReadProcesses().Length+" links "+AppLinks().Length);
            var sessions=await Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var sources=sessions.GetSessions();
            log("Media sessions "+sources.Count);
            foreach(var source in sources){
                var info=source.GetPlaybackInfo();
                var meta=await source.TryGetMediaPropertiesAsync();
                log("Metadata "+(meta!=null)+" controls "+(info.Controls!=null)+" stable session "+sessions.GetSessions().Contains(source));
            }
            foreach(bool air in new[]{true,false}){
                var series=ParseHours(await client.GetStringAsync(w.HoursUrl(air)),air,UnixHour());
                log((air?"Air":"Weather")+" hours "+series.time.Length);
            }
            log("CPU delta "+ReadProcesses().Any(p=>p.cpu>0));
        });
        Require(probe.Wait(50000),"Live tests timed out");w.Close();
    }
    void ExerciseTool(Card c,string label,Action<StackPanel> inspect){
        Exception failure=null;bool opened=false;
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
            var w=Application.Current.Windows.OfType<Window>().FirstOrDefault(x=>x.Owner==this&&x.IsVisible);
            if(w==null)return;
            try{
                opened=true;
                inspect((StackPanel)((ScrollViewer)w.Content).Content);
                if(label=="Open board" || label=="Mix" || label=="Calculate" || label=="Convert" || label=="Adjust"){
                    w.UpdateLayout();
                    var body=(FrameworkElement)w.Content;
                    CaptureEveryday(body,w.Background,new Size(body.ActualWidth,body.ActualHeight),label);
                }
            }catch(Exception ex){failure=ex;}finally{w.Close();}
        }));
        Press(surfaces[c].Children.OfType<Button>().Single(b=>Equals(b.Content,label)||System.Windows.Automation.AutomationProperties.GetName(b)==label));
        if(failure!=null)throw failure;
        Require(opened,"Open "+label);
    }
    static void CaptureEveryday(FrameworkElement body,System.Windows.Media.Brush background,Size size,string name){
        var visual=new System.Windows.Media.DrawingVisual();
        using(var dc=visual.RenderOpen()){
            var bounds=new Rect(size);
            dc.DrawRectangle(background,null,bounds);
            dc.DrawRectangle(new System.Windows.Media.VisualBrush(body){ViewboxUnits=System.Windows.Media.BrushMappingMode.Absolute,Viewbox=bounds},null,bounds);
        }
        var bmp=new RenderTargetBitmap((int)size.Width*2,(int)size.Height*2,192,192,System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(visual);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"everyday-"+name.ToLowerInvariant()+".png");
        using(var file=File.Create(path))png.Save(file);
    }
    void VerifyProductivity(string dist){
        opt=new Options{layout=3,hidden=widgetIds,cardOpacity=1,added=Extras.Where(x=>x.category=="Connected").Select(x=>x.id.ToString()).ToArray()};
        Require(opt.added.Length==7,"Connected catalog");
        Width=1600;Height=650;Opacity=0;ShowActivated=false;Show();
        Preset(5);
        opt.dashboard.widths=new[]{25,25,25,25};
        for(int i=0;i<opt.added.Length;i++)opt.dashboard.columns[opt.added[i]]=i%4;
        Draw(Now);
        foreach(var c in providers)ExerciseTool(c,"Connect",panel=>{
            Require(panel.Children.OfType<PasswordBox>().Count()==(c==Card.OutlookCalendar?0:1),"Provider setup "+c);
        });
        SampleProductivity();
        opt.data["Tasks"]="!Private task\nFinished";opt.data["Tasks.Finished"]=DayKey(Now);
        opt.data["Countdown"]=DayKey(Now.AddDays(2))+" 12:00 | Publish";
        RefreshExtras();
        RenderBoard(Path.Combine(dist,"connected.png"));
        ExerciseTool(Card.Kanban,"Open board",panel=>{
            var input=panel.Children.OfType<TextBox>().Single();
            input.Text="Plan next sprint";
            Press(panel.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().First());
            var columns=panel.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
            var todo=(StackPanel)columns.Children[0];
            var tile=(StackPanel)todo.Children.OfType<Border>().Last().Child;
            Press(tile.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().First());
            Require(BoardItems().Last().column==1,"Move Kanban task");
        });
        Require(json.Deserialize<Options>(File.ReadAllText(settings)).data["Kanban"]==ReadValue("Kanban"),"Board persistence");
        var titles=Timeline().Select(t=>t.title).ToArray();
        Require(titles.Contains("Private task")&&titles.Contains("Publish")&&!titles.Contains("Finished")&&titles.Contains("Plan next sprint"),"Combined timeline");
        foreach(var card in providers.Concat(new[]{Card.Unified}))ExerciseTool(card,"View",p=>Require(p.Children.Count>3,"Item list "+card));
        var city=TimeZoneInfo.FindSystemTimeZoneById("Pakistan Standard Time");
        var g=CalendarItem(json.DeserializeObject(json.Serialize(new{id="g",summary="One",start=new{dateTime="2026-12-31T20:00:00Z"},hangoutLink="https://meet.google.com/test"})),true,city);
        var m=CalendarItem(json.DeserializeObject(json.Serialize(new{subject="Two",start=new{dateTime="2026-12-31T20:00:00.0000000"},onlineMeeting=new{joinUrl="file:///unsafe"}})),false,city);
        Require(g.at==new DateTime(2027,1,1,1,0,0)&&g.at==m.at&&Https(g.url)&&m.url=="","Calendar offsets and meeting links");
        var allDay=CalendarItem(json.DeserializeObject(json.Serialize(new{start=new{date="2027-01-01"}})),true,TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time"));
        Require(allDay.allDay&&allDay.at.Day==1,"All day keeps calendar date");
        var gmail=GmailItem(json.DeserializeObject(json.Serialize(new{payload=new{headers=new[]{new{name="subject",value="Demo"},new{name="From",value="Studio"}}}})));
        Require(gmail.title=="Demo"&&gmail.detail=="Studio","Gmail headers");
        Require(TodoItem(json.DeserializeObject(json.Serialize(new{priority=4,id="15",content="Test"}))).detail.StartsWith("P1"),"Todoist priority");
        var task=NotionEntry(json.DeserializeObject(json.Serialize(new{properties=new{Name=new{type="title",title=new[]{new{plain_text="Roadmap"}}},State=new{type="status",status=new{name="Doing"}}}})));
        Require(task.title=="Roadmap"&&task.detail=="Doing","Notion properties");
        var testKey=new Access{token="example-private-token"};
        StoreAccount(Card.GoogleCalendar,testKey);
        Require(LoadAccount(Card.GoogleCalendar).token==testKey.token&&!File.ReadAllText(AccountFile(Card.GoogleCalendar)).Contains(testKey.token),"Windows credential protection");
        var share=json.Serialize(Shareable());
        Require(!share.Contains("Private task")&&!share.Contains("Plan next sprint")&&!share.Contains(testKey.token)&&!share.Contains("Team standup"),"Private content stays out of exports");
        DisconnectService(Card.GoogleCalendar);
        Require(!File.Exists(AccountFile(Card.GoogleCalendar))&&!Timeline().Any(t=>t.title=="Team standup")&&Timeline().Any(t=>t.title=="Private task"),"Disconnect preserves local tasks");
    }
    void VerifyEveryday(string dist){
        Require(Arithmetic.Calculate(" 240 × 15% ")==36 && Arithmetic.Calculate("-(2 + 4) / 3 + .25")==-1.75m,"Calculator precedence");
        Require(ConvertMeasure(0,"°C → °F",false)==32 && ConvertMeasure(212,"°C → °F",true)==100,"Temperature conversion");
        foreach(var pair in factors.Keys)Require(Math.Abs(ConvertMeasure(ConvertMeasure(10,pair,false),pair,true)-10)<.00001m,"Round trip "+pair);
        foreach(var input in new[]{"","1/0","2 +","(3","1;2","1..2","foo","12 34","2(3)"}){
            bool rejected=false;
            try{Arithmetic.Calculate(input);}catch(FormatException){rejected=true;}catch(ArithmeticException){rejected=true;}
            Require(rejected,"Reject "+input);
        }
        Require(SearchTarget("a&b #",false)=="search-ms:query=a%26b%20%23" && SearchTarget("a&b",true)=="https://www.bing.com/search?q=a%26b","Search routing");
        Require(Extras.Count(x=>x.category=="Everyday")==8,"Everyday catalog");
        opt=new Options{layout=3,cardOpacity=1,hidden=widgetIds,added=Extras.Where(x=>x.category=="Everyday").Select(x=>x.id.ToString()).ToArray()};
        Width=1600;Height=560;SampleEveryday();
        foreach(bool air in new[]{true,false}){
            var source=forecasts[air?Card.AirQuality:Card.Hourly].data;
            long now=source.time[6];
            var data=json.Serialize(new HourResponse{hourly=source});
            Require(ParseHours(data,air,now).time.Length==30,"Complete forecast");
            bool rejected=false;
            try{ParseHours(data,air,now+3600);}catch(InvalidDataException){rejected=true;}
            Require(rejected,"Reject partial forecast");
        }
        Preset(5);opt.dashboard.widths=new[]{25,25,25,25};
        for(int i=0;i<8;i++)LayoutConfig.columns[opt.added[i]]=i%4;
        Draw(Now);
        RenderBoard(Path.Combine(dist,"everyday.png"));
        Require(surfaces[Card.Hourly].Children.OfType<Border>().Count(b=>b.ToolTip!=null)==24,"Hourly graph");
        Require(surfaces[Card.AirQuality].Children.OfType<Border>().Count(b=>b.ToolTip!=null)==24,"Air graph");
        var browser=new[]{false,true};
        Require(MediaIndex(browser,-1,-1,1,false,"")==1,"Playing Firefox after paused WhatsApp");
        Require(MediaIndex(browser,0,0,-1,false,"")==1,"Ignore paused Windows default");
        Require(MediaIndex(browser,1,1,-1,false,"source")==0,"Cycle to paused session");
        Require(MediaIndex(browser,0,1,-1,true,"")==0,"Keep manual selection");
        Require(MediaIndex(browser,0,1,1,false,"play")==0,"Commands target displayed player");
        Require(MediaIndex(new[]{true,true},0,1,-1,false,"")==1,"Windows breaks playback ties");
        Require(MediaIndex(new[]{false,false},1,-1,-1,false,"")==1,"Stable paused session");
        Require(MediaName("308046B0AF4A39CB")=="Firefox","Browser display name");
        Require(surfaces[Card.MediaPlayer].Children.OfType<Button>().All(b=>b.IsEnabled),"Sample transport controls");
        Opacity=0;ShowActivated=false;Show();
        ExerciseTool(Card.Calculator,"Calculate",p=>{
            var keys=p.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single().Children.OfType<Button>();
            foreach(var k in new[]{"2","0","×","5","0","%","="})Press(keys.Single(b=>Equals(b.Content,k)));
            Require(p.Children.OfType<TextBox>().Single().Text=="10","Calculator keypad");
        });
        ExerciseTool(Card.Calculator,"Convert",p=>{
            p.Children.OfType<TextBox>().Single().Text="100";
            p.Children.OfType<ComboBox>().Single().SelectedItem="°C → °F";
            Press(p.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Single());
            Require(sums[0]=="100 °C = 212 °F","Converter UI");
        });
        ExerciseTool(Card.Hourly,"24 hours",p=>Require(p.Children.Count==27,"24-hour weather dialog"));
        ExerciseTool(Card.AirQuality,"24 hours",p=>Require(p.Children.Count==33,"Air quality past and future"));
        ExerciseTool(Card.Search,"Web",p=>Require(p.Children.OfType<TextBox>().Single().Text=="","Blank web search"));
        ExerciseTool(Card.Search,"Files",p=>Require(p.Children.OfType<TextBox>().Single().Text=="","Blank file search"));
        ExerciseTool(Card.Mixer,"Mix",p=>Require(p.Children.OfType<StackPanel>().Single().Children.OfType<DockPanel>().Count()==2,"Two session sliders"));
        ExerciseTool(Card.QuickControls,"Adjust",p=>Require(p.Children.OfType<StackPanel>().Single().Children.OfType<DockPanel>().Count()==2,"Input and output sliders"));
        Press(surfaces[Card.Processes].Children.OfType<Button>().First());
        Require(ReadValue("Processes")=="RAM","Memory sort");
        ApplyCity(Lahore(),1,1);Require(forecasts.Count==0,"City change resets forecasts");
    }
    void ThemeSampleData(){
        SampleTokens();
        weather=new Reading{temperature_2m=24,apparent_temperature=25,relative_humidity_2m=61,is_day=1};
        observed=Now;
        days=new Forecast{time=Enumerable.Range(0,7).Select(i=>Now.AddDays(i).ToString("yyyy-MM-dd")).ToArray(),
            weather_code=new[]{0,1,2,3,61,2,0},temperature_2m_max=Enumerable.Repeat(26d,7).ToArray(),
            temperature_2m_min=Enumerable.Repeat(18d,7).ToArray()};
        prayerDay=Now.Date;
        times=Array.ConvertAll(new[]{330,720,925,1020,1110},m=>prayerDay.AddMinutes(m));
    }
    internal static void VerifyThemeCatalog(){
        foreach(string style in styles.Where(styleName=>styleName!=classic)){
            var w=new Clock(true);
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,style);
            Directory.CreateDirectory(path);
            w.ThemeSampleData();w.VerifySmallCards(path,style);w.Close();
        }
    }
    void VerifySmallCards(string dist,string style=classic){
        SampleTokens();
        Require(NetworkRate("1.5 MB/s")==1536 && NetworkRate("1,25 Mbps")==1.25 && NetworkRate("—")==0 && DialScale(151)==200,"Network gauge scaling");
        Require(MemorySize(12UL<<30)=="12 GB" && MemorySize(512UL<<20)=="512 MB","Dedicated memory sizes");
        systemValues=new[]{"3.37 GHz","32 GB","11.7 GB"};
        Require(SpeedSampleSize(64000,.001)==MaxChunk && SpeedSampleSize(64000,1)==28800,"Adaptive transfer size");
        Require(SpeedMbps(1000000,.5)==16,"Convert bytes to Mbps");
        opt=new Options{layout=3,freeform=true,cardOpacity=1,outlook=true,cardTheme=style};
        Width=2520;Height=1418;
        foreach(Card c in Enum.GetValues(typeof(Card))){
            if(c<=Card.Azan)continue;
            opt.hidden=widgetIds;opt.added=new[]{c.ToString()};
            opt.positions[c.ToString()]=new[]{0d,0d,1256d,174d};
            Draw(Now);RefreshExtras();
            Require(surfaces[c].Width>1500,"Wide default state "+c);
        }
        SampleEveryday();SampleProductivity();SampleDeveloper();
        inbox=Enumerable.Range(1,3).Select(i=>new Mail{sender="Team "+i,subject="Plans for the next sprint"}).ToArray();
        opt.data["speedDown"]="321.45 Mbps";opt.data["speedUp"]="108.21 Mbps";opt.data["speedAt"]="17 Dec 13:20";
        down="2.7 KB/s";up="1.3 KB/s";latency="20 ms  ·  Cloudflare HTTPS";
        opt.data["Tasks"]="Write release notes";
        opt.data["Notes"]="Review the changes before the next team meeting.";
        opt.data["Habits"]="Morning walk";opt.data["growth"]="12";
        opt.data["Launcher"]="https://example.org\nhttps://github.com\nhttps://www.microsoft.com";
        var sampleAgenda=String.Join("\n",Enumerable.Range(1,3).Select(i=>DayKey(Now)+" "+(20+i)+":30 | Review "+i+" | https://example.org"));
        opt.data["Countdown"]=DayKey(Now.AddDays(3))+" 12:00 | Launch";
        opt.data["pins"]="Sample snippet";
        devices=new[]{new Metric("Laptop","95%",95),new Metric("Headphones","34%",34)};
        drives=new[]{new Metric("C:","235 / 512 GB free",46),new Metric("D:","700 / 1024 GB free",68)};
        for(int i=0;i<48;i++)for(int j=0;j<3;j++)SampleValue(metrics[j],new[]{26,68,15}[j]+10*Math.Sin(i*.3+j)+4*Math.Sin(i*1.7));
        Example(Card.News,"A new telescope gives astronomers a closer look at the night sky","Science","RSS");
        Example(Card.GitHub,"2 open issues  ·  3 open PRs","28 days of contributions","octocat");
        CurrentStory(Card.GitHub).heat=Enumerable.Range(0,28).Select(i=>i%4).ToArray();
        Example(Card.Pulse,"Build Windows app","main · success","GitHub Actions");
        Example(Card.Sports,"ARS  2     LIV  1","Full time","ESPN");
        Example(Card.Cricket,"PAK  154/3     NZ  167/6","Pakistan need 14 runs","ESPN · Stand 46");
        Example(Card.Watch,"Movie night","Personal watchlist","Saved locally");
        Example(Card.Currency,"276.70 PKR","1 USD  ·  Mon, 21 Dec 2026","ExchangeRate-API");
        Example(Card.Memories,"1969 · The first crewed Moon landing","History","Wikipedia");
        foreach(var f in feeds.Values){f.rows[0].url="https://example.org";f.rows.Add(f.rows[0]);}
        var github=feeds[Card.GitHub];
        github.updated=DateTime.Today.AddHours(10).AddMinutes(24).ToUniversalTime();
        github.rows[1]=new Story("Keep the forecast visible on smaller screens","Open issue · dashboard #24","GitHub","https://example.org/issues/24");
        github.rows.Add(new Story("Improve keyboard navigation","Open PR · dashboard #31","GitHub","https://example.org/pull/31"));
        var sampleRates=feeds[Card.Currency].rows;
        var highlights=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Rows=3,Background=Paint(dashboardColor)};
        today=new Activity{active=28440,apps=new[]{2160,420,180}};
        var featured=new[]{Card.Activity,Card.Battery,Card.MediaPlayer,Card.Habits,Card.GitHub,Card.Kanban,Card.Processes,Card.Breaks,Card.GoogleCalendar};
        foreach(var size in new[]{new Size(366,265),new Size(1256,198),new Size(1256,308),new Size(566,450),new Size(310,135),new Size(250,250),new Size(390,215),new Size(488,265),
            new Size(610,210),new Size(720,200),new Size(1256,174),new Size(2100,135)}){
            if(style!=classic && size.Width!=366 && size.Width!=720 && size.Width!=250 && size.Width!=310)continue;
            opt.data["Agenda"]=size.Width==366?"":sampleAgenda;
            feeds[Card.Currency].rows=sampleRates.Take(size.Width==366?1:2).ToList();
            bool wide=size.Width>=600;
            opt.light=size.Width==250;
            opt.matrixAccent=size.Width==366?"#65E3C4":null;
            opt.military=size.Width==390;
            sudoku=opt.light||size.Width==720;ResetPuzzle();
            int columns=wide?2:6;
            var sheet=new System.Windows.Controls.Primitives.UniformGrid{Columns=columns,Rows=7,Background=Paint(dashboardColor)};
            if(style==glass)sheet.Background=new System.Windows.Media.LinearGradientBrush(ColorOf("#103860"),ColorOf("#A44875"),23);
            int page=0;
            foreach(Card c in Enum.GetValues(typeof(Card))){
                opt.added=c>Card.Azan?new[]{c.ToString()}:new string[0];
                opt.hidden=widgetIds.Where(x=>x!=c.ToString()).ToArray();
                opt.positions[c.ToString()]=new[]{0d,0d,size.Width,size.Height};
                if(c==Card.Spotify && (size.Width==366 || size.Width==1256)){
                    cover=new BitmapImage();
                    cover.BeginInit();cover.CacheOption=BitmapCacheOption.OnLoad;
                    cover.StreamSource=new MemoryStream(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw=="));
                    cover.EndInit();
                }
                Draw(Now);
                RefreshExtras();
                var board=(Canvas)((Viewbox)foregroundLayer).Child;
                var card=board.Children.OfType<Canvas>().Single(x=>Equals(x.Tag,c));
                if(c==Card.Spotify && cover!=null){
                    var visible=card.Children.OfType<Grid>().Where(g=>g.Visibility==Visibility.Visible).Select(g=>CardText(g).Text);
                    Require(visible.SequenceEqual(new[]{"Spotify",song,artist}),"Spotify cover keeps title and artist visible");
                    cover=null;
                }
                var body=c>Card.Azan?surfaces[c]:card;
                double inset=c==Card.Azan?Math.Min(20,VerticalInset(body.Height)):VerticalInset(body.Height);
                foreach(var element in body.Children.OfType<FrameworkElement>().Where(e=>e.Visibility==Visibility.Visible && !(e is Canvas))){
                    double y=Canvas.GetTop(element);
                    Require(y>=inset-1 && y+element.Height<=body.Height-inset+1,"Vertical padding "+c+" "+size+" "+element.GetType().Name+" "+y+".."+(y+element.Height)+" in "+body.Height);
                }
                if(c>Card.Azan)Require(body.Tag is Card && body.Height==card.Height,"Keep compact layout after refresh "+c);
                if(c>Card.Azan && c!=Card.Agenda && c!=Card.Games){
                    var header=(Grid)body.Children[0];
                    var label=CardText(header);
                    Require(header.Children.OfType<Border>().Any(b=>b.Width>0 && b.Width<=header.Height),"Header icon "+c+" "+size);
                    label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                    Require(label.DesiredSize.Width<=header.Width+1,"Title fits "+c+" "+size+" "+label.DesiredSize.Width+"/"+header.Width);
                }
                if(size.Width==310 && (c==Card.Battery||c==Card.Storage||c==Card.World||c==Card.Launcher)){
                    var action=body.Children.OfType<Button>().Single(b=>b.Tag==FooterAction);
                    Require(Canvas.GetTop(action)<30 && Canvas.GetLeft(action)>=354,"Keep single action beside header "+c);
                }
                if(size.Width==366 && (c==Card.Battery||c==Card.Storage||c==Card.Mixer||c==Card.Processes||c==Card.QuickControls)){
                    var metricsShown=body.Children.OfType<Grid>().Where(g=>g.Tag is Metric).ToArray();
                    Require(metricsShown.Length>0 && metricsShown.All(g=>g.Children.OfType<Border>().Count()==2),"Show levels "+c);
                }
                if(c==Card.SystemStats){
                    var fields=body.Children.OfType<Grid>().Where(g=>g.Visibility==Visibility.Visible).ToArray();
                    Require(fields.Count(g=>g.Background is System.Windows.Media.DrawingBrush)==3,"Three system gauges "+size);
                    foreach(var value in systemValues)Require(fields.Any(g=>CardText(g).Text==value),"Hardware details "+value+" "+size);
                }
                if(c==Card.Network){
                    Require(body.Children.OfType<Button>().Select(b=>b.Content).SequenceEqual(new object[]{"Check latency","Speed test"}),"Network actions");
                    var readings=body.Children.OfType<Grid>().Where(g=>g.Background is System.Windows.Media.DrawingBrush).Select(g=>System.Windows.Automation.AutomationProperties.GetName(g)).ToArray();
                    Require(readings.Length==4,"Four network gauges");
                    foreach(var value in new[]{down,up,ReadValue("speedDown"),ReadValue("speedUp")})
                        Require(readings.Any(t=>t.Contains(value)),"Live and tested speeds together "+size);
                }
                if(wide){
                    double scale=card.RenderTransform.Value.M11;
                    Require(Math.Abs(scale*body.Width-size.Width)<5,"Fill width "+c+" at "+size);
                    Require(Math.Abs(scale*body.Height-size.Height)<2,"Fill height "+c+" at "+size);
                    var children=body.Children.OfType<FrameworkElement>().Where(e=>e.Visibility==Visibility.Visible && !(e is Canvas)).ToArray();
                    Require(children.Min(e=>Canvas.GetLeft(e))<body.Width*.14 && children.Max(e=>Canvas.GetLeft(e)+e.Width)>body.Width*.86,"Use both sides "+c+" at "+size);
                }
                var controls=body.Children.OfType<Button>().ToArray();
                foreach(var b in controls){
                    var r=new Rect(Canvas.GetLeft(b),Canvas.GetTop(b),b.Width,b.Height);
                    Require(r.Left>=0 && r.Top>=0 && r.Right<=body.Width+.001 && r.Bottom<=body.Height+.001,"Bounds "+c+" "+r);
                    if((c==Card.Launcher && b.Tag!=FooterAction) || (c==Card.Games && (String.IsNullOrEmpty((string)b.Content) || Char.IsDigit(((string)b.Content)[0])))){
                        var caption=new TextBlock{Text=(string)b.Content,FontFamily=b.FontFamily,FontWeight=b.FontWeight,FontSize=b.FontSize};
                        caption.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                        Require(caption.DesiredSize.Width<=r.Width+.1 && caption.DesiredSize.Height<=r.Height+.1,"Label fits "+c+" "+caption.Text);
                    }else{
                        b.ApplyTemplate();
                        Require(b.Template.FindName("Frame",b) is Border && b.Width==b.Height && b.Width<=52 && b.ToolTip!=null && !String.IsNullOrEmpty(System.Windows.Automation.AutomationProperties.GetName(b)),"Accessible action icon "+c+" "+b.Content+" "+size);
                    }
                    Require(!controls.Any(other=>other!=b && Overlap(r,new Rect(Canvas.GetLeft(other),Canvas.GetTop(other),other.Width,other.Height))),"Action overlap "+c);
                }
                board.Children.Remove(card);card.RenderTransform=System.Windows.Media.Transform.Identity;
                if(style!=classic){
                    var surface=cardLayer.Children.OfType<ThemeSurface>().Single();
                    Require(surface.style==style,"Card surface "+c);
                    cardLayer.Children.Remove(surface);
                    surface.Width=Double.NaN;surface.Height=Double.NaN;surface.CornerRadius=new CornerRadius(14);
                    surface.Child=new Viewbox{Child=card};surface.Margin=new Thickness(5);
                    sheet.Children.Add(surface);
                    if(sheet.Children.Count==columns*7||c==Card.PrayerLog){
                        RenderCards(sheet,dist,size,columns,++page);sheet.Children.Clear();
                    }
                    continue;
                }
                if(size.Width==366 || (size.Width==1256 && size.Height==308 && c==Card.Weather) || (size.Width==1256 && size.Height==198 && c==Card.Azan)){
                    var sample=new Border{Background=WidgetFill,CornerRadius=new CornerRadius(20),Child=new Viewbox{Child=card}};
                    sample.Measure(size);sample.Arrange(new Rect(size));sample.UpdateLayout();
                    var bitmap=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                    bitmap.Render(sample);
                    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using(var file=File.Create(Path.Combine(dist,c+"-"+size.Width+".png")))encoder.Save(file);
                    if(size.Width==366 && featured.Contains(c)){
                        highlights.Children.Add(new System.Windows.Controls.Image{Source=bitmap,Margin=new Thickness(7)});
                        if(highlights.Children.Count==featured.Length){
                            var bounds=new Size(1140,837);
                            highlights.Measure(bounds);highlights.Arrange(new Rect(bounds));highlights.UpdateLayout();
                            var sheetImage=new RenderTargetBitmap(1140,837,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                            sheetImage.Render(highlights);
                            var preview=new PngBitmapEncoder();preview.Frames.Add(BitmapFrame.Create(sheetImage));
                            using(var file=File.Create(Path.Combine(dist,"collection.png")))preview.Save(file);
                        }
                    }
                    ((Viewbox)sample.Child).Child=null;
                }
                if(c>=Card.MediaPlayer && size.Width==488){
                    var frame=new Border{Padding=new Thickness(14),Child=new Viewbox{Child=card}};
                    frame.Measure(size);frame.Arrange(new Rect(size));frame.UpdateLayout();
                    CaptureEveryday(frame,WidgetFill,size,c.ToString());
                    ((Viewbox)frame.Child).Child=null;
                }
                if(c==Card.GitHub && size.Width==488){
                    var frame=new Border{Background=WidgetFill,Child=new Viewbox{Child=card}};
                    foreach(var name in new[]{"summary","issue","pr"}){
                        frame.Measure(size);frame.Arrange(new Rect(size));frame.UpdateLayout();
                        var shot=new RenderTargetBitmap(976,530,192,192,System.Windows.Media.PixelFormats.Pbgra32);
                        shot.Render(frame);
                        var png=new PngBitmapEncoder();
                        png.Frames.Add(BitmapFrame.Create(shot));
                        using(var file=File.Create(Path.Combine(dist,"github-"+name+".png")))png.Save(file);
                        github.index=(github.index+1)%github.rows.Count;
                        UpdateCard(c);
                    }
                    ((Viewbox)frame.Child).Child=null;
                }
                sheet.Children.Add(new Border{Background=WidgetFill,Margin=new Thickness(5),CornerRadius=new CornerRadius(13),Child=new Viewbox{Child=card}});
                if(sheet.Children.Count==columns*7 || c==Card.PrayerLog){
                    if(!wide || size.Width==1256 || size.Width==720)
                        RenderCards(sheet,dist,size,columns,++page);
                    sheet.Children.Clear();
                }
            }
        }
    }
    static void RenderCards(System.Windows.Controls.Primitives.UniformGrid sheet,string dist,Size size,int columns,int page){
        sheet.Rows=(sheet.Children.Count+columns-1)/columns;
        var bounds=new Size((size.Width+10)*columns,(size.Height+10)*sheet.Rows);
        sheet.Measure(bounds);sheet.Arrange(new Rect(bounds));sheet.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)bounds.Width,(int)bounds.Height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(sheet);
        foreach(var panel in sheet.Children.OfType<ThemeSurface>()){
            var box=(Canvas)((Viewbox)panel.Child).Child;
            var grids=box.Children.OfType<Grid>().Concat(box.Children.OfType<Canvas>().SelectMany(c=>c.Children.OfType<Grid>())).Where(g=>g.Visibility==Visibility.Visible);
            if(panel.style==matrix && Equals(box.Tag,Card.SystemStats))
                Require(grids.OfType<MatrixGrid>().Count(g=>g.Background is System.Windows.Media.DrawingBrush && g.rendered)==3,"Dotted system gauges "+size);
            if(panel.style==matrix && Equals(box.Tag,Card.Network))
                Require(grids.OfType<MatrixGrid>().Count(g=>g.Background is System.Windows.Media.DrawingBrush && g.rendered)==4,"Dotted network gauges "+size);
            if(panel.style==matrix && Equals(box.Tag,Card.Activity)){
                Require(grids.OfType<MatrixGrid>().Take(7).Count(g=>g.rendered)==7,"Screen time readouts "+size);
            }
            foreach(var note in grids.Select(CardText).Where(t=>(bool)t.GetValue(IsFooterProperty)))Require(note.FontSize<=footerSize,"Footer size "+box.Tag);
            if(panel.style==matrix)Require(grids.OfType<MatrixGrid>().Any(g=>g.rendered),"Dot lettering "+box.Tag+" "+size);
            if(panel.style==glass)Require(grids.Any(g=>CardText(g).Effect!=null),"Glass text "+box.Tag+" "+size);
        }
        if(page==1)foreach(var card in new[]{Card.Network,Card.SystemStats,Card.Activity}){
            bool network=card==Card.Network;
            if(card==Card.Activity && size.Width!=366)continue;
            int index=(int)card;
            var region=new Int32Rect(index%columns*(int)(size.Width+10),index/columns*(int)(size.Height+10),(int)size.Width+10,(int)size.Height+10);
            var sample=new PngBitmapEncoder();
            sample.Frames.Add(BitmapFrame.Create(new CroppedBitmap(bmp,region)));
            using(var file=File.Create(Path.Combine(dist,(card==Card.Activity?"activity-":network?"network-":"system-")+size.Width+".png")))sample.Save(file);
        }
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(Path.Combine(dist,(columns==6?"small-"+size.Width+(page==1?"":"-"+page):"wide-"+size.Width+"-"+page)+".png")))png.Save(file);
    }
    internal static void VerifyIslamic(){
        var w=new Clock(true){Width=1220,Height=780,Opacity=0,ShowActivated=false};
        try{w.IslamicChecks();}finally{w.CloseDesktop();w.Close();}
    }
    static void CheckNastaliq(Grid row){
        var text=CardText(row);
        if(text.FontFamily!=nastaliq)return;
        Require(text.ActualHeight>0,"Empty Nastaliq line "+text.Text);
        var bounds=text.TransformToAncestor(row).TransformBounds(new Rect(text.RenderSize));
        Require(bounds.Top>=-0.5&&bounds.Bottom<=row.ActualHeight+.5,
            "Nastaliq line outside row "+text.Text+" "+bounds+" / "+row.ActualHeight);
        Require(System.Windows.Media.VisualTreeHelper.GetClip(text)==null,"Clipped Nastaliq "+text.Text);
    }
    void IslamicChecks(){
        var dist=AppDomain.CurrentDomain.BaseDirectory;
        opt=new Options{layout=3,freeform=true,cardOpacity=1,hidden=widgetIds,added=new[]{"Fasting"}};
        Require(NeedsSchedule&&!WantsPrayer,"Independent fasting widget");
        var day=Now.Date;
        ThemeSampleData();
        Require(!PrayerAlerts(times[0]).Any(),"No automatic audio or alerts");
        Faith.mask=1;Faith.lead=10;
        Require(PrayerAlerts(times[0].AddMinutes(-10)).Single()==5&&PrayerAlerts(times[0]).Single()==0&&
            !PrayerAlerts(times[0].AddMinutes(1)).Any()&&!PrayerAlerts(times[1]).Any(),"Prayer timing, masks and grace period");
        double km;
        double angle=Bearing(31.52,74.36,out km);
        Require(angle>260&&angle<261&&km>3500&&km<3700,"Lahore Qibla");
        Require(Bearing(51.51,-.13,out km)>118&&km>4700,"London Qibla");
        var start=LunarStart(1446,9);
        Require(start==new DateTime(2025,3,1),"Umm al-Qura Ramadan");
        Faith.offset=1;
        Require(LunarStart(1446,9)==start.AddDays(-1)&&Upcoming(start.AddDays(-1),1446)[0].Key==start.AddDays(-1),"Local date adjustment");
        Faith.offset=0;Faith.mask=0;
        AddBead(0,1);Require(DailyCount(0,day)==1&&DailyCount(0,day.AddDays(1))==0&&DailyCount(1,day)==0,"Daily dhikr isolation");
        AddBead(0,-1);Require(DailyCount(0,day)==0,"Undo count");
        opt.data["prayer."+DayKey(day.AddDays(-1))]="31";
        Require(Streak(day)==1,"Preserve streak before day ends");
        opt.data["prayer."+DayKey(day)]="31";
        Require(Streak(day)==2,"Consecutive days");
        opt.added=Extras.Where(x=>x.category=="Islamic").Select(x=>x.id.ToString()).ToArray();
        Require(opt.added.Length==10,"Islamic category");
        foreach(var font in new[]{scriptFont,nastaliq}){
            System.Windows.Media.GlyphTypeface glyph;
            Require(new System.Windows.Media.Typeface(font,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal).TryGetGlyphTypeface(out glyph)
                &&glyph.FontUri.Scheme=="pack"&&glyph.CharacterToGlyphMap.ContainsKey('ع'),"Embedded font "+font.Source);
        }
        for(int i=0;i<10;i++)opt.positions[opt.added[i]]=new[]{(i%3)*812d,(i/3)*310d,800d,302d};
        Faith.audio="private-file.wav";
        string shared=json.Serialize(Shareable());
        Require(!shared.Contains("private-file")&&!shared.Contains("prayer.")&&!shared.Contains("dhikr."),"No private activity exported");
        Faith.audio=null;
        for(int lang=0;lang<3;lang++){
            Faith.language=lang;
            Draw(Now);
            RenderBoard(Path.Combine(dist,"islamic-"+lang+".png"));
            foreach(var pair in surfaces){
                var rows=pair.Value.Children.OfType<Grid>().ToArray();
                Require(CardText(rows[0]).Text==FaithTitle(pair.Key),"Localized heading "+pair.Key);
                var board=(FrameworkElement)Content;
                var title=rows[0].TranslatePoint(new Point(rows[0].ActualWidth/2,0),board);
                var action=pair.Value.Children.OfType<Button>().First().TranslatePoint(new Point(),board);
                Require(lang==0?title.X<action.X:title.X>action.X,"Toolbar direction "+pair.Key);
                foreach(var art in pair.Value.Children.OfType<System.Windows.Controls.Image>())
                    Require(art.FlowDirection==FlowDirection.LeftToRight,"Instrument orientation");
                bool reading=pair.Key==Card.Quran||pair.Key==Card.Hadith;
                Require(pair.Value.Children.OfType<System.Windows.Controls.Image>().Count()==(reading?0:1),"Illustration "+pair.Key);
                if(reading)Require(CardText(rows[1]).FontFamily==scriptFont,"Arabic original");
                if(lang==2)Require(CardText(rows[0]).FontFamily==nastaliq,"Nastaliq title");
                foreach(var row in rows)CheckNastaliq(row);
                foreach(var row in rows.Skip(1))if(HasScript(CardText(row).Text))
                    Require(CardText(row).FlowDirection==FlowDirection.RightToLeft,"RTL "+pair.Key);
            }
        }
        var sample=SampleDashboard();
        try{
            int index=Array.IndexOf(templateNames,"Islamic");
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(TemplateImage(sample,index)));
            using(var file=File.Create(Path.Combine(dist,"islamic-rtl.png")))png.Save(file);
            sample.opt.positions["Azan"]=new[]{0d,0d,2424d,274d};
            sample.opt.added=new string[0];
            sample.opt.hidden=widgetIds.Where(id=>id!="Azan").ToArray();
            sample.Draw(sample.Now);
            var wide=RenderWorkspace(sample);
            var board=(Canvas)((Viewbox)sample.foregroundLayer).Child;
            var azan=board.Children.OfType<Canvas>().Single(x=>Equals(x.Tag,Card.Azan));
            Func<int,double> prayerX=i=>azan.Children.OfType<Grid>().Single(g=>CardText(g).Text==PrayerName(i)).TranslatePoint(new Point(),board).X;
            Require(prayerX(0)>prayerX(4),"Fajr starts at the right of an RTL banner");
            var banner=new PngBitmapEncoder();banner.Frames.Add(BitmapFrame.Create(wide));
            using(var file=File.Create(Path.Combine(dist,"azan-rtl.png")))banner.Save(file);
        }finally{sample.Close();}
        foreach(var card in new[]{Card.Quran,Card.Hadith}){
            int count=card==Card.Quran?verses.Length:sayings.Length;
            for(int page=0;page<count;page++){
                Advance(card,count);
                var view=(FrameworkElement)Content;
                view.Measure(new Size(Width,Height));view.Arrange(new Rect(0,0,Width,Height));view.UpdateLayout();
                foreach(var row in surfaces[card].Children.OfType<Grid>())CheckNastaliq(row);
            }
        }
        for(int i=0;i<10;i++)opt.positions[opt.added[i]]=i<5?
            new[]{i*486d,0d,474d,490d}:new[]{0d,500d+(i-5)*150,2420d,146d};
        Draw(Now);
        RenderBoard(Path.Combine(dist,"islamic-sizes.png"));
        foreach(var body in surfaces.Values)foreach(var row in body.Children.OfType<Grid>())CheckNastaliq(row);
        Show();
        ExerciseTool(Card.Hijri,"View",panel=>Require(panel.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single().Children.Count>=36,"Month grid"));
        ExerciseTool(Card.PrayerLog,"Edit",panel=>Require(panel.FlowDirection==FlowDirection.RightToLeft&&panel.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single().Children.OfType<CheckBox>().Count()==35,"Seven days"));
        ExerciseTool(Card.Quran,"View",panel=>Require(panel.Children.OfType<TextBlock>().Count()>=5,"Trilingual readings"));
        ExerciseTool(Card.Tasbeeh,"Edit",panel=>Require(panel.Children.OfType<ComboBox>().Single().Items.Count==5,"Dhikr presets"));
        ExerciseTool(Card.IslamicEvents,"View",panel=>Require(panel.Children.OfType<TextBlock>().Count()>=7,"Event list"));
    }
    internal static void VerifyWorkspace(){
        var w=new Clock(true){Width=1260,Height=710,Opacity=0,ShowActivated=false};
        try{w.WorkspaceChecks();}finally{w.CloseCompanions();w.CloseDesktop();w.Close();}
    }
    void WorkspaceChecks(){
        opt.layout=3;opt.hidden=widgetIds.Except(new[]{"Clock","Day","Focus","Weather"}).ToArray();
        opt.freeform=true;NormalizeAppearance();
        opt.positions["Clock"]=new double[]{0,0,500,300};
        opt.positions["Day"]=new double[]{510,0,500,300};
        opt.positions["Focus"]=new double[]{0,510,500,300};
        opt.positions["Weather"]=new double[]{510,510,500,300};
        Draw(Now);
        LinkCards(Card.Clock,Card.Day,true);
        Require(Behind(Card.Day)&&cardLayer.Children.Count==3,"Collapsed stack");
        var cluster=ClusterOf(Card.Day);cluster.seconds=10;
        for(int i=0;i<10;i++)RotateStacks();
        Require(Behind(Card.Clock)&&SavedBoxes()[Card.Day].X==0,"Rotate in same slot");
        ContextFor(Card.Day);
        Preset(0);
        var slot=BoundsOf(cardLayer.Children.OfType<Border>().Single(b=>Equals(b.Tag,Card.Day)));
        for(int i=0;i<10;i++)RotateStacks();
        Require(BoundsOf(cardLayer.Children.OfType<Border>().Single(b=>Equals(b.Tag,Card.Clock)))==slot,"Column stack slot");
        RestoreLayout(false);Require(Freeform,"Undo preset");
        Space.rules="08:00 | Work\n19:00 | Default\nCode.exe | Work";
        Space.actions="Private | https://example.org";opt.profiles["Work"]=CaptureProfile();
        Require(ProfileTarget(DateTime.Today.AddHours(9),"")=="Work"&&ProfileTarget(DateTime.Today,"")=="Default"&&
            ProfileTarget(DateTime.Today,"Code.exe")=="Work","Profile precedence and overnight rules");
        var shared=json.Serialize(Shareable());
        Require(!shared.Contains("Private")&&ReadLayout(shared).desktop.clusters.Count==1,"Portable stack without private rules");
        var malformed=ReadLayout(shared);malformed.desktop.clusters[0].members.Add("Clock");
        Require(!ValidDesktop(malformed.desktop),"Reject duplicates in stacks");
        LinkCards(Card.Focus,Card.Weather,false);
        StartEdit();
        var before=draft[Card.Focus];
        Require(DropCard(Card.Focus,new Rect(40,510,500,300),true)&&draft[Card.Weather].X==550,"Group translation");
        UndoEdit();Require(draft[Card.Focus]==before,"Undo");
        RedoEdit();Require(draft[Card.Focus].X==40,"Redo");
        Require(DropCard(Card.Focus,new Rect(40,510,600,300),false)&&draft[Card.Weather].Width==600,"Group scale");
        ClusterOf(Card.Focus).locked=true;
        Require(!DropCard(Card.Focus,before,true),"Group lock");
        FinishEdit(true);RestoreLayout(false);Require(SavedBoxes()[Card.Focus]==before,"Restore committed layout");
        RestoreLayout(true);Require(SavedBoxes()[Card.Focus].Width==600,"Redo committed layout");
        Threshold("CPU",90,80);Require(raised.Contains("CPU"),"Alert threshold");
        Threshold("CPU",60,80);Require(!raised.Contains("CPU"),"Re-arm alert");
        Duplicate(Card.Day);LinkCards(Card.Day,(Card)100,true);
        Require(Behind((Card)100),"Stack copy");RemoveCopy((Card)100);
        Require(ValidDesktop(opt.desktop),"Remove copy from stack");
        var sample=SampleDashboard();sample.Width=1120;sample.Height=630;
        sample.AdoptProfile(ReadLayout(json.Serialize(Shareable())));sample.Draw(sample.Now);
        Require(RenderWorkspace(sample).PixelWidth==1120,"Community preview");CheckCompanion();
        sample.Close();
    }
    void CheckCompanion(){
        var displays=System.Windows.Forms.Screen.AllScreens;
        if(displays.Length<2)return;
        var main=displays[0];var other=displays[1];
        opt.monitor=main.DeviceName;PlaceOn(main);Show();
        opt.profiles["Side"]=TemplateProfile(3);
        Space.screens[other.DeviceName]="Side";SyncCompanions();
        var side=companions[other.DeviceName];
        Require(side.IsVisible&&side.placedOn==other.DeviceName&&side.opt.positions!=opt.positions&&
            side.opt.cardTheme=="Minimal"&&side.companion,"Simultaneous independent dashboards");
        Space.screens.Clear();SyncCompanions();
        Require(!side.IsVisible&&companions.Count==0,"Close companion");
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"workspace-displays.txt"),"Passed on "+displays.Length+" displays");
    }
    internal static void VerifyFreedom(bool standalone=false){
        var w=new Clock(true){Opacity=0,ShowActivated=false};
        try{w.TestDesktop();}finally{w.CloseDesktop();w.Close();if(standalone && Directory.Exists(folder))Directory.Delete(folder,true);}
    }
    void TestDesktop(){
        opt=json.Deserialize<Options>("{\"layout\":3,\"hidden\":[\"Outlook\"],\"added\":[\"Notes\"],\"data\":{\"Notes\":\"secret\"}}");
        NormalizeAppearance();
        Require(opt.activeProfile=="Default" && opt.desktop.copies.Count==0 && !Enabled("Outlook"),"Legacy profile defaults");
        Width=1260;Height=709;Left=0;Top=0;
        IsVisibleChanged+=(s,e)=>SyncWindows();
        Draw(Now);
        Show();
        var copy=(Card)100;
        foreach(Card kind in Enum.GetValues(typeof(Card))){
            Duplicate(kind);
            Require(copies[copy].copyFrame.Children.Count==1 && Kind(copy)==kind,"Render copy "+kind);
            ContextFor(copy);
            FloatCard(copy);
            Require(floats[copy].IsVisible,"Detached "+kind);
            DockCard(copy);
            RemoveCopy(copy);
            Require(floats.Count==0 && copies.Count==0,"Release "+kind);
        }
        Duplicate(Card.Notes);
        copies[copy].Record("Notes","other secret");
        Require(ReadValue("Notes")=="secret","Separate notes");
        Duplicate(Card.Weather);
        var city=copies[(Card)101];
        var original=zone;
        city.ApplyCity(new City{name="Tokyo",timezone="Asia/Tokyo",latitude=35,longitude=139},1,1);
        Require(zone==original && city.copyZone.Id!=zone.Id,"Independent time zone");
        FloatCard(Card.Weather);
        FloatCard(copy);
        Require(floats.Count==2 && floats.Values.All(w=>w.Owner==this),"Multiple owned windows");
        var offscreen=opt.desktop.floating[copy.ToString()];
        offscreen.x=-99000;offscreen.y=-99000;
        CheckFloatDisplays();
        Require(offscreen.x>-99000 && floats[copy].Left==offscreen.x,"Recover floating window");
        SetThrough(true);
        foreach(var window in floats.Values.Concat(new Window[]{this}))
            Require((GetWindowLong(new System.Windows.Interop.WindowInteropHelper(window).Handle,-20)&32)!=0,"Click through");
        Shortcut(2);
        Require(!clickThrough && (GetWindowLong(new System.Windows.Interop.WindowInteropHelper(this).Handle,-20)&32)==0,"Input recovery");
        SetFloatsOnly(true);
        Require(floatsOnly && floats.Values.All(w=>w.IsVisible && (GetWindowLong(new System.Windows.Interop.WindowInteropHelper(w).Handle,-20)&32)==0),"Floating widgets remain interactive");
        Hide();Require(floats.Values.All(f=>!f.IsVisible),"Hide windows");Show();
        StartEdit();Require(!floatsOnly && draft.ContainsKey((Card)101)&&!draft.ContainsKey(Card.Weather)&&!draft.ContainsKey(copy),"Edit docked copies");
        FinishEdit(true);
        var text=json.Serialize(Shareable());
        Require(!text.Contains("secret")&&!text.Contains("Tokyo"),"Export privacy");
        var imported=ReadLayout(text);
        Require(imported.desktop.copies.Count==2 && imported.desktop.copies.All(r=>r.data.Count==0),"Layout import");
        bool rejected=false;
        try{ReadLayout(text.Replace("\"type\":\"Notes\"","\"type\":\"Bogus\""));}catch(InvalidDataException){rejected=true;}
        Require(rejected,"Invalid import");
        LoadProfile("Work",imported);
        DockAll();
        SetCardColor(copy,"#123456");
        Require(floats.Count==0 && opt.activeProfile=="Work","Switch to imported profile");
        Shortcut(3);
        Require(opt.activeProfile=="Default" && floats.Count==2 && OverrideFor(copy)==null &&
            copies[copy].ReadValue("Notes")=="other secret","Restore original profile");
        var saved=json.Deserialize<Options>(File.ReadAllText(settings));
        Require(saved.profiles.ContainsKey("Work")&&saved.desktop.floating.Count==2,"Persist profiles");
        DockAll();StartEdit();Require(draft.ContainsKey(copy)&&draft.ContainsKey(Card.Weather),"Return detached cards");
        FinishEdit(false);
        ConnectShortcuts();
        Shortcut(0);Require(!IsVisible,"Hide shortcut");Shortcut(0);
        Require(IsVisible && floats.Values.All(w=>w.IsVisible),"Show shortcut");
        opt.shortcuts=false;BindShortcuts();Require(registered.Count==0,"Opt out of global shortcuts");
        CaptureFreedom();
        CloseDesktop();
    }
    void CapturePanel(string path){
        var body=(DockPanel)settingsWindow.Content;
        var bmp=new RenderTargetBitmap((int)body.ActualWidth,(int)body.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        var visual=new System.Windows.Media.DrawingVisual();
        using(var ctx=visual.RenderOpen()){
            var rect=new Rect(0,0,bmp.PixelWidth,bmp.PixelHeight);
            ctx.DrawRectangle(settingsWindow.Background,null,rect);
            ctx.DrawRectangle(new System.Windows.Media.VisualBrush(body),null,rect);
        }
        bmp.Render(visual);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using(var output=File.Create(path))png.Save(output);
    }
    void CaptureFreedom(){
        var dist=AppDomain.CurrentDomain.BaseDirectory;
        Duplicate(Card.Clock);
        var copy=(Card)102;
        copies[copy].ApplyCity(new City{name="Tokyo",timezone="Asia/Tokyo",latitude=35,longitude=139},1,1);
        SetCardColor(copy,"#174944");
        FloatCard(Card.Clock);FloatCard(copy);
        foreach(var pair in floats){
            var grid=(Grid)pair.Value.Content;
            pair.Value.UpdateLayout();
            var bmp=new RenderTargetBitmap((int)pair.Value.Width*2,(int)pair.Value.Height*2,192,192,System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(grid);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
            using(var file=File.Create(Path.Combine(dist,pair.Key==copy?"clock-tokyo.png":"clock-local.png")))png.Save(file);
        }
        OpenSettings(7);
        settingsWindow.UpdateLayout();
        var profilesHeading=settingsBody.Children.OfType<TextBlock>().First(b=>b.Text=="Dashboard profiles");
        settingsScroll.ScrollToVerticalOffset(profilesHeading.TranslatePoint(new Point(),settingsBody).Y);
        settingsWindow.UpdateLayout();
        CapturePanel(Path.Combine(dist,"profiles.png"));
        settingsWindow.Close();
    }
    internal static void VerifyLocalTokens(){
        var directory=Path.Combine(folder,"token-test");
        Directory.CreateDirectory(directory);
        try{
        foreach(bool code in new[]{false,true}){
            var index=new TokenIndex(code,directory);
            var rows=index.Refresh().GetAwaiter().GetResult();
            var summary=CountTokens(rows,DateTime.Now,TimeZoneInfo.Local,index.partial);
            Require(!index.partial,"Incomplete local history");
            Require(summary.lifetime>0&&summary.lifetime>=summary.month&&summary.month>=summary.today,"Token history");
            var cached=new TokenIndex(code,directory).Refresh().GetAwaiter().GetResult();
            Require(cached.Length>=rows.Length,"Cached history");
        }
        }finally{Directory.Delete(directory,true);}
    }
    static void VerifyTokenHistory(){
        string root=Path.Combine(folder,"history");
        Directory.CreateDirectory(root);
        var log=Path.Combine(root,"session.jsonl");
        Func<string,long,string> snapshot=(stamp,total)=>json.Serialize(new{type="event_msg",timestamp=stamp,
            payload=new{type="token_count",info=new{total_token_usage=new{total_tokens=total,cached_input_tokens=19,reasoning_output_tokens=3}}}})+"\n";
        var first=snapshot("2026-01-31T18:59:00Z",100);
        var second=snapshot("2026-01-31T19:00:00Z",170);
        File.WriteAllText(log,first+second+snapshot("2026-01-31T20:00:00Z",170));
        var day=new DateTime(2026,2,2);
        var tz=TimeZoneInfo.FindSystemTimeZoneById("Pakistan Standard Time");
        var index=new TokenIndex(false,folder);
        var totals=CountTokens(index.Scan(root),day,tz,index.partial);
        Require(totals.lifetime==170&&totals.month==70&&totals.today==0,"Cumulative tokens, duplicates and local month");
        File.AppendAllText(log,snapshot("2026-02-02T01:00:00Z",201)+snapshot("2026-02-02T01:01:00Z",12));
        File.WriteAllText(Path.Combine(root,"fork.jsonl"),first+second);
        index=new TokenIndex(false,folder);
        totals=CountTokens(index.Scan(root),day,tz,index.partial);
        Require(totals.lifetime==213&&totals.month==113&&totals.today==43,"Cached append, copied history and counter reset");
        Func<int,string> response=n=>json.Serialize(new{type="assistant",timestamp="2026-02-02T01:00:00Z",
            message=new{id="same-reply",usage=new{input_tokens=3,output_tokens=n,cache_read_input_tokens=7,cache_creation_input_tokens=4}}})+"\n";
        File.WriteAllText(log,response(1)+response(6)+"{\"input_tokens\":");
        index=new TokenIndex(true,folder);
        totals=CountTokens(index.Scan(root),day,tz,index.partial);
        Require(index.partial&&totals.today==20&&totals.month==20&&totals.lifetime==20,"Deduplicate Claude blocks and skip broken record");
        File.WriteAllText(log,response(2));
        totals=CountTokens(index.Scan(root),day,tz,index.partial);
        Require(!index.partial&&totals.today==16,"Reindex replaced history");
    }
    static void VerifyClaudeWindows(){
        var now=TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,zone);
        var epoch=DateTimeOffset.UtcNow;
        var plan=new PlanSnapshot{fetchedAtMs=epoch.AddMinutes(-5).ToUnixTimeMilliseconds(),utilization=new PlanWindows{
            limits=new[]{new PlanWindow{kind="weekly_scoped",percent=4,resets_at=epoch.AddDays(1).ToString("o")},
                         new PlanWindow{kind="weekly_all",percent_precise=17.9,is_active=true,resets_at=epoch.AddDays(2).ToString("o")}}}};
        var status=new[]{new Usage{label="5h",used=12,reset=epoch.AddHours(1).ToUnixTimeSeconds()},
            new Usage{label="7d",used=0,reset=epoch.AddDays(-1).ToUnixTimeSeconds()}};
        var windows=MergeClaude(status,now,plan,now);
        Require(windows.Length==2 && windows[0].used==12 && windows[1].used==17.9,"Merge Claude windows independently");
        Require(MergeClaude(status,now,plan,now.AddDays(3)).Length==0,"Expired reports");
        plan.utilization.limits[1].is_active=false;
        Require(MergeClaude(status,now,plan,now).Length==1,"Do not substitute inactive or scoped usage");
    }
    internal static void VerifyRelease(){
        VerifyClaudeWindows();
        VerifyTokenHistory();
        var dist=AppDomain.CurrentDomain.BaseDirectory;
        var stage=Path.Combine(folder,"staged");
        var output=Path.Combine(folder,"install");
        Directory.CreateDirectory(stage);Directory.CreateDirectory(output);
        try{

            var w=new Clock(true);
            w.opt.hidden=new[]{"Activity","Outlook","Codex","Claude","Grok"};
            Require(w.EditLocation(true),"Wizard cancelled");

            var saved=json.Deserialize<Options>(File.ReadAllText(settings));
            Require(saved.city.name=="Lahore" && saved.monitor!=null && saved.hidden.Length==10,"Saved setup");
            w.PlaceOn(w.PreferredDisplay());
            Require(w.cardLayer.Children.Count==1,"Clock only");
            foreach(var id in widgetIds){
                w.opt.hidden=widgetIds.Where(v=>v!=id).ToArray();
                w.Draw(w.Now);
                Require(w.cardLayer.Children.Count==1,id);
            }
            w.opt.hidden=null;w.Draw(w.Now);
            Require(w.cardLayer.Children.Count==9,"Legacy layout");
            w.VerifySettings(dist);
            w.VerifyLayouts(dist);
            w.VerifyWidgets(dist);
            w.VerifyCompactFocus(dist);
            w.VerifyActionLinks(dist);
            VerifyIslamic();VerifyWorkspace();VerifyFreedom();
            VerifyThemes();
            VerifyPersonalization();
            var connected=new Clock(true);connected.VerifyProductivity(dist);connected.Close();
            var developer=new Clock(true);developer.VerifyDeveloper(dist);developer.Close();
            var essentials=new Clock(true);essentials.VerifyEveryday(dist);essentials.Close();
#if STORE
            StoreArtwork.Render(dist);
#else
            Require(NewRelease(new Release{tag_name="v99.0.0"}) && !NewRelease(new Release{tag_name="v"+ReleaseVersion}) &&
                !NewRelease(new Release{tag_name="v99.0.0",prerelease=true}),"Release selection");
            var bytes=File.ReadAllBytes(Path.Combine(dist,Package));
            bool rejected=false;
            try{Stage(bytes,"sha256:invalid",ReleaseVersion,stage);}catch(InvalidDataException){rejected=true;}
            Require(rejected,"Invalid digest");
            Stage(bytes,Digest(bytes),ReleaseVersion,stage);
            File.WriteAllText(Path.Combine(output,"rozora.exe"),"old");
            var block=Path.Combine(output,"outlook.ps1");
            Directory.CreateDirectory(block);
            bool rolledBack=false;
            try{InstallFiles(stage,output);}catch(IOException){rolledBack=true;}catch(UnauthorizedAccessException){rolledBack=true;}
            Require(rolledBack && File.ReadAllText(Path.Combine(output,"rozora.exe"))=="old","Failed update rollback");
            Directory.Delete(block);
            InstallFiles(stage,output);
            Require(packageFiles.All(name=>File.Exists(Path.Combine(output,name))),"Installed files");

            string stageName=".rozora-"+Guid.NewGuid().ToString("N");
            string handoff=Path.Combine(output,stageName);
            Directory.CreateDirectory(handoff);
            foreach(var file in packageFiles) File.Copy(Path.Combine(stage,file),Path.Combine(handoff,file));
            string child=Path.Combine(handoff,"rozora.exe");
            File.Copy(typeof(Clock).Assembly.Location,child,true);

            var helper=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(child,"--complete-update 2147483646"){UseShellExecute=false});

            Require(helper.WaitForExit(10000) && helper.ExitCode==0,"Update handoff");
            string marker=Path.Combine(output,"restart.ok");
            for(int i=0;i<80 && !File.Exists(marker);i++) System.Threading.Thread.Sleep(100);
            Require(File.Exists(marker) && File.ReadAllText(marker)==stageName,"Relaunch");
            System.Threading.Thread.Sleep(300);

#endif
            var compact=new Clock(true){days=w.days,weather=w.weather,observed=w.observed,prayerDay=w.prayerDay,times=w.times,claude=w.claude,codex=w.codex,claudeAt=w.claudeAt,codexAt=w.codexAt,grok=w.grok};
            compact.VerifyWidePrayer(dist);compact.VerifySmallCards(dist);compact.Close();
            w.Close();
        }finally{Directory.Delete(folder,true);}
    }
}

partial class Clock {
    internal static void VerifyDeveloperLive(){
        var checks=new[]{
            new {card=Card.Repository,input="msrbuilds/Rozora"},
            new {card=Card.Uptime,input="https://rozora.msrbuilds.com"},
            new {card=Card.Expiry,input="msrbuilds.com"},
            new {card=Card.Incidents,input="auto"},
            new {card=Card.Docker,input="auto"}
        };
        var runs=checks.Select(async check=>{
            try{
                var result=await DeveloperRows(check.card,check.input);
                if(check.card==Card.Docker)return "Docker rows: "+result.Count+" with stats: "+result.Count(s=>s.detail.StartsWith("CPU "));
                return String.Join("\n",result.Select(s=>s.title+" | "+s.detail+" | "+s.source));
            }catch(Exception e){return check.card+" "+e.GetType().Name;}
        });
        File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"developer-live.txt"),System.Threading.Tasks.Task.WhenAll(runs).GetAwaiter().GetResult());
    }
    void VerifyDeveloper(string dist){
        opt=new Options{layout=3,hidden=widgetIds,cardOpacity=1,added=developerCards.Select(x=>x.ToString()).ToArray()};
        Width=1600;Height=560;Opacity=0;ShowActivated=false;Show();
        Preset(5);opt.dashboard.widths=new[]{25,25,25,25};
        for(int i=0;i<opt.added.Length;i++)opt.dashboard.columns[opt.added[i]]=i%4;
        opt.data["Repository"]="msrbuilds/Rozora";
        SampleDeveloper();Draw(Now);Duplicate(Card.Repository);
        var other=copies[(Card)100];
        LayoutConfig.columns["100"]=3;
        other.opt.data["Repository"]="example/cli";
        other.SampleDeveloper();
        other.DevData(Card.Repository).rows[0]=new Story("example/cli","72 stars  ·  8 forks","v2.3.0  ·  4 open issues");
        Draw(Now);other.RefreshExtras();
        RenderBoard(Path.Combine(dist,"developer.png"));
        foreach(var card in new[]{Card.ApiCosts,Card.Deployments})ExerciseTool(card,"Edit",panel=>{
            Require(panel.Children.OfType<PasswordBox>().Count()==1,"Protected key input "+card);
        });
        ExerciseTool(Card.Docker,"Details",panel=>Require(panel.Children.OfType<WrapPanel>().Any(),"Docker refresh"));
        Require(DevData(Card.Repository).target!=other.DevData(Card.Repository).target,"Independent repository cards");
        opt.data["Repository"]="example/other";
        Require(DevData(Card.Repository).rows.Count==0,"Clear changed target");
        Require(!ValidDeveloper(Card.Uptime,"https://example.com/?secret=1")&&!ValidDeveloper(Card.Deployments,"Dokploy|web|http://example.com"),"Reject unsafe targets");
        var sample=new DateTimeOffset(2026,12,15,0,0,0,TimeSpan.Zero);
        var oa=json.DeserializeObject(json.Serialize(new{data=new[]{new{start_time=sample.ToUnixTimeSeconds(),results=new[]{new{amount=new{value=1.25,currency="usd"}}}}}}));
        Require(CostStory("OpenAI",oa,sample.UtcDateTime).title.Contains("$1.25"),"OpenAI USD");
        var ant=json.DeserializeObject(json.Serialize(new{data=new[]{new{starting_at="2026-12-14T00:00:00Z",results=new[]{new{amount="123.50"}}}}}));
        var bill=CostStory("Anthropic",ant,sample.UtcDateTime);
        Require(bill.title.Contains("$0.00")&&bill.detail.Contains("$1.24"),"Anthropic cents and UTC date");
        var docker=ContainerStories(@"{""ID"":""a"",""Names"":""db"",""State"":""running"",""Status"":""Up (healthy)""}",@"{""ID"":""a"",""CPUPerc"":""1%"",""MemUsage"":""42 MiB / 1 GiB""}").Single();
        Require(docker.detail.Contains("42 MiB")&&docker.source.Contains("healthy"),"Docker stats");
        Require(DeploymentStories("Vercel","web",json.DeserializeObject(@"{""deployments"":[{""readyState"":""READY""}]}")).Single().title.Contains("READY"),"Vercel state");
        Require(DeploymentStories("Netlify","web",json.DeserializeObject(@"[{""state"":""ready""}]")).Single().title.Contains("ready"),"Netlify state");
        Require(DeploymentStories("Dokploy","web",json.DeserializeObject(@"[{""status"":""done""}]")).Single().title.Contains("done"),"Dokploy state");
        string target="Dokploy|web|https://example.com";
        DeveloperToken(Card.Deployments,target,"sample-secret");
        Require(DeveloperToken(Card.Deployments,target)=="sample-secret"&&DeveloperToken(Card.Deployments,target+".org")==""&&
            !File.ReadAllText(AccountFile(Card.Deployments)).Contains("sample-secret")&&!json.Serialize(opt).Contains("sample-secret"),"Scope protected token");
        DeveloperToken(Card.Deployments,target,"");
    }
}

partial class Clock {
    internal static void VerifyPersonalization(){
        var w=new Clock(true){Width=1080,Height=610,Opacity=0,ShowActivated=false};
        w.Show();
        try{w.CheckPersonalization(AppDomain.CurrentDomain.BaseDirectory);}
        finally{w.Close();}
    }
    void CheckStylePreviews(string dist){
        var before=preferences.Serialize(opt);
        foreach(int page in new[]{1,7}){
            OpenSettings(page);settingsWindow.UpdateLayout();
            var grid=settingsBody.Children.OfType<Border>().Select(b=>b.Child).OfType<StackPanel>()
                .SelectMany(group=>group.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>())
                .Single(g=>g.Children.Count==(page==1?faces.Length:sets.Length));
            Require(grid.Children.OfType<Button>().All(b=>b.ActualWidth>80),"Preview widths");
            if(page==7){
                var picture=(Image)((StackPanel)((Button)grid.Children[0]).Content).Children[0];
                var dialog=TemplateWindow(0,(BitmapSource)picture.Source);
                dialog.Opacity=0;dialog.ShowActivated=false;
                dialog.ContentRendered+=(s,e)=>{RenderPreviewDialog(dialog,dist);dialog.Close();};
                Require(dialog.ShowDialog()!=true,"Dismiss template preview");
            }
            settingsWindow.Width=630;settingsWindow.UpdateLayout();
            Require(grid.Columns==(page==1?3:1),"Narrow preview columns");
            CapturePanel(Path.Combine(dist,"narrow-preview-"+page+".png"));
            settingsWindow.Close();
        }
        Require(preferences.Serialize(opt)==before,"Browsing previews preserves settings");
    }
    static void RenderPreviewDialog(Window dialog,string dist){
        var body=(FrameworkElement)dialog.Content;
        var bounds=new Rect(0,0,body.ActualWidth+40,body.ActualHeight+40);
        var bitmap=new RenderTargetBitmap((int)bounds.Width,(int)bounds.Height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        var visual=new System.Windows.Media.DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.DrawRectangle(dialog.Background,null,bounds);
            dc.DrawRectangle(new System.Windows.Media.VisualBrush(body),null,new Rect(20,20,body.ActualWidth,body.ActualHeight));
        }
        bitmap.Render(visual);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var output=File.Create(Path.Combine(dist,"template-dialog.png")))png.Save(output);
    }
    void CheckPersonalization(string dist){
        ThemeSampleData();
        var schedule=new Personalization{auto=true};
        Require(schedule.At(7,classic)==schedule.day&&schedule.At(19,classic)==schedule.night,"Schedule boundaries");
        schedule.morning=20;schedule.evening=6;
        Require(schedule.At(23,classic)==schedule.day&&schedule.At(6,classic)==schedule.night,"Overnight schedule");
        for(int i=0;i<sets.Length;i++){
            var p=TemplateProfile(i);ValidateLayout(p);
            opt=new Options{layout=3,freeform=true,hidden=p.hidden,added=p.added,look=p.look,
                positions=p.positions,cardTheme=p.cardTheme,cardOpacity=p.cardOpacity};
            var boxes=SavedBoxes();
            Require(boxes.Count==sets[i].Length,"Template bounds "+templateNames[i]);
            Draw(Now);
            Require(cardLayer.Children.Count==boxes.Count,"Template count");
            RenderBoard(Path.Combine(dist,"template-"+templateNames[i]+".png"));
        }
        AdoptProfile(TemplateProfile(Array.IndexOf(templateNames,"Minimal")));
        Draw(Now);
        CheckStylePreviews(dist);
        opt.look.wall="Image";opt.wallpaperFile=Path.Combine(dist,"template-Gaming.png");
        opt.look.blur=8;opt.look.hover=true;
        opt.look.cards["Clock"]=new Decoration{accent="#FF9988",radius=10,font="Georgia",clock="Flip"};
        opt.cardThemes["Clock"]="Neon";
        opt.data["private"]="secret-value";
        Draw(Now);
        Require(Shareable().wallpaperFile==null&&opt.look.wall=="Image","Layout excludes wallpaper path");
        var board=(Canvas)((Viewbox)foregroundLayer).Child;
        var focus=board.Children.OfType<Canvas>().Single(c=>Equals(c.Tag,Card.Focus));
        var button=focus.Children.OfType<Button>().First();
        button.ApplyTemplate();
        var frame=(Border)button.Template.FindName("Frame",button);
        focus.SetValue(HideIconsProperty,true);
        Require(frame.Opacity==0,"Hover hides action icons");
        focus.SetValue(HideIconsProperty,false);
        Require(frame.Opacity==1,"Hover reveals action icons");
        Require(wallpaperImage!=null&&FaceName=="Flip"&&ThemeFor(Card.Clock)=="Neon","Wallpaper and card overrides");
        var text=ExportTheme();
        Require(!text.Contains("secret-value")&&!text.Contains("template-Gaming")&&ReadTheme(text).look.wall=="Plain","Theme privacy");
        var t=ReadTheme(text);
        opt.look=new Personalization();ApplyTheme(t);
        Require(FaceName=="Flip"&&Decor(Card.Clock).font=="Georgia"&&opt.look.hover&&opt.data["private"]=="secret-value","Theme round trip");
        bool rejected=false;
        try{ReadTheme(text.Replace("#FF9988","bad"));}catch(InvalidDataException){rejected=true;}
        Require(rejected,"Reject bad accent");
        var restored=ReadLayout(json.Serialize(Shareable()));
        Require(restored.look.cards["Clock"].radius==10,"Profile appearance round trip");
        opt.look.cards.Clear();opt.cardThemes.Clear();
        var slots=new System.Collections.Generic.Dictionary<Card,Rect>{{Card.Clock,new Rect(0,0,360,204)},{Card.Day,new Rect(372,0,360,204)}};
        foreach(var size in footprints){
            var slot=SizeSlot(slots,Card.Clock,size);
            Require(slot.Size==size&&Fits(slots,Card.Clock,slot),"Non-overlapping size preset");
        }
        double? guide;
        var aligned=AlignAxis(new Rect(4,360,360,204),slots.Values,true,0,true,out guide);
        Require(guide==0&&aligned.X==0,"Edge alignment");
        foreach(var style in styles){
            opt.cardTheme=style;
            opt.look.clock=faces[Array.IndexOf(styles,style)%faces.Length];
            Draw(Now);Require(cardLayer.Children.OfType<ThemeSurface>().All(b=>b.style==style),"Shared style "+style);
        }
        opt.cardTheme="Neon";opt.look.wall="Aurora";opt.look.blur=0;
        foreach(var mode in faces){
            opt.look.clock=mode;
            foreach(var size in footprints){
                opt.positions["Clock"]=new[]{0d,0d,size.Width,size.Height};
                Draw(Now);
            }
            opt.positions["Clock"]=new[]{0d,0d,1452d,1236d};
            Draw(Now);
            RenderBoard(Path.Combine(dist,"face-"+mode+".png"));
        }
    }
    internal static void VerifyThemes(){
        var w=new Clock(true);
        w.ThemeExamples(AppDomain.CurrentDomain.BaseDirectory);
        w.Close();
    }
    void RenderLensSample(System.Windows.Media.DrawingBrush backdrop,string dist,string name){
        var display=new System.Drawing.Rectangle(0,0,(int)Width,(int)Height);
        using(var frame=new WallpaperFrame(display)){
            var source=new System.Windows.Media.DrawingVisual();
            using(var dc=source.RenderOpen())dc.DrawRectangle(backdrop,null,new Rect(0,0,frame.width,frame.height));
            var bmp=new RenderTargetBitmap(frame.width,frame.height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(source);
            bmp.CopyPixels(frame.pixels,frame.width*4,0);
            var before=(int[])frame.pixels.Clone();
            using(var initialize=new System.Drawing.Bitmap(1,1)){
                var pinned=System.Runtime.InteropServices.GCHandle.Alloc(frame.pixels,System.Runtime.InteropServices.GCHandleType.Pinned);
                try{frame.Blur(pinned.AddrOfPinnedObject(),frame.width*4);}finally{pinned.Free();}
            }
            Require(before.Where((v,i)=>(v&0xffffff)!=(frame.pixels[i]&0xffffff)).Count()>1000,"Windows blur changes wallpaper detail");
            var root=(Grid)Content;
            foreach(var panel in cardLayer.Children.OfType<ThemeSurface>()){
                var origin=panel.TranslatePoint(new Point(),root);
                var ext=panel.TranslatePoint(new Point(panel.ActualWidth,panel.ActualHeight),root);
                var rect=new System.Drawing.Rectangle((int)origin.X,(int)origin.Y,(int)(ext.X-origin.X),(int)(ext.Y-origin.Y));
                var lens=new GlassLens(rect,panel.CornerRadius.TopLeft*1.55*rect.Width/panel.ActualWidth,frame);
                lens.Sample(frame);
                var view=new GlassView{surface=panel};
                view.Present(lens,1,1-opt.opacity*opt.opacity);
            }
            RenderBoard(Path.Combine(dist,name));
            for(int i=0;i<frame.pixels.Length;i++)frame.pixels[i]=i;
            var test=new GlassLens(display,48,frame);test.Sample(frame);
            Require(test.output[frame.width/2]>frame.width*2,"Glass bends the upper edge toward the center");
            int center=frame.height/2*frame.width+frame.width/2;
            Require(test.output[center]==center,"Glass leaves center aligned");
        }
    }
    void VerifyHeaderThemes(string dist){
        var original=opt;
        var strip=new StackPanel();
        opt=new Options{layout=3,freeform=true,cardOpacity=.75,opacity=.35,foregroundOpacity=.96,
            hidden=widgetIds.Where(id=>id!="Azan").ToArray()};
        opt.positions["Azan"]=new[]{0d,0d,2436d,400d};
        foreach(var style in styles){
            opt.cardTheme=style;
            opt.cardThemes["Clock"]=style==classic?matrix:classic;
            opt.cardColors["Clock"]="#FFFFFF";
            Draw(Now);
            foreach(bool edit in new[]{false,true}){
                var root=(Grid)Content;
                var board=(Canvas)((Viewbox)foregroundLayer).Child;
                var buttons=board.Children.OfType<Button>().ToArray();
                var labels=edit?new[]{"Redo last change","Undo last change","Cancel","Done"}:new[]{"Quick actions","Widget gallery","Edit dashboard","Dashboard settings","Hide to tray"};
                Require(buttons.Select(b=>System.Windows.Automation.AutomationProperties.GetName(b)).SequenceEqual(labels),"Header actions "+style);
                Require(headerFills.Children.OfType<ThemeSurface>().Count(b=>b.toolbar&&b.style==style&&b.Opacity==opt.cardOpacity)==labels.Length,"Shared header surfaces "+style);
                Require(foregroundLayer.Opacity==(edit?1:opt.foregroundOpacity),"Header foreground");
                Require(board.Children.OfType<Image>().Count(i=>Canvas.GetLeft(i)+i.Width<=225)==2,"Compact branding");
                root.Background=new System.Windows.Media.LinearGradientBrush(ColorOf("#080D18"),ColorOf("#202D48"),0);
                root.Measure(new Size(Width,Height));root.Arrange(new Rect(0,0,Width,Height));root.UpdateLayout();
                var shot=new RenderTargetBitmap((int)Width,60,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                shot.Render(root);
                strip.Children.Add(new Image{Source=shot});
                Press(buttons.Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==(edit?"Cancel":"Edit dashboard")));
            }
            Require(!Editing,"Cancel dashboard editing");
        }
        opt=original;
        var area=new Size(Width,120*styles.Length);
        strip.Measure(area);strip.Arrange(new Rect(area));strip.UpdateLayout();
        var image=new RenderTargetBitmap((int)Width,120*styles.Length,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        image.Render(strip);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(image));
        using(var stream=File.Create(Path.Combine(dist,"header-themes.png")))png.Save(stream);
    }
    void ThemeExamples(string dist){
        opt=new Options{layout=3,freeform=true,cardOpacity=1,opacity=.1,military=true,
            hidden=widgetIds.Except(new[]{"Clock","Weather","Focus","Day"}).ToArray()};
        Width=1280;Height=640;Opacity=0;ShowActivated=false;Show();
        opt.positions["Clock"]=new[]{0d,0d,924d,608d};
        opt.positions["Weather"]=new[]{954d,0d,1482d,608d};
        opt.positions["Focus"]=new[]{0d,638d,1382d,601d};
        opt.positions["Day"]=new[]{1412d,638d,1024d,601d};
        weather=new Reading{temperature_2m=24,apparent_temperature=25,relative_humidity_2m=61,is_day=1};
        observed=Now;
        days=new Forecast{time=Enumerable.Range(0,7).Select(i=>Now.AddDays(i).ToString("yyyy-MM-dd")).ToArray(),
            weather_code=new[]{0,1,2,3,61,2,0},temperature_2m_max=new double[]{26,25,24,23,24,26,27},
            temperature_2m_min=new double[]{18,17,18,16,14,15,15}};
        Require(ThemeFor(Card.Clock)==classic,"Existing theme");
        VerifyHeaderThemes(dist);
        foreach(var style in new[]{glass,matrix}){
            opt.cardTheme=style;Draw(Now);
            var wallpaper=new System.Windows.Media.LinearGradientBrush(ColorOf("#10234C"),ColorOf("#762745"),32);
            wallpaper.GradientStops.Add(new System.Windows.Media.GradientStop(ColorOf("#167F96"),.38));
            wallpaper.GradientStops.Add(new System.Windows.Media.GradientStop(ColorOf("#6341A2"),.6));
            var waves=new System.Windows.Media.DrawingGroup();
            using(var dc=waves.Open()){
                var area=new Rect(0,0,Width,Height);
                dc.PushClip(new System.Windows.Media.RectangleGeometry(area));
                dc.DrawRectangle(wallpaper,null,area);
                foreach(var band in new[]{new{radius=920,color="#4252C9"},new{radius=775,color="#159698"},new{radius=620,color="#ED7750"},new{radius=480,color="#332E74"}}){
                    dc.DrawEllipse(Paint(band.color),null,new Point(410,895),band.radius,band.radius);
                }
                dc.Pop();
            }
            ((Grid)Content).Background=new System.Windows.Media.DrawingBrush(waves);
            RenderBoard(Path.Combine(dist,style==matrix?"matrix.png":"glass.png"));
            if(style==glass){
                RenderLensSample((System.Windows.Media.DrawingBrush)((Grid)Content).Background,dist,"glass-optics.png");
                opt.cardOpacity=.65;opt.opacity=.52;
                foreach(string name in opt.positions.Keys)opt.cardColors[name]="#000000";
                Draw(Now);
                var night=new System.Windows.Media.DrawingGroup();
                using(var dc=night.Open()){
                    var bounds=new Rect(0,0,Width,Height);
                    dc.PushClip(new System.Windows.Media.RectangleGeometry(bounds));
                    dc.DrawRectangle(Paint("#03040D"),null,bounds);
                    var random=new Random(29);
                    dc.PushTransform(new System.Windows.Media.RotateTransform(-17,640,320));
                    foreach(var shade in new[]{"#355CCD","#AA75FA","#FFCCD6"}){
                        var nebula=new System.Windows.Media.RadialGradientBrush(ColorOf(shade),ColorOf("#00000000"));
                        double k=shade=="#355CCD"?1:shade=="#AA75FA"?.53:.24;
                        dc.DrawEllipse(nebula,null,new Point(655,310),590*k,115*k);
                    }
                    for(int i=0;i<960;i++){
                        double x=random.NextDouble()*1600-160;
                        double width=1-Math.Min(1,Math.Abs(x-640)/660);
                        double y=i%8==0?random.NextDouble()*1100-220:310+(random.NextDouble()-random.NextDouble())*125;
                        double size=random.NextDouble()*(i%8==0?1.2:.9);
                        var star=new System.Windows.Media.SolidColorBrush(i%2==0?System.Windows.Media.Colors.Lavender:System.Windows.Media.Colors.CornflowerBlue){Opacity=random.NextDouble()*(.12+.6*width)};
                        dc.DrawEllipse(star,null,new Point(x,y),size,size);
                    }
                    dc.Pop();dc.Pop();
                }
                ((Grid)Content).Background=new System.Windows.Media.DrawingBrush(night);
                RenderBoard(Path.Combine(dist,"glass-night.png"));
                var clock=cardLayer.Children.OfType<ThemeSurface>().Single(p=>Equals(p.Tag,Card.Clock));
                clock.PositionLight(new Point(clock.ActualWidth*.62,5));
                RenderBoard(Path.Combine(dist,"glass-highlight.png"));
                Require(!File.ReadAllBytes(Path.Combine(dist,"glass-night.png")).SequenceEqual(File.ReadAllBytes(Path.Combine(dist,"glass-highlight.png"))),"Interactive glass reflection");
                RenderLensSample((System.Windows.Media.DrawingBrush)((Grid)Content).Background,dist,"glass-night-optics.png");
                opt.cardColors.Clear();opt.cardOpacity=1;opt.opacity=.1;
            }
            Require(cardLayer.Children.OfType<ThemeSurface>().Count(x=>x.style==style)==4,"Themed panels");
        }
        var menu=ThemeMenu(Card.Focus);
        menu.Items.OfType<MenuItem>().Single(i=>Equals(i.Header,glass)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Require(ThemeFor(Card.Focus)==glass&&ThemeFor(Card.Clock)==matrix,"Card override");
        SetMatrixAccent("#48DCCA");
        var profile=json.Deserialize<Profile>(json.Serialize(CaptureProfile()));
        ValidateLayout(profile);
        Require(profile.matrixAccent=="#48DCCA"&&profile.cardTheme==matrix&&profile.cardThemes["Focus"]==glass,"Theme profile round trip");
        Duplicate(Card.Focus);
        Require(copies[(Card)100].opt.cardTheme==glass,"Copy theme");
        SetCardTheme(Card.Focus,null);
        Require(ThemeFor(Card.Focus)==matrix&&ThemeFor((Card)100)==glass,"Independent themes");
        OpenSettings(1);settingsWindow.UpdateLayout();
        CapturePanel(Path.Combine(dist,"themes.png"));settingsWindow.Close();
    }
}

partial class Clock {
    internal static void VerifyGlassLive(){
        Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;
        using(var report=new StreamWriter(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"glass-live.txt"))){
            foreach(var screen in System.Windows.Forms.Screen.AllScreens){
                TestWallpaperWindow(screen,report);
                using(var f=new WallpaperFrame(screen.Bounds)){
                    var timer=System.Diagnostics.Stopwatch.StartNew();
                    for(int i=0;i<4;i++){
                        timer.Restart();
                        var ok=f.Read();
                        report.WriteLine(screen.DeviceName+" "+f.source+" "+ok+" "+timer.ElapsedMilliseconds+"ms "+f.signature+" "+f.pixels.Where((p,k)=>k%101==0).Aggregate(0L,(a,b)=>unchecked(a*31+(b&0xffffff))));
                        System.Threading.Thread.Sleep(140);
                    }
                }
            }
        }
    }
}

partial class Clock {
    static void TestWallpaperWindow(System.Windows.Forms.Screen screen,StreamWriter report){
        var w=new Clock(true){Width=480,Height=260,Opacity=.001,ShowActivated=false,IsHitTestVisible=false,
            Left=screen.Bounds.X+55,Top=screen.Bounds.Y+100};
        w.opt=new Options{layout=3,freeform=true,cardTheme=glass,opacity=.52,cardOpacity=.65,
            hidden=widgetIds.Except(new[]{"Clock","Day"}).ToArray()};
        w.opt.positions["Clock"]=new[]{0d,0d,1190d,1239d};
        w.opt.positions["Day"]=new[]{1230d,0d,1190d,1239d};
        GlassFeed.dashboard=w;GlassFeed.PresentedCount=0;
        try{
            w.Draw(w.Now);w.Show();
            WaitGlass(1800);
            int received=GlassFeed.PresentedCount;
            report.WriteLine(screen.DeviceName+" received "+received+" card updates from "+GlassFeed.SourceCount+" shared sources");
            Require(received>=2&&GlassFeed.SourceCount==1,"Live cards receive wallpaper from a shared source");
            w.Hide();WaitGlass(550);
            Require(GlassFeed.SourceCount==0,"Hidden glass released wallpaper");
            report.WriteLine("Hidden sources released");
        }finally{w.Close();GlassFeed.dashboard=null;}
    }
    static void WaitGlass(int ms){
        var frame=new DispatcherFrame();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
        timer.Tick+=(s,e)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);
    }
}
