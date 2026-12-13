using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sky
{
    public struct Region
    {
        public int X,Y,W,H;
        public Region(int x,int y,int w,int h) { X=x; Y=y; W=w; H=h; }
        public bool Flat { get { return W==12 && H==12; } }
    }

    // Both front ends use the same portrait coordinates for artwork and input.
    public sealed class View
    {
        public delegate void Blit(Region src,float x,float y,float w,float h,float opacity);
        readonly Dictionary<string,Region> sprites=new Dictionary<string,Region>();
        readonly Blit blit;
        readonly Game game;
        struct Target { public float X,Y,W,H; public Button Id; }
        readonly List<Target> targets=new List<Target>(16);
        static readonly string[] Worlds={"구름 초원","벚꽃 노을","비취 폭포","달빛 탑","오로라 빙하","별의 왕국"};
        static readonly string[] Paper={"bg0","bg1","bg2","bg3","bg4","bg5"};

        public View(Game state,string index,Blit draw)
        {
            game=state;
            blit=draw;
            foreach(string line in index.Split('\n'))
            {
                if(line.Trim().Length==0) continue;
                string[] a=line.Split('|');
                sprites.Add(a[0],new Region(int.Parse(a[1]),int.Parse(a[2]),int.Parse(a[3]),int.Parse(a[4])));
            }
        }

        public Button Hit(float x,float y)
        {
            if(x<0 || x>=540 || y<0 || y>=960) return Button.None;
            foreach(Target t in targets)
                if(Math.Abs(t.X-x)<=t.W/2 && Math.Abs(t.Y-y)<=t.H/2) return t.Id;
            return game.Page==Page.Play ? Button.Jump : Button.None;
        }

        void Area(Button id,float x,float y,float w,float h)
        {
            targets.Add(new Target {Id=id,X=x,Y=y,W=w,H=h});
        }

        void Pic(string key,float x,float y,float w,float h,float alpha=1)
        {
            blit(sprites[key],x-w/2,y-h/2,w,h,alpha);
        }

        void Label(string key,float x,float y,float height)
        {
            Region src=sprites[key];
            Pic(key,x,y,src.W*height/src.H,height);
        }

        void Number(string s,float x,float y,float h,bool white=false)
        {
            float width=0;
            foreach(char c in s) width+=c=='.'?h*0.36f:h*0.78f;
            x-=width/2;
            foreach(char c in s)
            {
                float w=c=='.'?h*0.36f:h*0.78f;
                string key=white?"on"+c:c.ToString();
                Label(key,x+w/2,y,h);
                x+=w;
            }
        }

        void Bar(Button id,string caption,float x,float y,float w,float h,bool primary=false)
        {
            Pic(primary?"action":w<200?"option":"secondary",x,y,w,h);
            Label(primary?"on"+caption:caption,x,y,h<70?21:25);
            Area(id,x,y,w,h);
        }

        void Icon(Button id,string icon,float x,float y,float d)
        {
            Pic(icon,x,y,d,d);
            Area(id,x,y,76,76);
        }

        void Stars(int got,float x,float y,float size)
        {
            for(int i=0;i<3;i++) Pic(i<got?"star":"empty",x+(i-1)*size*1.32f,y,size,size);
        }

        public void Draw()
        {
            targets.Clear();
            Pic(Paper[game.World],270,480,540,960);
            if(game.Page==Page.Home) Home();
            else if(game.Page==Page.Map) Map();
            else
            {
                Field(game.Run);
                if(game.Page!=Page.Play) Overlay(game.Run);
            }
        }

        void Home()
        {
            int total=0;
            foreach(int n in game.Best) total+=n;
            Pic("star",62,63,26,26);
            Number(total+"/180",142,63,22);
            Icon(Button.Audio,game.Muted?"silent":"sound",471,63,38);
            Pic("BOUNCE",270,197,444,73);
            Pic("KING",181,282,264,73);
            Pic("accent",342,306,23,23);

            // One parabolic arc between two ledges, traced by the title ball.
            for(int i=1;i<15;i++)
            {
                float t=i/15f;
                Pic("dot",111+310*t,569-61*t-472*t*(1-t),4,4);
            }
            float phase=game.Clock%2.6f/1.3f;
            float u=phase>1?2-phase:phase;
            Pic("ink",111,600,126,16);
            Pic("pass",421,535,132,10);
            Pic("ball",111+310*u,569-61*u-472*u*(1-u),46,46);
            Bar(Button.Accept,game.Unlocked>0?"이어하기":"시작하기",270,720,436,80,true);
            Bar(Button.Map,"코스 선택",270,818,436,80);
        }

        void Map()
        {
            Icon(Button.Home,"left",59,59,36);
            Icon(Button.Audio,game.Muted?"silent":"sound",481,59,36);
            Label("코스 선택",270,60,25);
            Label(Worlds[game.World],270,172,37);
            if(game.World>0) Icon(Button.Previous,"left",66,172,36);
            if(game.World<5) Icon(Button.Next,"right",474,172,36);
            for(int i=0;i<10;i++)
            {
                int index=game.World*10+i;
                bool locked=index>game.Unlocked, current=index==game.Unlocked;
                float x=162+i%2*216;
                float y=291+i/2*118;
                Pic(current?"tileOn":"tile",x,y,200,100,locked?0.52f:1);
                Number((index+1).ToString("00"),x-47,y,27,current);
                if(locked) Pic("lock",x+46,y,18,22);
                else
                {
                    Stars(game.Best[index],x+38,y,22);
                    Area(Button.Stage+i,x,y,200,100);
                }
            }
            Label("WORLD",237,893,15);
            Number((game.World+1)+"/6",318,893,19);
        }

        string Hint()
        {
            if(game.Level==0)
            {
                if(game.Run.Last==1) return "실선은 옆으로 돌아서";
                return game.Run.Time>3.5f?"점선은 아래에서 통과":"좌우 이동  /  탭으로 한 번 더 점프";
            }
            if(game.Level==1) return "실선은 옆으로 돌아서";
            if(game.Level==2) return "높은 곳은 정점에서 한 번 더";
            if(game.Level==4) return "화살표는 이동 발판";
            if(game.Level==6) return "옆으로 나가서 점프 후 복귀";
            if(game.Level==10) return "주황 발판은 한 번만";
            if(game.Level==20) return "빨간 가시는 피하기";
            return null;
        }

        void Field(Run r)
        {
            float t=game.Fraction;
            float baseY=734+r.PreviousCamera+(r.Camera-r.PreviousCamera)*t;
            foreach(Pad p in r.Pads)
            {
                float y=baseY-p.Y;
                if(p.Gone || y< -45 || y>1040) continue;
                float x=p.X;
                if(p.Solid) Pic("ink",x,y+Run.Slab/2,p.Width,Run.Slab);
                else
                {
                    float w=p.BreakAt>0?p.Width*Math.Max(0,(p.BreakAt-r.Time)/0.27f):p.Width;
                    if(w>1) Pic(p.Kind==Kind.Fragile?"break":"pass",x,y+4,w,9);
                }
                if(p.Kind==Kind.Ferry) Pic("move",x,y+21,45,14);
                if(p.Kind==Kind.Thorns) Pic("spike",x+p.SpikeOffset,y-12,38,26);
                if(p.Kind==Kind.Goal) Pic("flag",x+14,y-30,44,62);
                if(p.High) Pic("double",x-p.Width/2+12,y+32,14,18);
                if(p.Star) Pic("star",x,y-56,33,33);
            }
            float ballX=r.PreviousX+(r.X-r.PreviousX)*t;
            float ballY=baseY-r.PreviousY-(r.Y-r.PreviousY)*t-Run.Radius;
            if(r.Time-r.LastStar<0.2f)
            {
                float offset=21+100*(r.Time-r.LastStar);
                Pic("star",ballX-offset,ballY,10,10);
                Pic("star",ballX+offset,ballY,10,10);
            }

            Pic(Paper[game.World],270,46,540,92);
            Label("STAGE",64,33,14);
            Number((game.Level+1).ToString("00"),62,63,27);
            Stars(r.Stars,161,52,23);
            Number(r.Time.ToString("0.00",CultureInfo.InvariantCulture),368,52,24);
            Icon(Button.Pause,"pause",481,52,32);
            Pic("faint",270,94,478,3);
            float progress=Math.Max(0,Math.Min(1,r.Y/r.Pads[r.Pads.Length-1].Y));
            if(progress>0) Pic("red",31+239*progress,94,478*progress,3);
            if(r.Last<2 && (r.Time<7 || (game.Level==0 && r.Last==1)) && r.Y>=r.Camera)
            {
                string hint=Hint();
                if(hint!=null) Label(hint,270,782,20);
            }

            Pic(game.Left?"down":"control",89,881,121,86);
            Pic(game.Right?"down":"control",222,881,121,86);
            Pic("left",89,881,38,38);
            Pic("right",222,881,38,38);
            Pic(r.Charged?"jump":"down",449,881,128,86);
            Pic("up",449,881,37,37);
            Area(Button.Left,89,881,132,112);
            Area(Button.Right,222,881,132,112);
            Area(Button.Jump,449,881,150,112);
            // Keep the ball visible until it actually leaves the playfield.
            Pic(r.Charged?"ball":"spent",ballX,ballY,2*Run.Radius,2*Run.Radius);
        }

        void Overlay(Run r)
        {
            targets.Clear();
            Pic("ink",270,480,540,960,0.36f);
            Pic("modal",270,480,442,524);
            bool won=game.Page==Page.Won, paused=game.Page==Page.Pause;
            bool final=won && game.Level==Course.Count-1;
            string headline=paused?"잠시 멈춤":won?(final?"전체 완주":"코스 완주"):
                r.End==Result.Fall?"화면 밖으로 떨어졌어요":"가시에 닿았어요";
            Label(headline,270,302,32);
            Stars(r.Stars,270,375,43);
            Number(r.Time.ToString("0.00",CultureInfo.InvariantCulture),270,445,34);
            if(game.Times[game.Level]>0)
            {
                Label("최고 기록",217,493,19);
                Number(game.Times[game.Level].ToString("0.00",CultureInfo.InvariantCulture),325,493,20);
            }
            Bar(Button.Accept,paused?"계속하기":won?(final?"코스 선택":"다음 코스"):"다시 도전",270,580,354,75,true);
            if(paused || won) Bar(Button.Retry,"다시 도전",179,665,171,64);
            else Icon(Button.Audio,game.Muted?"silent":"sound",179,665,35);
            Bar(final?Button.Home:Button.Map,final?"처음으로":"코스 선택",361,665,171,64);
        }
    }
}
