using System;
using System.IO;
using System.Media;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Threading;

partial class Clock {
    static readonly string[] sounds={"Rain","Ocean","Fireplace","Café","White noise"};
    SoundPlayer ambient;
    int soundIndex;
    string soundError="";
    static MemoryStream Landscape(int kind){
        const int hz=22050,count=hz*12;
        var stream=new MemoryStream();
        var w=new BinaryWriter(stream);
        w.Write("RIFF".ToCharArray());w.Write(36+count*2);w.Write("WAVEfmt ".ToCharArray());
        w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(hz);w.Write(hz*2);
        w.Write((short)2);w.Write((short)16);w.Write("data".ToCharArray());w.Write(count*2);
        var random=new Random(70+kind);
        double low=0,mid=0,drop=0,pitch=0;
        for(int i=0;i<count;i++){
            double t=i/(double)hz,noise=random.NextDouble()*2-1;
            low=low*.985+.015*noise;mid=mid*.76+.24*noise;
            if(random.NextDouble()<(kind==0?.001:.00018)){drop=1;pitch=random.Next(650,1850);}
            drop*=kind==2?.993:.998;
            double sample=noise*.23;
            if(kind==0)sample=.5*mid+.08*drop*Math.Sin(6.283*t*pitch);
            if(kind==1)sample=(low*2+mid*.22)*(.72+.36*Math.Sin(t*Math.PI/3));
            if(kind==2)sample=low*1.4+noise*drop*.67;
            if(kind==3){
                sample=low*.9+mid*.18+drop*.12*Math.Sin(t*6.283*2200);
                for(int j=0;j<5;j++)sample+=.036*Math.Sin(6.283*(125+j*37)*t+8*Math.Sin(t*(8+j)))*Math.Sin(t*(5+j));
            }
            w.Write((short)(Math.Max(-1,Math.Min(1,sample))*9500*Math.Min(1,Math.Min(i,count-1-i)/500.0)));
        }
        stream.Position=0;return stream;
    }
    void StopAmbient(){
        if(ambient==null)return;
        ambient.Stop();ambient.Stream.Dispose();ambient.Dispose();ambient=null;
    }
    void ToggleAmbient(){
        soundError="";
        if(ambient!=null)StopAmbient();
        else try{ambient=new SoundPlayer(Landscape(soundIndex));ambient.PlayLooping();}
        catch(Exception){StopAmbient();soundError="Audio output unavailable";}
        UpdateCard(Card.Ambient);
    }
    Loopback loop;
    DispatcherTimer visualTimer;
    Border[] bars;
    string audioState="Ready for system playback";
    void StopSpectrum(){
        if(visualTimer!=null){visualTimer.Stop();visualTimer=null;}
        if(loop!=null){loop.Dispose();loop=null;}
        audioState="Ready for system playback";
    }
    void ToggleSpectrum(){
        if(loop!=null)StopSpectrum();
        else try{
            loop=new Loopback();loop.Open();
            audioState="Windows playback  ·  local only";
            visualTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(55)};
            visualTimer.Tick+=(s,e)=>{
                if(!VisibleBoard || !Enabled("Spectrum") || opt.layout!=3){StopSpectrum();return;}
                try{
                    var values=loop.Bands();
                    for(int i=0;i<bars.Length;i++){
                        double h=Math.Max(5,Math.Max(values[i]*124,bars[i].Height*.76));
                        bars[i].Height=h;Canvas.SetTop(bars[i],222-h);
                    }
                }catch(Exception){StopSpectrum();audioState="Output changed. Start again.";UpdateCard(Card.Spectrum);}
            };
            visualTimer.Start();
        }catch(Exception){StopSpectrum();audioState="Playback device unavailable";}
        UpdateCard(Card.Spectrum);
    }
    void AudioCard(Card c){
        if(c==Card.Ambient){
            Line(sounds[soundIndex],0,accent,36);
            Line(soundError!=""?soundError:ambient==null?"Synthesized soundscape":"Playing on repeat",1,muted);
            for(int i=0;i<sounds.Length;i++)Box(30+100*i,218,86,9,i==soundIndex?accent:tile,4);
            Controls(ambient==null?"Play":"Stop",(Action)ToggleAmbient,"Next sound",(Action)(()=>{
                bool play=ambient!=null;StopAmbient();soundIndex=(soundIndex+1)%sounds.Length;
                if(play)ToggleAmbient();else UpdateCard(c);
            }));
        }else{
            bars=new Border[32];
            for(int i=0;i<32;i++){
                Box(39+i*15,217,10,5,i<11?accent:i<22?blue:lavender,5);
                bars[i]=(Border)face.Children[face.Children.Count-1];
            }
            Txt(audioState,28,224,500,32,20,muted).Tag=loop==null;
            Controls(loop==null?"Start visualizer":"Stop visualizer",(Action)ToggleSpectrum);
        }
    }
    // WASAPI shared-mode render loopback. Keep only one analysis window in memory.
    sealed class Loopback:IDisposable {
        [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Devices {
            void Enumerate();
            void GetDefaultAudioEndpoint(int flow,int role,out Device device);
        }
        [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Device {
            void Activate(ref Guid iid,int context,IntPtr parameters,[MarshalAs(UnmanagedType.Interface)]out Client client);
        }
        [ComImport,Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Client {
            void Initialize(int mode,int flags,long duration,long period,IntPtr format,IntPtr session);
            void BufferSize();void Latency();void Padding();void Supported();
            void GetMixFormat(out IntPtr format);
            void Period();void Start();void Stop();void Reset();void Event();
            void GetService(ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out Capture capture);
        }
        [ComImport,Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Capture {
            void GetBuffer(out IntPtr ptr,out int frames,out int flags,IntPtr device,IntPtr time);
            void ReleaseBuffer(int frames);
            void GetNextPacketSize(out int frames);
        }
        Devices devices;Device device;Client client;Capture capture;
        const int length=2048;
        int channels,sampleRate,write;
        readonly float[] ring=new float[length];
        float[] buffer=new float[0];
        public void Open(){
            devices=(Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            devices.GetDefaultAudioEndpoint(0,1,out device);
            var id=typeof(Client).GUID;device.Activate(ref id,23,IntPtr.Zero,out client);
            IntPtr fmt;client.GetMixFormat(out fmt);
            try{
                channels=Marshal.ReadInt16(fmt,2);sampleRate=Marshal.ReadInt32(fmt,4);
                int tag=(ushort)Marshal.ReadInt16(fmt);
                if(tag==65534)tag=Marshal.ReadInt32(fmt,24);
                if(tag!=3 || Marshal.ReadInt16(fmt,14)!=32 || channels<1 || sampleRate<8000)throw new NotSupportedException();
                client.Initialize(0,0x20000,2000000,0,fmt,IntPtr.Zero);
            }finally{Marshal.FreeCoTaskMem(fmt);}
            id=typeof(Capture).GUID;client.GetService(ref id,out capture);client.Start();
        }
        public double[] Bands(){
            int frames,flags;IntPtr ptr;
            var bands=new double[32];bool received=false;
            for(int packet=0;packet<64;packet++){
                capture.GetNextPacketSize(out frames);if(frames==0)break;
                capture.GetBuffer(out ptr,out frames,out flags,IntPtr.Zero,IntPtr.Zero);
                try{
                    bool silent=(flags&2)!=0;
                    if(buffer.Length<frames*channels)buffer=new float[frames*channels];
                    if(!silent)Marshal.Copy(ptr,buffer,0,frames*channels);
                    for(int j=0;j<frames;j++){
                        float sum=0;
                        if(!silent)for(int k=0;k<channels;k++)sum+=buffer[j*channels+k];
                        ring[write++%length]=sum/channels;
                    }
                    write%=length;received=true;
                }finally{capture.ReleaseBuffer(frames);}
            }
            if(!received)return bands;
            // Goertzel filters at logarithmically spaced frequencies.
            for(int b=0;b<bands.Length;b++){
                double frequency=50*Math.Pow(Math.Min(16000,sampleRate*.45)/50,b/31.0);
                double coeff=2*Math.Cos(2*Math.PI*frequency/sampleRate),x=0,y=0;
                for(int j=0;j<length;j++){
                    double z=ring[(write+j)%length]+coeff*x-y;y=x;x=z;
                }
                double power=Math.Max(0,x*x+y*y-coeff*x*y);
                bands[b]=Math.Min(1,Math.Log10(1+Math.Sqrt(power)*.6)/2);
            }
            return bands;
        }
        public void Dispose(){
            if(client!=null)try{client.Stop();}catch(COMException){}
            foreach(object o in new object[]{capture,client,device,devices})if(o!=null)Marshal.ReleaseComObject(o);
        }
    }
}
