using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sky
{
    public struct Region
    {
        public int X,Y,W,H;
        public bool Sky;
        public Region(int x,int y,int w,int h,bool sky=false)
        { X=x; Y=y; W=w; H=h; Sky=sky; }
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
        static readonly string[] Pads={"pad0","pad1","pad2","pad3","pad4"};
        static readonly string[] WorldsArt={"sky0","sky1","sky2","sky3","sky4","sky5"};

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
            for(int i=0;i<6;i++)
                sprites.Add(WorldsArt[i],new Region(i%3*418+38,i/3*627+6,342,615,true));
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
            Region src=sprites[key];
            blit(src,x-w/2,y-h/2,w,h,alpha);
        }

        void Label(string key,float x,float y,float height)
        {
            Pic(key,x,y,sprites[key].W*height/40,height);
        }

        void Number(string s,float x,float y,float h)
        {
            float width=0;
            foreach(char c in s) width+=sprites[c.ToString()].W*h/40;
            x-=width/2;
            foreach(char c in s)
            {
                float w=sprites[c.ToString()].W*h/40;
                Pic(c.ToString(),x+w/2,y,w,h);
                x+=w;
            }
        }

        void Bar(Button id,string caption,float x,float y,float w,float h,bool gold=false)
        {
            Pic(gold?"play":"ice",x,y,w,h);
            Label(caption,x,y-h*0.045f,Math.Min(h*0.41f,w*0.8f*40/sprites[caption].W));
            Area(id,x,y,w,h);
        }

        void Key(Button id,string icon,float x,float y,float d,bool hot=false)
        {
            Pic(hot?"hot":"key",x,y,d,d);
            Pic(icon,x,y-3,d*0.54f,d*0.54f);
            Area(id,x,y,d,d);
        }

        void Stars(int got,float x,float y,float size)
        {
            for(int i=0;i<3;i++) Pic(i<got?"star":"empty",x+(i-1)*size*1.12f,y,size,size);
        }

        static float Wave(float t) { return (float)Math.Sin(t); }

        public void Draw()
        {
            targets.Clear();
            Pic(WorldsArt[game.World],270,480,540,960);
            for(int i=0;i<18;i++)
            {
                float size=9+6*Wave(game.Clock*2+i);
                Pic("shine",18+(i*149)%503,940-(i*57+game.Clock*16)%910,size,size,0.75f);
            }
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
            Pic("strip",103,57,167,52);
            Pic("star",49,55,39,39);
            Number(total+"/180",119,57,22);
            Bar(Button.Audio,game.Muted?"무음":"소리",471,57,102,58);
            float hop=Wave(game.Clock*3);
            Pic("BOUNCE",270,203,474,135);
            Pic("KING",270,309,342,138);
            Pic("cloud",270,587,290,98);
            Pic("ball",270,484+16*hop,134,168);
            Pic("star",134,464-17*hop,58,58);
            Pic("star",396,434+12*hop,47,47);
            Pic("shine",169,400,26,26);
            Pic("shine",378,490,30,30);
            Bar(Button.Accept,game.Unlocked>0?"이어하기":"시작하기",270,719,342,101,true);
            Bar(Button.Map,"코스 선택",270,822,276,79);
        }

        void Map()
        {
            Bar(Button.Home,"처음으로",89,58,138,61);
            Bar(Button.Audio,game.Muted?"무음":"소리",470,58,104,61);
            Pic("strip",270,158,314,78);
            Label(Worlds[game.World],270,158,40);
            if(game.World>0) Key(Button.Previous,"left",66,158,77);
            if(game.World<5) Key(Button.Next,"right",474,158,77);
            for(int i=0;i<10;i++)
            {
                int index=game.World*10+i;
                bool locked=index>game.Unlocked;
                float x=i==9?270:115+i%3*155;
                float y=310+i/3*154;
                Pic(locked?"dim":index==game.Unlocked?"chosen":"tile",x,y,132,134);
                if(locked) Pic("lock",x,y-18,34,40);
                else
                {
                    Number((index+1).ToString("00"),x,y-24,37);
                    Area(Button.Stage+i,x,y,132,134);
                }
                if(locked) Number((index+1).ToString("00"),x,y+24,21);
                else Stars(game.Best[index],x,y+22,29);
            }
            Pic("strip",270,899,129,45);
            Number((game.World+1)+"/6",270,899,21);
        }

        string Hint()
        {
            if(game.Level==0) return "좌우를 누르고 화면을 탭해 점프";
            if(game.Level<4) return "높은 곳은 정점에서 한 번 더!";
            if(game.Level<10) return "화살표 발판은 좌우로 움직여요";
            if(game.Level<20) return "금이 간 발판은 한 번만 밟아요";
            if(game.Level<30) return "빨간 가시를 조심하세요";
            if(game.Level<40) return "바람을 타고 더 높이";
            return game.Level<50 ? "빙하 위를 가볍게" : "마지막 왕관을 향해";
        }

        void Field(Run r)
        {
            float baseY=734+r.Camera;
            foreach(Pad p in r.Pads)
            {
                float y=baseY-p.Y;
                if(p.Gone || y < -50 || y>1060) continue;
                float x=p.X+(p.BreakAt>0?4*Wave(110*r.Time):0);
                Pic(Pads[(int)p.Kind],x,y+16,p.Width,33);
                if(p.Kind==Kind.Thorns) Pic("spike",x+p.SpikeOffset,y-13,38,31);
                if(p.Kind==Kind.Goal) Pic("flag",x+23,y-49,83,100);
                if(p.High)
                {
                    float left=x>270?x-38:x+38;
                    Pic("up",left,y+45,24,20);
                    Pic("up",left,y+57,24,20);
                }
                if(p.Star) Pic("star",x,y-59+Wave(r.Time*4)*4,46,46);
            }
            float b=baseY-r.Y;
            float squash=Math.Max(0,1-(r.Time-r.LastBounce)*9);
            if(r.Charged) Pic("ring",r.X,b-21,57,57,0.75f);
            float t=(r.Time-r.LastJump)*3;
            if(t<1) Pic("ring",r.X,b-21+130*t,40+t*95,40+30*t,1-t);
            for(int i=0;i<8;i++)
            {
                float a=i*0.7854f;
                float flash=(r.Time-r.LastStar)*2;
                if(flash<1) Pic("shine",r.X+Wave(a)*flash*100,b-24+Wave(a+1.57f)*flash*100,25,25,1-flash);
                float dust=(r.Time-r.LastBounce)*4;
                if(dust<1) Pic("puff",r.Pads[r.Last].X+Wave(a)*dust*65,baseY-r.Pads[r.Last].Y-12*dust,14,10,1-dust);
            }
            float h=54-squash*12;
            Pic("ball",r.X,b-h/2,43+squash*12,h);
            Pic("strip",226,58,408,70);
            Number((game.Level+1).ToString("00"),63,58,29);
            Stars(r.Stars,162,58,38);
            Number(r.Time.ToString("0.00",CultureInfo.InvariantCulture),322,58,26);
            Key(Button.Pause,"pause",478,58,76);
            Pic("tag",270,109,474,12);
            float progress=Math.Max(0,Math.Min(1,r.Y/r.Pads[r.Pads.Length-1].Y));
            if(progress>0) Pic("line",34+236*progress,109,472*progress,9);
            if(r.Last<2 && r.Time<7 && r.Y>=r.Camera)
            {
                Pic("strip",270,784,394,45);
                Label(Hint(),270,784,25);
            }
            Key(Button.Left,"left",82,872,126,game.Left);
            Key(Button.Right,"right",218,872,126,game.Right);
            Pic(r.Charged?"hot":"key",444,865,144,144,r.Charged?1:0.67f);
            Pic("up",444,839,46,38);
            Label("점프",444,882,31);
            Area(Button.Jump,444,865,154,154);
        }

        void Overlay(Run r)
        {
            targets.Clear();
            Pic("shade",270,480,540,960,0.58f);
            Pic("card",270,480,442,524);
            bool won=game.Page==Page.Won, paused=game.Page==Page.Pause;
            bool final=won && game.Level==Course.Count-1;
            string headline=paused?"잠시 멈춤":won?(final?"하늘 정복!":"완주 성공!"):
                r.End==Result.Fall?"아래로 떨어졌어요":"가시에 닿았어요";
            Label(headline,270,300,45);
            Stars(r.Stars,270,381,66);
            Number(r.Time.ToString("0.00",CultureInfo.InvariantCulture),270,450,32);
            if(game.Times[game.Level]>0)
            {
                Label("최고 기록",216,500,24);
                Number(game.Times[game.Level].ToString("0.00",CultureInfo.InvariantCulture),330,500,23);
            }
            Bar(Button.Accept,paused?"계속하기":won?(final?"코스 선택":"다음 코스"):"다시 도전",270,580,320,85,true);
            if(paused || won) Bar(Button.Retry,"다시 도전",181,665,165,63);
            else Bar(Button.Audio,game.Muted?"무음":"소리",181,665,165,63);
            Bar(final?Button.Home:Button.Map,final?"처음으로":"코스 선택",359,665,165,63);
        }
    }
}
