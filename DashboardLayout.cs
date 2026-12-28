using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Automation;

partial class Clock {
    public class LayoutOptions {
        public int[] widths={25,50,25};
        public int gap=23;
        public bool fit=true;
        public Dictionary<string,int> columns=new Dictionary<string,int>();
        public Dictionary<string,int> sizes=new Dictionary<string,int>();
    }
    static readonly string[] presetNames={"Classic","Equal","Mirrored","Two columns","Stack","Four columns"};
    static readonly int[][] splits={
        new[]{25,50,25},new[]{33,34,33},new[]{25,50,25},new[]{62,38},new[]{100},new[]{20,40,20,20}
    };
    // Each row follows the Card enum. Keep the three center widgets on a single surface.
    static readonly int[][] placements={
        new[]{1,0,0,0,1,2,2,2,2},new[]{1,0,0,0,1,2,2,2,2},
        new[]{1,2,2,2,1,0,0,0,0},new[]{0,0,1,1,0,1,1,1,0},
        new int[9],new[]{1,0,0,3,1,2,2,2,3}
    };
    static readonly int[] cardSizes={50,60,70,80,90,100};
    static readonly Card[] cardOrder=new[]{Card.Clock,Card.Focus,Card.Spotify,Card.Activity,Card.Outlook,Card.Codex,Card.Claude,Card.Grok,Card.Day}.Concat(Extras.Select(x=>x.id)).ToArray();
    static int DefaultColumn(int preset,Card c){
        if(c==Card.Weather||c==Card.Azan)c=Card.Clock;
        return c>Card.Azan ? ((int)c-11)%splits[preset].Length : placements[preset][(int)c];
    }
    LayoutOptions LayoutConfig {
        get {
            var l=opt.dashboard;
            if(l==null || l.widths==null || l.widths.Length<1 || l.widths.Length>4 ||
                l.widths.Any(x=>x<15||x>100) || l.widths.Sum()!=100)
                l=opt.dashboard=new LayoutOptions();
            if(l.columns==null) l.columns=new Dictionary<string,int>();
            if(l.sizes==null) l.sizes=new Dictionary<string,int>();
            l.gap=Math.Max(8,Math.Min(48,l.gap));
            return l;
        }
    }
    int ColumnOf(Card card){
        int col;
        var l=LayoutConfig;
        if(l.columns.TryGetValue(card.ToString(),out col) && col>=0 && col<l.widths.Length)return col;
        return DefaultColumn(Array.FindIndex(splits,s=>s.Length==l.widths.Length),Kind(card));
    }
    int SizeOf(Card card){
        int v;
        return LayoutConfig.sizes.TryGetValue(card.ToString(),out v)&&cardSizes.Contains(v)?v:100;
    }
    void Preset(int n){
        RememberLayout();opt.freeform=false;
        var l=opt.dashboard=new LayoutOptions{widths=(int[])splits[n].Clone(),fit=splits[n].Length>=3};
        foreach(Card c in cardOrder) l.columns[c.ToString()]=DefaultColumn(n,c);
        if(n==4)foreach(Card c in cardOrder)l.sizes[c.ToString()]=60;
        LayoutChanged();
    }
    void LayoutChanged(){
        SaveView();
        if(settingsPage==6)RefreshSettings();
    }
    bool ShowAIHeading(){
        var widths=LayoutConfig.widths;
        int last=widths.Length-1;
        return !Extras.Any(x=>Enabled(x.id.ToString()) && ColumnOf(x.id)==last) && widths[last]==25 && new[]{Card.Codex,Card.Claude,Card.Grok}.Any(c=>Enabled(c.ToString())&&ColumnOf(c)==last)
            && !new[]{Card.Clock,Card.Focus,Card.Activity,Card.Outlook,Card.Spotify}.Any(c=>ColumnOf(c)==last);
    }
    // Draw into the card's original coordinate system. Scale its contents and hit targets together.
    void Widget(Card card,Action draw){
        if(!Enabled(card.ToString()))return;
        BeginCard(card);
        var board=face;
        face=new Canvas{Tag=card};
        PrepareActions(face);
        draw();
        var bg=(Border)cardLayer.Children[cardLayer.Children.Count-1];
        face.Width=bg.Width;face.Height=bg.Height;
        foreach(UIElement child in face.Children){
            Canvas.SetLeft(child,Canvas.GetLeft(child)-Canvas.GetLeft(bg));
            Canvas.SetTop(child,Canvas.GetTop(child)-Canvas.GetTop(bg));
        }
        board.Children.Add(face);
        face=board;
    }
    ScrollViewer boardScroll;
    void ArrangeDashboard(){
        var l=LayoutConfig;
        double screenW=Width>0?Width:1680,screenH=Height>0?Height:945;
        double viewport=Math.Max(780,Math.Round(face.Width*screenH/screenW));
        var panels=cardLayer.Children.Cast<Border>().ToDictionary(b=>(Card)b.Tag);
        var content=face.Children.OfType<Canvas>().Where(c=>c.Tag is Card).ToDictionary(c=>(Card)c.Tag);
        double extent=viewport;
        const double top=137, margin=42;
        double left=0;
        for(int i=0;i<l.widths.Length;i++){
            double track=face.Width*l.widths[i]/100.0;
            double start=left+(i==0?margin:l.gap/2.0);
            double end=left+track-(i==l.widths.Length-1?margin:l.gap/2.0);
            left+=track;
            var order=BoardOrder().ToList();
            var cards=order.Where(c=>panels.ContainsKey(c)&&ColumnOf(StackAnchor(c))==i)
                .OrderBy(c=>order.IndexOf(StackAnchor(c))).ToArray();
            if(cards.Length==0)continue;
            double width=end-start;
            var natural=cards.Sum(c=>width*ColumnRatio(c,content[c]));
            double gaps=(cards.Length-1)*l.gap;
            double available=viewport-top-margin-gaps;
            double factor=l.fit?Math.Min(1,Math.Max(cards.Any(c=>c>Card.Azan)?Math.Min(1,440/width):0,available/natural)):1;
            double y=top;
            foreach(var c in cards){
                var box=content[c];
                var panel=panels[c];
                double w=width*factor*SizeOf(StackAnchor(c))/100.0;
                // Keep the selected column footprint even when the inner content reflows.
                double height=w*ColumnRatio(c,box);
                if(IsCopy(c))SizeCopy(c,box,w,height);
                else if(SeparateCenter && c<=Card.Azan)FitSingle(c,box,w,height);
                else if(c==Card.Focus)CompactFocus(box,w/height);
                else if(c!=Card.Clock)FitCompact(c,box,w,height);
                double scale=Math.Min(w/box.Width,height/box.Height);
                double x=start+(width-w)/2;
                panel.Width=w;panel.Height=height;
                panel.CornerRadius=new CornerRadius(Math.Min(panel.CornerRadius.TopLeft*scale,height/5));
                box.RenderTransform=new ScaleTransform(scale,scale);
                Canvas.SetLeft(panel,x);Canvas.SetTop(panel,y);
                Canvas.SetLeft(box,x+(w-box.Width*scale)/2);Canvas.SetTop(box,y+(height-box.Height*scale)/2);
                WorkspaceMarker(c,new Rect(x,y,w,height));
                y+=panel.Height+l.gap;
            }
            extent=Math.Max(extent,y-l.gap+margin);
        }
        face.Height=cardLayer.Height=extent;
        // Keep the two viewboxes aligned and restore the scroll position on timed data refreshes.
        double offset=boardScroll==null?0:boardScroll.VerticalOffset;
        boardScroll=null;
        if(extent>viewport+.01){
            var layers=(Grid)Content;
            Content=null;
            layers.Height=extent*screenW/face.Width;
            boardScroll=new ScrollViewer{Content=layers,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Background=Brushes.Transparent};
            Content=boardScroll;
            if(offset>0)boardScroll.ScrollToVerticalOffset(offset);
        }
    }

    void CardLayoutMenu(ContextMenu menu,Card card){
        var l=LayoutConfig;
        var move=new MenuItem{Header="Move to column"};
        for(int i=0;i<l.widths.Length;i++){
            int col=i;
            Command(move,"Column "+(i+1),()=>{RememberLayout();l.columns[StackAnchor(card).ToString()]=col;LayoutChanged();},ColumnOf(StackAnchor(card))==col);
        }
        if(l.widths.Length>1)menu.Items.Add(move);
        var size=new MenuItem{Header="Card size"};
        foreach(var percent in cardSizes){
            int v=percent;
            Command(size,v+"%",()=>{RememberLayout();l.sizes[StackAnchor(card).ToString()]=v;LayoutChanged();},SizeOf(StackAnchor(card))==v);
        }
        menu.Items.Add(size);
    }
    static void SetWidth(int[] widths,int index,int target){
        // Change one percentage point at a time so other columns respect the 15% minimum.
        target=Math.Max(15,Math.Min(target,100-15*(widths.Length-1)));
        while(widths[index]!=target){
            int step=target>widths[index]?1:-1;
            int other=Enumerable.Range(0,widths.Length).Where(k=>k!=index).OrderByDescending(k=>step*widths[k]).First();
            widths[index]+=step;widths[other]-=step;
        }
    }
    static ComboBox Choice(string label,string[] options,int index,Action<int> change){
        var combo=new ComboBox{ItemsSource=options,SelectedIndex=index,Padding=new Thickness(6),MinWidth=80};
        AutomationProperties.SetName(combo,label);
        combo.SelectionChanged+=(s,e)=>{if(combo.SelectedIndex>=0)change(combo.SelectedIndex);};
        return combo;
    }
    void LayoutPage(){
        var l=LayoutConfig;
        if(opt.layout!=3)settingsBody.Children.Add(PanelButton("Switch to Dashboard",()=>ChangeLayout(3)));
        if(opt.layout==3){
            var controls=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,4)};
            controls.Children.Add(PanelButton("Edit dashboard",()=>{settingsWindow.Close();StartEdit();}));
            if(opt.freeform || opt.positions.Count>0){
                var toggle=PanelButton(opt.freeform?"Use columns":"Restore freeform",()=>{RememberLayout();opt.freeform=!opt.freeform;LayoutChanged();});
                toggle.Margin=new Thickness(8,0,0,0);controls.Children.Add(toggle);
            }
            settingsBody.Children.Add(controls);
        }
        if(opt.freeform)settingsBody.Children.Add(Note("Freeform is active. Choose a preset or Use columns to return to the grid. Your freeform layout will be kept."));
        settingsBody.Children.Add(Note("Presets replace column and size settings. Widget visibility and colors stay the same."));
        var tiles=new UniformGrid{Columns=3,Rows=2};
        for(int i=0;i<splits.Length;i++){
            int n=i;
            var b=PanelButton(presetNames[i],()=>Preset(n));
            b.Margin=new Thickness(3);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            AutomationProperties.SetName(b,presetNames[i]);
            bool match=!opt.freeform && l.widths.SequenceEqual(splits[i]) && cardOrder.All(c=>ColumnOf(c)==DefaultColumn(n,c));
            b.Background=match?Paint("#C4E6E2"):Brushes.White;
            var stack=new StackPanel();
            var picture=new Grid{Height=30,Margin=new Thickness(0,2,0,4)};
            for(int j=0;j<splits[i].Length;j++){
                picture.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(splits[i][j],GridUnitType.Star)});
                var bar=new Border{CornerRadius=new CornerRadius(4),Margin=new Thickness(2,0,2,0),
                    Background=Paint(j==placements[i][0]?"#158979":j==placements[i][5]?"#7C96BA":"#BACCD7")};
                Grid.SetColumn(bar,j);picture.Children.Add(bar);
            }
            stack.Children.Add(picture);
            var label=CopyText(presetNames[i],13,"#172C42",match);
            label.HorizontalAlignment=HorizontalAlignment.Center;stack.Children.Add(label);
            b.Content=stack;tiles.Children.Add(b);
        }
        settingsBody.Children.Add(tiles);
        if(opt.freeform)return;
        Group("Columns");
        Row("Column count",Choice("Columns",new[]{"1","2","3","4"},l.widths.Length-1,n=>Preset(new[]{4,3,0,5}[n])));
        if(l.widths.Length>1){
            var sliders=new Slider[l.widths.Length];
            var labels=new TextBlock[l.widths.Length];
            bool syncing=false;
            for(int i=0;i<l.widths.Length;i++){
                int idx=i;
                var line=new StackPanel{Orientation=Orientation.Horizontal};
                var slider=sliders[i]=new Slider{Minimum=15,Maximum=100-15*(l.widths.Length-1),Width=180,
                    TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Value=l.widths[i]};
                string title="Column "+(i+1);
                AutomationProperties.SetName(slider,title+" width");
                labels[i]=CopyText(l.widths[i]+"%");labels[i].Width=46;labels[i].TextAlignment=TextAlignment.Right;
                line.Children.Add(slider);line.Children.Add(labels[i]);Row(title,line);
                slider.ValueChanged+=(s,e)=>{
                    if(syncing)return;
                    RememberLayout();SetWidth(l.widths,idx,(int)slider.Value);
                    syncing=true;
                    for(int j=0;j<sliders.Length;j++){sliders[j].Value=l.widths[j];labels[j].Text=l.widths[j]+"%";}
                    syncing=false;
                    SaveView();
                };
            }
        }
        Switch("Fit columns to screen",l.fit,v=>{RememberLayout();l.fit=v;SaveView();},"Turn off for larger cards with vertical scrolling.");
        Row("Spacing",Choice("Spacing",new[]{"Tight","Regular","Wide"},l.gap==8?0:l.gap==23?1:2,i=>{RememberLayout();l.gap=new[]{8,23,48}[i];SaveView();}));
        Group("Card placement and size");
        settingsBody.Children.Add(Note("Size is relative to the available space in each column. Clock, weather and Azan share a card."));
        foreach(Card c in cardOrder){
            var card=c;
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            string title=cardNames[(int)c];
            var move=Choice(title+" column",Enumerable.Range(1,l.widths.Length).Select(i=>"Column "+i).ToArray(),ColumnOf(StackAnchor(c)),
                i=>{RememberLayout();l.columns[StackAnchor(card).ToString()]=i;SaveView();});
            move.Margin=new Thickness(0,0,8,0);line.Children.Add(move);
            line.Children.Add(Choice(title+" size",cardSizes.Select(v=>v+"%").ToArray(),Array.IndexOf(cardSizes,SizeOf(StackAnchor(c))),
                i=>{RememberLayout();l.sizes[StackAnchor(card).ToString()]=cardSizes[i];SaveView();}));
            Row(title,line,CardWidgets(c).Any(Enabled)?null:"Hidden");
        }
        settingsBody.Children.Add(PanelButton("Reset to Classic",()=>Preset(0)));
    }
}
