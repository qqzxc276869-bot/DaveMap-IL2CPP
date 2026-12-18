// SPDX-License-Identifier: MIT
// Original instrument glyphs for the DaveMap community port.
// Build on Windows with the .NET Framework C# compiler:
// csc /nologo /r:System.Drawing.dll DrawHud.cs
// Run DrawHud.exe [output-directory] to write ten transparent RGBA PNGs.
// No fonts, reference images or game files are required.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class DrawHud
{
    const int Ink=0x061629, Navy=0x102D48, Steel=0x276283, Aqua=0x45E4F3,
        Ice=0xA2FBFF, White=0xF1FFFF, Amber=0xFFBA33, Lemon=0xFFF3A4;
    static string destination;
    static Graphics g;

    static Color Rgb(int rgb) { return Color.FromArgb(unchecked((int)0xff000000) | rgb); }
    static PointF[] Chain(float[] coords) {
        PointF[] points = new PointF[coords.Length/2];
        for (int i=0; i<points.Length; i++) points[i]=new PointF(coords[2*i],coords[2*i+1]);
        return points;
    }
    static void P(int color,params float[] points) {
        using (var brush=new SolidBrush(Rgb(color))) g.FillPolygon(brush,Chain(points));
    }
    static void L(int color,float width,params float[] points) {
        using(var pen=new Pen(Rgb(color),width)) {
            pen.LineJoin=LineJoin.Round;
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawLines(pen,Chain(points));
        }
    }
    static void Box(int color,float x,float y,float w,float h) {
        using(var brush=new SolidBrush(Rgb(color))) g.FillRectangle(brush,x,y,w,h);
    }
    static void Dot(int color,float x,float y,float radius) {
        using(var brush=new SolidBrush(Rgb(color))) g.FillEllipse(brush,x-radius,y-radius,2*radius,2*radius);
    }
    static void Arc(int color,float x,float y,float r,float width,float start,float sweep) {
        using(var pen=new Pen(Rgb(color),width)) g.DrawArc(pen,x-r,y-r,2*r,2*r,start,sweep);
    }
    static void Oct(int color,float left,float top,float right,float bottom,float cut) {
        P(color,left+cut,top,right-cut,top,right,top+cut,right,bottom-cut,
          right-cut,bottom,left+cut,bottom,left,bottom-cut,left,top+cut);
    }
    static void Draw(string name,int width,int height,int scale,Action action) {
        using(var bmp=new Bitmap(width*scale,height*scale,PixelFormat.Format32bppArgb)) {
            using (g=Graphics.FromImage(bmp)) {
                g.Clear(Color.Transparent);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.ScaleTransform(scale,scale);
                action();
            }
            bmp.Save(Path.Combine(destination,name+".png"),ImageFormat.Png);
        }
    }
    static void Icon(string name,Action action) { Draw("MapIcons."+name,24,24,4,action); }

    static void Player() {
        Dot(Ink,12,12,11.5f);
        Dot(Navy,12,12,9);
        Arc(Amber,12,12,9.6f,2.2f,-72,144);
        Arc(Amber,12,12,9.6f,2.2f,108,144);
        P(Ink,12,.5f,20.5f,20.5f,12,17,3.5f,20.5f);
        P(White,12,2,18.3f,18.2f,12,15.5f,5.7f,18.2f);
        P(Aqua,12,7,16,16,12,14);
        Dot(White,12,21.1f,1.4f);
    }
    static void Escape() {
        // Ascent arrow with surface ripples.
        P(Ink,12,.3f,23,9,23,13,18,13,18,15,22,15,22,20,17,23,12,21,7,23,2,20,2,15,6,15,6,13,1,13,1,9);
        P(0x42F19B,12,2.3f,21,10.5f,16,10.5f,16,16,8,16,8,10.5f,3,10.5f);
        P(White,12,2.3f,21,10.5f,16.5f,10.5f,12,6.7f,7.5f,10.5f,3,10.5f);
        Box(0x18BB7F,12,10,4,6);
        L(Ice,2.3f,3.8f,18,7.4f,19.6f,12,18,16.6f,19.6f,20.2f,18);
    }
    static void Entrance() {
        // Sonar gate and inward heading.
        P(Ink,.6f,5,11,5,14,1,19,1,23.4f,6,23.4f,18,19,23,14,23,11,19,.6f,19);
        P(Navy,2,7,13,7,13,17,2,17);
        P(Aqua,10,7,15,2.6f,18.5f,2.6f,22,6,22,18,18.5f,21.4f,15,21.4f,10,17,
          15,17,17,18.6f,19,16.5f,19,7.5f,17,5.4f,15,7);
        P(White,2,10,9,10,9,6.4f,16,12,9,17.6f,9,14,2,14);
        Box(0x198DC4,19,9,3,6);
        Box(Ice,19,9,1,6);
    }
    static void CatchNet() {
        // Mesh hoop and offset handle.
        L(Ink,6,10.5f,13.5f,3.6f,20.4f);
        L(Amber,2.9f,10.5f,13.5f,3.6f,20.4f);
        Dot(Ink,14,10,9.5f);
        Dot(0x72F2BD,14,10,8.1f);
        Dot(Navy,14,10,5.8f);
        L(0x64D9BA,1.65f,9.4f,8.6f,15.4f,14.6f);
        L(0x64D9BA,1.65f,12.6f,5.4f,18.6f,11.4f);
        L(0x64D9BA,1.65f,9.4f,11.4f,15.4f,5.4f);
        L(0x64D9BA,1.65f,12.6f,14.6f,18.6f,8.6f);
        Arc(White,14,10,6.9f,2.25f,183,111);
    }
    static void Chest() {
        Oct(Ink,.5f,2.7f,23.5f,21.6f,3);
        P(Amber,2,10,2,6.9f,4.7f,4.2f,19.3f,4.2f,22,6.9f,22,10);
        P(Lemon,2,7.2f,5,4.2f,19,4.2f,22,7.2f);
        P(0xEF7629,2,12,22,12,22,17.6f,19.5f,20,4.5f,20,2,17.6f);
        P(Amber,2,12,22,12,22,16,20.5f,17.5f,3.5f,17.5f,2,16);
        Box(Navy,5,6.5f,2,12.1f);
        Box(Navy,17,6.5f,2,12.1f);
        Oct(Ink,8.4f,8,15.6f,16,1);
        Box(White,10.25f,9.5f,3.5f,4.5f);
    }
    static void Weapon() {
        // Diagonal spear with a broad guard and two barbs.
        Oct(Ink,1,1,23,23,5);
        Oct(0xF06940,2.6f,2.6f,21.4f,21.4f,4);
        Oct(0x672337,4.5f,4.5f,19.5f,19.5f,3);
        L(Ink,5.3f,5.4f,18.6f,15,9);
        L(Amber,2.6f,5.4f,18.6f,15,9);
        L(White,2.25f,6.2f,12,12,17.8f);
        P(Ink,6.8f,7.6f,21.6f,2.4f,16.4f,17.2f,13.2f,10.8f);
        P(White,8.1f,8.5f,20.2f,3.8f,15.5f,15.9f,14.1f,9.9f);
        P(Lemon,14.1f,9.9f,20.2f,3.8f,15.5f,15.9f);
    }
    static void Oxygen() {
        // Oxygen cylinder and bubbles.
        Oct(Ink,5.4f,.4f,13.6f,7,1.6f);
        Box(Ice,7,2,5,2.5f);
        Oct(Ink,2,4,17,23.5f,3.5f);
        Oct(0x198CE6,3.5f,5.5f,15.5f,22,2.5f);
        Oct(Aqua,3.5f,5.5f,13.5f,19,2.5f);
        P(White,4,8,6,5.5f,13,5.5f,15,8);
        Box(Ink,5.1f,12.1f,8.8f,2.8f);
        Box(Ink,8.1f,9.1f,2.8f,8.8f);
        Dot(Ink,19.5f,5,3.55f);
        Dot(Ice,19.5f,5,2.25f);
        Dot(Ink,20.2f,12.2f,2.65f);
        Dot(Aqua,20.2f,12.2f,1.45f);
    }
    static void Seasoning() {
        // A kitchen shaker with a faceted glass body.
        Oct(Ink,4.4f,.8f,19.6f,9.8f,2.2f);
        Oct(0xFD77A7,6,2.3f,18,6.8f,1.3f);
        Box(0xFFCCDD,7,2.3f,10,1.7f);
        Box(Ink,8.5f,4,2,2.8f);
        Box(Ink,13.5f,4,2,2.8f);
        Oct(Ink,2.6f,7.5f,21.4f,23.2f,3);
        Oct(0xC22562,4.4f,9,19.6f,21.4f,2);
        P(0xFF5481,4.4f,11,6.4f,9,17.6f,9,19.6f,11,19.6f,15.6f,4.4f,19);
        P(White,12,9.5f,13.8f,13.2f,18,15,13.8f,16.8f,12,20.5f,10.2f,16.8f,6,15,10.2f,13.2f);
    }

    // Unity uses a 48 px nine-slice border, 0.75 UI units per pixel for
    // the main map and 0.375 for the sidebar. Keep the stretch lanes flat.
    static void Frame() {
        const int n=176;
        using(var shell=new GraphicsPath(FillMode.Alternate)) {
            shell.AddPolygon(Chain(new float[]{17,0,n-17,0,n,17,n,n-17,n-17,n,17,n,0,n-17,0,17}));
            shell.AddRectangle(new Rectangle(19,19,n-38,n-38));
            using(var brush=new SolidBrush(Rgb(Ink))) g.FillPath(brush,shell);
        }
        for(int i=0; i<4; ++i) {
            GraphicsState state=g.Save();
            g.TranslateTransform(n/2,n/2); g.RotateTransform(90*i); g.TranslateTransform(-n/2,-n/2);
            Box(Steel,18,2,n-36,14);
            Box(Aqua,18,2,n-36,2);
            Box(Navy,18,6,n-36,7);
            Box(0x398C9C,18,13,n-36,2);
            Box(0x89F8F5,18,16,n-36,1);
            g.Restore(state);
        }
        for(int i=0; i<4; ++i) {
            GraphicsState state=g.Save();
            g.TranslateTransform(n/2,n/2); g.RotateTransform(90*i); g.TranslateTransform(-n/2,-n/2);
            P(Ink,1,17,17,1,44,1,32,15,20,15,15,20,15,32,1,44);
            P(0x1A6F85,2,18,18,2,42,2,31,13,19,13,13,19,13,31,2,42);
            P(Aqua,2,18,18,2,42,2,39,5,19,5,5,19,5,39,2,42);
            P(Ice,2,18,18,2,22,2,2,22);
            P(Navy,21,7,36,7,31,12,21,12);
            P(Navy,7,21,12,21,12,31,7,36);
            Box(Amber,22,8,7,3);
            Box(Amber,8,22,3,7);
            Dot(Ink,13.5f,13.5f,5);
            Dot(Ice,13.5f,13.5f,3.3f);
            L(Steel,1.8f,12.2f,14.8f,14.8f,12.2f);
            g.Restore(state);
        }
    }
    static void Heading() {
        // Top-centre heading index; the point faces into the map.
        P(Ink,0,0,84,0,84,9,72,19,54,19,42,27,30,19,12,19,0,9);
        P(Steel,3,2,81,2,81,8,71,17,53,17,42,24,31,17,13,17,3,8);
        P(Navy,4,3,80,3,80,7,71,14,53,14,42,21,31,14,13,14,4,7);
        Box(Aqua,4,2,76,2);
        for (int i=0;i<2;i++) {
            GraphicsState state=g.Save();
            if(i==1){ g.TranslateTransform(84,0); g.ScaleTransform(-1,1); }
            for(int c=0;c<3;c++) {
                int x=9+7*c;
                P(c==2 ? Lemon : Amber,x,6,x+5,6,x+10,12,x+5,12);
            }
            g.Restore(state);
        }
        P(Aqua,33,6,51,6,42,18);
        P(White,33,6,42,6,42,18);
    }

    public static void Main(string[] args) {
        destination=Path.GetFullPath(args.Length==0 ? "png" : args[0]);
        Directory.CreateDirectory(destination);
        Icon("player",Player);
        Icon("escape",Escape);
        Icon("regionentrance",Entrance);
        Icon("catchnet",CatchNet);
        Icon("chest",Chest);
        Icon("weapon",Weapon);
        Icon("oxygen",Oxygen);
        Icon("seasoning",Seasoning);
        Draw("MapFrame.frame",176,176,1,Frame);
        Draw("MapFrame.warning",84,27,1,Heading);
    }
}
