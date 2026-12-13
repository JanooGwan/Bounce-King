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

    static void CheckSettings()
    {
        var g=new Game();
        g.Load("1|3,7.25|2,9");
        Require(g.Muted && g.SizeStep==2 && g.LiftStep==1 && g.Unlocked==2,"old save settings");
        string saved=null;
        g.Store=data=>saved=data;
        int sounds=0;
        g.Audio=delegate { sounds++; };
        g.Press(Button.Settings);
        Require(g.Page==Page.Settings && sounds==0,"settings from home");
        g.Press(Button.Audio);
        Require(!g.Muted && sounds==1,"turn sound on");
        g.Press(Button.Audio);
        Require(g.Muted && sounds==1,"turn sound off");
        for(int i=0;i<8;i++) g.Press(Button.Bigger);
        Require(g.SizeStep==4 && sounds==1,"upper bounds");
        var view=new View(g,System.IO.File.ReadAllText("Assets/Resources/Sky/ArtIndex.txt"),delegate {});
        view.Draw();
        int writes=0;
        g.Store=data=>{ saved=data; writes++; };
        view.BeginDrag(7,Button.Right,894);
        view.Drag(8,0);
        view.EndDrag(8);
        Require(view.Dragging && view.ControlY==881,"second finger stole drag");
        view.Drag(7,694);
        Require(view.ControlY==681 && writes==0,"grab offset or drag write");
        view.EndDrag(7);
        Require(!view.Dragging && writes==1,"save on release");
        view.BeginDrag(9,Button.Left,681);
        view.Drag(9,-100);
        view.CancelDrag();
        Require(view.ControlY==681 && writes==1,"cancel restores position");
        view.BeginDrag(9,Button.Jump,681);
        view.EndDrag(9);
        Require(writes==1,"tap wrote settings");
        view.BeginDrag(10,Button.Left,681);
        view.Drag(10,790);
        view.Fit(720,1516,64,20);
        Require(!view.Dragging && writes==1 && view.ControlY>681,"resize during drag");
        var loaded=new Game();
        loaded.Load(saved);
        Require(loaded.SizeStep==4 && loaded.Lift==g.Lift && loaded.Lift.HasValue && loaded.Muted &&
            loaded.Unlocked==2 && loaded.Times[0]==7.25f && loaded.Best[1]==2,"saved controls and scores");
        loaded.Load("0,3,4|3,9");
        Require(!loaded.Lift.HasValue && loaded.LiftStep==4,"legacy position");
        var legacy=new View(loaded,"",delegate {});
        Require(legacy.ControlY==809,"legacy height changed");
        loaded.Press(Button.Settings);
        loaded.SetLift(1);
        loaded.Press(Button.Bigger);
        Require(Math.Abs(legacy.ControlY-545.6f)<0.01f,"resize crossed midpoint");
        loaded.Load("0,2,1,NaN");
        Require(!loaded.Lift.HasValue,"invalid position");
        for(int i=0;i<8;i++) g.Press(Button.Smaller);
        Require(g.SizeStep==0,"lower bounds");
        g.Accept();
        Require(g.Page==Page.Home,"settings close");
        g.Press(Button.Map);
        g.Press(Button.Next);
        g.Press(Button.Settings);
        g.Back();
        Require(g.Page==Page.Map && g.World==1,"return to selected world");
        g.Start(0);
        g.Tick(0.05f,0,false);
        g.Back();
        Run run=g.Run;
        float time=run.Time;
        g.Press(Button.Settings);
        g.Press(Button.Jump);
        g.Tick(0.1f,1,true);
        g.Accept();
        Require(g.Page==Page.Pause && run==g.Run && run.Time==time && run.Charged,"paused settings");
        g.Accept();
        g.Tick(0.02f,0,false);
        Require(run.Charged && run.Time>time,"no preview jump on resume");
        Console.WriteLine("Settings bounds, sound, old saves, persistence and return path OK");
    }

    sealed class Ads : IGameAds
    {
        public bool RewardReady { get; set; }
        public bool PrivacyRequired { get { return false; } }
        public bool Available=true;
        public AdKind Last;
        public Action<bool> Finish;
        public int Requests;
        public bool TryShow(AdKind kind,Action<bool> done)
        {
            Requests++;
            Last=kind;
            if(!Available) return false;
            Finish=done;
            return true;
        }
    }

    static void Win(Game game)
    {
        for(int i=0;i<7200 && game.Page==Page.Play;i++)
            game.Tick(Run.Dt,Pilot.Axis(game.Run),Pilot.Tap(game.Run));
        Require(game.Page==Page.Won,"finish after ad");
    }

    static void CheckAds()
    {
        var ads=new Ads();
        var g=new Game { Ads=ads };
        g.Start(0);
        while(g.Run.Last<2 && g.Page==Page.Play && g.Run.Time<5)
            g.Tick(Run.Dt,Pilot.Axis(g.Run),Pilot.Tap(g.Run));
        Run r=g.Run;
        int landing=r.Last;
        Require(landing==2 && r.Stars>0,"revive setup");
        r.End=Result.Fall;
        g.Tick(Run.Dt,0,false);
        g.Press(Button.Revive);
        Require(!g.CanRevive && ads.Requests==0,"no reward when unloaded");
        ads.RewardReady=true;
        g.Press(Button.Revive);
        float clock=g.Clock;
        g.Accept(); g.Back(); g.Press(Button.Map); g.Tick(5,1,true);
        Require(ads.Last==AdKind.Reward && g.AdBusy && g.Clock==clock && g.Page==Page.Lost,"ad input leak");
        var skipped=ads.Finish;
        skipped(false);
        Require(!g.AdBusy && !r.Revived && g.Page==Page.Lost,"unearned revive");
        g.Press(Button.Revive);
        skipped(true);
        Require(g.AdBusy,"late callback");
        ads.Finish(true);
        Require(g.Page==Page.Play && r.Revived && r.X==r.Pads[landing].X && r.Y==r.Pads[landing].Y &&
            r.Charged && r.Stars==1 && !g.AdBusy,"checkpoint");
        Win(g);
        Require(g.Times[0]==0 && g.Best[0]==3 && g.Unlocked==1,"assisted record");
        var loaded=new Game { Ads=ads };
        loaded.Load(g.Save());
        Require(loaded.Times[0]==0 && loaded.Unlocked==1 && loaded.Best[0]==3,"assisted load");
        for(int i=1;i<=4;i++) { loaded.Start(i); Win(loaded); loaded.Accept(); }
        Require(ads.Requests==2 && loaded.Level==5,"reward cooldown");
        loaded.Record(0,2,11);
        loaded.Record(0,3,0);
        Require(loaded.Times[0]==11,"preserve unassisted time");
        g.Start(0);
        r.End=Result.Spike;
        g.Tick(Run.Dt,0,false);
        g.Press(Button.Revive);
        ads.Finish(true);
        r.End=Result.Fall;
        g.Tick(Run.Dt,0,false);
        Require(!g.CanRevive,"only one revive");
        g.Accept();
        Require(!g.Run.Revived && g.Page==Page.Play && ads.Requests==3,"free retry");

        ads=new Ads();
        g=new Game { Ads=ads };
        g.Start(0);
        for(int i=0;i<4;i++) { Win(g); g.Accept(); }
        Require(ads.Requests==0,"early interstitial");
        loaded=new Game { Ads=ads };
        loaded.Load(g.Save());
        loaded.Accept();
        Win(loaded);
        Require(ads.Requests==0,"wait for next course");
        loaded.Accept();
        Require(ads.Last==AdKind.Interstitial && loaded.AdBusy && loaded.Level==4,"fifth completion");
        ads.Finish(true);
        ads.Finish(true);
        Require(loaded.Level==5 && loaded.Page==Page.Play,"one transition");
        for(int i=5;i<10;i++) { Win(loaded); loaded.Accept(); }
        Require(ads.Requests==1,"interstitial cooldown");
        foreach(bool ready in new[]{false,true})
        {
            g=new Game { Ads=ads };
            ads.Available=ready;
            g.Load("0,2,1,,4,0");
            g.Start(0);
            Win(g); g.Accept();
            if(ready) ads.Finish(false);
            Require(g.Level==1 && !g.AdBusy && g.Page==Page.Play,"no fill or show failure");
        }
        Console.WriteLine("Reward, skip, checkpoint, save, cooldown, no fill and fifth-clear ads OK");
    }

    static void Main()
    {
        CheckSurfaces();
        CheckSettings();
        CheckAds();
        Require(Course.Count==180,"expected 180 stages");
        string index=System.IO.File.ReadAllText("Assets/Resources/Sky/ArtIndex.txt");
        int peak=0,samples=0;
        var regions=new Dictionary<string,Region>();
        foreach(string line in index.Split('\n'))
        {
            if(line.Trim().Length==0) continue;
            string[] a=line.Split('|');
            var rect=new Region(int.Parse(a[1]),int.Parse(a[2]),int.Parse(a[3]),int.Parse(a[4]));
            Require(rect.X>=0 && rect.Y>=0 && rect.X+rect.W<=2048 && rect.Y+rect.H<=1024,"outside atlas "+a[0]);
            foreach(var b in regions.Values)
                Require(rect.X+rect.W<=b.X || rect.Y+rect.H<=b.Y || b.X+b.W<=rect.X || b.Y+b.H<=rect.Y,"overlap "+a[0]);
            regions.Add(a[0],rect);
        }
        foreach(string key in new[]{"paper","ball","spent","dash","slab","fragile","flag","spikes"})
            Require(regions.ContainsKey(key),"missing sketch "+key);
        try { PhoneCheck.Verify(index,regions); }
        catch(Exception e) { Require(false,e.Message); }
        Action<Game> sample=delegate(Game session)
        {
            int count=0;
            bool ball=false;
            var view=new View(session,index,delegate(Region src,float x,float y,float w,float h,float alpha)
            {
                count++;
                Require(w>0 && h>0 && alpha>=0 && alpha<=1,"invalid draw");
                if(session.Run!=null && src.Equals(regions[session.Run.Charged?"ball":"spent"])) ball=true;
            });
            for(int layout=0;layout<4;layout++)
            {
                count=0;
                ball=false;
                if(layout==1) view.Fit(1080,2412,72,36);
                if(layout==2) view.Fit(904,2316,0,0);
                if(layout==3) view.Fit(2012,2012,84,56,44,20);
                view.Draw();
                Require(count<=128 && count>4,"ink batch limit");
                if(session.Page==Page.Play) Require(ball,"missing player");
                peak=Math.Max(peak,count);
                samples++;
            }
        };
        sample(new Game());
        var drawing=new Game();
        drawing.Start(0);
        Pad first=drawing.Run.Pads[0];
        foreach(Kind kind in new[]{Kind.Cloud,Kind.Solid,Kind.Fragile,Kind.Ferry,Kind.Thorns,Kind.Goal})
        {
            first.Kind=kind;
            bool baseShown=false,detailShown=false;
            var view=new View(drawing,index,delegate(Region src,float x,float y,float w,float h,float alpha)
            {
                if(Math.Abs(y+h/2-734)<=8 && w==first.Width)
                    baseShown=src.Equals(regions[kind==Kind.Solid?"slab":kind==Kind.Fragile?"fragile":"dash"]);
                if(kind==Kind.Thorns && src.Equals(regions["spikes"])) detailShown=true;
                if(kind==Kind.Ferry && src.Equals(regions["move"])) detailShown=true;
                if(kind==Kind.Goal && src.Equals(regions["flag"])) detailShown=true;
            });
            view.Draw();
            Require(baseShown,"wrong pad drawing "+kind);
            if(kind==Kind.Thorns || kind==Kind.Ferry || kind==Kind.Goal) Require(detailShown,"missing marker "+kind);
        }
        int solids=0, returns=0;
        var shapes = new HashSet<string>();
        int landings = 0, ferries = 0, broken = 0, thorns = 0;
        for (int level = 0; level < Course.Count; ++level)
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
            if(level>=60)
            {
                int high=0,narrow=0,hazards=0;
                foreach(Pad p in r.Pads)
                {
                    if(p.High) high++;
                    if(p.Width<=78) narrow++;
                    if(p.Kind==Kind.Thorns || p.Kind==Kind.Fragile || p.Kind==Kind.Ferry) hazards++;
                }
                Require(r.Pads.Length>=22 && high>=5 && narrow>=6 && hazards>=8,
                    "missing challenge in course "+(level+1));
            }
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
        Console.WriteLine("{0} unique courses, {1} stars, {2} climbs",Course.Count,Course.Count*3,landings);
        Require(returns>=20,"missing vertical returns");
        Console.WriteLine("Solids {0}, vertical returns {1}",solids,returns);
        Require(ferries>0 && broken>0 && thorns>0,"missing obstacle");
        Console.WriteLine("Ferries {0}, collapsed {1}, spikes {2}",ferries,broken,thorns);

        // Sample input only once per rendered frame, including the jump edge.
        foreach(int fps in new[]{30,60,90,120})
        {
            var timing=new Game();
            timing.Start(0);
            for(int i=0;i<fps;i++) timing.Tick(1f/fps,0,false);
            Require(Math.Abs(timing.Run.Time-1)<Run.Dt+0.0001f, "clock drift at "+fps+" FPS");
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
        Console.WriteLine("Notebook samples {0}, peak quads {1}",samples,peak);

        // At 30 Hz these thresholds shift the second jump by about one frame.
        foreach(int threshold in new[]{0,145})
        for(int level=60;level<Course.Count;level++)
        {
            var r=new Run(level);
            for(int frame=0;frame<1800 && r.End==Result.None;frame++)
            {
                int axis=Pilot.Axis(r);
                bool tap=r.Charged && r.Pads[r.Last+1].High && r.Speed<threshold;
                for(int j=0;j<4;j++) r.Step(axis,j==0 && tap);
            }
            Require(r.End==Result.Clear && r.Stars==3,"jump tolerance "+(level+1));
        }
        Console.WriteLine("Early and late taps cleared all 120 challenge courses");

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
        int writes=0;
        game.Store=delegate { writes++; };
        game.Record(0,3,11);
        game.Record(0,1,15);
        game.Record(0,0,10);
        Require(writes==2,"saved an unchanged score");
        game.Press(Button.Audio);
        Require(writes==3,"mute setting not saved");
        var copy = new Game();
        copy.Load(game.Save());
        Require(copy.Best[0] == 3 && copy.Times[0] == 10 && copy.Unlocked == 1, "save");
        for(int i=1;i<60;i++) copy.Record(i,0,9);
        var imported=new Game();
        imported.Load(copy.Save());
        Require(imported.Unlocked==60 && imported.World==6 && imported.Best[0]==3 &&
            imported.Times[59]==9,"legacy save must open stage 61");
        imported.Accept();
        Require(imported.Level==60 && imported.Page==Page.Play,"resume stage 61");
        for(int i=60;i<Course.Count;i++) copy.Record(i,3,18);
        int last=Course.Count-1;
        var restored=new Game();
        restored.Load(copy.Save());
        Require(restored.Unlocked==last && restored.Times[last]==18 && restored.Best[last]==3,"final save");
        copy=restored;
        copy.Start(last);
        while (copy.Page==Page.Play && copy.Run.Time<60)
        {
            Run r=copy.Run;
            copy.Tick(Run.Dt,Pilot.Axis(r),Pilot.Tap(r));
        }
        Require(copy.Page==Page.Won,"ending");
        copy.Accept();
        Require(copy.Page==Page.Map,"exit last course");
        Run completed=copy.Run;
        copy.Start(last);
        Require(completed==copy.Run && copy.Run.End==Result.None && copy.Run.Charged &&
            copy.Run.Last==0 && copy.Run.Stars==0 && copy.Run.Time==0 && copy.Run.Camera==0 &&
            copy.Run.X==270 && copy.Run.Y==0 && copy.Run.PreviousX==270 && copy.Run.PreviousY==0,
            "retry must reset the existing run");
        var baseline=Course.Make(last);
        for(int i=0;i<baseline.Length;i++)
        {
            Pad p=copy.Run.Pads[i];
            Require(!p.Gone && p.BreakAt==0 && p.X==baseline[i].X && p.Star==baseline[i].Star,
                "retry failed to restore pad "+i);
        }
        while(copy.Page==Page.Play && copy.Run.Time<60)
            copy.Tick(Run.Dt,Pilot.Axis(copy.Run),Pilot.Tap(copy.Run));
        Require(copy.Page==Page.Won && copy.Run.Stars==3,"replay after retry");
        Console.WriteLine("Input, fall, pause, retry and progress OK");
    }
}
