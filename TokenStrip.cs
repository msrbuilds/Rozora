using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Automation;
using System.Globalization;

partial class Clock {
    void SampleTokens(){
        codexTotals=new TokenTotals{today=40700,month=1284000,lifetime=2600000000,first=Now.AddMonths(-5)};
        claudeTotals=new TokenTotals{today=1234567,month=54000000,lifetime=250000000,first=Now.AddMonths(-7)};
    }
    static bool IsUsageCard(Card c){return c==Card.Codex||c==Card.Claude||c==Card.Grok;}
    static double TokenHeight(double h){return Limit(h*.23,50,78);}
    static string ShortTokens(long n){
        string[] units={"","K","M","B","T"};
        double value=n;int i=0;
        while(value>=999.95&&i<units.Length-1){value/=1000;i++;}
        return value.ToString(i==0?"0":value<10?"0.##":"0.#",CultureInfo.InvariantCulture)+units[i];
    }
    void TokenStrip(Card card,Canvas widget){
        if(!IsUsageCard(card))return;
        var rows=widget.Children.OfType<Grid>().ToArray();
        var note=rows.Last();
        var report=CardText(note);
        var tag=CardText(rows[1]);
        var provider=card==Card.Claude?"Claude Code":card==Card.Codex?"Codex":"Grok Bot";
        var data=card==Card.Codex?codexTotals:card==Card.Claude?claudeTotals:null;
        double w=widget.Width,h=widget.Height,depth=TokenHeight(h);
        double y=h-VerticalInset(h)-depth;
        var tint=tag.Foreground;
        var font=report.FontFamily;
        var strip=new UniformGrid{Columns=4,Rows=1,Background=Brushes.Transparent};
        Place(strip,20,y,w-40,depth);
        note.Visibility=Visibility.Collapsed;
        // Preserve the plan report and its help text above the token breakdown.
        tag.Text=report.Text.Replace("Reported ","");
        rows[1].ToolTip=report.Text+(report.ToolTip==null?"":"\n"+report.ToolTip);
        TypeRow(rows[1],w-322,Canvas.GetTop(rows[1]),240,rows[1].Height,21,TextAlignment.Right);
        string help;
        if(data==null||data.lifetime==0){
            string status=card==Card.Grok?"Token counts unavailable":data==null?"Reading local tokens…":
                data.partial?"Token history unavailable":"No local token history";
            help=card==Card.Grok?"Grok Bot reports a weekly percentage only.":provider+" · "+status;
            strip.Columns=1;
            strip.Children.Add(new TextBlock{Text=status,FontFamily=font,Foreground=report.Foreground,FontSize=21,
                VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center});
        }else{
            string[] labels={data.partial?"Partial":"Local","Today","This month","Lifetime"};
            string[] values={"Tokens",ShortTokens(data.today),ShortTokens(data.month),ShortTokens(data.lifetime)};
            help=provider+" · Local token history since "+data.first.ToString("d MMM yyyy")+
                "\nToday   "+data.today.ToString("N0")+"\nThis month   "+data.month.ToString("N0")+
                "\nLifetime   "+data.lifetime.ToString("N0")+"\nCalendar periods follow the dashboard city."+
                (data.partial?"\nSome local records could not be read.":"");
            for(int i=0;i<4;i++){
                var cell=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                cell.Children.Add(new TextBlock{Text=labels[i],FontFamily=font,FontSize=19,Foreground=report.Foreground,TextAlignment=TextAlignment.Center});
                cell.Children.Add(new TextBlock{Text=values[i],FontFamily=font,FontSize=25,FontWeight=FontWeights.SemiBold,
                    Foreground=i==0?tint:CardText(rows[0]).Foreground,TextAlignment=TextAlignment.Center});
                strip.Children.Add(new Viewbox{Child=cell,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(3,1,3,0)});
            }
        }
        strip.ToolTip=help;
        AutomationProperties.SetName(strip,help);
        widget.Children.Add(strip);
    }
}
