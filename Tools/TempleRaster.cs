using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Sky;

// CPU fallback for the standalone Windows preview. The same 3D triangles as Unity
// are depth-tested and shaded in a reusable framebuffer. Only the distant sky is a bitmap.
sealed class TempleRaster : IDisposable
{
    readonly Temple scene=new Temple();
    readonly Bitmap skies;
    readonly Stream source;
    Bitmap screen;
    GCHandle pin;
    float[] depth;
    int[] sky,pixels;
    readonly int[][] strips=new int[2][];
    int span,margin;
    int width,height,world=-1;
    float zoom;

    public TempleRaster()
    {
        source=typeof(TempleRaster).Assembly.GetManifestResourceStream("TempleSkies");
        skies=new Bitmap(source);
    }

    void Resize(float scale)
    {
        Release();
        zoom=scale;
        width=(int)(540*scale);
        height=(int)(960*scale);
        pixels=new int[width*height];
        depth=new float[pixels.Length];
        sky=new int[width*(height+height/4)];
        span=(int)Math.Round(Temple.PillarSpan*scale);
        margin=(int)Math.Ceiling(88*scale);
        strips[0]=strips[1]=null;
        world=-1;
        pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
        screen=new Bitmap(width,height,width*4,PixelFormat.Format32bppPArgb,pin.AddrOfPinnedObject());
    }

    void Backdrop(int index)
    {
        world=index;
        using(var buffer=new Bitmap(width,height+height/4,PixelFormat.Format32bppPArgb))
        {
            using(var g=Graphics.FromImage(buffer))
            {
                g.DrawImage(skies,new Rectangle(0,0,width,buffer.Height),
                    Temple.SkyX(index),Temple.SkyY(index),Temple.SkyWidth,Temple.SkyHeight,GraphicsUnit.Pixel);
            }
            var data=buffer.LockBits(new Rectangle(0,0,width,buffer.Height),ImageLockMode.ReadOnly,buffer.PixelFormat);
            try { Marshal.Copy(data.Scan0,sky,0,sky.Length); }
            finally { buffer.UnlockBits(data); }
        }
    }

    // With a fixed projection the columns repeat exactly. Cache one full turn
    // of each side, keeping only the narrow edge strips, not a second screen.
    void BakeEdges(int layer)
    {
        scene.Columns(layer==1,0);
        Array.Clear(pixels,0,pixels.Length);
        DrawTriangles();
        int[] strip=strips[layer]=new int[2*margin*span];
        for(int j=0;j<span;j++)
        {
            Array.Copy(pixels,j*width,strip,j*2*margin,margin);
            Array.Copy(pixels,(j+1)*width-margin,strip,(j*2+1)*margin,margin);
        }
    }

    void DrawEdges(int[] strip)
    {
        int shift=(int)Math.Round(scene.Camera*Temple.PillarSpeed*zoom)%span;
        for(int j=0;j<height;j++)
        {
            int at=(j+span-shift)%span*2*margin;
            int left=j*width,right=(j+1)*width-margin;
            for(int i=0;i<margin;i++)
            {
                int a=strip[at+i], b=strip[at+margin+i];
                if(a!=0) pixels[left+i]=a;
                if(b!=0) pixels[right+i]=b;
            }
        }
    }

    public void Draw(Game game,Graphics graphics,float scale)
    {
        if(zoom!=scale) Resize(scale);
        if(world!=game.World) Backdrop(game.World);
        int layer=game.Page==Page.Home || game.Page==Page.Map?0:1;
        if(strips[layer]==null) BakeEdges(layer);
        scene.Build(game,false);
        int offset=(int)Math.Round((height/4)*(1-scene.Scroll));
        Array.Copy(sky,offset*width,pixels,0,pixels.Length);
        DrawEdges(strips[layer]);
        DrawTriangles();
        graphics.DrawImageUnscaled(screen,0,0);
    }

    void DrawTriangles()
    {
        Array.Clear(depth,0,depth.Length);
        Point3[] points=scene.Vertices;
        ushort[] ids=scene.Indices;
        for(int i=0;i<scene.IndexCount;i+=3)
            Triangle(points[ids[i]],points[ids[i+1]],points[ids[i+2]]);
    }

    // Sort by screen Y and walk horizontal spans between the long and short edges.
    void Triangle(Point3 a,Point3 b,Point3 c)
    {
        Point3 temp;
        if(a.Y>b.Y) { temp=a; a=b; b=temp; }
        if(a.Y>c.Y) { temp=a; a=c; c=temp; }
        if(b.Y>c.Y) { temp=b; b=c; c=temp; }
        if(c.Y<0 || a.Y>=960 || (a.X<0 && b.X<0 && c.X<0) || (a.X>=540 && b.X>=540 && c.X>=540)) return;
        float ax=a.X*zoom,ay=a.Y*zoom,bx=b.X*zoom,by=b.Y*zoom,cx=c.X*zoom,cy=c.Y*zoom;
        int start=Math.Max(0,(int)Math.Ceiling(ay-0.5f)),stop=Math.Min(height,(int)Math.Ceiling(cy-0.5f));
        if(start>=stop) return;
        float den=(bx-ax)*(cy-ay)-(cx-ax)*(by-ay);
        if(Math.Abs(den)<0.0001f) return;
        float ux=(cy-ay)/den,vx=(ay-by)/den,uy=(ax-cx)/den,vy=(bx-ax)/den;
        float ra=a.Rgb>>16,ga=(a.Rgb>>8)&255,ba=a.Rgb&255;
        float rb=(b.Rgb>>16)-ra,gb=((b.Rgb>>8)&255)-ga,bb=(b.Rgb&255)-ba;
        float rc=(c.Rgb>>16)-ra,gc=((c.Rgb>>8)&255)-ga,bc=(c.Rgb&255)-ba;
        float zb=b.Z-a.Z,zc=c.Z-a.Z;
        float dz=ux*zb+vx*zc,dr=ux*rb+vx*rc,dg=ux*gb+vx*gc,db=ux*bb+vx*bc;
        float ac=(cx-ax)/(cy-ay),ab=by>ay?(bx-ax)/(by-ay):0,bcSlope=cy>by?(cx-bx)/(cy-by):0;
        for(int row=start;row<stop;row++)
        {
            float y=row+0.5f;
            float l=ax+(y-ay)*ac,r=y<by?ax+(y-ay)*ab:bx+(y-by)*bcSlope;
            int left=Math.Max(0,(int)Math.Ceiling(Math.Min(l,r)-0.5f));
            int right=Math.Min(width,(int)Math.Ceiling(Math.Max(l,r)-0.5f));
            if(right<=left) continue;
            float u=ux*(left+0.5f-ax)+uy*(y-ay),v=vx*(left+0.5f-ax)+vy*(y-ay);
            float z=a.Z+1000+zb*u+zc*v;
            float red=ra+0.5f+rb*u+rc*v,green=ga+0.5f+gb*u+gc*v,blue=ba+0.5f+bb*u+bc*v;
            int end=row*width+right;
            for(int i=row*width+left;i<end;i++)
            {
                if(z>=depth[i])
                {
                    pixels[i]=unchecked((int)0xFF000000)|((int)red<<16)|((int)green<<8)|(int)blue;
                    depth[i]=z;
                }
                z+=dz; red+=dr; green+=dg; blue+=db;
            }
        }
    }

    void Release()
    {
        if(screen!=null) screen.Dispose();
        if(pin.IsAllocated) pin.Free();
    }

    public void Dispose()
    {
        Release();
        skies.Dispose();
        source.Dispose();
    }
}
