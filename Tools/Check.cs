using System;
using System.Collections.Generic;
using Sky;

static class Check
{
    static void Require(bool ok, string why)
    {
        if (!ok) { Console.Error.WriteLine(why); Environment.Exit(1); }
    }

    // Feedback controller, limited to the same three inputs as a player.
    public static void Guide(Run r)
    {
        Pad target = r.Pads[r.Last + 1];
        float error = target.X - r.X;
        bool high = target.Y - r.Pads[r.Last].Y > 160;
        r.Step(Math.Abs(error) > 2 ? Math.Sign(error) : 0,
            high && r.Charged && r.Speed < 80);
    }

    static void Main()
    {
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
            for (int i=0; i<120*60 && r.End == Result.None; ++i) Guide(r);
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
                    Pad p=r.Pads[r.Last+1];
                    int axis=Math.Sign(p.X-r.X);
                    session.Tick(1f/fps,axis,p.High && r.Charged && r.Speed<80);
                }
                Require(session.Page==Page.Won && session.Run.Stars==3,
                    fps+" FPS, level "+(level+1));
            }
            Console.WriteLine("All courses cleared at "+fps+" FPS");
        }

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
            Pad p=r.Pads[r.Last+1];
            copy.Tick(Run.Dt,Math.Sign(p.X-r.X),p.High && r.Charged && r.Speed<80);
        }
        Require(copy.Page==Page.Won,"ending");
        copy.Accept();
        Require(copy.Page==Page.Map,"exit last course");
        copy.Start(59);
        foreach (Pad p in copy.Run.Pads) Require(!p.Gone && p.BreakAt==0,"reset fragile");
        Console.WriteLine("Input, fall, pause, retry and progress OK");
    }
}
