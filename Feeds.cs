using System;
using System.Linq;
using System.Windows;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Xml;
using System.Xml.Linq;
using System.IO;
using System.Windows.Controls;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Clock {
    class Story {
        public string title,detail,source,url;
        public int[] heat;
        public Story(string a,string b,string c,string link=""){title=a;detail=b;source=c;url=link;}
    }
    class Feed {
        public DateTime due,updated;
        public List<Story> rows=new List<Story>();
        public bool busy,failed;
        public int index;
    }
    readonly Dictionary<Card,Feed> feeds=new Dictionary<Card,Feed>();
    static readonly HttpClient reader=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
        Timeout=TimeSpan.FromSeconds(14),MaxResponseContentBufferSize=6000000};
    static async Task<string> Download(string url,bool personal=false){
        if(!Https(url))throw new FormatException();
        using(var req=new HttpRequestMessage(HttpMethod.Get,url)){
            req.Headers.UserAgent.ParseAdd("Rozora/"+ReleaseVersion+" (+https://github.com/msrbuilds/Rozora)");
            if(personal && req.RequestUri.Host=="api.github.com")
                req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",Environment.GetEnvironmentVariable("ROZORA_GITHUB_TOKEN"));
            using(var res=await reader.SendAsync(req).ConfigureAwait(false)){
                res.EnsureSuccessStatusCode();
                return await res.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
        }
    }
    static async Task<object> FetchJson(string url,bool personal=false){
        var raw=await Download(url,personal).ConfigureAwait(false);
        return new JavaScriptSerializer{MaxJsonLength=6000000}.DeserializeObject(raw);
    }
    static object Field(object data,string path){
        foreach(string name in path.Split('.')){
            var map=data as Map;
            if(map==null || !map.TryGetValue(name,out data))return null;
        }
        return data;
    }
    static string Value(object data,string path){return Convert.ToString(Field(data,path),CultureInfo.InvariantCulture)??"";}
    static IEnumerable<object> Rows(object data,string path=""){
        return ((path==""?data:Field(data,path)) as object[])??new object[0];
    }
    static IEnumerable<Story> Headlines(string xml,string origin){
        var options=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4000000};
        using(var input=XmlReader.Create(new StringReader(xml),options)){
            var doc=XDocument.Load(input);
            foreach(var item in doc.Descendants().Where(e=>e.Name.LocalName=="entry"||e.Name.LocalName=="item").Take(40)){
                var title=item.Elements().FirstOrDefault(e=>e.Name.LocalName=="title");
                var link=item.Elements().FirstOrDefault(e=>e.Name.LocalName=="link");
                if(title==null || link==null)continue;
                var address=(string)link.Attribute("href")??link.Value.Trim();
                if(Https(address))yield return new Story(title.Value.Trim(),new Uri(origin).Host,"RSS",address);
            }
        }
    }
    const string sportsRoot="https://site.api.espn.com/apis/personalized/v2/scoreboard/header?sport=";
    static async Task<string> Innings(string link,string type){
        var m=Regex.Match(link,@"/series/(\d+)/(?:scorecard|game)/(\d+)");
        if(!m.Success)return "";
        var data=await FetchJson("https://site.web.api.espn.com/apis/site/v2/sports/cricket/"+m.Groups[1]+"/summary?event="+m.Groups[2]);
        var match=Rows(data,"header.competitions").FirstOrDefault();
        var innings=Rows(match,"competitors").SelectMany(x=>Rows(x,"linescores")).OrderBy(x=>Value(x,"period")).LastOrDefault();
        string runs=Value(Rows(innings,"partnerships").LastOrDefault(),"runs");
        string detail=runs==""?"":"Stand "+runs;
        int target,score;
        double overs;
        if(int.TryParse(Value(innings,"target"),out target)&&int.TryParse(Value(innings,"runs"),out score)&&target>score &&
            double.TryParse(Value(innings,"overs"),NumberStyles.Float,CultureInfo.InvariantCulture,out overs)){
            int balls=(type.Contains("T20")?120:type=="ODI"?300:0)-(int)overs*6-(int)Math.Round(10*(overs-(int)overs));
            if(balls>0 && Value(match,"reducedOvers")!="True")
                detail+="  RRR "+(6.0*(target-score)/balls).ToString("0.00");
        }
        return detail;
    }
    static async Task<List<Story>> Scores(bool cricket,bool companion){
        var result=new List<Story>();
        var root=await FetchJson(sportsRoot+(cricket?"cricket":"soccer&league=eng.1"));
        var events=Rows(root,"sports").SelectMany(s=>Rows(s,"leagues")).SelectMany(l=>Rows(l,"events"))
            .OrderByDescending(e=>companion && Value(e,"name").Contains("Pakistan"))
            .ThenBy(e=>Value(e,"status")=="in"?0:Value(e,"status")=="pre"?1:2);
        bool detailed=false;
        foreach(var e in events){
            string status=Value(e,"status"),url=Value(e,"link"),info=Value(e,"fullStatus.summary");
            if(info=="")info=Value(e,"summary");
            if(status=="pre")info=DateTimeOffset.Parse(Value(e,"date"),CultureInfo.InvariantCulture).UtcDateTime.ToString("dd MMM HH:mm")+" UTC";
            var title=String.Join("   ",Rows(e,"competitors").Select(t=>Value(t,"abbreviation")+" "+(status=="pre"?"":Value(t,"score"))));
            string extra="";
            if(status=="in" && companion && !detailed){
                detailed=true;
                try{extra=await Innings(url,Value(e,"eventType"));}catch(Exception){}
            }
            result.Add(new Story(title,info,"ESPN  ·  "+(extra==""?Value(e,"shortName"):extra),url));
        }
        return result;
    }
    static async Task<List<Story>> GitStories(bool pulse,string target,bool token){
        const string api="https://api.github.com/";
        var rows=new List<Story>();
        if(pulse){
            string repo=api+"repos/"+target,link="https://github.com/"+target;
            var runs=await FetchJson(repo+"/actions/runs?per_page=3");
            foreach(var run in Rows(runs,"workflow_runs"))
                rows.Add(new Story(Value(run,"name"),Value(run,"head_branch")+"  ·  "+(Value(run,"conclusion")==""?Value(run,"status"):Value(run,"conclusion")),"GitHub Actions",Value(run,"html_url")));
            var deploy=Rows(await FetchJson(repo+"/deployments?per_page=1")).FirstOrDefault();
            if(deploy!=null){
                var state=Rows(await FetchJson(repo+"/deployments/"+Value(deploy,"id")+"/statuses?per_page=1")).FirstOrDefault();
                rows.Insert(0,new Story(Value(deploy,"environment"),Value(deploy,"ref")+"  ·  "+Value(state,"state"),"Deployment",link+"/deployments"));
            }
            if(rows.Count==0)rows.Add(new Story("No runs or deployments",target,"GitHub",link));
        }else{
            var heat=new int[28];
            bool org=Value(await FetchJson(api+"users/"+target),"type")=="Organization";
            var today=DateTime.UtcNow.Date;
            string caption=null;
            if(!org)try{
                string html=await Download("https://github.com/users/"+target+"/contributions");
                var cells=Regex.Matches(html,@"<td[^>]+data-date=""(\d{4}-\d\d-\d\d)""[^>]*data-level=""(\d)""");
                if(cells.Count==0)throw new FormatException();
                foreach(Match m in cells){
                    var date=DateTime.ParseExact(m.Groups[1].Value,"yyyy-MM-dd",CultureInfo.InvariantCulture);
                    int age=(today-date).Days;
                    if(age>=0&&age<28)heat[27-age]=int.Parse(m.Groups[2].Value);
                }
                caption="28 days of contributions";
            }catch(Exception){Array.Clear(heat,0,heat.Length);}
            if(caption==null){
                string events=org?"orgs/"+target+"/events":"users/"+target+"/events/public";
                foreach(var x in Rows(await FetchJson(api+events+"?per_page=100"))){
                    int age=(today-DateTime.Parse(Value(x,"created_at"),CultureInfo.InvariantCulture,DateTimeStyles.AdjustToUniversal).Date).Days;
                    if(age>=0&&age<28)heat[27-age]++;
                }
                int count=heat.Sum();
                caption=(count==0?"No":count==100?"100+":count.ToString())+
                    (org?" public org event":" public event")+(count==1?"":"s")+" · 28 days";
            }
            string scope=(org?"org:":"author:")+target+"&sort=updated&order=desc&per_page=5";
            object issues=null,pulls=null;
            // A failed search should not hide the heatmap or look like a zero count.
            try{issues=await FetchJson(api+"search/issues?q=is:issue+is:open+"+scope);}catch(Exception){}
            try{pulls=await FetchJson(api+"search/issues?q=is:pr+is:open+"+scope);}catch(Exception){}
            string title=GitCount(issues,"issue")+"  ·  "+GitCount(pulls,"PR");
            rows.Add(new Story(title,caption,target,"https://github.com/"+target){heat=heat});
            var tickets=Rows(issues,"items").ToArray();
            var requests=Rows(pulls,"items").ToArray();
            for(int i=0;i<Math.Max(tickets.Length,requests.Length);i++){
                if(i<tickets.Length)rows.Add(GitItem(tickets[i],"Open issue"));
                if(i<requests.Length)rows.Add(GitItem(requests[i],"Open PR"));
            }
            if(token){
                try{
                    foreach(var notice in Rows(await FetchJson(api+"notifications?per_page=10",true)))
                        rows.Add(new Story(Value(notice,"subject.title"),Value(notice,"repository.full_name"),"Notification","https://github.com/notifications"));
                }catch(Exception){rows.Add(new Story("Notifications unavailable","Check ROZORA_GITHUB_TOKEN","GitHub"));}
            }
        }
        return rows;
    }
    static string GitCount(object result,string kind){
        string count=Value(result,"total_count");
        if(count=="")return kind=="issue"?"Issues unavailable":"PRs unavailable";
        return count+" open "+kind+(count=="1"?"":"s");
    }
    static Story GitItem(object item,string kind){
        string repo=Value(item,"repository_url").Split('/').Last();
        return new Story(Value(item,"title"),kind+" · "+repo+" #"+Value(item,"number"),"GitHub",Value(item,"html_url"));
    }
    const string defaultRss="https://feeds.bbci.co.uk/news/technology/rss.xml";
    static string DefaultInput(Card c){
        return c==Card.Currency?"1 USD PKR":c==Card.News?defaultRss:c==Card.Sports?"Football":"";
    }
    static bool ValidInput(Card c,string input){
        if(input=="")return c!=Card.Sports;
        if(c==Card.Currency)return Regex.IsMatch(input,@"^\d{1,12}(\.\d{1,6})? [A-Za-z]{3} [A-Za-z]{3}$");
        if(c==Card.News)return Lines(input).Length<=5 && Lines(input).All(Https);
        if(c==Card.GitHub)return Regex.IsMatch(input,@"^[a-zA-Z0-9-]{1,39}$");
        if(c==Card.Pulse)return Regex.IsMatch(input,@"^[a-zA-Z0-9-]+/[\w.-]+$") && !input.EndsWith("/..")&&!input.EndsWith("/.");
        return true;
    }
    static async Task<List<Story>> LoadFeed(Card c,string input,DateTime day,bool token){
        var rows=new List<Story>();
        if(!ValidInput(c,input))throw new FormatException();
        if(c==Card.Currency){
            var parts=input.ToUpperInvariant().Split(' ');
            var fx=await FetchJson("https://open.er-api.com/v6/latest/"+parts[1]);
            decimal rate=decimal.Parse(Value(fx,"rates."+parts[2]),NumberStyles.Float,CultureInfo.InvariantCulture);
            decimal amount=decimal.Parse(parts[0],CultureInfo.InvariantCulture);
            rows.Add(new Story((amount*rate).ToString("N2")+" "+parts[2],parts[0]+" "+parts[1]+"  ·  "+Value(fx,"time_last_update_utc").Substring(0,16),"ExchangeRate-API","https://www.exchangerate-api.com/"));
        }else if(c==Card.GitHub || c==Card.Pulse)return await GitStories(c==Card.Pulse,input,token);
        else if(c==Card.Sports || c==Card.Cricket)return await Scores(c==Card.Cricket||input=="Cricket",c==Card.Cricket);
        else if(c==Card.News){
            foreach(var url in Lines(input)){
                try{rows.AddRange(Headlines(await Download(url),url));}catch(Exception){}
            }
        }else if(c==Card.Watch){
            foreach(var title in Lines(input)){
                var pieces=title.Split('|');
                DateTime release;
                if(pieces.Length==2 && DateTime.TryParseExact(pieces[0].Trim(),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out release)){
                    int left=(release-day.Date).Days;
                    rows.Add(new Story(pieces[1].Trim(),release.ToString("d MMM yyyy")+"  ·  "+(left>0?left+" days left":left==0?"Today":"Released"),"Watchlist"));
                }else rows.Add(new Story(title,"Personal watchlist","Saved locally"));
            }
            var date=DayKey(day.AddDays(1));
            var movies=new List<Story>();
            try{
                foreach(var film in Rows(await FetchJson("https://itunes.apple.com/us/rss/topmovies/limit=50/json"),"feed.entry")){
                    string title=Value(Field(film,"im:name"),"label");
                    string released=Value(Field(film,"im:releaseDate"),"attributes.label");
                    if(title!="")movies.Add(new Story(title,released,"Apple Movies · US",Value(film,"id.label")));
                }
            }catch(Exception){}
            var shows=new List<Story>();
            try{
                foreach(var ep in Rows(await FetchJson("https://api.tvmaze.com/schedule?country=US&date="+date)))
                    shows.Add(new Story(Value(ep,"show.name"),date+"  ·  "+Value(ep,"name"),"TVmaze · US",Value(ep,"url")));
            }catch(Exception){if(rows.Count+movies.Count==0)throw;shows.Add(new Story("TV schedule offline","","TVmaze"));}
            for(int n=0;n<Math.Max(movies.Count,shows.Count);n++){
                if(n<shows.Count)rows.Add(shows[n]);
                if(n<movies.Count)rows.Add(movies[n]);
            }
        }else if(c==Card.Memories){
            var history=await FetchJson("https://api.wikimedia.org/feed/v1/wikipedia/en/onthisday/events/"+day.ToString("MM'/'dd",CultureInfo.InvariantCulture));
            foreach(var e in Rows(history,"events")){
                var page=Rows(e,"pages").FirstOrDefault();
                rows.Add(new Story(Value(e,"year")+"  ·  "+Value(e,"text"),"Wikipedia","History",Value(page,"content_urls.desktop.page")));
            }
        }
        return rows;
    }
    string InputFor(Card c){return ReadValue(c.ToString(),DefaultInput(c));}
    void InvalidateFeed(Card c){feeds.Remove(c);}
    void Fetch(Card c){
        Feed f;
        if(!feeds.TryGetValue(c,out f))feeds[c]=f=new Feed();
        if(f.busy || DateTime.UtcNow<f.due)return;
        string value=InputFor(c);
        if(value=="" && c!=Card.Watch && c!=Card.Memories && c!=Card.Cricket)return;
        f.busy=true;
        LoadStories(c,f,value);
    }
    async void LoadStories(Card c,Feed f,string input){
        var day=Now;
        try{
            bool token=ReadTokenEnabled(c);
            var rows=await Task.Run(()=>LoadFeed(c,input,day,token));
            if(rows.Count==0 && (c==Card.News||c==Card.Watch))throw new FormatException();
            f.rows=rows;f.failed=false;f.updated=DateTime.UtcNow;
            f.due=f.updated.AddMinutes(c==Card.Currency?360:c==Card.Sports||c==Card.Cricket?1:c==Card.Memories?60:10);
        }catch(Exception){f.failed=true;f.due=DateTime.UtcNow.AddMinutes(3);}
        f.busy=false;UpdateCard(c);
    }
    bool ReadTokenEnabled(Card c){return c==Card.GitHub && ReadValue("notifications")=="on" && !String.IsNullOrEmpty(Environment.GetEnvironmentVariable("ROZORA_GITHUB_TOKEN"));}
    void TickFeeds(){
        foreach(var c in new[]{Card.Currency,Card.GitHub,Card.Pulse,Card.Watch,Card.Memories,Card.Sports,Card.Cricket,Card.News}){
            if(!Enabled(c.ToString()))continue;
            Fetch(c);
            if(c==Card.News && counter%15==0)NextStory(c);
        }
    }
    Story CurrentStory(Card c){
        Feed f;
        return feeds.TryGetValue(c,out f)&&f.rows.Count>0?f.rows[f.index%f.rows.Count]:null;
    }
    void NextStory(Card c){
        Feed f;
        if(feeds.TryGetValue(c,out f)){f.index++;UpdateCard(c);}
    }
    void FeedCard(Card c){
        Feed feed;
        feeds.TryGetValue(c,out feed);
        var story=CurrentStory(c);
        var hint=c==Card.GitHub?"GitHub username or organization":c==Card.Pulse?"Public GitHub owner/repository":c==Card.Currency?"Amount and currency codes, e.g. 25 USD PKR":c==Card.News?"One HTTPS RSS or Atom URL per line, up to five.":"One movie or series per line. For a release countdown, use YYYY-MM-DD | Title.";
        Action edit=()=>ConfigureText(c,hint,DefaultInput(c),s=>ValidInput(c,s));
        Action refresh=()=>{if(feed!=null)feed.due=DateTime.MinValue;Fetch(c);UpdateCard(c);};
        if(story==null){
            bool empty=InputFor(c)==""&&c!=Card.Watch&&c!=Card.Cricket;
            Line(empty?"Set up this widget":feed==null||feed.busy?"Checking for updates…":feed.failed?"Source unavailable":"No events reported");
            Line(empty?hint:feed!=null&&feed.failed?"Check the source or try again later":CardLabel(c),1,muted,21);
        }else{
            var title=Txt(story.title,30,80,496,78,27,ink,true);
            title.TextWrapping=TextWrapping.Wrap;title.ToolTip=story.title;
            if(story.heat!=null){
                for(int i=0;i<28;i++)Box(30+17*i,150,14,20,story.heat[i]==0?tile:story.heat[i]>2?green:blue,3);
                Footnote(story.detail,30,172,496,32,muted);
            }else Txt(story.detail,30,157,496,43,23,muted).ToolTip=story.detail;
            Footnote((feed.failed?"Stale  ·  ":"")+story.source+"  ·  "+feed.updated.ToLocalTime().ToString("HH:mm"),30,205,495,41,feed.failed?gold:accent);
        }
        var buttons=new List<object>();
        if(story!=null&&feed.rows.Count>1){buttons.Add("Next");buttons.Add((Action)(()=>NextStory(c)));}
        if(story!=null && Https(story.url)){
            buttons.Add(c==Card.Currency?"Rates ↗":"Open ↗");buttons.Add((Action)(()=>Launch(story.url)));
        }else if(story==null||feed.rows.Count<=1){buttons.Add("Refresh");buttons.Add(refresh);}
        if(c==Card.Sports){
            buttons.Add(InputFor(c)=="Cricket"?"Football":"Cricket");
            buttons.Add((Action)(()=>{InvalidateFeed(c);Record("Sports",InputFor(c)=="Cricket"?"Football":"Cricket");Fetch(c);}));
        }else if(c==Card.Cricket){
            buttons.Add("Pakistan ↗");buttons.Add((Action)(()=>Launch("https://www.espncricinfo.com/team/pakistan-7/match-schedule-fixtures-and-results")));
        }else{
            buttons.Add(c==Card.Watch?"Watchlist":"Edit");buttons.Add(edit);
            if(c==Card.GitHub){
                buttons.Add(ReadValue("notifications")=="on"?"Mute":"Alerts");
                buttons.Add((Action)(()=>{
                    if(ReadValue("notifications")!="on" && String.IsNullOrEmpty(Environment.GetEnvironmentVariable("ROZORA_GITHUB_TOKEN"))){
                        System.Windows.MessageBox.Show("Set ROZORA_GITHUB_TOKEN with read access to GitHub notifications and restart Rozora.");return;
                    }
                    InvalidateFeed(c);Record("notifications",ReadValue("notifications")=="on"?"off":"on");
                }));
            }
        }
        Controls(buttons.ToArray());
    }
}
