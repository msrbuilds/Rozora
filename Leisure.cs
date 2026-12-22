using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using Forms=System.Windows.Forms;

partial class Clock {
    class Album {
        public string[] files;
        public BitmapSource photo;
        public string name;
        public int position;
        public bool busy;
        public string day;
    }
    readonly Dictionary<Card,Album> albums=new Dictionary<Card,Album>();
    void PickFolder(Card c){
        using(var picker=new Forms.FolderBrowserDialog{Description="Choose a local folder with JPEG or PNG photos",ShowNewFolderButton=false}){
            if(picker.ShowDialog(new PickerOwner{Handle=new System.Windows.Interop.WindowInteropHelper(this).Handle})!=Forms.DialogResult.OK)return;
            albums.Remove(c);Record(c.ToString(),picker.SelectedPath);NextPhoto(c);
        }
    }
    async void NextPhoto(Card c){
        var path=ReadValue(c.ToString());if(path=="")return;
        Album a;
        if(!albums.TryGetValue(c,out a))albums[c]=a=new Album();
        if(a.busy)return;
        a.busy=true;
        var date=Now;
        try{
            if(a.files==null || a.day!=DayKey(date)){
                a.day=DayKey(date);
                a.files=await Task.Run(()=>Directory.EnumerateFiles(path).Where(p=>new[]{".jpg",".jpeg",".png"}.Contains(Path.GetExtension(p).ToLowerInvariant())).Where(p=>{
                    if(c==Card.Photos)return true;
                    var stamp=File.GetLastWriteTime(p);
                    return stamp.Year<date.Year&&stamp.Month==date.Month&&stamp.Day==date.Day;
                }).Take(2000).ToArray());
            }
            if(a.files.Length==0){a.photo=null;a.name=c==Card.Photos?"No JPEG or PNG files":"No anniversaries today";return;}
            string file=a.files[a.position++%a.files.Length];
            a.photo=await Task.Run(()=>{
                var img=new BitmapImage();
                using(var stream=File.OpenRead(file)){
                    img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=900;
                    img.StreamSource=stream;img.EndInit();img.Freeze();
                }
                return img;
            });
            a.name=Path.GetFileName(file);
        }catch(Exception){a.photo=null;a.name="Cannot read this photo or folder";}
        finally{a.busy=false;UpdateCard(c);}
    }
    void PhotoCard(Card c){
        bool memories=c==Card.Memories;
        Album a;
        albums.TryGetValue(c,out a);
        var story=CurrentStory(c);
        int w=memories?175:496;
        if(a!=null && a.photo!=null){
            var image=new Border{Width=w,Height=162,CornerRadius=new CornerRadius(14),Background=new ImageBrush(a.photo){Stretch=Stretch.UniformToFill},ToolTip=a.name};
            Put(image,30,85);
            image.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(550)));
        }else{
            var note=Txt(a==null?"Choose a photo folder":a.name??"Loading…",30,100,w,124,23,muted);note.TextWrapping=TextWrapping.Wrap;
        }
        if(memories){
            var label=Txt(story==null?"Wikipedia · "+Now.ToString("d MMM"):story.title,221,83,304,164,22,ink);
            label.TextWrapping=TextWrapping.Wrap;label.ToolTip=label.Text;
        }
        Action pick=()=>PickFolder(c),nextPhoto=()=>{NextPhoto(c);if(memories)NextStory(c);};
        if(memories && story!=null && Https(story.url))Controls("Next",nextPhoto,"Folder",pick,"Read ↗",(Action)(()=>Launch(story.url)));
        else Controls("Choose folder",pick,"Next",nextPhoto);
    }
    void SkyWatch(){
        var age=((DateTime.UtcNow-new DateTime(2000,1,6,18,14,0,DateTimeKind.Utc)).TotalDays%29.530588853+29.530588853)%29.530588853;
        var phase=new[]{"New moon","Waxing crescent","First quarter","Waxing gibbous","Full moon","Waning gibbous","Last quarter","Waning crescent"}[(int)Math.Round(age/29.530588853*8)%8];
        double light=(1-Math.Cos(2*Math.PI*age/29.530588853))/2;
        Box(32,102,123,123,tile,62);
        for(int i=0;i<61;i++){
            double radius=Math.Sqrt(Math.Max(0,61*61-(i*2-60)*(i*2-60)));
            Box(93+(age<14.765?radius*(1-2*light):-radius),103+i*2,2*radius*light,3,lavender,0);
        }
        Txt(phase,181,93,350,55,32,ink,true);
        Txt(light.ToString("0%")+" illuminated · approx.",181,149,352,42,22,muted);
        int n=days==null||days.time==null?-1:Array.IndexOf(days.time,DayKey(Now));
        DateTime rise,set;
        if(n>=0 && days.sunrise!=null && days.sunset!=null && DateTime.TryParse(days.sunrise.ElementAtOrDefault(n),out rise)&&DateTime.TryParse(days.sunset.ElementAtOrDefault(n),out set)){
            Txt("↑  "+rise.ToString("HH:mm")+"     ↓  "+set.ToString("HH:mm"),181,200,348,41,26,gold,true);
            Line(Now<rise?"Sunrise in "+Duration((int)(rise-Now).TotalSeconds):Now>=set?"After sunset":Duration((int)(set-Now).TotalSeconds)+" daylight left",3,accent,24);
        }else Controls("Refresh daylight",(Action)Refresh);
    }
    static readonly string[] trivia={
        "Which planet has the shortest day?|Jupiter rotates in just under ten hours.",
        "What does the P in PNG mean?|Portable, in Portable Network Graphics.",
        "Which animal has three hearts?|An octopus has two gill hearts and one systemic heart.",
        "Where is the Sea of Tranquility?|On the Moon. Apollo 11 landed there in 1969.",
        "Which number is the only even prime?|Two. Every larger even number is divisible by two.",
        "Which is the largest ocean?|The Pacific covers more area than all land combined.",
        "Which language gave us the word algebra?|Arabic, from al-jabr.",
        "What is the smallest bone in the body?|The stapes, in the middle ear.",
        "Which gas makes up most of our air?|Nitrogen makes up about 78 percent.",
        "Which continent spans every hemisphere?|Africa crosses the equator and the prime meridian.",
        "How many bits are in an IPv6 address?|128 bits, compared with 32 in IPv4.",
        "Which country has a non-rectangular national flag?|Nepal uses two joined pennants.",
        "What was the first artificial satellite?|Sputnik 1 entered orbit in 1957.",
        "Which planet has the Great Red Spot?|Jupiter. The spot is a giant storm."
    };
    bool revealed;
    void Discover(){
        var pair=trivia[(Now.DayOfYear+IndexFor(Card.Discovery,trivia.Length))%trivia.Length].Split('|');
        var text=Txt(pair[revealed?1:0],30,91,496,131,29,revealed?accent:ink,true);
        text.TextWrapping=TextWrapping.Wrap;
        Controls(revealed?"Question":"Reveal",(Action)(()=>{revealed=!revealed;UpdateCard(Card.Discovery);}),"Next",(Action)(()=>{revealed=false;Advance(Card.Discovery,trivia.Length);}));
    }
    bool sudoku;
    readonly Random dice=new Random();
    int[] puzzle;
    string clues;
    void ResetPuzzle(){
        if(sudoku){
            var numbers="1234".OrderBy(x=>dice.Next()).ToArray();
            clues=new string("1004041021030320".Select(ch=>ch=='0'?'0':numbers[ch-'1']).ToArray());
            puzzle=clues.Select(ch=>ch-'0').ToArray();
        }else{
            puzzle=new[]{1,2,3,4,5,6,7,8,0};
            for(int i=0;i<90;i++)Slide(dice.Next(9));
        }
    }
    void Slide(int i){
        int j=Array.IndexOf(puzzle,0);
        if(Math.Abs(i/3-j/3)+Math.Abs(i%3-j%3)!=1)return;
        puzzle[j]=puzzle[i];puzzle[i]=0;
    }
    bool Solved(){
        if(!sudoku)return puzzle.SequenceEqual(new[]{1,2,3,4,5,6,7,8,0});
        if(puzzle.Contains(0))return false;
        for(int i=0;i<4;i++){
            var range=Enumerable.Range(0,4);
            if(range.Select(j=>puzzle[4*i+j]).Distinct().Count()!=4 ||
                range.Select(j=>puzzle[4*j+i]).Distinct().Count()!=4 ||
                range.Select(j=>puzzle[8*(i/2)+2*(i%2)+4*(j/2)+j%2]).Distinct().Count()!=4)return false;
        }
        return true;
    }
    void MiniGames(){
        if(puzzle==null)ResetPuzzle();
        int cols=sudoku?4:3,side=sudoku?54:73;
        for(int i=0;i<puzzle.Length;i++){
            int idx=i;
            int x=28+i%cols*side+(sudoku?i%4/2*5:0),y=87+i/cols*side+(sudoku?i/8*5:0);
            if(sudoku && clues[i]!='0')Label(puzzle[i].ToString(),x,y,49,49,26,accent,true,true);
            else ActionButton(puzzle[i]==0?"":puzzle[i].ToString(),x,y,side-5,side-5,()=>{
                if(sudoku)puzzle[idx]=(puzzle[idx]+1)%5;else Slide(idx);
                UpdateCard(Card.Games);
            },null,"Cell "+(i+1)+" · "+puzzle[i]);
        }
        MatrixHeading(Txt(Solved()?"Solved!":sudoku?"Mini Sudoku":"Sliding tiles",276,86,251,47,30,accent,true));
        var help=Txt(sudoku?"Tap to cycle 1–4. Fill rows, columns and blocks.":"Slide tiles into order from 1 to 8.",276,132,249,72,20,muted);
        help.TextWrapping=TextWrapping.Wrap;
        ActionButton("New puzzle",274,209,247,45,()=>{ResetPuzzle();UpdateCard(Card.Games);});
        ActionButton(sudoku?"Sliding tiles":"Mini Sudoku",274,263,247,45,()=>{sudoku=!sudoku;ResetPuzzle();UpdateCard(Card.Games);});
    }
    void Leisure(Card c){
        if(c==Card.Photos || c==Card.Memories)PhotoCard(c);
        else if(c==Card.Discovery)Discover();
        else if(c==Card.Sky)SkyWatch();
        else if(c==Card.Games)MiniGames();
        else AudioCard(c);
    }
    void TickLeisure(){
        foreach(var c in new[]{Card.Photos,Card.Memories})
            if(Enabled(c.ToString()) && (!albums.ContainsKey(c)||counter%30==0))NextPhoto(c);
        if(!Enabled("Spectrum"))StopSpectrum();
        if(!Enabled("Ambient"))StopAmbient();
    }
    void StopWidgets(){
        StopSpeedTest();StopAmbient();StopSpectrum();ClearClips();CommitWork(false);
    }
}
