using System;
using Sky;

// Uses the same horizontal and tap inputs as a player. No teleports or special physics.
static class Pilot
{
    public static int Axis(Run r)
    {
        Pad start=r.Pads[r.Last], next=r.Pads[r.Last+1];
        float aim=next.X;
        if(next.Solid && r.Y<next.Y && r.Speed>0)
        {
            // Take the open side of the slab. On a vertical return, go towards mid-screen.
            int side=Math.Sign(start.Origin-next.Origin);
            if(side==0) side=next.X<270?1:-1;
            aim+=side*(next.Width/2+Run.Radius+12);
        }
        return Math.Abs(aim-r.X)<2 ? 0 : Math.Sign(aim-r.X);
    }

    public static bool Tap(Run r)
    {
        return r.Pads[r.Last+1].Y-r.Pads[r.Last].Y>160 && r.Charged && r.Speed<80;
    }
}
