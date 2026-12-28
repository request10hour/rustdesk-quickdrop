using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.IO;

class IconMaker {
    public static void Main(){
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        var images=new List<byte[]>();
        foreach(int size in sizes){
            using(Bitmap b=new Bitmap(size,size,PixelFormat.Format32bppArgb))
            using(Graphics g=Graphics.FromImage(b)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.ScaleTransform(size/64f,size/64f);
                GraphicsPath shape=new GraphicsPath();
                shape.AddArc(2,2,28,28,180,90);shape.AddArc(34,2,28,28,270,90);
                shape.AddArc(34,34,28,28,0,90);shape.AddArc(2,34,28,28,90,90);shape.CloseFigure();
                using(var paint=new LinearGradientBrush(new Point(8,0),new Point(50,65),Color.FromArgb(2,161,255),Color.FromArgb(0,94,255)))
                    g.FillPath(paint,shape);
                using(var p=new Pen(Color.White,5.5f)){
                    p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
                    g.DrawLine(p,32,14,32,38);
                    g.DrawLines(p,new Point[]{new Point(21,29),new Point(32,40),new Point(43,29)});
                    p.Width=4.6f;
                    using(var tray=new GraphicsPath()){
                        tray.AddLine(15,42,15,46);tray.AddArc(15,41,10,10,180,-90);
                        tray.AddLine(20,51,44,51);tray.AddArc(39,41,10,10,90,-90);
                        tray.AddLine(49,46,49,42);g.DrawPath(p,tray);
                    }
                }
                using(var ms=new MemoryStream()){b.Save(ms,ImageFormat.Png);images.Add(ms.ToArray());}
            }
        }
        using(var w=new BinaryWriter(File.Create("QuickDrop.ico"))){
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++){
                w.Write((byte)sizes[i]);w.Write((byte)sizes[i]);w.Write((short)0);w.Write((short)1);w.Write((short)32);
                w.Write(images[i].Length);w.Write(offset);offset+=images[i].Length;
            }
            foreach(var arr in images)w.Write(arr);
        }
    }
}
