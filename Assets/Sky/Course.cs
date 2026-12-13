using System;

namespace Sky
{
    public enum Kind { Cloud, Ferry, Fragile, Thorns, Goal, Solid }

    public sealed class Pad
    {
        public float X, Y, Width, Origin, SpikeOffset;
        public Kind Kind;
        public bool Star, Gone, High;
        public float BreakAt;
        public bool Solid { get { return Kind==Kind.Solid; } }
    }

    public static class Course
    {
        public const int Count = 60;
        // Read from launch to goal. 0..6 are pass-through lanes, A..G are solid
        // in the same lanes. e.g. 3D asks for a detour around an overhead slab.
        static readonly string[] Routes = {
            "35D12E53", "31D54C13", "352E20C35", "314C46E31", "35D14C02E3",
            "314D024G42", "35D1B35F31", "324E20C4E63", "3146E31B352", "353D14D02C53",
            "35D1B24G4C13", "324E531D02E53", "31D53B24E6313", "353D124G42C03", "324F3D10C4E63",
            "314E20C3F6E23", "35F31D4G42C03", "302E6E31B25D3", "354C0C4E63D13", "31B353D02E46D13",
            "352C0D42C14E63", "31D63D14F30C43", "324G4C13D52C03", "35F31B24G3D1353", "314C03D46E35C13",
            "353B20C5F31D423", "320C4E631D35F23", "35D14E20C36D143", "31B24G42C03D463", "354C02E46D31B253",
            "32C46D14D30C463", "31D46E203D52C03", "35D20C46E31B253", "31B3F6D31D52C03", "353D14C03D64C13",
            "30C4E63B24G3D13", "364C02E35D10C453", "31D53D02C46E31B3", "35F31D46D20C35F3", "324E6D31B24G42C03",
            "35D20C46D31B25F3", "31D46E31B25D02C3", "324G3D10C46E31D3", "353D02C46D35F31B3", "31B25D03D64C13D53",
            "36D31B24G4C03D143", "35F31D46D02E53B13", "30C4E63B24G3D14D3", "31D52C0D36D31B253", "354C02E46D31B24E63",
            "31D53B24G3D02C46D3", "35D20C46D31B25D13", "32C46D14D30C46D31B3", "353D10C46D32C03D53", "31B35D20C46D31B25D3",
            "36D31B24G42C03D64C13", "30C4E63B25D03D46D31B3", "35F31D46D20C35D10C453", "31D52C03D46D31B24G3D13", "353D02E46D31B25D03D64C13"
        };

        static int Lane(char c) { return c>='A' ? c-'A' : c-'0'; }

        public static Pad[] Make(int level)
        {
            string path=Routes[level];
            int world=level/10;
            var pads=new Pad[path.Length];
            float height=0;
            for(int i=0;i<path.Length;i++)
            {
                Pad p=pads[i]=new Pad();
                int lane=Lane(path[i]);
                int delta=i==0?0:lane-Lane(path[i-1]);
                int beat=(level*7+i*3)%11;
                bool solid=path[i]>='A';
                bool turn=solid && delta==0;
                bool runway=i+1<path.Length && path[i+1]>='A' && Lane(path[i+1])==lane;
                p.High=turn || Math.Abs(delta)>=3 || (world>=2 && i>2 && beat==7);
                // Leave room at the first apex to move around the slab before jumping.
                if(i>0) height+=p.High ? 218+beat*2 : 112+beat*2+world*2;
                p.Y=height;
                p.Origin=p.X=270+(lane-3)*68;
                p.Width=i==0?196:Math.Min(126,132-world*7-beat*2);
                p.Star=i==path.Length/4 || i==path.Length/2 || i==3*path.Length/4;

                if(i==path.Length-1) { p.Kind=Kind.Goal; p.Width=126; }
                else if(solid)
                {
                    p.Kind=Kind.Solid;
                    p.Width=Math.Abs(delta)==1?78:turn?96:116-4*world;
                }
                else if(runway) p.Width=lane==0 || lane==6 ? 128 : 158;
                else if(i>1)
                {
                    if(level>=20 && beat<(world>=4?4:3))
                    {
                        p.Kind=Kind.Thorns;
                        p.Width=132;
                        p.SpikeOffset=delta>0 ? 48 : -48;
                    }
                    else if(level>=10 && (beat==4 || beat==6 || beat==8))
                        p.Kind=Kind.Fragile;
                    else if(level>=4 && lane>0 && lane<6 && (beat==3 || beat==5 || beat==9))
                        p.Kind=Kind.Ferry;
                }
            }
            return pads;
        }
    }
}
