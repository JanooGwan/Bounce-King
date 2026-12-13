using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Sky;

// CPU fallback for the standalone Windows preview. The same 3D triangles as Unity
// are depth-tested and shaded in a reusable framebuffer. Materials and UVs match TempleStone.
sealed class TempleRaster : IDisposable
{
    readonly Temple scene=new Temple();
    readonly int[] relics=new int[1024*1024];
    Bitmap screen;
    GCHandle pin;
    float[] depth;
    int[] sky,pixels;
    int travel;
    int width,height,world=-1;
    float zoom;

    public TempleRaster()
    {
        using(var stream=typeof(TempleRaster).Assembly.GetManifestResourceStream("Relics"))
        using(var atlas=new Bitmap(stream))
        {
            var data=atlas.LockBits(new Rectangle(0,0,1024,1024),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try { Marshal.Copy(data.Scan0,relics,0,relics.Length); }
            finally { atlas.UnlockBits(data); }
        }
    }

    void Resize(float scale)
    {
        Release();
        zoom=scale;
        width=(int)(540*scale);
        height=(int)(960*scale);
        pixels=new int[width*height];
        depth=new float[pixels.Length];
        travel=(int)Math.Round(height*Temple.SkyTravel/(double)Temple.SkyHeight);
        sky=new int[width*(height+travel)];
        world=-1;
        pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
        screen=new Bitmap(width,height,width*4,PixelFormat.Format32bppPArgb,pin.AddrOfPinnedObject());
    }

    void Backdrop(int index)
    {
        world=index;
        using(var stream=typeof(TempleRaster).Assembly.GetManifestResourceStream(index<3?"TempleSkies":"TempleDusk"))
        using(var skies=new Bitmap(stream))
        using(var buffer=new Bitmap(width,height+travel,PixelFormat.Format32bppPArgb))
        {
            using(var g=Graphics.FromImage(buffer))
            {
                g.DrawImage(skies,new Rectangle(0,0,width,buffer.Height),
                    Temple.SkyX(index),(int)Temple.SkyY(1),Temple.SkyWidth,Temple.SkyHeight+Temple.SkyTravel,GraphicsUnit.Pixel);
            }
            var data=buffer.LockBits(new Rectangle(0,0,width,buffer.Height),ImageLockMode.ReadOnly,buffer.PixelFormat);
            try { Marshal.Copy(data.Scan0,sky,0,sky.Length); }
            finally { buffer.UnlockBits(data); }
        }
    }

    public void Draw(Game game,Graphics graphics,float scale)
    {
        if(zoom!=scale) Resize(scale);
        if(world!=game.World) Backdrop(game.World);
        scene.Build(game);
        int offset=(int)Math.Round(travel*(1-scene.Scroll));
        Array.Copy(sky,offset*width,pixels,0,pixels.Length);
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
        float ub=(b.U-a.U)*1024,uc=(c.U-a.U)*1024,vb=(b.V-a.V)*1024,vc=(c.V-a.V)*1024;
        float du=ux*ub+vx*uc,dv=ux*vb+vx*vc;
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
            float tx=a.U*1024+ub*u+uc*v,ty=a.V*1024+vb*u+vc*v;
            int end=row*width+right;
            for(int i=row*width+left;i<end;i++)
            {
                if(z>=depth[i])
                {
                    int tex=relics[((int)ty<<10)+(int)tx];
                    int cr=(int)red*(tex>>16&255)/255,cg=(int)green*(tex>>8&255)/255,cb=(int)blue*(tex&255)/255;
                    pixels[i]=unchecked((int)0xFF000000)|(cr<<16)|(cg<<8)|cb;
                    depth[i]=z;
                }
                tx+=du; ty+=dv; z+=dz; red+=dr; green+=dg; blue+=db;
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
    }
}
