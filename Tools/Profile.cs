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

    [STAThread]
    static void Main()
    {
        var game=new Game();
        game.Start(0);
        using(var window=new Control())
        using(var frame=new Bitmap(540,960))
        using(var surface=Graphics.FromImage(frame))
        using(var painter=new Painter(game))
        {
            window.CreateControl();
            var intervals=new List<double>();
            var draws=new List<double>();
            painter.Draw(surface,1);
            var watch=Stopwatch.StartNew();
            double previous=0;
            using(new FrameClock(window,delegate
            {
                double now=watch.Elapsed.TotalMilliseconds;
                intervals.Add(now-previous);
                previous=now;
                Run r=game.Run;
                game.Tick(1f/60,Pilot.Axis(r),Pilot.Tap(r));
                painter.Draw(surface,1);
                draws.Add(watch.Elapsed.TotalMilliseconds-now);
                if(draws.Count==180) Application.ExitThread();
            })) Application.Run();
            Stats("Frame interval",intervals);
            Stats("Update and draw",draws);
        }
    }
}
