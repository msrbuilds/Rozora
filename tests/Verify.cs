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
            if(args.Length==1 && args[0]=="--speed-test")Clock.VerifyNetworkSpeed();
            else if(args.Length==1 && args[0]=="--system-test")Clock.VerifySystem();
            else if(args.Length==1 && args[0]=="--freedom")Clock.VerifyFreedom(true);
            else if(args.Length==1 && args[0]=="--everyday-live")Clock.VerifyEverydayLive();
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
        weather=new Reading{temperature_2m=24,apparent_temperature=25,relative_humidity_2m=61,is_day=1};
        observed=Now;
        days=new Forecast{time=Enumerable.Range(0,7).Select(i=>Now.AddDays(i).ToString("yyyy-MM-dd")).ToArray(),
            weather_code=new[]{0,1,2,3,61,2,0},temperature_2m_max=Enumerable.Repeat(26d,7).ToArray(),
            temperature_2m_min=Enumerable.Repeat(18d,7).ToArray()};
        prayerDay=Now.Date;
        times=Array.ConvertAll(new[]{330,720,925,1020,1110},m=>prayerDay.AddMinutes(m));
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
        opt=new Options{layout=3,cardOpacity=1,hidden=widgetIds.Where(id=>id!="Codex" && id!="Claude" && id!="Grok").ToArray()};
        Draw(Now);
        var board=(Canvas)((Viewbox)foregroundLayer).Child;
        var stack=new StackPanel{Background=Paint(dashboardColor)};
        foreach(var card in new[]{Card.Codex,Card.Claude,Card.Grok}){
            var canvas=board.Children.OfType<Canvas>().Single(x=>Equals(x.Tag,card));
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
        Require(AllIds.Distinct().Count()==57 && AllIds.Count(Enabled)==11,"Existing layout stays unchanged");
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
            Require(cardLayer.Children.Count==55 && cardLayer.Children.Cast<Border>().All(b=>b.Height>0),"Full preset "+i);
            StartEdit();
            Require(draft.Count==57 && draft.All(p=>Fits(draft,p.Key,p.Value)),"Full edit "+i);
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
        OpenSettings();
        Exception failure=null;
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
            var gallery=Application.Current.Windows.OfType<Window>().First(w=>w.Title.Contains("gallery"));
            try{
                var root=(DockPanel)gallery.Content;
                var tiles=(WrapPanel)((ScrollViewer)root.Children[1]).Content;
                var heading=(WrapPanel)((StackPanel)root.Children[0]).Children[0];
                var count=(TextBlock)((Border)heading.Children[1]).Child;
                Require(tiles.Children.Count==57 && count.Text=="57 widgets  ·  12 on dashboard","Gallery count");
                var filters=(DockPanel)((StackPanel)root.Children[0]).Children.OfType<DockPanel>().Single();
                var dropdown=(ComboBox)filters.Children[0];
                Func<int,string> option=i=>(string)((ComboBoxItem)dropdown.Items[i]).Content;
                Require(Enumerable.Range(0,dropdown.Items.Count).Select(option).SequenceEqual(new[]{
                    "All widgets (12/57)","On dashboard (12/57)","Essentials (0/11)","Utility (1/8)","Productivity (5/8)","Entertainment (3/8)","Signature (3/7)","Everyday (0/8)","Connected (0/7)"}),"Category counts");
                ((TextBox)filters.Children[2]).Text="garden";
                Require(option(0)=="All widgets (12/57)" && option(2)=="Essentials (0/11)" && option(6)=="Signature (3/7)","Search category counts");
                dropdown.SelectedIndex=1;
                Require(tiles.Children.Count==1 && count.Text=="1 of 57 widgets  ·  12 on dashboard","Gallery search");
                var row=(DockPanel)((StackPanel)((Border)tiles.Children[0]).Child).Children[1];
                Press((Button)row.Children[0]);
                Require(!Enabled("Garden") && count.Text.EndsWith("11 on dashboard"),"Gallery remove");
                Require(dropdown.SelectedIndex==1 && option(1)=="On dashboard (11/57)" && option(6)=="Signature (2/7)","Live dashboard category count");
                ((TextBox)filters.Children[2]).Text="no matching widget";
                Require(count.Text.StartsWith("0 of 57 widgets"),"Empty search count");
                ((TextBox)filters.Children[2]).Text="";
                Require(option(1)=="On dashboard (11/57)" && tiles.Children.Count==11,"Restore category counts");
                dropdown.SelectedIndex=6;
                Require(tiles.Children.Count==7 && count.Text=="7 of 57 widgets  ·  11 on dashboard","Signature category");
                ((TextBox)filters.Children[2]).Text="garden";
                Press((Button)((DockPanel)((StackPanel)((Border)tiles.Children[0]).Child).Children[1]).Children[0]);
                Require(option(6)=="Signature (3/7)" && dropdown.SelectedIndex==6,"Restore active category count");
                ((TextBox)filters.Children[2]).Text="";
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
            }catch(Exception ex){failure=ex;}finally{gallery.Close();}
        }));
        Gallery();settingsWindow.Close();if(failure!=null)throw failure;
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
        Press(surfaces[c].Children.OfType<Button>().Single(b=>Equals(b.Content,label)));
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
    void VerifySmallCards(string dist){
        Require(MemorySize(12UL<<30)=="12 GB" && MemorySize(512UL<<20)=="512 MB","Dedicated memory sizes");
        systemValues=new[]{"3.37 GHz","32 GB","11.7 GB"};
        Require(SpeedSampleSize(64000,.001)==MaxChunk && SpeedSampleSize(64000,1)==28800,"Adaptive transfer size");
        Require(SpeedMbps(1000000,.5)==16,"Convert bytes to Mbps");
        opt=new Options{layout=3,freeform=true,cardOpacity=1,outlook=true};
        Width=2520;Height=1418;
        foreach(Card c in Enum.GetValues(typeof(Card))){
            if(c<=Card.Azan)continue;
            opt.hidden=widgetIds;opt.added=new[]{c.ToString()};
            opt.positions[c.ToString()]=new[]{0d,0d,1256d,174d};
            Draw(Now);RefreshExtras();
            Require(surfaces[c].Width>1500,"Wide default state "+c);
        }
        SampleEveryday();SampleProductivity();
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
        var featured=new[]{Card.Activity,Card.Battery,Card.MediaPlayer,Card.Habits,Card.GitHub,Card.Kanban,Card.Processes,Card.Breaks,Card.GoogleCalendar};
        foreach(var size in new[]{new Size(366,265),new Size(1256,198),new Size(1256,308),new Size(566,450),new Size(310,135),new Size(250,250),new Size(390,215),new Size(488,265),
            new Size(610,210),new Size(720,200),new Size(1256,174),new Size(2100,135)}){
            opt.data["Agenda"]=size.Width==366?"":sampleAgenda;
            feeds[Card.Currency].rows=sampleRates.Take(size.Width==366?1:2).ToList();
            bool wide=size.Width>=600;
            opt.light=size.Width==250;
            opt.military=size.Width==390;
            sudoku=opt.light||size.Width==720;ResetPuzzle();
            int columns=wide?2:6;
            var sheet=new System.Windows.Controls.Primitives.UniformGrid{Columns=columns,Rows=7,Background=Paint(dashboardColor)};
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
                    foreach(var value in systemValues)Require(fields.Any(g=>CardText(g).Text==value),"Hardware details "+value+" "+size);
                }
                if(c==Card.Network){
                    Require(body.Children.OfType<Button>().Select(b=>b.Content).SequenceEqual(new object[]{"Check latency","Speed test"}),"Network actions");
                    var readings=body.Children.OfType<Grid>().Select(g=>CardText(g).Text).ToArray();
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
                if(sheet.Children.Count==columns*7 || c==Card.Notion){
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
        if(page==1)foreach(var card in new[]{Card.Network,Card.SystemStats}){
            bool network=card==Card.Network;
            if(size.Width!=720 && size.Width!=(network?488:566))continue;
            int index=(int)card;
            var region=new Int32Rect(index%columns*(int)(size.Width+10),index/columns*(int)(size.Height+10),(int)size.Width+10,(int)size.Height+10);
            var sample=new PngBitmapEncoder();
            sample.Frames.Add(BitmapFrame.Create(new CroppedBitmap(bmp,region)));
            using(var file=File.Create(Path.Combine(dist,(network?"network-":"system-")+size.Width+".png")))sample.Save(file);
        }
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var file=File.Create(Path.Combine(dist,(columns==6?"small-"+size.Width+(page==1?"":"-"+page):"wide-"+size.Width+"-"+page)+".png")))png.Save(file);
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
        CapturePanel(Path.Combine(dist,"profiles.png"));
        settingsWindow.Close();
    }
    internal static void VerifyRelease(){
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
            VerifyFreedom();
            var connected=new Clock(true);connected.VerifyProductivity(dist);connected.Close();
            var essentials=new Clock(true);essentials.VerifyEveryday(dist);essentials.Close();
#if STORE
            w.Width=1920;w.Height=1080;
            w.Preset(0);
            w.RenderBoard(Path.Combine(dist,"01-Dashboard.png"));
            w.StartEdit();
            w.RenderBoard(Path.Combine(dist,"02-Editor.png"));
            w.FinishEdit(false);
            w.opt.light=true;
            w.Preset(5);
            w.RenderBoard(Path.Combine(dist,"03-Four-columns.png"));
            w.opt.light=false;
            w.Preset(3);
            w.SetWidgets(new[]{"Outlook","Grok","Day"},false);
            w.RenderBoard(Path.Combine(dist,"04-Focus.png"));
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
