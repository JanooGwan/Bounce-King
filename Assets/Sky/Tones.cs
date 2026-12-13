using System;

namespace Sky
{
    public static class Tones
    {
        public const int Rate=22050;

        // Short pitch envelopes for the ball, stars and finish fanfare.
        public static float[] Make(Cue cue)
        {
            float[] notes;
            switch(cue)
            {
                case Cue.Bounce: notes=new[]{392f}; break;
                case Cue.Jump: notes=new[]{530f,790f}; break;
                case Cue.Star: notes=new[]{988f,1319f,1568f}; break;
                case Cue.Crack: notes=new[]{190f,127f}; break;
                case Cue.Fail: notes=new[]{392f,330f,247f,165f}; break;
                case Cue.Win: notes=new[]{523f,659f,784f,1047f,1319f,1568f}; break;
                default: notes=new[]{660f}; break;
            }
            int span=cue==Cue.Win || cue==Cue.Fail ? 2440 : 1490;
            float[] samples=new float[notes.Length*span];
            for(int i=0;i<samples.Length;i++)
            {
                float t=(i%span)/(float)span;
                double phase=2*Math.PI*notes[i/span]*t*span/Rate;
                if(cue==Cue.Bounce) phase*=0.8+0.42*t;
                samples[i]=(float)(Math.Sin(phase)*Math.Sin(t*Math.PI)*(1-t)*0.31);
            }
            return samples;
        }
    }
}
