using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;
using Form=System.Collections.Generic.Dictionary<string,string>;

partial class Clock {
    class Access {
        public string client,secret,refresh,token,source;
        public DateTime expires;
    }
    static string AccountFile(Card c){return Path.Combine(folder,"connection-"+c+".dat");}
    static void StoreAccount(Card c,Access key){
        Directory.CreateDirectory(folder);
        string file=AccountFile(c);
        var bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(key));
        File.WriteAllBytes(file+".new",ProtectedData.Protect(bytes,Encoding.UTF8.GetBytes(c.ToString()),DataProtectionScope.CurrentUser));
        if(File.Exists(file))File.Replace(file+".new",file,null);
        else File.Move(file+".new",file);
    }
    static Access LoadAccount(Card c){
        var raw=ProtectedData.Unprotect(File.ReadAllBytes(AccountFile(c)),Encoding.UTF8.GetBytes(c.ToString()),DataProtectionScope.CurrentUser);
        return new JavaScriptSerializer().Deserialize<Access>(Encoding.UTF8.GetString(raw));
    }
    static bool BrowserLogin(Card c){return c==Card.GoogleCalendar||c==Card.Gmail||c==Card.OutlookCalendar;}
    static string Url64(byte[] bytes){return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');}
    static string RandomText(){
        byte[] bytes=new byte[32];
        using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);
        return Url64(bytes);
    }
    const string microsoftIdentity="https://login.microsoftonline.com/common/oauth2/v2.0/";
    static async Task Exchange(Card c,Access key,Form form){
        bool ms=c==Card.OutlookCalendar;
        form["client_id"]=key.client;
        if(!ms)form["client_secret"]=key.secret;
        using(var payload=new FormUrlEncodedContent(form))
        using(var response=await reader.PostAsync(ms?microsoftIdentity+"token":"https://oauth2.googleapis.com/token",payload)){
            response.EnsureSuccessStatusCode();
            var obj=new JavaScriptSerializer().DeserializeObject(await response.Content.ReadAsStringAsync());
            key.token=Value(obj,"access_token");
            if(Value(obj,"refresh_token")!="")key.refresh=Value(obj,"refresh_token");
            if(String.IsNullOrEmpty(key.refresh)||String.IsNullOrEmpty(key.token))throw new InvalidDataException();
            key.expires=DateTime.UtcNow.AddSeconds(Int32.Parse(Value(obj,"expires_in"))-120);
        }
    }
    static async Task<string> ReceiveCode(TcpListener listener,string state,CancellationToken token){
        using(token.Register(listener.Stop))
        using(var socket=await listener.AcceptTcpClientAsync())
        using(token.Register(socket.Close))
        using(var stream=socket.GetStream()){
            var buffer=new byte[16384];int n=0;
            string request="";
            while(n<buffer.Length&&!request.Contains("\r\n\r\n")){
                int got=await stream.ReadAsync(buffer,n,buffer.Length-n);
                if(got==0)break;
                n+=got;request=Encoding.ASCII.GetString(buffer,0,n);
            }
            if(!request.StartsWith("GET /?",StringComparison.Ordinal))throw new InvalidDataException();
            var query=System.Web.HttpUtility.ParseQueryString(request.Split(' ')[1].Substring(2));
            if(query["state"]!=state||String.IsNullOrEmpty(query["code"]))throw new InvalidDataException();
            var reply=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nConnection: close\r\n\r\nReturn to Rozora to check your connection.");
            await stream.WriteAsync(reply,0,reply.Length);
            return query["code"];
        }
    }
    static async Task Authorize(Card c,Access key,CancellationToken token){
        bool ms=c==Card.OutlookCalendar;
        var listener=new TcpListener(IPAddress.Loopback,0);
        listener.Start(1);
        try{
            string redirect="http://"+(ms?"localhost":"127.0.0.1")+":"+((IPEndPoint)listener.LocalEndpoint).Port+"/";
            string state=RandomText(),verifier=RandomText(),challenge;
            using(var sha=SHA256.Create())challenge=Url64(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
            string scope=ms?"offline_access https://graph.microsoft.com/Calendars.Read":
                "https://www.googleapis.com/auth/"+(c==Card.Gmail?"gmail.metadata":"calendar.events.readonly");
            var args=new Form{{"client_id",key.client},{"response_type","code"},{"redirect_uri",redirect},
                {"state",state},{"scope",scope},{"code_challenge",challenge},{"code_challenge_method","S256"}};
            if(!ms){args["access_type"]="offline";args["prompt"]="consent";}
            using(var encoded=new FormUrlEncodedContent(args))
                Launch((ms?microsoftIdentity+"authorize":"https://accounts.google.com/o/oauth2/v2/auth")+"?"+await encoded.ReadAsStringAsync());
            var code=await ReceiveCode(listener,state,token);
            token.ThrowIfCancellationRequested();
            await Exchange(c,key,new Form{{"grant_type","authorization_code"},{"code",code},
                {"redirect_uri",redirect},{"code_verifier",verifier}});
        }finally{listener.Stop();}
    }
    void ConnectService(Card c){
        var root=host??this;
        var d=DataFor(c);
        if(d.busy)return;
        StackPanel panel;var w=ToolWindow(c,out panel);
        bool oauth=BrowserLogin(c),ms=c==Card.OutlookCalendar;
        panel.Children.Add(Note(ms?"Use a Microsoft Entra desktop app with delegated Calendars.Read access and http://localhost as a redirect URI.":
            oauth?"Use a Google Desktop OAuth client with the "+(c==Card.Gmail?"Gmail":"Google Calendar")+" API enabled. Sign in through your browser.":
            c==Card.Todoist?"Paste a Todoist API token to view and complete today’s tasks.":"Paste a Notion internal integration secret. Share the pages and databases you want to read with that integration."));
        var clientId=new TextBox{Padding=new Thickness(8)};
        var password=new PasswordBox{Padding=new Thickness(8)};
        if(oauth){panel.Children.Add(Note("Application client ID"));panel.Children.Add(clientId);}
        if(!ms){panel.Children.Add(Note(oauth?"Desktop client secret":"Access token"));panel.Children.Add(password);}
        System.Windows.Automation.AutomationProperties.SetName(clientId,"Application client ID");
        System.Windows.Automation.AutomationProperties.SetName(password,oauth?"Desktop client secret":"Access token");
        panel.Children.Add(Note("Saved for this Windows user with Windows data protection. All copies of this widget share the connection. Disconnect in View to remove it locally."));
        var info=Note("");panel.Children.Add(info);
        ToolActions(panel,"Connect",(Action)(()=>{
            if((oauth&&clientId.Text.Trim()=="")||(!ms&&password.Password.Trim()=="")){info.Text="Fill in the required fields.";return;}
            w.DialogResult=true;
        }),"Cancel",(Action)(()=>w.Close()));
        if(w.ShowDialog()!=true)return;
        var key=new Access{client=clientId.Text.Trim()};
        if(oauth)key.secret=password.Password.Trim();else key.token=password.Password.Trim();
        password.Clear();
        root.SyncService(c,key);
    }
    void RedrawService(Card c){
        UpdateCard(c);
        if(c!=Card.Unified)UpdateCard(Card.Unified);
        foreach(var copy in copies.Values){
            copy.UpdateCard(c);
            if(c!=Card.Unified)copy.UpdateCard(Card.Unified);
        }
    }
    void DisconnectService(Card c){
        var d=accounts[c];
        try{File.Delete(AccountFile(c)+".new");File.Delete(AccountFile(c));}
        catch(Exception){d.status="Could not remove local connection";RedrawService(c);return;}
        d.generation++;
        accounts[c]=new InboxData();RedrawService(c);
    }
    void SelectSource(string id){
        try{
            var key=LoadAccount(Card.Notion);key.source=id;
            StoreAccount(Card.Notion,key);accounts[Card.Notion].items.Clear();SyncService(Card.Notion);
        }catch(Exception){accounts[Card.Notion].status="Could not select source";RedrawService(Card.Notion);}
    }
    void CompleteTask(Entry task){
        var d=DataFor(Card.Todoist);
        if(d.busy||!d.items.Contains(task)||String.IsNullOrEmpty(task.id))return;
        if(MessageBox.Show(DialogOwner,"Complete “"+task.title+"” in Todoist?","Todoist",MessageBoxButton.YesNo)==MessageBoxResult.Yes)
            (host??this).SyncService(Card.Todoist,null,task.id);
    }
    async void SyncService(Card c,Access first=null,string complete=null){
        var d=accounts[c];
        if(d.busy)return;
        int generation=++d.generation;
        d.busy=true;d.status=first!=null&&BrowserLogin(c)?"Finish sign-in in your browser":"";
        RedrawService(c);
        try{
            var key=first??LoadAccount(c);
            if(BrowserLogin(c)){
                if(first!=null){
                    using(var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3))){
                        d.signIn=timeout;RedrawService(c);
                        try{
                            await Authorize(c,key,timeout.Token);
                            timeout.Token.ThrowIfCancellationRequested();
                        }finally{if(d.signIn==timeout)d.signIn=null;}
                    }
                }
                else if(key.expires<=DateTime.UtcNow){
                    await Exchange(c,key,new Form{{"grant_type","refresh_token"},{"refresh_token",key.refresh}});
                    if(generation!=d.generation)return;
                    StoreAccount(c,key);
                }
            }
            if(generation!=d.generation)return;
            if(complete!=null){
                await Api(key,"https://api.todoist.com/api/v1/tasks/"+Uri.EscapeDataString(complete)+"/close","{}");
                d.items.RemoveAll(t=>t.id==complete);
                if(generation!=d.generation)return;
            }
            var result=await LoadService(c,key);
            if(generation!=d.generation)return;
            if(first!=null)StoreAccount(c,key);
            foreach(var item in result.items)
                item.reminded=d.items.Any(old=>old.reminded&&old.id==item.id&&old.at==item.at);
            d.items=result.items;d.summary=result.summary;d.sources=result.sources;
            d.connected=true;d.source=key.source??"";
        }catch(Exception){
            if(generation!=d.generation)return;
            d.status=first!=null?"Connection failed · Check setup":complete!=null?"Check Todoist before retrying":d.items.Count>0?"Offline · Showing previous data":"Sync failed · Check connection";
        }finally{
            if(generation==d.generation){
                d.busy=false;d.due=DateTime.UtcNow.AddMinutes(5);
                RedrawService(c);
            }
        }
    }
    void ResetCalendarTimes(){
        if(host!=null)return;
        foreach(var c in new[]{Card.GoogleCalendar,Card.OutlookCalendar}){
            var data=accounts[c];
            data.items.Clear();data.due=DateTime.MinValue;
        }
    }
    void TickProductivity(){
        if(host!=null)return;
        bool unified=Enabled("Unified")||copies.Values.Any(x=>x.Enabled("Unified"));
        if(unified&&counter%60==1)RedrawService(Card.Unified);
        foreach(var c in providers){
            if(!Enabled(c.ToString())&&!copies.Values.Any(x=>x.Enabled(c.ToString()))&&
                !(unified&&(c==Card.GoogleCalendar||c==Card.OutlookCalendar||c==Card.Todoist)))continue;
            var data=accounts[c];
            if(!data.busy && data.due<=DateTime.UtcNow){
                data.due=DateTime.UtcNow.AddMinutes(5);
                if(File.Exists(AccountFile(c))){data.connected=true;SyncService(c);}
            }
            if(counter%60==1&&(c==Card.GoogleCalendar||c==Card.OutlookCalendar)){
                data.items.RemoveAll(e=>e.allDay?e.at.Date<Now.Date:e.at<Now);
                foreach(var e in data.items.Where(x=>!x.allDay&&x.at>Now&&x.at<=Now.AddMinutes(10)&&!x.reminded)){
                    e.reminded=true;
                    if(tray!=null)tray.ShowBalloonTip(5000,CardLabel(c),"Upcoming event · "+e.at.ToString("HH:mm"),System.Windows.Forms.ToolTipIcon.Info);
                }
                RedrawService(c);
            }
        }
    }
}
