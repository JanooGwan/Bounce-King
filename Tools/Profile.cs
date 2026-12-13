using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Sky;

// Profile the same message pump, clock, simulation and renderer offscreen.
// Excludes monitor presentation and audio. The test does not read or write saves.
static class Profile
{
    static void Stats(string name,List<double> samples)
    {
        double sum=0;
        int late=0;
        samples.Sort();
        foreach(double value in samples) { sum+=value; if(value>24) late++; }
        Console.WriteLine("{0}: mean {1:F2} ms, p95 {2:F2} ms, max {3:F2} ms, >24 ms {4}/{5}",
            name,sum/samples.Count,samples[samples.Count*95/100],samples[samples.Count-1],late,samples.Count);
    }

    // Fixed workloads so the physics and menu costs can be compared without
    // depending on a monitor refresh rate, vsync, or file system latency.
    static void Measure(string label,int count,Action work)
    {
        work();
        var watch=new Stopwatch();
        long allocated=GC.GetAllocatedBytesForCurrentThread();
        watch.Start();
        for(int i=0;i<count;i++) work();
        watch.Stop();
        long bytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
        Console.WriteLine("{0} x{1}: {2:F2} ms; {3} managed bytes",label,count,
            watch.Elapsed.TotalMilliseconds,bytes);
    }

    static void Workloads()
    {
        var game=new Game { Unlocked=Course.Count-1 };
        int last=Course.Count-1;
        Measure("Restart stage 180",10000,delegate { game.Start(last); });
        Measure("Play through stage 180",200,delegate
        {
            game.Start(last);
            Run r=game.Run;
            for(int i=0;i<7200 && r.End==Result.None;i++) r.Step(Pilot.Axis(r),Pilot.Tap(r));
            if(r.End!=Result.Clear || r.Stars!=3) throw new Exception("incomplete run");
        });
        for(int i=0;i<Course.Count;i++) game.Record(i,3,15);
        int saves=0;
        game.Store=delegate { saves++; };
        Measure("Repeat without a new record",500,delegate { game.Record(last,2,20); });
        Console.WriteLine("Save callbacks including warmup: "+saves);
        var view=new Sky.View(game,System.IO.File.ReadAllText("Assets/Resources/Sky/ArtIndex.txt"),
            delegate { });
        game.Press(Sky.Button.Map);
        Measure("Map layout",1000,view.Draw);
        game.Start(last);
        Measure("Gameplay layout",10000,view.Draw);
    }

    [STAThread]
    static void Main()
    {
        Workloads();
        var game=new Game { Unlocked=Course.Count-1 };
        game.Start(Course.Count-1);
        using(var window=new Control())
        using(var frame=new Bitmap(540,960))
        using(var surface=Graphics.FromImage(frame))
        using(var painter=new Painter(game))
        {
            window.CreateControl();
            var intervals=new List<double>(3*Game.MaxFps);
            var draws=new List<double>(3*Game.MaxFps);
            painter.Draw(surface,1);
            var watch=Stopwatch.StartNew();
            double previous=0;
            using(new FrameClock(window,delegate
            {
                double now=watch.Elapsed.TotalMilliseconds;
                intervals.Add(now-previous);
                previous=now;
                Run r=game.Run;
                game.Tick(1f/Game.MaxFps,Pilot.Axis(r),Pilot.Tap(r));
                painter.Draw(surface,1);
                draws.Add(watch.Elapsed.TotalMilliseconds-now);
                if(draws.Count==3*Game.MaxFps) Application.ExitThread();
            })) Application.Run();
            Stats("Frame interval (target "+Game.MaxFps+" FPS)",intervals);
            Stats("Update and draw",draws);
        }
    }
}
