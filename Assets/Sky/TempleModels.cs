using System;
using System.Collections.Generic;

namespace Sky
{
    // Local space is right, down, towards the viewer. Each model is built once.
    // Diffuse sunlight, sky bounce and the key highlights are baked into its vertices.
    public struct Point3
    {
        public float X,Y,Z;
        public int Rgb;
        public float U,V;
        public Point3(float x,float y,float z,int rgb,float u=0.875f,float v=0.875f)
        { X=x; Y=y; Z=z; Rgb=rgb; U=u; V=v; }
    }

    sealed class Model
    {
        public readonly List<Point3> Points=new List<Point3>();
        public readonly List<int> Indices=new List<int>();
        const float Tau=(float)(2*Math.PI);
        const int Gold=0xDFB56F, Pale=0xFFF4CD, Bronze=0x694123;
        static float Sin(float a) { return (float)Math.Sin(a); }
        static float Cos(float a) { return (float)Math.Cos(a); }

        static int Channel(float f) { return (int)Math.Min(255,Math.Max(0,f)); }
        static int Light(int color,float key,float spec=0)
        {
            return Channel((color>>16)*key+spec)<<16 |
                Channel((color>>8&255)*key+spec*0.98f)<<8 |
                Channel((color&255)*key+spec*0.92f+Math.Max(0,1-key)*31);
        }

        int V(float x,float y,float z,int c,float u=0.875f,float v=0.875f)
        {
            Points.Add(new Point3(x,y,z,c,u,v));
            return Points.Count-1;
        }

        void Tri(int a,int b,int c) { Indices.Add(a); Indices.Add(b); Indices.Add(c); }
        void Quad(int a,int b,int c,int d) { Tri(a,b,c); Tri(c,d,a); }

        // Octagonal cross sections keep silhouettes crisp at small screen sizes.
        void Block(float x,float y,float z,float w,float h,float d,int color,float bevel,bool lid=true)
        {
            float a=w/2, b=d/2, c=Math.Min(Math.Min(a,b)*0.45f,bevel);
            float[] xs={-a+c,a-c,a,a,a-c,-a+c,-a,-a};
            float[] zs={-b,-b,-b+c,b-c,b,b,b-c,-b+c};
            float[] shade={0.58f,0.51f,0.52f,0.65f,0.85f,1,1.06f,0.85f};
            if(lid)
            {
                float u=color==Gold?0.375f:0.125f;
                int top=V(x,y,z,Light(color,1.29f,36),u,0.875f);
                for(int j=0;j<8;j++)
                {
                    int p=V(x+xs[j],y,z+zs[j],Light(color,1.07f-0.27f*xs[j]/a-0.12f*zs[j]/b,22),u+xs[j]/a*0.12f,0.875f+zs[j]/b*0.12f);
                    Tri(top,p,j==7?top+1:p+1);
                }
            }
            // Only front-facing bevels and the front wall are visible to the fixed camera.
            for(int j=3;j<=5;j++)
            {
                int k=(j+1)%8;
                float x1=x+xs[j],x2=x+xs[k],z1=z+zs[j],z2=z+zs[k];
                float s=shade[j];
                float u=color==Gold?0.25f:color==0x395268?0.5f:0;
                int f=V(x1,y,z1,Light(color,s,10),u+0.245f,0.755f);
                V(x2,y,z2,Light(color,s,24),u+0.005f,0.755f);
                V(x2,y+h,z2,Light(color,s*0.65f),u+0.005f,0.995f);
                V(x1,y+h,z1,Light(color,s*0.52f),u+0.245f,0.995f);
                Quad(f,f+1,f+2,f+3);
            }
        }

        // The same 100-unit ledge mesh can be stretched to the authored collision width.
        public static Model Ledge(Kind kind)
        {
            Model m=new Model();
            if(kind==Kind.Solid)
            {
                m.Block(0,0,0,100,2,38,Gold,4);
                m.Block(0,2,0,98,12,35,0x395268,3,false);
                m.Block(0,14,0,100,2,36,Gold,4,false);
                foreach(int side in new[]{-1,1})
                {
                    m.Block(43*side,2,18,5,12,3,Gold,1);
                    m.Gem(43*side,8,20,2,4,Pale,Bronze);
                }
                m.Gem(0,8,20,7,4,Gold,Bronze);
                m.Gem(0,8,23,3,4,Pale,Gold);
                return m;
            }

            int tint=kind==Kind.Fragile?0xFF8834:kind==Kind.Goal?0xFFCC56:0x51E0CE;
            int edge=kind==Kind.Fragile?0xB75521:kind==Kind.Goal?Bronze:0x276365;
            int count=kind==Kind.Fragile?4:5;
            float step=100f/count;
            for(int i=0;i<count;i++)
            {
                float x=-50+step*(i+0.5f);
                m.Block(x,0,0,step-1.8f,2,32,tint,3);
                m.Block(x,2,0,step-1.8f,7,32,edge,3,false);
                m.Block(x,9,0,step-4,2,27,0x19232B,2,false);
                m.Block(x,4,16,step-8,1.8f,1,tint,0.4f,false);
            }
            return m;
        }

        void Gem(float x,float y,float z,float r,int count,int lit,int shade)
        {
            int center=V(x,y,z+r*0.44f,lit);
            for(int i=0;i<count;i++)
            {
                float a=Tau*i/count,b=Tau*(i+1)/count;
                int p=V(x+Sin(a)*r,y-Cos(a)*r,z,i%2==0?lit:shade);
                V(x+Sin(b)*r,y-Cos(b)*r,z,i%2==0?shade:lit);
                Tri(center,p,p+1);
            }
        }

        // View-space normal coordinates index the baked environment material.
        // Only the visible hemisphere is needed for the fixed camera.
        public static Model Orb()
        {
            Model m=new Model();
            const int slices=48, bands=10;
            for(int i=0;i<=bands;i++)
            {
                float angle=i*Tau/(4*bands);
                float r=Sin(angle),z=Cos(angle);
                for(int j=0;j<slices;j++)
                {
                    float x=Sin(Tau*j/slices)*r,y=Cos(Tau*j/slices)*r;
                    int v=m.V(x,y*0.970296f-z*0.241922f,z*0.970296f+y*0.241922f,
                        0xFFFFFF,0.125f+x*0.121f,0.125f+y*0.121f);
                    if(i>0)
                    {
                        int next=j+1==slices?v-j:v+1;
                        m.Quad(v-slices,next-slices,next,v);
                    }
                }
            }
            return m;
        }

        public static Model Star()
        {
            Model m=new Model();
            for(int i=0;i<10;i++)
            {
                float a=Tau*i/10,b=Tau*(i+1)/10;
                float r=i%2==0?19:9.5f, s=i%2==0?9.5f:19;
                float x=Sin(a)*r,y=-Cos(a)*r,u=Sin(b)*s,v=-Cos(b)*s;
                int gold=i%2==0?0xFFDF80:0xCD8132;
                int p=m.V(x,y,2,gold);
                m.V(u,v,2,gold);
                m.V(0,0,8,i%2==0?0xFFFFDF:0xFFE275);
                m.Tri(p,p+1,p+2);
                m.V(x*1.12f,y*1.12f,0,0x714616);
                m.V(u*1.12f,v*1.12f,0,0x46220E);
                m.Quad(p,p+1,p+4,p+3);
                m.V(0,0,-7,Pale);
                m.Tri(p+3,p+4,p+5);
            }
            return m;
        }

        public static Model Thorns()
        {
            Model m=new Model();
            for(int i=-1;i<=1;i+=2)
                for(int j=0;j<8;j++)
                {
                    float a=Tau*j/8,b=Tau*(j+1)/8;
                    int p=m.V(i*9,-27,0,j>4?0xFFE8C1:0xFF997F);
                    m.V(i*9+10*Sin(a),0,9*Cos(a),j>4?0xEC3320:0x590C19);
                    m.V(i*9+10*Sin(b),0,9*Cos(b),j>4?0xEC3320:0x590C19);
                    m.Tri(p,p+1,p+2);
                }
            return m;
        }

        public static Model Flag()
        {
            Model m=new Model();
            m.Block(0,-68,0,4,68,4,Gold,1);
            m.Gem(0,-68,0,5,8,Pale,Bronze);
            m.Block(0,-4,0,14,4,11,Gold,1);
            for(int i=0;i<=6;i++)
            {
                float h=2*Sin(i*1.1f);
                int v=m.V(i*6,-60+h,h,i%3==1?0xFF7352:0xFC2444);
                m.V(i*6,-35+h,h,i%3==1?0xFF2E44:0x9D1835);
                if(i>0) m.Quad(v-2,v,v+1,v-1);
            }
            return m;
        }

        public static Model Ring()
        {
            Model m=new Model();
            const int n=80;
            for(int i=0;i<n;i++)
            {
                float a=Tau*i/n,x=Sin(a),y=Cos(a);
                float k=0.78f+0.27f*Cos(a*4+0.5f)+0.35f*Cos(a*9);
                int v=m.V(x*100,y*100,0,Light(Gold,k));
                m.V(x*97,y*97,1,Light(Pale,k));
                m.V(x*97,y*97,-3,Bronze);
                int next=i==n-1?0:v+3;
                m.Quad(v,v+1,next+1,next);
                m.Quad(v+1,v+2,next+2,next+1);
            }
            for(int i=0;i<24;i++)
            {
                float a=Tau*i/24;
                m.Gem(Sin(a)*99,Cos(a)*99,2,i%6==0?6:2,4,Pale,Bronze);
            }
            return m;
        }

        public static Model Spark()
        {
            Model m=new Model();
            m.Gem(0,0,0,1,4,0xFFFDE0,0xFFCE59);
            return m;
        }

        public static Model Shadow()
        {
            Model m=new Model();
            int center=m.V(0,0,0,0x19223C);
            for(int j=0;j<16;j++)
            {
                float a=Tau*j/16;
                int p=m.V(Sin(a),0,Cos(a),0x33425A);
                m.Tri(center,p,j==15?1:p+1);
            }
            return m;
        }
    }
}
