using System;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Clock {
    static async Task<object> Api(Access key,string url,string post=null){
        using(var req=new HttpRequestMessage(post==null?HttpMethod.Get:HttpMethod.Post,url)){
            req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key.token);
            if(req.RequestUri.Host=="api.notion.com")req.Headers.Add("Notion-Version","2025-09-03");
            if(post!=null)req.Content=new StringContent(post,Encoding.UTF8,"application/json");
            using(var res=await reader.SendAsync(req).ConfigureAwait(false)){
                res.EnsureSuccessStatusCode();
                string raw=await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                return String.IsNullOrWhiteSpace(raw)?null:new JavaScriptSerializer{MaxJsonLength=6000000}.DeserializeObject(raw);
            }
        }
    }
    static string FirstText(params string[] values){return values.FirstOrDefault(x=>!String.IsNullOrWhiteSpace(x))??"";}
    static string WebLink(params string[] values){return values.FirstOrDefault(Https)??"";}
    static Entry CalendarItem(object item,bool google,TimeZoneInfo city){
        if(Value(item,"status")=="cancelled"||Value(item,"isCancelled")=="True")return null;
        bool day=google?Value(item,"start.date")!="":Value(item,"isAllDay")=="True";
        string when=FirstText(Value(item,"start.date"),Value(item,"start.dateTime"));
        DateTimeOffset instant;
        if(!DateTimeOffset.TryParse(when,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out instant))return null;
        var local=day?instant.Date:TimeZoneInfo.ConvertTimeFromUtc(instant.UtcDateTime,city);
        var link=WebLink(Value(item,"hangoutLink"),Value(item,"onlineMeeting.joinUrl"),
            Rows(item,"conferenceData.entryPoints").Where(x=>Value(x,"entryPointType")=="video").Select(x=>Value(x,"uri")).FirstOrDefault(),
            Value(item,"htmlLink"),Value(item,"webLink"));
        return new Entry(FirstText(Value(item,google?"summary":"subject"),"Busy"),google?"Google":"Outlook",link,local){allDay=day,id=Value(item,"id")};
    }
    static string NotionText(object obj,string path){
        return String.Concat(Rows(obj,path).Select(x=>Value(x,"plain_text")));
    }
    static Entry NotionEntry(object item){
        var props=Field(item,"properties") as Map;
        string title=NotionText(item,"title"),detail="";
        if(props!=null)foreach(var field in props.Values){
            if(Value(field,"type")=="title")title=NotionText(field,"title");
            if(Value(field,"type")=="status")detail=Value(field,"status.name");
            if(Value(field,"type")=="checkbox"&&detail=="")detail=Value(field,"checkbox")=="True"?"Checked":"Unchecked";
        }
        return new Entry(FirstText(title,"Untitled"),FirstText(detail,"Notion"),WebLink(Value(item,"url"))){id=Value(item,"id")};
    }
    static Entry TodoItem(object task){
        int priority;
        if(!Int32.TryParse(Value(task,"priority"),out priority)||priority<1||priority>4)priority=1;
        string id=Value(task,"id");
        return new Entry(Value(task,"content"),"P"+(5-priority)+" · Today · Todoist",
            WebLink(Value(task,"url"),"https://app.todoist.com/app/task/"+Uri.EscapeDataString(id))){id=id};
    }
    static Entry GmailItem(object item){
        var headers=Rows(item,"payload.headers");
        Func<string,string> header=name=>headers.Where(h=>String.Equals(Value(h,"name"),name,StringComparison.OrdinalIgnoreCase))
            .Select(h=>Value(h,"value")).FirstOrDefault();
        return new Entry(FirstText(header("Subject"),"(No subject)"),FirstText(header("From"),"Gmail"),
            "https://mail.google.com/mail/u/0/#inbox/"+Uri.EscapeDataString(Value(item,"id")));
    }
    async Task<InboxData> LoadService(Card c,Access key){
        var result=new InboxData();
        if(c==Card.GoogleCalendar||c==Card.OutlookCalendar){
            bool google=c==Card.GoogleCalendar;
            var start=DateTime.UtcNow;
            string from=Uri.EscapeDataString(start.ToString("o")),end=Uri.EscapeDataString(start.AddDays(14).ToString("o"));
            var page=await Api(key,google?
                "https://www.googleapis.com/calendar/v3/calendars/primary/events?singleEvents=true&orderBy=startTime&maxResults=100&timeMin="+from+"&timeMax="+end:
                "https://graph.microsoft.com/v1.0/me/calendarView?$top=100&$orderby=start/dateTime&$select=id,subject,start,isAllDay,isCancelled,onlineMeeting,webLink&startDateTime="+from+"&endDateTime="+end);
            result.items=Rows(page,google?"items":"value").Select(x=>CalendarItem(x,google,zone))
                .Where(x=>x!=null&&(x.allDay?x.at.Date>=Now.Date:x.at>=Now)).OrderBy(x=>x.at).ToList();
            result.summary=cityName+" · 14 days";
        }else if(c==Card.Gmail){
            const string gmail="https://gmail.googleapis.com/gmail/v1/users/me/";
            var label=await Api(key,gmail+"labels/INBOX");
            result.summary=Value(label,"messagesUnread")+" unread in inbox";
            var page=await Api(key,gmail+"messages?labelIds=INBOX&labelIds=IMPORTANT&labelIds=UNREAD&maxResults=5");
            foreach(var row in Rows(page,"messages")){
                var message=await Api(key,gmail+"messages/"+Uri.EscapeDataString(Value(row,"id"))+"?format=metadata&metadataHeaders=Subject&metadataHeaders=From");
                result.items.Add(GmailItem(message));
            }
        }else if(c==Card.Todoist){
            var page=await Api(key,"https://api.todoist.com/api/v1/tasks/filter?query=today&limit=100");
            result.items=Rows(page,"results").Select(TodoItem).OrderBy(x=>x.detail).ToList();
            result.summary="Due today";
        }else if(c==Card.Notion){
            const string notion="https://api.notion.com/v1/";
            Func<string,string> search=kind=>json.Serialize(new{filter=new{property="object",value=kind},sort=new{direction="descending",timestamp="last_edited_time"}});
            result.sources=Rows(await Api(key,notion+"search",search("data_source")),"results").Select(NotionEntry).ToList();
            var source=result.sources.FirstOrDefault(x=>x.id==key.source);
            var page=source==null?await Api(key,notion+"search",search("page")):
                await Api(key,notion+"data_sources/"+Uri.EscapeDataString(source.id)+"/query","{}");
            result.items=Rows(page,"results").Select(NotionEntry).ToList();
            result.summary=source==null?"Recent pages":source.title;
        }
        return result;
    }
}
