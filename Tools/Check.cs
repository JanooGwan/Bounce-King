using System;
using System.Collections.Generic;
using Sky;

static class Check
{
    static void Require(bool ok, string why)
    {
        if (!ok) { Console.Error.WriteLine(why); Environment.Exit(1); }
    }

    static void CheckSurfaces()
    {
        var r=new Run(0);
        Pad p=r.Pads[1];
        r.X=p.X;
        r.Y=p.Y-Run.Slab-Run.Radius*2-1;
        r.Step(0,false);
        Require(r.Speed>0,"one-way blocks ascent");
        p.Kind=Kind.Solid;
        r.Y=p.Y-Run.Slab-Run.Radius*2-1;
        r.Charged=false;
        r.Step(0,false);
        Require(r.Speed<0 && !r.Charged && r.Y==p.Y-Run.Slab-Run.Radius*2,"ceiling impact");
        r.X=p.X-p.Width/2-Run.Radius-1;
        r.Y=p.Y-18;
        r.Speed=50;
        r.Step(1,false);
        Require(r.X<=p.X-p.Width/2-Run.Radius && !r.Charged,"solid side");
        r.X=p.X;
        r.Speed=-600;
        r.Y=p.Y+1;
        r.Step(0,false);
        Require(r.Charged && r.Last==1 && r.Speed>0,"solid top bounce");
        Console.WriteLine("One-way, ceiling, side and top collisions OK");
    }

    static void Main()
    {
        CheckSurfaces();
        var geometry=new Temple();
        int vertices=0,triangles=0,samples=0;
        Require(System.Runtime.InteropServices.Marshal.SizeOf(typeof(Point3))==24,"GPU layout");
        Action<Game> sample=delegate(Game session)
        {
            geometry.Build(session);
            vertices=Math.Max(vertices,geometry.VertexCount);
            triangles=Math.Max(triangles,geometry.IndexCount/3);
            samples++;
            Require(geometry.VertexCount>0 && geometry.IndexCount%3==0,"geometry missing");
            for(int j=0;j<geometry.IndexCount;j++)
                if(geometry.Indices[j]>=geometry.VertexCount) Require(false,"GPU index out of range");
            for(int j=0;j<geometry.VertexCount;j++)
            {
                Point3 point=geometry.Vertices[j];
                Require(point.U>=0 && point.U<1 && point.V>=0 && point.V<1,"invalid material UV");
                if(!(point.Z> -900 && point.Z<900 && Math.Abs(point.X)<1200 && Math.Abs(point.Y)<1900))
                    Require(false,"invalid camera coordinates");
            }
        };
        sample(new Game());
        for(int world=0;world<6;world++)
        {
            int x=Temple.SkyX(world);
            Require(x>=0 && x+Temple.SkyWidth<=Temple.SkySize &&
                Temple.SkyY(1)>=0 && Temple.SkyY(0)+Temple.SkyHeight<=Temple.SkySize,"panorama bounds");
            var state=new Game { Unlocked=59 };
            state.Start(world*10);
            for(int spent=0;spent<=1;spent++)
            {
                state.Run.Charged=spent==0;
                geometry.Build(state);
                Point3 orb=geometry.Vertices[geometry.VertexCount-1];
                Require((int)(orb.U*4)+4*(int)(orb.V*4)==world*2+spent,"wrong orb material");
            }
        }
        int solids=0, returns=0;
        var shapes = new HashSet<string>();
        int landings = 0, ferries = 0, broken = 0, thorns = 0;
        for (int level = 0; level < 60; ++level)
        {
            var r = new Run(level);
            string shape = "";
            foreach (Pad p in r.Pads)
            {
                shape += p.X + "/" + p.Y + ",";
                Require(p.X - p.Width/2 >= 0 && p.X + p.Width/2 <= 540, "bounds");
                if (p.Kind == Kind.Thorns)
                {
                    var hit = new Run(level);
                    hit.X = p.X+p.SpikeOffset;
                    hit.Y = p.Y+12;
                    hit.Step(0,false);
                    Require(hit.End==Result.Spike, "spike contact");
                    thorns++;
                }
            }
            Require(shapes.Add(shape), "duplicate " + level);
            int before=solids;
            for(int i=1;i<r.Pads.Length;i++)
                if(r.Pads[i].Solid)
                {
                    solids++;
                    if(r.Pads[i-1].Origin==r.Pads[i].Origin) returns++;
                }
            Require(solids>before,"missing solid "+level);
            for (int i=0; i<120*60 && r.End == Result.None; ++i) r.Step(Pilot.Axis(r),Pilot.Tap(r));
            Require(r.End == Result.Clear && r.Stars == 3,
                "level " + (level+1) + " pad " + r.Last + " " + r.End + " stars " + r.Stars);
            landings += r.Last;
            foreach (Pad p in r.Pads)
            {
                if (p.Kind==Kind.Fragile) { Require(p.Gone, "collapse"); broken++; }
                if (p.Kind==Kind.Ferry && p.Origin!=p.X) ferries++;
            }
        }
        Console.WriteLine("60 unique courses, 180 stars, " + landings + " climbs");
        Require(returns>=20,"missing vertical returns");
        Console.WriteLine("Solids {0}, vertical returns {1}",solids,returns);
        Require(ferries>0 && broken>0 && thorns>0,"missing obstacle");
        Console.WriteLine("Ferries {0}, collapsed {1}, spikes {2}",ferries,broken,thorns);

        // Sample input only once per rendered frame, including the jump edge.
        foreach(int fps in new[]{30,60})
        {
            var session = new Game();
            for(int level=0;level<Course.Count;level++)
            {
                session.Start(level);
                for(int frame=0;frame<60*fps && session.Page==Page.Play;frame++)
                {
                    Run r=session.Run;
                    session.Tick(1f/fps,Pilot.Axis(r),Pilot.Tap(r));
                    if(fps==30 && frame%6==0) sample(session);
                }
                Require(session.Page==Page.Won && session.Run.Stars==3,
                    fps+" FPS, level "+(level+1));
            }
            Console.WriteLine("All courses cleared at "+fps+" FPS");
        }
        Console.WriteLine("Mesh samples {0}, peak vertices {1}, peak triangles {2}",samples,vertices,triangles);

        var run = new Run(0);
        for (int i=0;i<35;i++) run.Step(0,false);
        run.Step(0,true);
        Require(!run.Charged, "jump");
        float v = run.Speed;
        run.Step(0,true);
        Require(run.Speed < v, "extra jump");
        for (int i=0;i<140 && !run.Charged;i++) run.Step(0,false);
        Require(run.Charged, "recharge");
        run = new Run(0);
        for (int i=0;i<240;i++) run.Step(-1,false);
        Require(run.End == Result.Fall, "fall");
        var game = new Game();
        game.Press(Button.Map);
        game.Press(Button.Next);
        sample(game);
        game.Accept();
        Require(game.Page==Page.Map && game.World==1, "locked world started another course");
        game.Start(0);
        game.Back();
        game.Tick(0.08f,1,true);
        Require(game.Run.Time == 0, "paused");
        game.Back();
        for(int i=0; i<120; i++) game.Tick(0.02f,-1,false);
        Require(game.Page == Page.Lost, "lost");
        game.Accept();
        Require(game.Run.Time == 0 && game.Page == Page.Play, "retry");
        game.Record(0,3,11);
        game.Record(0,1,15);
        game.Record(0,0,10);
        var copy = new Game();
        copy.Load(game.Save());
        Require(copy.Best[0] == 3 && copy.Times[0] == 10 && copy.Unlocked == 1, "save");
        for(int i=1;i<60;i++) copy.Record(i,0,9);
        Require(copy.Unlocked == 59 && copy.Times[59] == 9, "last course");
        copy.Start(59);
        while (copy.Page==Page.Play && copy.Run.Time<60)
        {
            Run r=copy.Run;
            copy.Tick(Run.Dt,Pilot.Axis(r),Pilot.Tap(r));
        }
        Require(copy.Page==Page.Won,"ending");
        copy.Accept();
        Require(copy.Page==Page.Map,"exit last course");
        copy.Start(59);
        foreach (Pad p in copy.Run.Pads) Require(!p.Gone && p.BreakAt==0,"reset fragile");
        Console.WriteLine("Input, fall, pause, retry and progress OK");
    }
}
