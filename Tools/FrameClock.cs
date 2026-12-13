using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

// Schedule against elapsed time rather than adding draw duration to each frame.
// Only one callback can be outstanding, even when the UI thread is stalled.
sealed class FrameClock : IDisposable
{
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern SafeWaitHandle CreateWaitableTimerEx(IntPtr attributes,string name,uint flags,uint access);
    [DllImport("kernel32.dll")]
    static extern bool SetWaitableTimer(SafeWaitHandle timer,ref long due,int period,
        IntPtr callback,IntPtr state,bool resume);

    readonly Thread thread;
    readonly Control owner;
    readonly MethodInvoker render;
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    volatile bool stopping,paused;

    // Page changes arrive on the UI thread even when the worker is asleep.
    public bool Paused
    {
        get { return paused; }
        set
        {
            if(paused==value) return;
            paused=value;
            if(!paused) wake.Set();
        }
    }

    int pending;

    public FrameClock(Control control,Action tick)
    {
        owner=control;
        render=delegate
        {
            try { if(!stopping && !paused) tick(); }
            finally { Interlocked.Exchange(ref pending,0); }
        };
        thread=new Thread(Loop) { IsBackground=true,Name="Bounce King frame clock" };
        thread.Start();
    }

    void Loop()
    {
        // A high-resolution timer avoids spinning or changing the system timer period.
        using(var timer=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x00100002))
        using(var signal=new AutoResetEvent(false))
        {
            if(!timer.IsInvalid) signal.SafeWaitHandle=timer;
            var clock=Stopwatch.StartNew();
            const double step=1000.0/Sky.Game.MaxFps;
            double next=step;
            while(!stopping)
            {
                if(paused)
                {
                    wake.WaitOne();
                    next=clock.Elapsed.TotalMilliseconds+step;
                    continue;
                }
                double remaining=next-clock.Elapsed.TotalMilliseconds;
                if(remaining>0)
                {
                    long due=-Math.Max(1,(long)(remaining*10000));
                    if(!timer.IsInvalid && SetWaitableTimer(timer,ref due,0,IntPtr.Zero,IntPtr.Zero,false))
                        signal.WaitOne(35);
                    else Thread.Sleep(Math.Max(1,(int)remaining));
                    continue;
                }
                next+=step;
                if(next<=clock.Elapsed.TotalMilliseconds) next=clock.Elapsed.TotalMilliseconds+step;
                if(Interlocked.Exchange(ref pending,1)==0)
                {
                    try { owner.BeginInvoke(render); }
                    catch(InvalidOperationException) { break; } // Window handle closed.
                }
            }
        }
    }

    public void Dispose()
    {
        stopping=true;
        wake.Set();
        thread.Join();
        wake.Dispose();
    }
}
