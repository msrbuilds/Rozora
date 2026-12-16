using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class IconBuilder {
    static byte[] Render(int size,bool logo=false){
        int width=logo?900:size;
        var visual=new DrawingVisual();
        using(var ctx=visual.RenderOpen()){
            ctx.DrawImage(RozoraBrand.Artwork(size<=32?"tray.svg":"rozora.svg"),new Rect(0,0,size,size));
            if(logo) ctx.DrawImage(RozoraBrand.Artwork("wordmark.svg"),new Rect(238,26,657,144));
        }
        var bitmap=new RenderTargetBitmap(width,size,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using(var output=new MemoryStream()){
            encoder.Save(output); return output.ToArray();
        }
    }
    [STAThread] static void Main(){
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        using(var file=new BinaryWriter(File.Create("brand/Rozora.ico"))){
            file.Write((short)0); file.Write((short)1); file.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            var images=new byte[sizes.Length][];
            for(int i=0;i<sizes.Length;i++){
                int s=sizes[i]; images[i]=Render(s);
                file.Write((byte)s); file.Write((byte)s); file.Write((short)0);
                file.Write((short)1); file.Write((short)32);
                file.Write(images[i].Length); file.Write(offset); offset+=images[i].Length;
            }
            foreach(var png in images) file.Write(png);
        }
        File.WriteAllBytes("brand/Rozora.png",Render(512));
        File.WriteAllBytes("brand/Logo.png",Render(200,true));
        File.WriteAllBytes("brand/Tray16.png",Render(16));
    }
}
