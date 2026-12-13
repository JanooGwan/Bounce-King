using System;

namespace Sky
{
    public enum Result { None, Fall, Spike, Clear }
    public enum Cue { Bounce, Jump, Star, Crack, Fail, Win, Tap }

    public sealed class Run
    {
        public const float Dt = 1f/120;
        public readonly Pad[] Pads;
        public float X = 270, Y, Speed = 842, Camera, Time, LastBounce, LastStar = -1, LastJump = -1;
        public int Stars, Last;
        public bool Charged = true;
        public Result End;
        public Action<Cue> Sound;

        public Run(int level) { Pads = Course.Make(level); }

        void Play(Cue cue) { if (Sound != null) Sound(cue); }

        // Y tracks the bottom of the ball. Only descending top crossings can recharge it.
        public void Step(int axis, bool tap)
        {
            if (End != Result.None) return;
            Time += Dt;
            if (tap && Charged)
            {
                Speed = 770;
                LastJump = Time;
                Charged = false;
                Play(Cue.Jump);
            }

            X = Math.Max(21, Math.Min(519, X + axis*315*Dt));
            float previous = Y;
            Speed -= 2220*Dt;
            Y += Speed*Dt;
            Camera = Math.Max(Camera, Y-238);
            if (Y+42 < Camera-226) { End=Result.Fall; Play(Cue.Fail); return; }

            for (int i=0; i<Pads.Length; i++)
            {
                Pad p = Pads[i];
                if (p.Gone) continue;
                if (p.Kind == Kind.Ferry) p.X = p.Origin + 42*(float)Math.Sin(Time*2.4 + i);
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
                if (Speed >= 0 || previous < p.Y || dy > 0 || Math.Abs(dx)>p.Width/2+6) continue;

                Last = i;
                Y = p.Y;
                LastBounce = Time;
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
