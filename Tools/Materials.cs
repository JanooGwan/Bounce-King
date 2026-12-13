using System;
using System.Drawing;
using System.Drawing.Imaging;

// Offline material capture. The orthographic camera makes the view vector
// constant, so each sphere normal always sees the same reflection direction.
static class Materials
{
    static int Byte(double x) { return (int)Math.Max(0,Math.Min(255,x)); }
    static double Sq(double x) { return x*x; }

    static Color Crystal(Bitmap sky,int world,bool ready,double x,double y)
    {
        double radius=Math.Sqrt(x*x+y*y);
        if(radius>1) { x/=radius; y/=radius; }
        double z=Math.Sqrt(Math.Max(0,1-x*x-y*y));
        double rx=2*x*z,ry=2*y*z;
        Color env=sky.GetPixel(209+418*world+(int)(199*rx),535+(int)(526*ry));
        double fresnel=Math.Pow(1-z,3);
        double gloss=0.32+0.58*fresnel+0.37*Math.Max(0,-ry);
        double light=Math.Max(0,0.5*z-0.43*x-0.73*y);
        double sun=Math.Max(0,0.855*z-0.255*x-0.451*y);
        double spec=700*Math.Pow(sun,320)+96*Math.Pow(sun,42);
        // Light concentrated by the curved rear face and fine mineral inclusions.
        double caustic=Math.Exp(-8*Sq(radius-0.72)-6*Sq(x-0.25)-8*Sq(y-0.60));
        double grain=Math.Sin(18*x+12*y+4*Math.Sin(8*y)+Math.Sin(41*y+x*13));
        double body=0.21+0.74*light+caustic*(0.84+0.08*grain);
        double edge=200*fresnel+115*Math.Exp(-380*Sq(radius-0.94))*Math.Max(0,x-y);
        double r=env.R*gloss+spec+edge+body*(ready?215:12);
        double g=env.G*gloss+spec+edge*0.90+body*(ready?5:96)+caustic*(ready?41:85);
        double b=env.B*gloss+spec+edge*0.76+body*(ready?10:210)+caustic*20;
        return Color.FromArgb(Byte(r),Byte(g),Byte(b));
    }

    public static void Bake()
    {
        const string root="Assets/Resources/Sky/";
        using(var atlas=new Bitmap(1024,1024))
        {
            for(int sheet=0;sheet<2;sheet++)
            using(var sky=new Bitmap(root+(sheet==0?"TempleSkies":"TempleDusk")+".png"))
            {
                if(sky.Width!=1254 || sky.Height!=1254) throw new Exception("Check panorama dimensions");
                for(int i=0;i<6;i++)
                {
                    int tile=sheet*6+i;
                    for(int y=0;y<256;y++)
                    for(int x=0;x<256;x++)
                        atlas.SetPixel(256*(tile%4)+x,256*(tile/4)+y,
                            Crystal(sky,i/2,i%2==0,(x-127.5)/124,(y-127.5)/124));
                }
            }
            var noise=new Random(840);
            for(int y=0;y<256;y++)
            for(int x=0;x<256;x++)
            {
                double grain=noise.NextDouble()*13-6;
                double veins=Math.Sin(x*0.028+1.5*Math.Sin(y*0.018+x*0.025)+y*0.021);
                double brushed=214+grain+19*Math.Sin(x*0.064)+9*Math.Sin(y*0.11)+9*veins;
                double fret=Math.Abs((x%32)-16)*5+Math.Abs(y-128);
                int steel=Byte(235+grain+14*veins-20*Math.Pow(Math.Abs(veins),12));
                int brass=Byte(brushed+34*Math.Sin(x*0.041+0.7));
                int relief=Byte(Math.Abs(fret-79)<14 || Math.Abs(y-128)>91?255:brushed-25);
                atlas.SetPixel(x,768+y,Color.FromArgb(steel,steel,steel));
                atlas.SetPixel(x+256,768+y,Color.FromArgb(brass,brass,brass));
                atlas.SetPixel(x+512,768+y,Color.FromArgb(relief,relief,relief));
                atlas.SetPixel(x+768,768+y,Color.White);
            }
            atlas.Save(root+"Relics.png",ImageFormat.Png);
        }
    }
}
