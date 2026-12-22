using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Screen=System.Windows.Forms.Screen;
using Bounds=System.Drawing.Rectangle;

partial class Clock {
    // A frame is shared by all glass cards on one monitor. There is deliberately
    // no screen DC, desktop duplication, foreground window or monitor capture.
    sealed class WallpaperFrame : IDisposable {
        [StructLayout(LayoutKind.Sequential)] struct RectI {public int x,y,right,bottom;}
        [StructLayout(LayoutKind.Sequential)] struct BlurParams {public float radius;public int expandEdge;}
        delegate bool EnumProc(IntPtr window,IntPtr state);
        [DllImport("user32")] static extern bool EnumWindows(EnumProc callback,IntPtr state);
        [DllImport("user32")] static extern bool EnumChildWindows(IntPtr parent,EnumProc callback,IntPtr state);
        [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int len);
        [DllImport("user32")] static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32")] static extern IntPtr GetShellWindow();
        [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport("user32")] static extern bool GetWindowRect(IntPtr h,out RectI rect);
        [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32")] static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
        [DllImport("user32")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr h);
        [DllImport("gdi32")] static extern IntPtr CreateBitmap(int width,int height,int planes,int bits,IntPtr data);
        [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
        [DllImport("gdi32")] static extern bool DeleteObject(IntPtr bitmap);
        [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] static extern int SetStretchBltMode(IntPtr dc,int mode);
        [DllImport("gdi32")] static extern bool StretchBlt(IntPtr dc,int x,int y,int w,int h,IntPtr src,int sx,int sy,int sw,int sh,uint op);
        [DllImport("gdi32")] static extern bool PatBlt(IntPtr dc,int x,int y,int w,int h,uint op);
        [DllImport("gdiplus")] static extern int GdipCreateEffect(Guid id,out IntPtr effect);
        [DllImport("gdiplus")] static extern int GdipSetEffectParameters(IntPtr effect,ref BlurParams data,uint length);
        [DllImport("gdiplus")] static extern int GdipBitmapApplyEffect(IntPtr bitmap,IntPtr effect,IntPtr roi,int aux,IntPtr data,IntPtr size);
        [DllImport("gdiplus")] static extern int GdipDeleteEffect(IntPtr effect);
        [DllImport("gdiplus")] static extern int GdipCreateBitmapFromScan0(int width,int height,int stride,int format,IntPtr data,out IntPtr image);
        [DllImport("gdiplus")] static extern int GdipDisposeImage(IntPtr image);

        static string ClassOf(IntPtr h){
            var b=new StringBuilder(128);
            GetClassName(h,b,b.Capacity);return b.ToString();
        }
        static uint Pid(IntPtr h){uint id;GetWindowThreadProcessId(h,out id);return id;}
        static Bounds Area(IntPtr h){
            RectI r;return GetWindowRect(h,out r)?Bounds.FromLTRB(r.x,r.y,r.right,r.bottom):Bounds.Empty;
        }
        static bool Engine(IntPtr h){
            string name=ClassOf(h);
            if(!name.StartsWith("WPE",StringComparison.Ordinal))return false;
            try{
                using(var proc=System.Diagnostics.Process.GetProcessById((int)Pid(h))){
                    string exe=proc.ProcessName.ToLowerInvariant();
                    return exe=="wallpaper64"||exe=="wallpaper32"||exe=="webwallpaper32"||exe=="webwallpaper64";
                }
            }catch{return false;}
        }
        static bool Host(IntPtr h){
            var shell=GetShellWindow();
            return shell!=IntPtr.Zero && ClassOf(h)=="WorkerW" && Pid(h)==Pid(shell) &&
                (GetParent(h)==IntPtr.Zero||GetParent(h)==shell);
        }
        // An Explorer WorkerW containing SHELLDLL_DefView also contains the
        // user's desktop icons. Never sample it, or any unrelated child.
        static bool Isolated(IntPtr h){
            if(!Host(h))return false;
            bool clean=true;
            EnumChildWindows(h,(child,p)=>{
                if(ClassOf(child)=="SHELLDLL_DefView" || (IsWindowVisible(child)&&!Engine(child)))clean=false;
                return clean;
            },IntPtr.Zero);
            return clean;
        }
        static IEnumerable<IntPtr> Sources(Bounds monitor){
            var hosts=new List<IntPtr>();var windows=new List<IntPtr>();
            EnumProc add=(h,p)=>{
                if(IsWindowVisible(h)&&Area(h).Contains(monitor)&&Host(h))hosts.Add(h);
                return true;
            };
            if(GetShellWindow()==IntPtr.Zero)return windows;
            EnumChildWindows(GetShellWindow(),add,IntPtr.Zero);EnumWindows(add,IntPtr.Zero);
            foreach(var host in hosts.Distinct()){
                EnumChildWindows(host,(h,p)=>{
                    if(IsWindowVisible(h)&&Area(h).Contains(monitor)&&Engine(h))windows.Add(h);
                    return true;
                },IntPtr.Zero);
                if(Isolated(host))windows.Add(host);
            }
            return windows;
        }
        public readonly Bounds monitor;
        public readonly int width,height;
        public readonly int[] pixels;
        public string source="";
        public bool live;
        public long signature;
        IntPtr window,dc,bitmap,previous,effect;
        Bounds bounds;
        DateTime discover;
        System.Drawing.Bitmap small;
        const int scale=3;
        public WallpaperFrame(Bounds screen){
            monitor=screen;
            width=(screen.Width+scale-1)/scale;height=(screen.Height+scale-1)/scale;
            pixels=new int[width*height];
        }
        void FreeSource(){
            if(previous!=IntPtr.Zero)SelectObject(dc,previous);
            if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);
            if(dc!=IntPtr.Zero)DeleteDC(dc);
            dc=previous=bitmap=window=IntPtr.Zero;
        }
        public void Dispose(){
            FreeSource();
            if(small!=null){small.Dispose();small=null;}
            if(effect!=IntPtr.Zero){GdipDeleteEffect(effect);effect=IntPtr.Zero;}
        }
        bool SelectSource(IntPtr h){
            FreeSource();bounds=Area(h);
            if(!bounds.Contains(monitor)||(long)bounds.Width*bounds.Height>48000000)return false;
            dc=CreateCompatibleDC(IntPtr.Zero);
            bitmap=CreateBitmap(bounds.Width,bounds.Height,1,32,IntPtr.Zero);
            if(dc==IntPtr.Zero||bitmap==IntPtr.Zero)return false;
            previous=SelectObject(dc,bitmap);window=h;source=ClassOf(h);
            live=Engine(h);
            if(!live)EnumChildWindows(h,(child,p)=>{if(Engine(child))live=true;return !live;},IntPtr.Zero);
            return previous!=IntPtr.Zero;
        }
        bool Valid(){
            return window!=IntPtr.Zero && IsWindowVisible(window)&&Area(window)==bounds&&
                (source=="WorkerW"?Isolated(window):Host(GetParent(window))&&Engine(window));
        }
        public bool Read(){
            var old=SetThreadDpiAwarenessContext(new IntPtr(-4));
            try{
                if(small==null)small=new System.Drawing.Bitmap(width,height,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                if(DateTime.UtcNow<discover && Valid()&&Sample())return true;
                FreeSource();
                foreach(var h in Sources(monitor)){
                    if(SelectSource(h)&&Valid()&&Sample()){
                        discover=DateTime.UtcNow.AddSeconds(20);return true;
                    }
                }
                FreeSource();return !live&&StaticWallpaper();
            }finally{if(old!=IntPtr.Zero)SetThreadDpiAwarenessContext(old);}
        }
        // On a conventional Windows desktop the shell may draw the background
        // and desktop icons together. Read only the configured image in that case.
        [ComImport,Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDesktopWallpaper {
            void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)]string device,[MarshalAs(UnmanagedType.LPWStr)]string file);
            void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)]string device,[MarshalAs(UnmanagedType.LPWStr)]out string path);
            void GetMonitorDevicePathAt(uint index,[MarshalAs(UnmanagedType.LPWStr)]out string device);
            void GetMonitorDevicePathCount(out uint count);
            void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)]string device,out RectI rect);
            void SetBackgroundColor(uint color);
            void GetBackgroundColor(out uint color);
            void SetPosition(int position);
            void GetPosition(out int position);
        }
        string cachedPath;
        DateTime modified;
        int layout;
        uint background;
        bool StaticWallpaper(){
            var shell=(IDesktopWallpaper)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")));
            try{
                uint count,color;int mode;
                shell.GetMonitorDevicePathCount(out count);
                shell.GetPosition(out mode);shell.GetBackgroundColor(out color);
                string path=null;
                Bounds span=monitor;
                for(uint i=0;i<count;i++){
                    string id;RectI r;
                    shell.GetMonitorDevicePathAt(i,out id);shell.GetMonitorRECT(id,out r);
                    var bounds=Bounds.FromLTRB(r.x,r.y,r.right,r.bottom);
                    if(mode==5)span=Bounds.Union(span,bounds);
                    if(bounds==monitor)shell.GetWallpaper(id,out path);
                }
                if(String.IsNullOrEmpty(path)||!System.IO.File.Exists(path))return false;
                var stamp=System.IO.File.GetLastWriteTimeUtc(path);
                live=false;
                if(source=="Windows"&&path==cachedPath&&modified==stamp&&layout==mode&&background==color)return true;
                using(var image=System.Drawing.Image.FromFile(path))
                using(var g=System.Drawing.Graphics.FromImage(small)){
                    g.Clear(System.Drawing.ColorTranslator.FromWin32((int)color));
                    g.ScaleTransform((float)width/monitor.Width,(float)height/monitor.Height);
                    if(mode==1){
                        using(var brush=new System.Drawing.TextureBrush(image))
                            g.FillRectangle(brush,0,0,monitor.Width,monitor.Height);
                    }else{
                        float x=(float)span.Width/image.Width,y=(float)span.Height/image.Height;
                        if(mode!=2)x=y=mode==0?1:mode==3?Math.Min(x,y):Math.Max(x,y);
                        float w=image.Width*x,h=image.Height*y;
                        g.DrawImage(image,span.Left-monitor.Left+(span.Width-w)/2,span.Top-monitor.Top+(span.Height-h)/2,w,h);
                    }
                }
                if(!Filter())return false;
                source="Windows";cachedPath=path;modified=stamp;layout=mode;background=color;return true;
            }finally{Marshal.ReleaseComObject(shell);}
        }
        bool Sample(){
            int x=monitor.X-bounds.X,y=monitor.Y-bounds.Y;
            PatBlt(dc,x,y,monitor.Width,monitor.Height,0x42);
            if(!PrintWindow(window,dc,3))return false; // PW_CLIENTONLY | PW_RENDERFULLCONTENT
            using(var g=System.Drawing.Graphics.FromImage(small)){
                var target=g.GetHdc();
                try{
                    SetStretchBltMode(target,4);
                    if(!StretchBlt(target,0,0,width,height,dc,x,y,monitor.Width,monitor.Height,0xCC0020))return false;
                }finally{g.ReleaseHdc(target);}
            }
            return Filter();
        }
        bool Filter(){
            var data=small.LockBits(new Bounds(0,0,width,height),System.Drawing.Imaging.ImageLockMode.ReadWrite,small.PixelFormat);
            try{
                long hash=0;
                for(int i=0;i<pixels.Length;i+=101)hash=unchecked(hash*31+(Marshal.ReadInt32(data.Scan0,i*4)&0xffffff));
                if(hash==0)return false;
                if(hash==signature)return true;
                Blur(data.Scan0,data.Stride);
                Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
                signature=hash;
                return true;
            }finally{small.UnlockBits(data);}
        }
        public void Blur(IntPtr buffer,int stride){
            if(effect==IntPtr.Zero){
                var id=new Guid("633C80A4-1843-482B-9EF2-BE2834C5FDD4");
                var parameters=new BlurParams{radius=6f};
                if(GdipCreateEffect(id,out effect)!=0||GdipSetEffectParameters(effect,ref parameters,8)!=0)
                    throw new InvalidOperationException("Windows blur initialization failed");
            }
            IntPtr image;
            if(GdipCreateBitmapFromScan0(width,height,stride,(int)System.Drawing.Imaging.PixelFormat.Format32bppRgb,buffer,out image)!=0)
                throw new InvalidOperationException("Wallpaper bitmap unavailable");
            try{
                if(GdipBitmapApplyEffect(image,effect,IntPtr.Zero,0,IntPtr.Zero,IntPtr.Zero)!=0)
                    throw new InvalidOperationException("Windows blur failed");
            }finally{GdipDisposeImage(image);}
        }
    }
}

partial class Clock {
    // Sample along the inward normal of a rounded slab. The flat center has no
    // displacement. At the rim, Snell's law bends the ray toward the normal.
    sealed class GlassLens {
        readonly Bounds card;
        readonly double radius;
        public readonly int w,h;
        readonly int[] map;
        readonly List<EdgeSample> edges=new List<EdgeSample>();
        struct EdgeSample {public int index,fx,fy;}
        static int Blend(int a,int b,int amount){
            int inv=256-amount;
            return unchecked(((((a&0xff00ff)*inv+(b&0xff00ff)*amount)>>8)&0xff00ff)|
                ((((a&0xff00)*inv+(b&0xff00)*amount)>>8)&0xff00));
        }
        public readonly int[] output;
        public GlassLens(Bounds rect,double corner,WallpaperFrame frame){
            card=rect;radius=corner;
            w=Math.Max(1,(rect.Width+2)/3);h=Math.Max(1,(rect.Height+2)/3);
            map=new int[w*h];output=new int[map.Length];
            var display=frame.monitor;
            double sx=(double)frame.width/display.Width,sy=(double)frame.height/display.Height;
            double halfW=rect.Width*.5,halfH=rect.Height*.5;
            double rim=Math.Min(radius,Math.Min(38,Math.Min(halfW,halfH)*.42));
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                double u=(x+.5)*rect.Width/w-halfW,v=(y+.5)*rect.Height/h-halfH;
                double dx=Math.Max(0,Math.Abs(u)-halfW+radius);
                double dy=Math.Max(0,Math.Abs(v)-halfH+radius);
                bool refract=false;
                if(dx>0||dy>0){
                    double length=Math.Sqrt(dx*dx+dy*dy);
                    double distance=radius-length;
                    if(distance<rim && rim>0){
                        refract=true;
                        double t=Limit(1-distance/rim,0,1);
                        double incidence=Math.Asin(t*.985);
                        double transmitted=Math.Asin(Math.Sin(incidence)/1.46);
                        double shift=rim*.87*Math.Tan(incidence-transmitted)/length;
                        u-=Math.Sign(u)*dx*shift;v-=Math.Sign(v)*dy*shift;
                    }
                }
                double px=Limit((rect.X-display.X+halfW+u)*sx-.5,0,frame.width-1);
                double py=Limit((rect.Y-display.Y+halfH+v)*sy-.5,0,frame.height-1);
                int index=y*w+x;
                if(refract&&px<frame.width-1&&py<frame.height-1){
                    map[index]=(int)py*frame.width+(int)px;
                    edges.Add(new EdgeSample{index=index,fx=(int)((px-(int)px)*256),fy=(int)((py-(int)py)*256)});
                }else map[index]=(int)(py+.5)*frame.width+(int)(px+.5);
            }
        }
        public bool Matches(Bounds rect,double corner){return card==rect && radius==corner;}
        public void Sample(WallpaperFrame frame){
            var input=frame.pixels;
            for(int i=0;i<output.Length;i++)output[i]=input[map[i]];
            foreach(var edge in edges){
                int a=map[edge.index],b=a+frame.width;
                output[edge.index]=Blend(Blend(input[a],input[a+1],edge.fx),Blend(input[b],input[b+1],edge.fx),edge.fy);
            }
        }
    }

    sealed class GlassView {
        public ThemeSurface surface;
        public Bounds area,screen;
        public double radius;
        public GlassLens lens;
        public WriteableBitmap image;
        public long signature;
        public bool Locate(){
            if(!surface.IsVisible||surface.Opacity<=0||surface.ActualWidth<10||surface.ActualHeight<10)return false;
            var window=Window.GetWindow(surface);
            if(window==GlassFeed.dashboard && GlassFeed.dashboard.opt.layout==3 && GlassFeed.dashboard.opt.opacity>=1)return false;
            if(window==null||window.WindowState==WindowState.Minimized||window.Opacity==0)return false;
            var start=surface.PointToScreen(new Point(0,0));
            var end=surface.PointToScreen(new Point(surface.ActualWidth,surface.ActualHeight));
            area=Bounds.FromLTRB((int)Math.Round(start.X),(int)Math.Round(start.Y),(int)Math.Round(end.X),(int)Math.Round(end.Y));
            if(area.Width<8||area.Height<8||(long)area.Width*area.Height>36000000)return false;
            var next=Screen.FromRectangle(area).Bounds;
            if(!next.IntersectsWith(area))return false;
            if(next!=screen){lens=null;screen=next;}
            radius=surface.GlassRadius*area.Width/surface.ActualWidth;
            return true;
        }
        public void Clear(){
            if(image!=null)surface.SetWallpaper(null);
            image=null;lens=null;
        }
        public void Present(GlassLens result,long hash,double opacity){
            lens=result;signature=hash;
            if(image==null||image.PixelWidth!=result.w||image.PixelHeight!=result.h){
                image=new WriteableBitmap(result.w,result.h,96,96,PixelFormats.Bgr32,null);
                surface.SetWallpaper(image);
            }
            image.WritePixels(new Int32Rect(0,0,result.w,result.h),result.output,result.w*4,0);
            surface.SetWallpaperOpacity(opacity);
        }
    }
    sealed class GlassSource {
        public WallpaperFrame frame;
        public DateTime next;
        public bool ready;
        public int still;
        public void Refresh(){
            if(DateTime.UtcNow<next)return;
            var previous=frame.signature;
            try{
                ready=frame.Read();
                still=ready && previous==frame.signature?still+1:0;
                next=DateTime.UtcNow.AddMilliseconds(!ready?4000:!frame.live?2000:still>8?320:0);
            }catch{frame.Dispose();ready=false;next=DateTime.UtcNow.AddSeconds(5);}
        }
    }
    // Runs once per UI dispatcher. Capture, blur and lookup table generation
    // stay off the UI thread. No queued frames accumulate when Windows is busy.
    sealed class GlassFeed {
        public static Clock dashboard;
#if VERIFY
        public static int PresentedCount;
        public static int SourceCount {get{return sources.Count;}}
#endif
        static readonly Dictionary<ThemeSurface,GlassView> views=new Dictionary<ThemeSurface,GlassView>();
        static readonly Dictionary<Bounds,GlassSource> sources=new Dictionary<Bounds,GlassSource>();
        static readonly DispatcherTimer pulse=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(90)};
        static bool busy;
        static GlassFeed(){pulse.Tick+=(s,e)=>Update();}
        public static void Attach(ThemeSurface surface){
            if(dashboard==null||!dashboard.opt.liveGlass)return;
            views[surface]=new GlassView{surface=surface};pulse.Start();
        }
        public static void Detach(ThemeSurface surface){
            views.Remove(surface);surface.SetWallpaper(null);
            if(views.Count==0){pulse.Stop();if(!busy)ReleaseUnused(new Bounds[0]);}
        }
        static void ReleaseUnused(Bounds[] screens){
            foreach(var key in sources.Keys.Where(k=>!screens.Contains(k)).ToArray()){
                sources[key].frame.Dispose();sources.Remove(key);
            }
        }
        static async void Update(){
            if(busy||dashboard==null)return;
            busy=true;
            try{
                var groups=new Dictionary<Bounds,List<GlassView>>();
                foreach(var view in views.Values.ToArray()){
                    if(!dashboard.opt.liveGlass||dashboard.Editing||!view.Locate()){
                        view.Clear();continue;
                    }
                    if(!groups.ContainsKey(view.screen))groups[view.screen]=new List<GlassView>();
                    groups[view.screen].Add(view);
                }
                ReleaseUnused(groups.Keys.ToArray());
                foreach(var group in groups){
                    GlassSource src;
                    if(!sources.TryGetValue(group.Key,out src))sources[group.Key]=src=new GlassSource{frame=new WallpaperFrame(group.Key)};
                    var changed=new Dictionary<GlassView,GlassLens>();
                    await Task.Run(()=>{
                        src.Refresh();
                        if(!src.ready)return;
                        foreach(var view in group.Value){
                            var lens=view.lens;
                            if(lens==null||!lens.Matches(view.area,view.radius))
                                lens=new GlassLens(view.area,view.radius,src.frame);
                            else if(view.signature==src.frame.signature)continue;
                            lens.Sample(src.frame);
                            changed.Add(view,lens);
                        }
                    });
                    foreach(var view in group.Value){
                        GlassView current;
                        if(!views.TryGetValue(view.surface,out current)||current!=view||!view.surface.IsVisible)continue;
                        GlassLens lens;
                        double opacity=Window.GetWindow(view.surface)==dashboard && dashboard.opt.layout==3?
                            1-dashboard.opt.opacity*dashboard.opt.opacity:1;
                        if(!src.ready)view.Clear();
                        else if(changed.TryGetValue(view,out lens)){
                            view.Present(lens,src.frame.signature,opacity);
#if VERIFY
                            PresentedCount++;
#endif
                        }
                        else view.surface.SetWallpaperOpacity(opacity);
                    }
                }
            }catch(Exception){
                foreach(var view in views.Values)view.Clear();
            }finally{
                busy=false;
                if(views.Count==0)ReleaseUnused(new Bounds[0]);
            }
        }
    }
}
