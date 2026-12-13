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
        static readonly string[] Worlds={"새벽 성채","벚꽃 노을","비취 폭포","달빛 탑","오로라 빙하","일식의 제단"};
        static readonly string[] Digits={"0","1","2","3","4","5","6","7","8","9"};
        int lastTotal=-1;
        string totalLabel;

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
                string key=white?"on"+c:c=='.'?".":c=='/'?"/":Digits[c-'0'];
                Label(key,x+w/2,y,h);
                x+=w;
            }
        }

        // No formatting or temporary strings on the active gameplay path.
        void Timer(float seconds,float x,float y,float h)
        {
            int value=(int)(seconds*100+0.5f);
            int divisor=100;
            while(divisor<=value/10 && divisor<1000000000) divisor*=10;
            float step=h*0.78f;
            float half=h*0.18f;
            for(int n=divisor;n>0;n/=10) half+=step*0.5f;
            x-=half;
            while(divisor>0)
            {
                Label(Digits[value/divisor%10],x+step/2,y,h);
                x+=step;
                if(divisor==100)
                {
                    Label(".",x+h*0.18f,y,h);
                    x+=h*0.36f;
                }
                divisor/=10;
            }
        }

        void Bar(Button id,string caption,float x,float y,float w,float h,bool primary=false)
        {
            Pic(primary?"action":w<200?"option":"secondary",x,y,w,h);
            Label(caption,x,y,h<70?21:25);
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
            if(game.Page==Page.Map) Pic("mist",270,480,540,960,0.65f);
            if(game.Page==Page.Home) Home();
            else if(game.Page==Page.Map) Map();
            else
            {
                Field(game.Run);
                if(game.Page!=Page.Play) Overlay(game.Run);
            }
        }

        public void MaskEdges()
        {
            // On tall screens keep off-field geometry outside the safe play area.
            Pic("ink",270,-480,1620,960);
            Pic("ink",270,1440,1620,960);
            Pic("ink",-270,480,540,960);
            Pic("ink",810,480,540,960);
        }

        void Home()
        {
            int total=0;
            foreach(int n in game.Best) total+=n;
            Pic("haze",220+115*(float)Math.Sin(game.Clock*0.13),583,735,186,0.68f);
            Pic("ember",270,474+6*(float)Math.Sin(1.7f*game.Clock),430,430,0.72f);
            Pic("top",270,193,540,386);
            Pic("base",270,783,540,354);
            Pic("counter",113,63,166,52,0.78f);
            Pic("soundBox",471,63,54,54,0.78f);
            Pic("star",62,63,26,26);
            if(total!=lastTotal) { totalLabel=total+"/180"; lastTotal=total; }
            Number(totalLabel,142,63,22);
            Icon(Button.Audio,game.Muted?"silent":"sound",471,63,38);
            Pic("BOUNCE",270,164,395,75);
            Pic("KING",270,247,317,91);
            Pic("rule",270,305,334,20);
            Bar(Button.Accept,game.Unlocked>0?"on이어하기":"on시작하기",270,720,386,72,true);
            Bar(Button.Map,"코스 선택",270,810,386,72);
        }

        void Map()
        {
            Pic("ribbon",270,59,502,74,0.95f);
            Pic("ribbon",270,172,502,78,0.91f);
            Pic("counter",270,893,174,52,0.95f);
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
            float camera=baseY-734;
            for(int i=0;i<2;i++)
            {
                float drift=160*(float)Math.Sin(0.15f*r.Time+3*i);
                float height=(camera*0.34f+i*610+483)%1220-130;
                Pic("haze",270+drift,height,672,211,0.67f);
            }
            float bx=r.PreviousX+(r.X-r.PreviousX)*t;
            float by=baseY-r.PreviousY-(r.Y-r.PreviousY)*t-Run.Radius;
            Pic(r.Charged?"ember":"ice",bx,by,98,98);
            foreach(Pad p in r.Pads)
            {
                float y=baseY-p.Y;
                if(p.Gone || y< -45 || y>1040) continue;
                if(p.Star) Pic("shine",p.X,y-56+3*(float)Math.Sin(r.Time*3+p.Y),116,98);
                if(p.Kind==Kind.Ferry) Pic("move",p.X,y+25,49,16);
                if(p.High) Pic("double",p.X-p.Width/2+12,y+36,16,20);
            }
            Pic("ribbon",270,50,508,70,0.85f);
            Label("STAGE",62,35,11);
            Label(Digits[(game.Level+1)/10],54,60,21);
            Label(Digits[(game.Level+1)%10],70,60,21);
            Stars(r.Stars,152,50,19);
            Timer(r.Time,368,50,21);
            Icon(Button.Pause,"pause",481,50,29);
            Pic("faint",270,82,478,2);
            float progress=Math.Max(0,Math.Min(1,r.Y/r.Pads[r.Pads.Length-1].Y));
            if(progress>0) Pic("red",31+239*progress,82,478*progress,2);
            if(r.Last<2 && (r.Time<7 || (game.Level==0 && r.Last==1)) && r.Y>=r.Camera)
            {
                string hint=Hint();
                if(hint!=null)
                {
                    Pic("hint",270,782,Math.Max(246,sprites[hint].W*20f/sprites[hint].H+42),40,0.83f);
                    Label(hint,270,782,20);
                }
            }

            float opacity=baseY-r.Y>818?0.38f:0.74f;
            Pic(game.Left?"down":"control",89,881,91,82,opacity);
            Pic(game.Right?"down":"control",222,881,91,82,opacity);
            Pic("left",89,881,32,32);
            Pic("right",222,881,32,32);
            Pic(r.Charged?"jump":"down",449,881,91,82,opacity);
            Pic("up",449,881,32,32);
            Area(Button.Left,89,881,132,112);
            Area(Button.Right,222,881,132,112);
            Area(Button.Jump,449,881,150,112);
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
            Bar(Button.Accept,paused?"on계속하기":won?(final?"on코스 선택":"on다음 코스"):"on다시 도전",270,580,354,75,true);
            if(paused || won) Bar(Button.Retry,"다시 도전",179,665,171,64);
            else Icon(Button.Audio,game.Muted?"silent":"sound",179,665,35);
            Bar(final?Button.Home:Button.Map,final?"처음으로":"코스 선택",361,665,171,64);
        }
    }
}
