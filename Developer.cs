using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;

partial class Clock {
    class DevFeed : Feed { public string target; }
    readonly Dictionary<Card,DevFeed> devFeeds=new Dictionary<Card,DevFeed>();
    static readonly Card[] developerCards={Card.Docker,Card.Uptime,Card.Repository,Card.Deployments,Card.ApiCosts,Card.Expiry,Card.Incidents};
    string DevTarget(Card c){
        return c==Card.Docker||c==Card.Incidents?"auto":ReadValue(c.ToString());
    }
    void SampleDeveloper(){
        var samples=new[]{
            new Story("web  ·  running","CPU 2.1%  ·  86 MiB","Healthy"),
            new Story("rozora.msrbuilds.com","HTTP 200  ·  184 ms","Online"),
            new Story("msrbuilds/Rozora","128 stars  ·  14 forks","v1.6.0  ·  3 open issues"),
            new Story("Vercel  ·  Ready","rozora  ·  main","Production"),
            new Story("OpenAI  ·  $1.42 today","$26.80 this month","USD  ·  UTC"),
            new Story("msrbuilds.com","TLS  ·  62 days","Domain  ·  246 days"),
            new Story("GitHub","No active incidents","All systems operational")
        };
        for(int i=0;i<samples.Length;i++){
            var c=developerCards[i];
            devFeeds[c]=new DevFeed{target=DevTarget(c),updated=DateTime.UtcNow,due=DateTime.MaxValue,rows=new List<Story>{samples[i]}};
        }
    }
    DevFeed DevData(Card c){
        DevFeed f;string target=DevTarget(c);
        if(!devFeeds.TryGetValue(c,out f)||f.target!=target){
            pagesOf[c]=0;devFeeds[c]=f=new DevFeed{target=target};
        }
        return f;
    }
    static bool ValidDeveloper(Card c,string input){
        if(c==Card.Repository)return ValidInput(Card.Pulse,input);
        if(c==Card.Expiry)return input.Contains(".")&&Uri.CheckHostName(input)==UriHostNameType.Dns&&input.All(ch=>ch<128);
        if(c==Card.Uptime){
            var sites=Lines(input);
            return sites.Length>0&&sites.Length<=6&&sites.All(s=>Https(s)&&new Uri(s).Query==""&&new Uri(s).Fragment=="");
        }
        string[] p=input.Split('|');
        if(c==Card.ApiCosts)return input=="Anthropic"||input=="OpenAI";
        if(c==Card.Deployments){
            if(p.Length!=3||!System.Text.RegularExpressions.Regex.IsMatch(p[1],@"\A[A-Za-z0-9_-]+\z"))return false;
            if(p[0]=="Dokploy")return Https(p[2])&&new Uri(p[2]).GetLeftPart(UriPartial.Authority)==p[2];
            return (p[0]=="Netlify"&&p[2]=="")||(p[0]=="Vercel"&&System.Text.RegularExpressions.Regex.IsMatch(p[2],@"\A[A-Za-z0-9_-]*\z"));
        }
        return c==Card.Docker||c==Card.Incidents;
    }
    void TickDeveloper(){
        foreach(var c in developerCards)if(Enabled(c.ToString())){
            var f=DevData(c);
            if(f.target!=""&&!f.busy&&DateTime.UtcNow>=f.due)RefreshDeveloper(c,f);
        }
    }
    async void RefreshDeveloper(Card c,DevFeed f){
        if(f.busy||f.target==""||DevData(c)!=f)return;
        f.busy=true;UpdateCard(c);
        try{
            if(!ValidDeveloper(c,f.target))throw new FormatException();
            var rows=await Task.Run(()=>DeveloperRows(c,f.target));
            if(rows.Count==0)throw new InvalidDataException();
            f.rows=rows;f.updated=DateTime.UtcNow;f.failed=false;
        }catch{f.failed=true;}
        finally{
            f.busy=false;
            int seconds=c==Card.Docker?15:c==Card.Uptime?60:c==Card.Expiry?21600:c==Card.ApiCosts?900:c==Card.Repository?600:120;
            f.due=DateTime.UtcNow.AddSeconds(f.failed?Math.Min(300,Math.Max(60,seconds)):seconds);
            DevFeed active;
            if(devFeeds.TryGetValue(c,out active)&&active==f&&DevTarget(c)==f.target&&Enabled(c.ToString()))UpdateCard(c);
        }
    }
    void DeveloperCard(Card c){
        var f=DevData(c);
        bool setup=c!=Card.Incidents&&c!=Card.Docker;
        var actions=new List<object>();
        if(f.rows.Count>0){
            int i=IndexFor(c,f.rows.Count);
            var row=f.rows[i];
            Line(row.title);Line(row.detail,1,accent,24);
            Line((f.failed?"Stale · "+f.updated.ToLocalTime().ToString("g")+" · ":f.busy?"Updating… · ":"")+
                (f.rows.Count>1?(i+1)+"/"+f.rows.Count+" · ":"")+row.source,2,muted,21);
            if(f.rows.Count>1)actions.AddRange(new object[]{"Next",(Action)(()=>Advance(c,f.rows.Count))});
            actions.AddRange(new object[]{"Details",(Action)(()=>DeveloperDetails(c,f))});
        }else{
            Line(f.target==""?"Set up "+CardLabel(c):f.failed?"Unavailable":"Checking…");
            Line(f.failed?(c==Card.Docker?"Check Docker Desktop and its CLI":setup?"Check connection and settings":"Status provider unreachable"):Extras[(int)c-11].hint,1,muted,22);
            if(f.failed)actions.AddRange(new object[]{"Retry",(Action)(()=>RefreshDeveloper(c,f))});
        }
        if(setup)actions.AddRange(new object[]{f.target==""&&f.rows.Count==0?"Set up":"Edit",(Action)(()=>SetupDeveloper(c))});
        if(actions.Count>0)Controls(actions.ToArray());
    }
    void DeveloperDetails(Card c,DevFeed f){
        StackPanel panel;var win=ToolWindow(c,out panel);
        panel.Children.Add(Note((f.failed?"Stale · Last successful update ":"Updated ")+f.updated.ToLocalTime().ToString("g")));
        ToolActions(panel,"Refresh",(Action)(()=>{win.Close();RefreshDeveloper(c,f);}));
        foreach(var row in f.rows){
            panel.Children.Add(Note(row.title+"\n"+row.detail+"\n"+row.source));
            if(Https(row.url))ToolActions(panel,"Open ↗",(Action)(()=>Launch(row.url)));
        }
        win.ShowDialog();
    }

    // Keep tokens out of layout data. Dokploy tokens are scoped to an exact HTTPS origin.
    static string DevScope(string input){
        var p=input.Split('|');
        return p[0]=="Dokploy"?p[2]:p[0];
    }
    static readonly object developerLock=new object();
    static string DeveloperToken(Card c,string target,string change=null){
        lock(developerLock){
            var json=new JavaScriptSerializer();
            var keys=File.Exists(AccountFile(c))?json.Deserialize<Dictionary<string,string>>(LoadAccount(c).token):new Dictionary<string,string>();
            var scope=DevScope(target);
            if(change!=null){
                if(change=="")keys.Remove(scope);else keys[scope]=change;
                if(keys.Count==0)File.Delete(AccountFile(c));
                else StoreAccount(c,new Access{token=json.Serialize(keys)});
            }
            string value;
            return keys.TryGetValue(scope,out value)?value:"";
        }
    }
    void SetupDeveloper(Card c){
        string key=c.ToString();
        if(c!=Card.Deployments&&c!=Card.ApiCosts){
            string help=c==Card.Repository?"GitHub owner/repository, e.g. msrbuilds/Rozora":c==Card.Uptime?
                "Enter up to six HTTPS addresses, one per line. Use public paths without secrets or queries. Redirects are reported directly.":
                "Domain name without https://, e.g. example.com. Use the registered domain for registration dates. TLS checks this exact host.";
            EditValue(CardLabel(c),help,ReadValue(key),s=>Record(key,s),s=>s==""||ValidDeveloper(c,s));
            return;
        }
        bool costs=c==Card.ApiCosts;
        var current=ReadValue(key).Split('|');
        StackPanel panel;var win=ToolWindow(c,out panel);
        var select=new ComboBox{ItemsSource=costs?new[]{"OpenAI","Anthropic"}:new[]{"Vercel","Netlify","Dokploy"},SelectedItem=current[0],Padding=new Thickness(6)};
        if(select.SelectedIndex<0)select.SelectedIndex=0;
        panel.Children.Add(select);
        var project=new TextBox{Text=current.Length>1?current[1]:"",Padding=new Thickness(6)};
        var extra=new TextBox{Text=current.Length>2?current[2]:"",Padding=new Thickness(6)};
        var hint=Note("");
        if(!costs){
            panel.Children.Add(Note("Project ID (Vercel), site ID (Netlify) or application ID (Dokploy)"));
            panel.Children.Add(project);panel.Children.Add(hint);panel.Children.Add(extra);
        }
        panel.Children.Add(Note((costs?"Organization admin API key. Daily and monthly API costs use UTC.":"API token. Use read-only access where available.")+
            " Saved with Windows protection and shared by cards for this provider or Dokploy server. Leave blank to reuse."));
        var password=new PasswordBox{Padding=new Thickness(6)};
        panel.Children.Add(password);
        var message=Note("");panel.Children.Add(message);
        Action reset=()=>{
            string name=(string)select.SelectedItem;
            password.Clear();message.Text="";
            extra.Visibility=hint.Visibility=name=="Netlify"?Visibility.Collapsed:Visibility.Visible;
            hint.Text=name=="Dokploy"?"Trusted server origin, e.g. https://panel.example.com":"Team ID (optional)";
        };
        reset();select.SelectionChanged+=(s,e)=>{project.Clear();extra.Clear();reset();};
        Func<string> target=()=>select.SelectedItem.ToString()+(costs?"":"|"+project.Text.Trim()+"|"+extra.Text.Trim().TrimEnd('/'));
        Action<bool> submit=forget=>{
            string input=target();
            if(forget && input!=ReadValue(key)){message.Text="Reopen the saved connection to forget its key.";return;}
            if(!ValidDeveloper(c,input)){message.Text="Check the ID and server or team settings.";return;}
            try{
                string token=password.Password.Trim();
                if(DeveloperToken(c,input,forget?"":token==""?null:token)==""&&!forget){message.Text="Enter a key for this provider.";return;}
                var root=host??this;
                foreach(var board in root.copies.Values.Concat(new[]{root})){
                    DevFeed cached;
                    if(board.devFeeds.TryGetValue(c,out cached)&&ValidDeveloper(c,cached.target)&&DevScope(cached.target)==DevScope(input)){
                        board.devFeeds.Remove(c);board.UpdateCard(c);
                    }
                }
                Record(key,forget?"":input);win.Close();
            }catch{message.Text="Could not access protected credentials.";}
        };
        if(ReadValue(key)=="")ToolActions(panel,"Save",(Action)(()=>submit(false)));
        else ToolActions(panel,"Save",(Action)(()=>submit(false)),"Forget shared key",(Action)(()=>submit(true)));
        win.ShowDialog();
    }
}
