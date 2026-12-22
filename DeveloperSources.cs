using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

partial class Clock {
    static readonly string[] statusSites={"status.openai.com","status.claude.com","www.githubstatus.com","www.cloudflarestatus.com"};
    static async Task<List<Story>> DeveloperRows(Card c,string target){
        switch(c){
            case Card.Repository:return await RepositoryData(target);
            case Card.Docker:return await ContainerData();
            case Card.Uptime:
                return (await Task.WhenAll(Lines(target).Select(CheckWebsite))).OrderBy(s=>s.source=="Online").ToList();
            case Card.Incidents:
                return (await Task.WhenAll(statusSites.Select(ServiceData))).SelectMany(s=>s)
                    .OrderBy(s=>s.title.EndsWith(" · Clear")?2:s.detail=="Unavailable"?1:0).ToList();
            case Card.Expiry:
                var dates=await Task.WhenAll(ExpiryDate(target,true),ExpiryDate(target,false));
                if(dates.All(x=>x=="Unavailable"))throw new IOException();
                return new List<Story>{new Story(target,"TLS  ·  "+dates[0],"Domain  ·  "+dates[1])};
            default:
                string token=DeveloperToken(c,target);
                if(token=="")throw new InvalidOperationException();
                return c==Card.ApiCosts?await OrganizationCosts(target,token):await DeploymentData(target,token);
        }
    }
    static async Task<Story> CheckWebsite(string url){
        var watch=Stopwatch.StartNew();
        var address=new Uri(url);
        var name=address.Authority+(address.AbsolutePath=="/"?"":address.AbsolutePath);
        try{
            using(var req=new HttpRequestMessage(HttpMethod.Get,url)){
                req.Headers.UserAgent.ParseAdd("Rozora/"+ReleaseVersion);
                using(var res=await reader.SendAsync(req,HttpCompletionOption.ResponseHeadersRead)){
                    int code=(int)res.StatusCode;
                    return new Story(name,"HTTP "+code+"  ·  "+watch.ElapsedMilliseconds+" ms",
                        res.IsSuccessStatusCode?"Online":code>=300&&code<400?"Redirect":"HTTP error",url);
                }
            }
        }catch{return new Story(name,"No response","Unavailable",url);}
    }
    static async Task<List<Story>> ServiceData(string host){
        string root="https://"+host;
        string name=new[]{"OpenAI","Anthropic","GitHub","Cloudflare"}[Array.IndexOf(statusSites,host)];
        try{
            var data=await FetchJson(root+"/api/v2/"+(host==statusSites[0]?"summary":"incidents/unresolved")+".json");
            var rows=Rows(data,"incidents").Where(i=>Value(i,"status")!="resolved"&&Value(i,"status")!="postmortem")
                .Select(i=>new Story(name+" · "+Value(i,"status"),Value(i,"name"),Value(i,"impact"),root)).ToList();
            if(rows.Count==0){
                string state=Value(data,"status.indicator");
                if(state!=""&&state!="none")rows.Add(new Story(name,Value(data,"status.description"),state,root));
                else if(Field(data,"incidents") is object[]||state=="none")rows.Add(new Story(name+" · Clear","No active incidents","Status page",root));
                else throw new InvalidDataException();
            }
            return rows;
        }catch{return new List<Story>{new Story(name,"Unavailable","Check status page",root)};}
    }
    static async Task<List<Story>> RepositoryData(string slug){
        string api="https://api.github.com/repos/"+slug;
        var data=await FetchJson(api);
        if(Field(data,"stargazers_count")==null)throw new InvalidDataException();
        string release="Release unavailable",issues="Issues unavailable";
        try{
            var item=Rows(await FetchJson(api+"/releases?per_page=1")).FirstOrDefault();
            release=item==null?"No releases":Value(item,"tag_name");
        }catch{}
        try{
            var result=await FetchJson("https://api.github.com/search/issues?q=repo:"+slug+"+is:issue+is:open&per_page=1");
            if(Value(result,"incomplete_results")!="True"&&Field(result,"total_count")!=null)issues=Value(result,"total_count")+" open issues";
        }catch{}
        return new List<Story>{new Story(slug,Value(data,"stargazers_count")+" stars  ·  "+Value(data,"forks_count")+" forks",
            release+"  ·  "+issues,"https://github.com/"+slug)};
    }
    static async Task<string> ExpiryDate(string name,bool tls){
        try{
            DateTime date;
            if(tls){
                using(var socket=new TcpClient()){
                    var connect=socket.ConnectAsync(name,443);
                    if(await Task.WhenAny(connect,Task.Delay(8000))!=connect)throw new TimeoutException();
                    await connect;
                    using(var ssl=new SslStream(socket.GetStream())){
                        var handshake=ssl.AuthenticateAsClientAsync(name);
                        if(await Task.WhenAny(handshake,Task.Delay(8000))!=handshake)throw new TimeoutException();
                        await handshake;
                        using(var cert=new X509Certificate2(ssl.RemoteCertificate))date=cert.NotAfter.ToUniversalTime();
                    }
                }
            }else{
                var bootstrap=await FetchJson("https://data.iana.org/rdap/dns.json");
                var service=Rows(bootstrap,"services").Select(a=>Rows(a).ToArray())
                    .First(a=>Rows(a[0]).Contains(name.Split('.').Last().ToLowerInvariant()));
                string endpoint=Rows(service[1]).Cast<string>().First(Https);
                var domain=await FetchJson(endpoint.TrimEnd('/')+"/domain/"+name);
                var entry=Rows(domain,"events").First(e=>Value(e,"eventAction")=="expiration");
                date=DateTimeOffset.Parse(Value(entry,"eventDate"),CultureInfo.InvariantCulture).UtcDateTime;
            }
            int days=(int)Math.Ceiling((date-DateTime.UtcNow).TotalDays);
            return (date<=DateTime.UtcNow?"Expired":days+"d")+" · "+date.ToString("dd MMM yyyy")+" UTC";
        }catch{return "Unavailable";}
    }

    static async Task<string> DockerCommand(string args){
        string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Docker\Docker\resources\bin\docker.exe");
        if(!File.Exists(exe))exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\DockerDesktop\resources\bin\docker.exe");
        var start=new ProcessStartInfo(exe,args+" --no-trunc --format \"{{json .}}\""){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        using(var process=Process.Start(start)){
            var output=process.StandardOutput.ReadToEndAsync();
            var errors=process.StandardError.ReadToEndAsync();
            if(!process.WaitForExit(10000)){process.Kill();throw new TimeoutException();}
            await errors;
            if(process.ExitCode!=0)throw new IOException();
            return await output;
        }
    }
    static async Task<List<Story>> ContainerData(){
        string ps=await DockerCommand("ps -a"),stats="";
        if(ps.Trim()=="")return new List<Story>{new Story("No containers","Docker is connected","Docker")};
        try{stats=await DockerCommand("stats --no-stream");}catch{}
        return ContainerStories(ps,stats);
    }
    static List<Story> ContainerStories(string ps,string stats){
        var json=new JavaScriptSerializer();
        var usage=Lines(stats).Select(json.DeserializeObject).ToDictionary(x=>Value(x,"ID"));
        return Lines(ps).Select(json.DeserializeObject).Select(x=>{
            object stat;
            string state=Value(x,"State");
            string info=usage.TryGetValue(Value(x,"ID"),out stat)?"CPU "+Value(stat,"CPUPerc")+" · "+Value(stat,"MemUsage").Split('/')[0]:
                state=="running"?"Stats unavailable":"Inactive";
            return new Story(Value(x,"Names")+" · "+state,info,Value(x,"Status"));
        }).OrderByDescending(s=>s.source.Contains("unhealthy")).ToList();
    }
    static async Task<object> DevRequest(string url,string provider,string token){
        using(var req=new HttpRequestMessage(HttpMethod.Get,url)){
            if(provider=="Anthropic"||provider=="Dokploy")req.Headers.Add("x-api-key",token);
            else req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
            if(provider=="Anthropic")req.Headers.Add("anthropic-version","2023-06-01");
            using(var res=await reader.SendAsync(req)){
                res.EnsureSuccessStatusCode();
                return new JavaScriptSerializer{MaxJsonLength=6000000}.DeserializeObject(await res.Content.ReadAsStringAsync());
            }
        }
    }
    static async Task<List<Story>> DeploymentData(string input,string token){
        var p=input.Split('|');
        string url=p[0]=="Dokploy"?p[2]+"/api/deployment.all?applicationId="+p[1]:
            p[0]=="Netlify"?"https://api.netlify.com/api/v1/sites/"+p[1]+"/deploys?per_page=5":
            "https://api.vercel.com/v7/deployments?limit=5&projectId="+p[1]+(p[2]==""?"":"&teamId="+p[2]);
        return DeploymentStories(p[0],p[1],await DevRequest(url,p[0],token));
    }
    static List<Story> DeploymentStories(string provider,string id,object data){
        var array=(provider=="Vercel"?Field(data,"deployments"):data) as object[];
        if(array==null)throw new InvalidDataException();
        var items=array.Select(x=>{
            string status=new[]{"status","readyState","state"}.Select(k=>Value(x,k)).First(s=>s!="");
            string title=new[]{"title","name","site_name","branch"}.Select(k=>Value(x,k)).FirstOrDefault(s=>s!="")??id;
            string when=Value(x,provider=="Netlify"?"created_at":"createdAt");
            long epoch;DateTimeOffset time;
            if(Int64.TryParse(when,out epoch))when=DateTimeOffset.FromUnixTimeMilliseconds(epoch).ToString("o");
            return new Story(provider+" · "+status,title,DateTimeOffset.TryParse(when,out time)?time.LocalDateTime.ToString("g"):id);
        }).Take(5).ToList();
        if(items.Count==0)items.Add(new Story(provider,"No deployments",id));
        return items;
    }
    static async Task<List<Story>> OrganizationCosts(string provider,string token){
        var now=DateTime.UtcNow;
        var start=new DateTimeOffset(now.Year,now.Month,1,0,0,0,TimeSpan.Zero);
        string url=provider=="OpenAI"?"https://api.openai.com/v1/organization/costs?start_time="+start.ToUnixTimeSeconds():
            "https://api.anthropic.com/v1/organizations/cost_report?starting_at="+DayKey(start.UtcDateTime)+"T00:00:00Z";
        var data=await DevRequest(url+"&bucket_width=1d&limit=31",provider,token);
        return new List<Story>{CostStory(provider,data,now)};
    }
    static Story CostStory(string provider,object data,DateTime now){
        if(!(Field(data,"data") is object[])||Value(data,"has_more")=="True"||Value(data,"next_page")!="")throw new InvalidDataException();
        decimal today=0,month=0;
        bool anthropic=provider=="Anthropic";
        foreach(var bucket in Rows(data,"data")){
            var day=anthropic?DateTimeOffset.Parse(Value(bucket,"starting_at"),CultureInfo.InvariantCulture).UtcDateTime:
                DateTimeOffset.FromUnixTimeSeconds(Int64.Parse(Value(bucket,"start_time"))).UtcDateTime;
            if(day.Year!=now.Year||day.Month!=now.Month||day.Date>now.Date)continue;
            if(!(Field(bucket,"results") is object[]))throw new InvalidDataException();
            foreach(var charge in Rows(bucket,"results")){
                if(!anthropic&&Value(charge,"amount.currency").ToLowerInvariant()!="usd")throw new InvalidDataException();
                decimal amount=Decimal.Parse(Value(charge,anthropic?"amount":"amount.value"),NumberStyles.Float,CultureInfo.InvariantCulture)/(anthropic?100:1);
                month+=amount;
                if(day.Date==now.Date)today+=amount;
            }
        }
        return new Story(provider+" · $"+today.ToString("F2",CultureInfo.InvariantCulture)+" today","$"+month.ToString("F2",CultureInfo.InvariantCulture)+" this month","Reported USD · UTC");
    }
}
