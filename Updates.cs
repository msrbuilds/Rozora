using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;

[assembly:AssemblyTitle("Rozora")]
[assembly:AssemblyProduct("Rozora")]
[assembly:AssemblyVersion("1.1.0.0")]

partial class Clock {
    static readonly string ReleaseVersion=typeof(Clock).Assembly.GetName().Version.ToString(3);
#if STORE
    static void OpenStore(){Launch("ms-windows-store://pdp/?productid=9N9LBQTR4HFB");}
#else
    const string Repo="msrbuilds/Rozora";
    const string Package="Rozora-win-x64.zip";
    static readonly string[] packageFiles={"rozora.exe","rozora.exe.config","outlook.ps1","claude-usage.cjs","README.md"};
    static readonly HttpClient updates=new HttpClient{Timeout=TimeSpan.FromSeconds(60),MaxResponseContentBufferSize=16777216};
    public class Release {
        public string tag_name {get;set;}
        public bool prerelease {get;set;}
        public bool draft {get;set;}
        public Asset[] assets {get;set;}
    }
    public class Asset {
        public string name {get;set;}
        public string digest {get;set;}
    }
    bool updating;
    static bool NewRelease(Release data){
        Version version;
        return data!=null && !data.draft && !data.prerelease && data.tag_name!=null &&
            Regex.IsMatch(data.tag_name,@"\Av[0-9]+\.[0-9]+\.[0-9]+\z") &&
            Version.TryParse(data.tag_name.Substring(1),out version) && version>new Version(ReleaseVersion);
    }
    static string Digest(byte[] data){
        using(var sha=SHA256.Create()) return "sha256:"+BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();
    }
    static void Stage(byte[] bytes,string digest,string version,string stage){
        if(!String.Equals(Digest(bytes),digest,StringComparison.Ordinal)) throw new InvalidDataException("Package checksum mismatch.");
        using(var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
            if(zip.Entries.Count!=packageFiles.Length) throw new InvalidDataException("Unexpected archive layout.");
            foreach(string name in packageFiles){
                var entry=zip.GetEntry(name);
                if(entry==null || entry.Length<1 || entry.Length>16777216) throw new InvalidDataException("Invalid package file: "+name);
                using(var input=entry.Open())
                using(var output=new FileStream(Path.Combine(stage,name),FileMode.CreateNew)){
                    var buffer=new byte[32768];
                    int n;
                    while((n=input.Read(buffer,0,buffer.Length))>0){
                        if(output.Length+n>entry.Length) throw new InvalidDataException("Invalid archive size.");
                        output.Write(buffer,0,n);
                    }
                }
            }
        }
        var assembly=AssemblyName.GetAssemblyName(Path.Combine(stage,"rozora.exe"));
        if(!String.Equals(assembly.Name,"rozora",StringComparison.OrdinalIgnoreCase) || assembly.Version.ToString(3)!=version)
            throw new InvalidDataException("Release version mismatch.");
    }
    async void CheckUpdates(bool manual){
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if(updating || (!manual && (!opt.autoUpdate || now-opt.lastUpdateCheck<86400))) return;
        updating=true;
        try{
            opt.lastUpdateCheck=now;Save();
            var request=new HttpRequestMessage(HttpMethod.Get,"https://api.github.com/repos/"+Repo+"/releases/latest");
            request.Headers.UserAgent.ParseAdd("Rozora/"+ReleaseVersion);
            Release release;
            using(var response=await updates.SendAsync(request)){
                if(response.StatusCode==HttpStatusCode.NotFound){
                    if(manual) MessageBox.Show("No public release is available yet at "+Repo+".",Title);
                    return;
                }
                response.EnsureSuccessStatusCode();
                release=json.Deserialize<Release>(await response.Content.ReadAsStringAsync());
            }
            if(!NewRelease(release)){
                if(manual) MessageBox.Show("Rozora "+ReleaseVersion+" is up to date.",Title);
                return;
            }
            if(!manual){
                tray.ShowBalloonTip(9000,"Rozora "+release.tag_name+" available","Choose Check for updates in the tray menu to install.",System.Windows.Forms.ToolTipIcon.Info);
                return;
            }
            var asset=(release.assets??new Asset[0]).SingleOrDefault(a=>a.name==Package);
            if(asset==null || !Regex.IsMatch(asset.digest??"",@"\Asha256:[a-f0-9]{64}\z")) throw new InvalidDataException("No verified Windows package available.");
            if(MessageBox.Show("Download "+release.tag_name+" from "+Repo+" and restart Rozora?\n\nYour saved preferences will stay in place. An active focus timer will end.",Title,MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
            string root=AppDomain.CurrentDomain.BaseDirectory;
            string stage=Path.Combine(root,".rozora-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            try{
                byte[] bytes=await updates.GetByteArrayAsync("https://github.com/"+Repo+"/releases/download/"+release.tag_name+"/"+Package);
                Stage(bytes,asset.digest,release.tag_name.Substring(1),stage);
                Process.Start(new ProcessStartInfo(Path.Combine(stage,"rozora.exe"),"--complete-update "+Process.GetCurrentProcess().Id){UseShellExecute=false,WorkingDirectory=stage});
            }catch{ClearStage(stage);throw;}
            Close();
        }catch(Exception ex){
            if(manual) MessageBox.Show("Rozora could not update.\n"+ex.Message,Title,MessageBoxButton.OK,MessageBoxImage.Warning);
        }finally{updating=false;}
    }
    static void ClearStage(string path){
        try{
            foreach(string file in packageFiles) File.Delete(Path.Combine(path,file));
            Directory.Delete(path);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static void InstallFiles(string stage,string root){
        string backup=Path.Combine(stage,"previous");
        Directory.CreateDirectory(backup);
        int moved=0;
        try{
            foreach(string file in packageFiles){
                string dest=Path.Combine(root,file);
                if(File.Exists(dest)) File.Move(dest,Path.Combine(backup,file));
                moved++;
                File.Copy(Path.Combine(stage,file),dest);
            }
        }catch{
            foreach(string file in packageFiles.Take(moved).Reverse()){
                string dest=Path.Combine(root,file),old=Path.Combine(backup,file);
                if(File.Exists(dest)) File.Delete(dest);
                if(File.Exists(old)) File.Move(old,dest);
            }
            throw;
        }
    }
    static void CompleteUpdate(string pid){
        var stage=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        int id;
        if(!Regex.IsMatch(stage.Name,@"\A\.rozora-[0-9a-f]{32}\z") || !int.TryParse(pid,out id)) return;
        string root=stage.Parent.FullName;
        string exe=Path.Combine(root,"rozora.exe");
        if(!File.Exists(exe)) return;
        try{
            try{using(var old=Process.GetProcessById(id)){
                if(!old.WaitForExit(30000)) throw new IOException("Rozora is still running.");
            }}catch(ArgumentException){}
            InstallFiles(stage.FullName,root);
            Process.Start(new ProcessStartInfo(exe,"--updated "+stage.Name){UseShellExecute=false,WorkingDirectory=root});
        }catch(Exception error){
            MessageBox.Show("Update failed. Check the app folder before retrying.\n"+error.Message,"Rozora");
        }
    }
    static async void CleanPrevious(string name){
        if(!Regex.IsMatch(name,@"\A\.rozora-[0-9a-f]{32}\z")) return;
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name);
        await Task.Delay(4000);
        try{
            if(!Directory.Exists(path) || (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0) return;
            string backup=Path.Combine(path,"previous");
            if(Directory.Exists(backup) && (File.GetAttributes(backup)&FileAttributes.ReparsePoint)==0) ClearStage(backup);
            ClearStage(path);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
#endif
}
