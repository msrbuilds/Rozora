using System;
using System.Linq;
using System.Diagnostics;
using System.Management;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

partial class Clock {
    // Windows Core Audio. All COM handles stay on the worker that enumerated them.
    sealed class Sound {
        [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Devices {
            void List(int flow,int mask,out Collection all);
            void Default(int flow,int role,out Device device);
        }
        [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Collection { void Count(out int count);void Item(int i,out Device d); }
        [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Device {
            void Activate(ref Guid iid,int context,IntPtr arg,[MarshalAs(UnmanagedType.IUnknown)]out object instance);
            void Properties(int access,out Properties store);
            void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);
        }
        [StructLayout(LayoutKind.Sequential,Pack=4)]
        struct Key {public Guid schema;public int id;}
        [StructLayout(LayoutKind.Explicit,Size=24)]
        struct Variant {[FieldOffset(0)]public ushort type;[FieldOffset(8)]public IntPtr value;}
        [DllImport("ole32.dll")]static extern int PropVariantClear(ref Variant v);
        [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Properties { void Count();void At();void Get(ref Key key,out Variant v); }
        [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Endpoint {
            void Register();void Unregister();void Channels();void SetDb();
            void Set(float level,IntPtr context);void Db();void Get(out float level);
            void SetChannel();void SetChannelScalar();void GetChannel();void GetChannelScalar();
            void Mute(int mute,IntPtr context);void Muted(out int mute);
        }
        [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Manager { void Control();void Volume();void Sessions(out Sessions list); }
        [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Sessions {void Count(out int n);void Item(int i,[MarshalAs(UnmanagedType.IUnknown)]out object session);}
        [ComImport,Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface SessionInfo {
            void State(out int state);void Name();void SetName();void Icon();void SetIcon();
            void Group();void SetGroup();void Register();void Unregister();void Identifier();void Instance();
            void Pid(out int pid);
        }
        [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface SessionLevel {
            void Set(float level,IntPtr context);void Get(out float level);
            void Mute(int mute,IntPtr context);void Muted(out int mute);
        }
        // Windows exposes no public Core Audio setter for the default output.
        // Use the Windows policy interface when present, with Sound Settings as fallback.
        [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface OutputPolicy {
            void Mix();void Format();void Reset();void SetFormat();void Period();void SetPeriod();
            void Mode();void SetMode();void Property();void SetProperty();
            void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
        }
        public class Level {
            public string name,id;public int percent;public bool muted;
            public string Display {get{return muted?"Muted":percent+"%";}}
        }
        public Level master,mic;
        public List<Level> apps=new List<Level>(),outputs=new List<Level>();
        public static Sound Sample(){
            var s=new Sound();
            s.master=new Level{name="Speakers",percent=64};s.mic=new Level{name="Microphone",percent=78};
            s.apps.Add(new Level{name="Music",percent=75});s.apps.Add(new Level{name="Browser",percent=28});
            return s;
        }
        static object Create(string cls){return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(cls)));}
        static void Release(object o){if(o!=null)Marshal.ReleaseComObject(o);}
        static T Open<T>(Device d){
            object instance;Guid guid=typeof(T).GUID;
            d.Activate(ref guid,23,IntPtr.Zero,out instance);return (T)instance;
        }
        static Level Describe(Device device){
            string id;device.Id(out id);
            Properties store;device.Properties(0,out store);
            var key=new Key{schema=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),id=14};
            Variant v=new Variant();
            try{
                store.Get(ref key,out v);
                return new Level{id=id,name=v.type==31?Marshal.PtrToStringUni(v.value):"Audio device"};
            }finally{PropVariantClear(ref v);Release(store);}
        }
        static Level EndpointLevel(Device d,Action<string,Action<int>,Action<bool>> apply,string key){
            var x=Describe(d);
            var volume=Open<Endpoint>(d);
            try{
                if(apply!=null)apply(key+x.id,n=>volume.Set(n/100f,IntPtr.Zero),m=>volume.Mute(m?1:0,IntPtr.Zero));
                float f;int mute;volume.Get(out f);volume.Muted(out mute);
                x.percent=(int)Math.Round(100*f);x.muted=mute!=0;return x;
            }finally{Release(volume);}
        }
        void ReadApps(Device d,Action<string,Action<int>,Action<bool>> apply){
            Manager manager=Open<Manager>(d);Sessions list=null;
            try{
                manager.Sessions(out list);int count;list.Count(out count);
                for(int i=0;i<count;i++){
                    object obj=null;
                    try{
                        list.Item(i,out obj);var info=(SessionInfo)obj;
                        int pid,state;info.State(out state);if(state==2)continue;
                        info.Pid(out pid);string name="System sounds";
                        if(pid!=0)using(var p=Process.GetProcessById(pid))name=p.ProcessName;
                        var level=(SessionLevel)obj;
                        string id="app:"+master.id+":"+name;
                        if(apply!=null)apply(id,n=>level.Set(n/100f,IntPtr.Zero),m=>level.Mute(m?1:0,IntPtr.Zero));
                        int muted;float f;level.Get(out f);level.Muted(out muted);
                        var existing=apps.FirstOrDefault(x=>x.id==id);
                        if(existing==null){existing=new Level{id=id,name=name,muted=true};apps.Add(existing);}
                        existing.percent=Math.Max(existing.percent,(int)Math.Round(f*100));existing.muted&=muted!=0;
                    }catch(Exception){/* A session can disappear during enumeration. */}
                    finally{Release(obj);}
                }
            }finally{Release(list);Release(manager);}
        }
        static readonly object gate=new object();
        public static Sound Read(bool mixer,bool devices,string target=null,int? value=null,bool mute=false){
            lock(gate){
                var result=new Sound();bool applied=false;
                Action<string,Action<int>,Action<bool>> apply=null;
                if(target!=null)apply=(key,set,toggle)=>{
                    if(key!=target)return;
                    if(value.HasValue)set(Math.Max(0,Math.Min(100,value.Value)));else toggle(mute);
                    applied=true;
                };
                var api=(Devices)Create("BCDE0395-E52F-467C-8E3D-C4579291692E");
                try{
                    for(int flow=0;flow<(devices?2:1);flow++){
                        Device d=null;
                        try{
                            api.Default(flow,1,out d);
                            if(flow==0){
                                result.master=EndpointLevel(d,apply,"out:");
                                if(mixer)result.ReadApps(d,apply);
                            }else result.mic=EndpointLevel(d,apply,"in:");
                        }catch(COMException){}finally{Release(d);}
                    }
                    if(devices){
                        Collection all=null;
                        try{
                            api.List(0,1,out all);int n;all.Count(out n);
                            for(int i=0;i<n;i++){
                                Device d=null;
                                try{all.Item(i,out d);result.outputs.Add(Describe(d));}
                                catch(COMException){}finally{Release(d);}
                            }
                        }finally{Release(all);}
                    }
                }finally{Release(api);}
                if(target!=null&&!applied)throw new InvalidOperationException("Audio device or session changed.");
                return result;
            }
        }
        public static void SelectOutput(string id){
            lock(gate){
                var policy=(OutputPolicy)Create("870af99c-171d-4f9e-af0d-e63df40c2bc9");
                try{policy.SetDefaultEndpoint(id,0);policy.SetDefaultEndpoint(id,1);}
                finally{Release(policy);}
            }
        }
    }
    Sound sound=new Sound();
    DateTime soundDue;
    bool readingSound;
    string soundErrorText="";
    Action refreshSoundPanel;
    async void ReadSound(string target=null,int? value=null,bool mute=false,string output=null){
        if(target==null&&output==null&&(readingSound||DateTime.UtcNow<soundDue))return;
        bool mixer=Enabled("Mixer"),devices=Enabled("QuickControls");
        readingSound=true;
        try{
            sound=await Task.Run(()=>{
                if(output!=null)Sound.SelectOutput(output);
                return Sound.Read(mixer,devices,target,value,mute);
            });
            if(output!=null&& (sound.master==null||sound.master.id!=output))throw new InvalidOperationException();
            soundErrorText="";
        }catch(Exception){
            soundErrorText="Device changed or unavailable";
            if(target==null&&output==null)sound=new Sound();
        }finally{
            readingSound=false;soundDue=DateTime.UtcNow.AddSeconds(3);
            if(!disposedCopy){
                UpdateCard(Card.Mixer);UpdateCard(Card.QuickControls);
                if(refreshSoundPanel!=null)refreshSoundPanel();
            }
        }
    }
    void AudioToolsCard(Card c){
        bool mix=c==Card.Mixer;
        if(mix){
            if(sound.apps.Count==0){Line("No audio sessions");Line("Play audio to see apps here",1,muted,22);}
            else{
                int i=IndexFor(c,sound.apps.Count);var app=sound.apps[i];
                MetricLine(new Metric(app.name,app.Display,app.muted?0:app.percent),0,accent);
                Line((i+1)+" of "+sound.apps.Count+"   ·   "+sound.master.name,1,muted,21);
            }
            Line(soundErrorText==""?"Adjust each app independently":soundErrorText,2,muted,21);
        }else{
            if(sound.master==null)Line("Output unavailable",0,accent,25);
            else MetricLine(new Metric(sound.master.name,sound.master.Display,sound.master.muted?0:sound.master.percent),0,accent);
            if(sound.mic==null)Line("Microphone unavailable",1,ink,23);
            else MetricLine(new Metric("Microphone",sound.mic.Display,sound.mic.muted?0:sound.mic.percent),1,ink);
            Line(soundErrorText==""?"Sound and display controls":soundErrorText,2,muted,21);
        }
        var current=mix?sound.apps.ElementAtOrDefault(IndexFor(c,sound.apps.Count)):sound.master;
        var actions=new List<object>{mix?"Mix":"Adjust",(Action)(()=>SoundPanel(c))};
        if(current!=null)actions.AddRange(new object[]{current.muted?"Unmute":"Mute",(Action)(()=>ReadSound(mix?current.id:"out:"+current.id,null,!current.muted))});
        if(mix && sound.apps.Count>1)actions.AddRange(new object[]{"Next",(Action)(()=>Advance(c,sound.apps.Count))});
        if(!mix)actions.AddRange(new object[]{"Display",(Action)BrightnessPanel});
        Controls(actions.ToArray());
    }
    void VolumeRow(StackPanel panel,Sound.Level x,string prefix){
        var caption=Note(x.name+"  ·  "+x.Display);panel.Children.Add(caption);
        var bar=new DockPanel();
        var slider=new Slider{Value=x.percent,Minimum=0,Maximum=100,TickFrequency=1,IsSnapToTickEnabled=true,
            AutoToolTipPlacement=System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft,VerticalAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(slider,x.name+" volume");
        slider.ValueChanged+=(s,e)=>caption.Text=x.name+"  ·  "+(int)slider.Value+"%"+(x.muted?"  ·  Muted":"");
        string key=prefix+x.id;
        var mute=PanelButton(x.muted?"Unmute":"Mute",()=>ReadSound(key,null,!x.muted));
        DockPanel.SetDock(mute,Dock.Right);bar.Children.Add(mute);
        int last=x.percent;
        Action commit=()=>{
            if(last==(int)slider.Value)return;
            last=(int)slider.Value;
            ReadSound(key,last);
        };
        slider.AddHandler(UIElement.MouseLeftButtonUpEvent,new System.Windows.Input.MouseButtonEventHandler((s,e)=>commit()),true);
        slider.KeyUp+=(s,e)=>commit();
        bar.Children.Add(slider);panel.Children.Add(bar);
    }
    void SoundPanel(Card c){
        StackPanel panel;var w=ToolWindow(c,out panel);
        bool mix=c==Card.Mixer;
        var rows=new StackPanel();panel.Children.Add(rows);
        refreshSoundPanel=()=>{
            if(rows.IsMouseCaptureWithin || rows.IsKeyboardFocusWithin && System.Windows.Input.Keyboard.FocusedElement is Slider)return;
            rows.Children.Clear();
            if(soundErrorText!="")rows.Children.Add(Note(soundErrorText));
            if(mix){
                rows.Children.Add(Note(sound.master==null?"No output device":sound.master.name+" · Release a slider to apply."));
                if(sound.apps.Count==0)rows.Children.Add(Note("No active sessions on this output."));
                foreach(var app in sound.apps)VolumeRow(rows,app,"");
            }else{
                if(sound.master!=null)VolumeRow(rows,sound.master,"out:");
                if(sound.mic!=null)VolumeRow(rows,sound.mic,"in:");
                rows.Children.Add(Note("Default playback device · calls keep their own setting"));
                foreach(var dest in sound.outputs){
                    var item=dest;
                    var b=PanelButton(item.name,()=>ReadSound(null,null,false,item.id));
                    b.IsEnabled=sound.master==null||item.id!=sound.master.id;
                    b.Margin=new Thickness(0,0,0,5);rows.Children.Add(b);
                }
            }
        };
        refreshSoundPanel();
        ToolActions(panel,"Refresh",(Action)(()=>{soundDue=DateTime.MinValue;ReadSound();}),"Windows sound",(Action)(()=>Launch("ms-settings:sound")));
        w.Closed+=(s,e)=>refreshSoundPanel=null;
        w.ShowDialog();
    }

    // External DDC/CI monitors and built-in WMI panels are queried only on demand.
    sealed class DisplayLevel {
        public string name,id;
        public int percent;
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct Physical {
            public IntPtr handle;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string label;
        }
        [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(System.Drawing.Point pt,int flags);
        [DllImport("dxva2.dll")]static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr m,out uint count);
        [DllImport("dxva2.dll")]static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr m,uint count,[Out]Physical[] items);
        [DllImport("dxva2.dll")]static extern bool DestroyPhysicalMonitors(uint count,Physical[] items);
        [DllImport("dxva2.dll")]static extern bool GetMonitorBrightness(IntPtr m,out uint min,out uint current,out uint max);
        [DllImport("dxva2.dll")]static extern bool SetMonitorBrightness(IntPtr m,uint value);
        public static List<DisplayLevel> Levels(string setId=null,int value=0){
            var result=new List<DisplayLevel>();
            try{
                using(var query=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM "+(setId!=null?"WmiMonitorBrightnessMethods":"WmiMonitorBrightness")+" WHERE Active=True"))
                using(var items=query.Get()){
                    foreach(ManagementObject o in items)using(o){
                        string key=(string)o["InstanceName"];
                        if(setId==null)result.Add(new DisplayLevel{name="Built-in display",id=key,percent=Convert.ToInt32(o["CurrentBrightness"])});
                        else if(setId==key){
                            var status=o.InvokeMethod("WmiSetBrightness",new object[]{(uint)1,(byte)value});
                            if(Convert.ToUInt32(status)==0)return result;
                        }
                    }
                }
            }catch(Exception){}
            foreach(var screen in System.Windows.Forms.Screen.AllScreens){
                var monitor=MonitorFromPoint(screen.Bounds.Location,0);
                uint count;if(!GetNumberOfPhysicalMonitorsFromHMONITOR(monitor,out count)||count==0)continue;
                var items=new Physical[count];if(!GetPhysicalMonitorsFromHMONITOR(monitor,count,items))continue;
                try{
                    for(int i=0;i<count;i++){
                        var device=items[i];uint min,current,max;
                        string key=screen.DeviceName+"-"+i+"-"+device.label;
                        if(setId!=null&&key!=setId)continue;
                        if(!GetMonitorBrightness(device.handle,out min,out current,out max)||max<=min)continue;
                        if(setId==null)result.Add(new DisplayLevel{name=screen.DeviceName.Replace(@"\\.\DISPLAY","Display ")+" · "+device.label,
                            id=key,percent=(int)Math.Round((current-min)*100.0/(max-min))});
                        else if(SetMonitorBrightness(device.handle,min+(uint)Math.Round((max-min)*value/100.0)))return result;
                    }
                }finally{DestroyPhysicalMonitors(count,items);}
            }
            if(setId!=null)throw new InvalidOperationException();
            return result;
        }
    }
    void BrightnessPanel(){
        StackPanel panel;var w=ToolWindow(Card.QuickControls,out panel);
        var status=Note("Checking brightness support…");panel.Children.Add(status);
        ToolActions(panel,"Windows display settings",(Action)(()=>Launch("ms-settings:display")));
        w.Loaded+=async(s,e)=>{
            try{
                var levels=await Task.Run(()=>DisplayLevel.Levels());
                status.Text=levels.Count==0?"No brightness controls found. Check your monitor’s DDC/CI setting.":"Brightness · adjust a slider and select Apply.";
                foreach(var d in levels){
                    var item=d;
                    var caption=Note(item.name+"  ·  "+item.percent+"%");panel.Children.Add(caption);
                    var slider=new Slider{Minimum=0,Maximum=100,Value=item.percent,TickFrequency=1,IsSnapToTickEnabled=true};
                    AutomationProperties.SetName(slider,item.name+" brightness");
                    slider.ValueChanged+=(a,b)=>caption.Text=item.name+"  ·  "+slider.Value+"%";
                    panel.Children.Add(slider);
                    var apply=PanelButton("Apply",null);
                    apply.Click+=async(a,b)=>{
                        int value=(int)slider.Value;apply.IsEnabled=false;
                        try{await Task.Run(()=>DisplayLevel.Levels(item.id,value));status.Text="Brightness applied.";}
                        catch(Exception){status.Text="Could not change brightness. Check monitor support.";}
                        finally{apply.IsEnabled=true;}
                    };
                    panel.Children.Add(apply);
                }
            }catch(Exception){status.Text="Brightness unavailable on this PC.";}
        };
        w.ShowDialog();
    }
}
