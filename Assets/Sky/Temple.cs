using System;

namespace Sky
{
    // Shared orthographic 3D scene. Camera-space X/Y use the same scale as the
    // simulation, with real Z kept for visibility and for the orbiting objects.
    public sealed class Temple
    {
        public const int SkyWidth=334,SkyHeight=760;
        public const float PillarSpan=720*0.970296f;
        public const float PillarSpeed=0.28f;
        public static int SkyX(int world) { return 4+world%3*341; }
        public static int SkyY(int world) { return 4+world/3*768; }
        public readonly Point3[] Vertices=new Point3[16384];
        public readonly ushort[] Indices=new ushort[49152];
        public int VertexCount, IndexCount;
        public float Scroll,Camera;
        readonly Model column=Model.Column(), gold=Model.Star(), thorns=Model.Thorns();
        readonly Model ruby=Model.Orb(true), dusk=Model.Orb(false), goal=Model.Flag();
        readonly Model ring=Model.Ring(), spark=Model.Spark(), shadow=Model.Shadow();
        readonly Model pass=Model.Ledge(Kind.Cloud), solid=Model.Ledge(Kind.Solid);
        readonly Model brittle=Model.Ledge(Kind.Fragile), finish=Model.Ledge(Kind.Goal);

        static float Sin(float a) { return (float)Math.Sin(a); }
        static float Cos(float a) { return (float)Math.Cos(a); }

        // Local yaw and roll, then a fixed 14 degree downward viewing angle.
        void Place(Model mesh,float x,float y,float z,float sx=1,float sy=1,float sz=1,
            float yaw=0,float roll=0)
        {
            float c=Cos(yaw),s=Sin(yaw),a=Cos(roll),b=Sin(roll);
            const float ct=0.970296f,st=0.241922f;
            int first=VertexCount;
            for(int i=0;i<mesh.Points.Count;i++)
            {
                Point3 v=mesh.Points[i];
                float u=v.X*sx*a-v.Y*sy*b;
                float h=v.X*sx*b+v.Y*sy*a;
                float d=v.Z*sz*c-u*s;
                Vertices[VertexCount++]=new Point3(x+u*c+v.Z*sz*s,y+h*ct+d*st,z+d*ct-h*st,v.Rgb);
            }
            for(int i=0;i<mesh.Indices.Count;i++) Indices[IndexCount++]=(ushort)(first+mesh.Indices[i]);
        }

        public void Columns(bool field,float camera)
        {
            VertexCount=IndexCount=0;
            float edge=field?4:19;
            for(int i=0;i<2;i++)
            {
                float top=(camera*PillarSpeed+173+i*200)%PillarSpan-PillarSpan;
                for(;top<982;top+=PillarSpan)
                    Place(column,i==0?edge:540-edge,top,-410,i==0?1:-1);
            }
        }

        public void Build(Game game,bool includeColumns=true)
        {
            VertexCount=IndexCount=0;
            bool field=game.Page!=Page.Home && game.Page!=Page.Map;
            Run r=game.Run;
            float t=game.Fraction;
            float time=field?r.Time:game.Clock;
            float camera=Camera=field?r.PreviousCamera+(r.Camera-r.PreviousCamera)*t:0;
            Scroll=field?Math.Min(1,camera/Math.Max(1,r.Pads[r.Pads.Length-1].Y-240)):0;
            // Repeat just the two near colonnades. The far sky moves much more slowly.
            if(includeColumns) Columns(field,camera);

            int count=game.Page==Page.Map?0:13;
            for(int i=0;i<count;i++)
            {
                float size=1.8f+0.9f*Sin(1.8f*time+i);
                float px=58+(i*157)%423+10*Sin(time+i);
                float py=950-(i*103+time*12)%940;
                Place(spark,px,py,-190,size,size*1.7f,1);
            }

            if(game.Page==Page.Home)
            {
                float cy=461+10*Sin(1.7f*time);
                Place(ring,270,cy,-20,1.14f,1.14f,1.14f,time*0.48f,0.42f);
                Place(ring,270,cy,-20,1.29f,1.29f,1.29f,-time*0.57f-0.83f,1.18f);
                Place(ruby,270,cy,-20,64,64,64);
                Place(solid,270,613,0,2.25f,1.35f,1.75f);
                Place(shadow,270,612,0,36,1,11);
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
                Place(shape,p.X,y,0,width/100);
                if(p.Kind==Kind.Thorns) Place(thorns,p.X+p.SpikeOffset,y,5);
                if(p.Kind==Kind.Goal) Place(goal,p.X,y,8,1,1,1,0.26f*Sin(time*4));
                if(p.Star)
                    Place(gold,p.X,y-56+3*Sin(time*3+p.Y),18,1,1,1,0.75f*Sin(3*time),0.1f*Sin(time*2));
                float gap=y-foot;
                if(gap>=0 && gap<125 && Math.Abs(p.X-bx)<width/2-8)
                    Place(shadow,bx,y-0.8f,0,Math.Min(width/3,16-gap*0.07f),1,7);
            }
            // Keep the player readable while ascending through a pass-through ledge.
            Place(r.Charged?ruby:dusk,bx,foot-Run.Radius,65,Run.Radius,Run.Radius,Run.Radius);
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
