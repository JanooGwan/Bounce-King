using System;

namespace Sky
{
    public enum Kind { Cloud, Ferry, Fragile, Thorns, Goal }

    public sealed class Pad
    {
        public float X, Y, Width, Origin, SpikeOffset;
        public Kind Kind;
        public bool Star, Gone, High;
        public float BreakAt;
    }

    public static class Course
    {
        public const int Count = 60;
        // Seven lanes, read from launch to flag. Three-lane crossings need an air jump.
        // The strings fix each route independently of the frame rate and replay count.
        static readonly string[] Routes = {
            "345432123", "32123456543", "34201245423", "32456531023", "35312464213",
            "312453102435", "346420135423", "320246531023", "354213564203", "31356420134653",
            "34532102453543", "32102356453123", "34213564310243", "31024643124563", "35643102464313",
            "31352465310243", "36421354631023", "32032564642103", "354201356420243", "302464135641303",
            "342013564310243", "324563124653123", "312464203546423", "353102464310253", "364201324564103",
            "302456310235643", "3453103146531023", "3201356420313563", "3564203146352031", "31364631024642013",
            "3420356410245313", "3203146531203563", "3642013563202463", "3102356431354203", "3542013645310243",
            "30253642013564213", "34631302465310243", "32135642032536423", "35310245364631023", "310246420353135643",
            "32465310243135643", "35642013531024643", "30245631023564103", "34531364203564123", "32013564310253643",
            "364203253642013563", "312453024653102463", "353102464203531243", "320364201353102463", "3631024642035642013",
            "310246420356431253", "345312463103564203", "302536431356420313", "356420135642031253", "321364203531024653",
            "3642035310246431023", "3024631356420313563", "3464203253642013523", "3103564203642013563", "3631036420135642031363"
        };

        public static Pad[] Make(int level)
        {
            string path = Routes[level];
            int world = level/10;
            var pads = new Pad[path.Length];
            float height = 0;
            for (int i=0; i<path.Length; i++)
            {
                Pad p = pads[i] = new Pad();
                int lane = path[i]-'0';
                int delta = i == 0 ? 0 : path[i]-path[i-1];
                int beat = (level*7 + i*3) % 11;
                p.High = Math.Abs(delta) >= 3 || (level >= 2 && i >= 3 && beat <= world/2);
                if (i > 0) height += p.High ? 195 + beat*4 : 108 + beat*2 + world*2;
                p.Y = height;
                p.Origin = p.X = 270 + (lane-3)*68;
                p.Width = i == 0 ? 216 : Math.Min(132, 136-world*9-beat*2);
                p.Star = i == path.Length/4 || i == path.Length/2 || i == 3*path.Length/4;
                if (i == path.Length-1) { p.Kind=Kind.Goal; p.Width=132; }
                else if (i > 1)
                {
                    if (level >= 20 && beat < (world >= 4 ? 3 : 2))
                    {
                        p.Kind=Kind.Thorns;
                        p.Width=132;
                        p.SpikeOffset=delta>0 ? 48 : -48;
                    }
                    else if (level >= 10 && (beat == 4 || beat == 6 || (world>=3 && beat==8)))
                        p.Kind=Kind.Fragile;
                    else if (level >= 4 && lane>0 && lane<6 && (beat==3 || beat==5 || beat==9))
                        p.Kind=Kind.Ferry;
                }
            }
            return pads;
        }
    }
}
