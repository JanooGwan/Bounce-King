using System;

namespace Sky
{
    // Shared orthographic 3D scene. Camera-space X/Y use the same scale as the
    // simulation, with real Z kept for visibility and for the orbiting objects.
    public sealed class Temple
    {
        // Three panoramas per sheet. Leave a gutter for bilinear sampling.
        public const int SkySize=1254,SkyWidth=410,SkyHeight=729,SkyTravel=516;
        public static int SkyX(int world) { return 4+world%3*418; }
        public static float SkyY(float scroll) { return 4+(1-scroll)*SkyTravel; }
        public readonly Point3[] Vertices=new Point3[8192];
        public readonly ushort[] Indices=new ushort[24576];
        public int VertexCount, IndexCount;
        public float Scroll;
        readonly Model gold=Model.Star(), thorns=Model.Thorns();
        readonly Model orb=Model.Orb(), goal=Model.Flag();
        readonly Model ring=Model.Ring(), spark=Model.Spark(), shadow=Model.Shadow();
        readonly Model pass=Model.Ledge(Kind.Cloud), solid=Model.Ledge(Kind.Solid);
        readonly Model brittle=Model.Ledge(Kind.Fragile), finish=Model.Ledge(Kind.Goal);

        static float Sin(float a) { return (float)Math.Sin(a); }
        static float Cos(float a) { return (float)Math.Cos(a); }

        // Local yaw and roll, then a fixed 14 degree downward viewing angle.
        void Place(Model mesh,float x,float y,float z,float sx=1,float sy=1,float sz=1,
            float yaw=0,float roll=0,int tile=0)
        {
            float c=Cos(yaw),s=Sin(yaw),a=Cos(roll),b=Sin(roll);
            const float ct=0.970296f,st=0.241922f;
            int first=VertexCount;
            float du=(tile%4)*0.25f,dv=(tile/4)*0.25f;
            for(int i=0;i<mesh.Points.Count;i++)
            {
                Point3 v=mesh.Points[i];
                float u=v.X*sx*a-v.Y*sy*b;
                float h=v.X*sx*b+v.Y*sy*a;
                float d=v.Z*sz*c-u*s;
                Vertices[VertexCount++]=new Point3(x+u*c+v.Z*sz*s,y+h*ct+d*st,z+d*ct-h*st,v.Rgb,v.U+du,v.V+dv);
            }
            for(int i=0;i<mesh.Indices.Count;i++) Indices[IndexCount++]=(ushort)(first+mesh.Indices[i]);
        }

        // Apply local light only to the nearest pad vertices. Fades to zero at
        // the cutoff, so a moving ledge never flashes as it enters the radius.
        void Illuminate(int first,float x,float y,bool charged)
        {
            for(int i=first;i<VertexCount;i++)
            {
                Point3 v=Vertices[i];
                float dx=v.X-x,dy=v.Y-y;
                float falloff=1-(dx*dx+dy*dy)/10000f;
                if(falloff<=0) continue;
                int f=(int)(105*falloff*falloff);
                int red=Math.Min(255,(v.Rgb>>16)+(charged?f:f/5));
                int green=Math.Min(255,(v.Rgb>>8&255)+(charged?f/4:f/2));
                int blue=Math.Min(255,(v.Rgb&255)+(charged?f/8:f));
                Vertices[i].Rgb=red<<16|green<<8|blue;
            }
        }

        public void Build(Game game)
        {
            VertexCount=IndexCount=0;
            bool field=game.Page!=Page.Home && game.Page!=Page.Map;
            Run r=game.Run;
            float t=game.Fraction;
            float time=field?r.Time:game.Clock;
            float camera=field?r.PreviousCamera+(r.Camera-r.PreviousCamera)*t:0;
            Scroll=field?Math.Min(1,camera/Math.Max(1,r.Pads[r.Pads.Length-1].Y-240)):0.91f;
            int tile=game.World*2;
            // Ash in two depth planes moves independently of the distant vista.
            int count=game.Page==Page.Map?12:32;
            for(int i=0;i<count;i++)
            {
                float depth=i%2==0?0.22f:0.56f;
                float size=(1.5f+0.72f*Sin(1.8f*time+i))*depth;
                float px=12+(i*157)%512+18*Sin(time*0.52f+i);
                float py=960-(i*103+time*30*depth-camera*depth+9600)%960;
                Place(spark,px,py,-190,size,size*2,1,0,0.4f);
            }

            if(game.Page==Page.Home)
            {
                float cy=474+6*Sin(1.7f*time);
                Place(ring,270,cy,-20,1.14f,1.14f,1.14f,time*0.48f,0.42f);
                Place(ring,270,cy,-20,1.29f,1.29f,1.29f,-time*0.57f-0.83f,1.18f);
                Place(orb,270,cy,-20,79,79,79,0,0,tile);
                return;
            }
            if(!field) return;

            float foot=734+camera-r.PreviousY-(r.Y-r.PreviousY)*t;
            float bx=r.PreviousX+(r.X-r.PreviousX)*t;
            foreach(Pad p in r.Pads)
            {
                float y=734+camera-p.Y;
                if(p.Gone || y< -42 || y>1040) continue;
                float width=p.Width;
                if(p.BreakAt>0) width*=Math.Max(0,(p.BreakAt-r.Time)/0.27f);
                if(width<1) continue;
                Model shape=p.Solid?solid:p.Kind==Kind.Fragile?brittle:p.Kind==Kind.Goal?finish:pass;
                int first=VertexCount;
                Place(shape,p.X,y,0,width/100);
                if(Math.Abs(y-foot+Run.Radius)<125 && Math.Abs(p.X-bx)<width/2+100)
                    Illuminate(first,bx,foot-Run.Radius,r.Charged);
                if(p.Kind==Kind.Thorns) Place(thorns,p.X+p.SpikeOffset,y,5);
                if(p.Kind==Kind.Goal) Place(goal,p.X,y,8,1,1,1,0.26f*Sin(time*4));
                if(p.Star)
                    Place(gold,p.X,y-56+3*Sin(time*3+p.Y),18,1,1,1,0.75f*Sin(3*time),0.1f*Sin(time*2));
                float gap=y-foot;
                if(gap>=0 && gap<125 && Math.Abs(p.X-bx)<width/2-8)
                    Place(shadow,bx,y-0.8f,0,Math.Min(width/3,16-gap*0.07f),1,7);
            }
            // Keep the player readable while ascending through a pass-through ledge.
            Place(orb,bx,foot-Run.Radius,65,Run.Radius,Run.Radius,Run.Radius,0,0,tile+(r.Charged?0:1));
            float burst=(time-r.LastStar)*2.6f;
            if(burst<1)
                for(int i=0;i<8;i++)
                {
                    float angle=i*0.785398f;
                    float distance=18+burst*47,scale=5*(1-burst);
                    Place(spark,bx+Cos(angle)*distance,foot-18+Sin(angle)*distance,97,scale,scale*1.7f,1);
                }
        }
    }
}
