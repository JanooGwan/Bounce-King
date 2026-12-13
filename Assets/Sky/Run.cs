using System;

namespace Sky
{
    public enum Result { None, Fall, Spike, Clear }
    public enum Cue { Bounce, Jump, Star, Crack, Fail, Win, Tap }

    public sealed class Run
    {
        public const float Dt = 1f/120;
        public const float Radius = 18, Slab = 16;
        public readonly Pad[] Pads;
        public float X,Y,Speed,Camera,Time,LastStar;
        public float PreviousX,PreviousY,PreviousCamera;
        public int Stars, Last;
        public bool Charged;
        public bool Revived { get; private set; }
        int checkpoint;
        public Result End;
        public Action<Cue> Sound;

        internal int FirstPad { get; private set; }
        internal int PadLimit { get; private set; }

        public Run(int level)
        {
            Pads=Course.Make(level);
            ResetBall();
        }

        internal void Restart()
        {
            for(int i=0;i<Pads.Length;i++) Pads[i].Reset(i,Pads.Length);
            ResetBall();
        }

        void ResetBall()
        {
            X=PreviousX=270;
            Y=PreviousY=Camera=PreviousCamera=Time=0;
            Speed=842;
            LastStar=-1;
            Charged=true;
            End=Result.None;
            Revived=false;
            checkpoint=0;
            FirstPad=PadLimit=Last=Stars=0;
            AdvanceWindow();
        }

        internal void Revive()
        {
            if(Revived || (End!=Result.Fall && End!=Result.Spike)) return;
            Revived=true;
            // Keep picked stars and the moving platforms' clock. A broken pad
            // above the checkpoint must be usable again to finish the route.
            for(int i=checkpoint;i<Pads.Length;i++)
            {
                Pad p=Pads[i];
                if(p.Kind==Kind.Fragile) { p.Gone=false; p.BreakAt=0; }
                if(p.Kind==Kind.Ferry) p.X=p.FerryX(Time,i);
            }
            Last=checkpoint;
            X=PreviousX=Pads[checkpoint].X;
            Camera=PreviousCamera=Y=PreviousY=Pads[checkpoint].Y;
            FirstPad=PadLimit=0;
            AdvanceWindow();
            Speed=842;
            Charged=true;
            LastStar=-1;
            End=Result.None;
        }

        // Pads are ordered by height and the camera can only climb. Include
        // the base 16:9 render range (-306..779) plus one step of interpolation slack.
        // A falling ball is out at camera - 262, before any pad is retired.
        void AdvanceWindow()
        {
            while(FirstPad<PadLimit && Pads[FirstPad].Y<Camera-320) FirstPad++;
            while(PadLimit<Pads.Length && Pads[PadLimit].Y<=Camera+800) PadLimit++;
        }

        void Play(Cue cue) { if (Sound != null) Sound(cue); }

        void Move(int axis)
        {
            float x=Math.Max(Radius,Math.Min(540-Radius,X+axis*315*Dt));
            Speed-=2220*Dt;
            float y=Y+Speed*Dt;
            for(int i=FirstPad;i<PadLimit;i++)
            {
                Pad p=Pads[i];
                if(!p.Solid) continue;
                float limit=p.Width/2+Radius;
                float ceiling=p.Y-Slab-2*Radius;
                // Resolve the sides before vertical crossings. Sliding up an edge
                // still allows steering over the top once the foot clears it.
                if(Y>ceiling && Y<p.Y && Math.Abs(x-p.X)<limit)
                    x=p.X+(X<p.X?-limit:limit);
                if(Y<=ceiling && y>ceiling && Math.Abs(x-p.X)<limit)
                {
                    y=ceiling;
                    Speed=-Math.Max(100,Speed*0.4f);
                    Play(Cue.Crack);
                }
            }
            X=x;
            Y=y;
        }

        // Y tracks the bottom of the ball. Only descending top crossings can recharge it.
        public void Step(int axis, bool tap)
        {
            if (End != Result.None) return;
            Time += Dt;
            if (tap && Charged)
            {
                Speed = 770;
                Charged = false;
                Play(Cue.Jump);
            }

            PreviousX=X;
            PreviousY=Y;
            PreviousCamera=Camera;
            Move(axis);
            Camera = Math.Max(Camera, Y-238);
            if (Y+2*Radius < Camera-226) { End=Result.Fall; Play(Cue.Fail); return; }

            if(Camera!=PreviousCamera) AdvanceWindow();
            for(int i=FirstPad;i<PadLimit;i++)
            {
                Pad p = Pads[i];
                if (p.Gone) continue;
                if (p.Kind == Kind.Ferry) p.X = p.FerryX(Time,i);
                if (p.BreakAt > 0 && Time >= p.BreakAt) { p.Gone = true; continue; }
                float dx = X-p.X, dy = Y-p.Y;
                if (p.Kind == Kind.Thorns && dy > -34 && dy < 27 &&
                    Math.Abs(dx-p.SpikeOffset) < 26)
                {
                    End = Result.Spike;
                    Play(Cue.Fail);
                    return;
                }
                if (p.Star && dx*dx + (dy-38)*(dy-38) < 39*39)
                {
                    p.Star = false;
                    Stars++;
                    LastStar = Time;
                    Play(Cue.Star);
                }
                float edge=p.Width/2+(p.Solid?Radius:6);
                if (Speed >= 0 || PreviousY < p.Y || dy > 0 || Math.Abs(dx)>=edge) continue;

                Last = i;
                if(p.Kind==Kind.Cloud || p.Kind==Kind.Solid || p.Kind==Kind.Ferry) checkpoint=i;
                Y = p.Y;
                Speed = 842;
                Charged = true;
                if (p.Kind == Kind.Goal) { End = Result.Clear; Play(Cue.Win); }
                else if (p.Kind == Kind.Fragile) { p.BreakAt = Time+0.27f; Play(Cue.Crack); }
                else Play(Cue.Bounce);
                break;
            }
        }
    }
}
