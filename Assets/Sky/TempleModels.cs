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
        public Point3(float x,float y,float z,int rgb)
        { X=x; Y=y; Z=z; Rgb=rgb; }
    }

    sealed class Model
    {
        public readonly List<Point3> Points=new List<Point3>();
        public readonly List<int> Indices=new List<int>();
        const float Tau=(float)(2*Math.PI);
        const int Gold=0xEBB854, Pale=0xFFEB9C, Bronze=0x91602F;
        static float Sin(float a) { return (float)Math.Sin(a); }
        static float Cos(float a) { return (float)Math.Cos(a); }

        static int Channel(float f) { return (int)Math.Min(255,Math.Max(0,f)); }
        static int Light(int color,float key,float spec=0)
        {
            return Channel((color>>16)*key+spec)<<16 |
                Channel((color>>8&255)*key+spec*0.98f)<<8 |
                Channel((color&255)*key+spec*0.92f+Math.Max(0,1-key)*31);
        }

        int V(float x,float y,float z,int c)
        {
            Points.Add(new Point3(x,y,z,c));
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
                int top=V(x,y,z,Light(color,1.24f,27));
                for(int j=0;j<8;j++)
                {
                    int p=V(x+xs[j],y,z+zs[j],Light(color,1.03f+0.14f*zs[j]/b,16));
                    Tri(top,p,j==7?top+1:p+1);
                }
            }
            // Only front-facing bevels and the front wall are visible to the fixed camera.
            for(int j=3;j<=5;j++)
            {
                int k=(j+1)%8;
                float x1=x+xs[j],x2=x+xs[k],z1=z+zs[j],z2=z+zs[k];
                float s=shade[j];
                int f=V(x1,y,z1,Light(color,s,10));
                V(x2,y,z2,Light(color,s,10));
                V(x2,y+h,z2,Light(color,s*0.7f));
                V(x1,y+h,z1,Light(color,s*0.7f));
                Quad(f,f+1,f+2,f+3);
            }
        }

        // The same 100-unit ledge mesh can be stretched to the authored collision width.
        public static Model Ledge(Kind kind)
        {
            Model m=new Model();
            if(kind==Kind.Solid)
            {
                m.Block(0,0,0,100,3,35,Gold,5);
                m.Block(0,3,0,98,10,34,0x213350,4,false);
                m.Block(0,13,0,100,3,35,Gold,5);
                m.Block(0,6,17,77,2,2,0x4F7394,0.4f);
                foreach(int side in new[]{-1,1}) m.Block(43*side,3,17,4,10,2,Gold,0.5f);
                m.Gem(0,8,20,5,4,0xFFE599,0xBF731C);
                return m;
            }

            int tint=kind==Kind.Fragile?0xED7929:kind==Kind.Goal?0xFCBB3A:0x02B5AB;
            int edge=kind==Kind.Fragile?0x8D3820:kind==Kind.Goal?Bronze:0x095565;
            int count=kind==Kind.Fragile?4:6;
            float step=100f/count;
            for(int i=0;i<count;i++)
            {
                float x=-50+step*(i+0.5f);
                m.Block(x,0,0,step-2,2,25,Light(tint,1.18f,30),2);
                m.Block(x,2,0,step-2,6,25,tint,2,false);
                m.Block(x,8,0,step-2.5f,2.3f,23,edge,2,false);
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

        public static Model Orb(bool charged)
        {
            Model m=new Model();
            const int slices=28, bands=18;
            for(int i=0;i<=bands;i++)
            {
                float lat=(i/(float)bands-0.5f)*Tau/2;
                for(int j=0;j<slices;j++)
                {
                    float angle=Tau*j/slices;
                    float x=Sin(angle)*Cos(lat),y=Sin(lat),z=Cos(angle)*Cos(lat);
                    float light=-0.52f*x-0.75f*y+0.4f*z;
                    float highlight=Math.Max(0,-0.34f*x-0.525f*y+0.78f*z);
                    float diffuse=0.45f+0.76f*Math.Max(0,light);
                    float rim=(float)Math.Pow(1-Math.Abs(0.97f*z-0.24f*y),3)*0.72f;
                    float sky=Math.Max(0,1-6*Math.Abs(y+0.68f))*Math.Max(0,z);
                    float bounce=Math.Max(0,0.7f*x+0.54f*y+0.43f*z);
                    int c=Light(charged?0xFF2111:0x37599F,diffuse,
                        310*(float)Math.Pow(highlight,52)+118*rim+64*sky+50*(float)Math.Pow(bounce,10));
                    int v=m.V(x,y,z,c);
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
                int gold=i%2==0?0xFFDA49:0xF49714;
                int p=m.V(x,y,2,gold);
                m.V(u,v,2,gold);
                m.V(0,0,8,i%2==0?0xFFFFBF:0xFFCC27);
                m.Tri(p,p+1,p+2);
                m.V(x*1.12f,y*1.12f,0,0xA66A11);
                m.V(u*1.12f,v*1.12f,0,0x7E4809);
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
                    int p=m.V(i*9,-27,0,j>4?0xFFF5D2:0xFF614F);
                    m.V(i*9+10*Sin(a),0,9*Cos(a),j>4?0xF62824:0x900E2D);
                    m.V(i*9+10*Sin(b),0,9*Cos(b),j>4?0xF62824:0x900E2D);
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

        // A lathed fluted marble column with bronze collars and hanging ivy.
        public static Model Column()
        {
            Model m=new Model();
            float[] ys={0,14,20,29,38,52,58,72,78,84,637,643,650,660,677,684,700,708,720};
            float[] rs={60,60,56,56,49,38,45,45,37,36,36,37,46,46,41,50,54,59,60};
            int[] stone={0xFFF5DA,Gold,0xFFF2DD,Bronze,0xE4E2DD,Gold,0xFFEEBE,Gold,
                0xC6D3D7,0xF8F4E9,Gold,0xE8DEC7,Gold,0xCFDCDE,Gold,0xFFF2DB,Gold,0xD8D2CA};
            const int n=32;
            for(int i=0;i<stone.Length;i++)
            {
                bool metal=stone[i]==Gold;
                for(int j=0;j<n;j++)
                {
                    float a=Tau*j/n,x=Sin(a),z=Cos(a);
                    float shade=0.75f-0.24f*x+0.14f*z;
                    if(i==9 && j%2==1) shade*=0.82f;
                    float spec=metal?125*(float)Math.Pow(Math.Max(0,z*0.91f-x*0.42f),16):0;
                    float ao=i==9?0.91f:0.84f;
                    int v=m.V(x*rs[i],ys[i],z*rs[i],Light(stone[i],shade*ao,spec));
                    m.V(x*rs[i+1],ys[i+1],z*rs[i+1],Light(stone[i],shade,spec));
                    int next=j==n-1?v-2*j:v+2;
                    m.Quad(v,next,next+1,v+1);
                }
            }
            for(int i=0;i<3;i++)
                for(int j=0;j<22-i*5;j++)
                {
                    float angle=i*0.9f-0.48f+0.33f*Sin(j*0.47f+i);
                    float x=Sin(angle)*47,y=21+j*8,z=Cos(angle)*51;
                    float s=(j%2==0?1:-1)*(9+6*Cos(0.71f*j));
                    int p=m.V(x,y,z,0x315735);
                    m.V(x+s*0.9f,y+3,z+3,0x9FC850);
                    m.V(x+s*1.3f,y+16,z+4,0x538338);
                    m.V(x-1,y+9,z+2,0x34643B);
                    m.Quad(p,p+1,p+2,p+3);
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
                float k=0.88f+0.26f*Cos(a*4+0.5f);
                int v=m.V(x*100,y*100,0,Light(Gold,k));
                m.V(x*96,y*96,1,Light(Pale,k));
                m.V(x*96,y*96,-3,Bronze);
                int next=i==n-1?0:v+3;
                m.Quad(v,v+1,next+1,next);
                m.Quad(v+1,v+2,next+2,next+1);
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
