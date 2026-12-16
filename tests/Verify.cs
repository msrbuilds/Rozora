using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

class Verify {
    [STAThread] static int Main(string[] args){
        if(args.Length==2) return Clock.VerifyRestart(args);
        try{new Application();Clock.VerifyRelease();return 0;}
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
    internal static int VerifyRestart(string[] args){
        if(args[0]=="--complete-update"){CompleteUpdate(args[1]);return 0;}
        if(args[0]!="--updated") return 1;
        var root=AppDomain.CurrentDomain.BaseDirectory;
        if(!packageFiles.All(name=>File.Exists(Path.Combine(root,name))))return 1;
        File.WriteAllText(Path.Combine(root,"restart.ok"),args[1]);
        return 0;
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
                w.Draw(Now);
                Require(w.cardLayer.Children.Count==1,id);
            }
            w.opt.hidden=null;w.Draw(Now);
            Require(w.cardLayer.Children.Count==9,"Legacy layout");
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

            w.Close();
        }finally{Directory.Delete(folder,true);}
    }
}
