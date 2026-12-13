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
        static readonly string[] Worlds={"새벽 성채","벚꽃 노을","비취 폭포","달빛 탑","오로라 빙하","일식의 제단",
            "바람 언덕","가시 정원","낙엽 다리","초승달 길","얼음 절벽","유성 지대","태양 계단","장미 미로","회오리 숲","한밤의 탑","눈보라 고개","마지막 궤도"};
        static readonly string[] Lines={"dash","dash2","dash3"};
        static readonly string[] Margins={"sun","flower","leaf","moon","snow","planet"};
        static readonly string[] Digits={"0","1","2","3","4","5","6","7","8","9"};
        static readonly string[] WorldNumbers=MakeWorldNumbers();
        static string[] MakeWorldNumbers()
        {
            var numbers=new string[Course.Worlds];
            for(int i=0;i<numbers.Length;i++) numbers[i]=(i+1)+"/"+Course.Worlds;
            return numbers;
        }
        // Keep the 540-unit course centered inside the safe rectangle.
        // side is usable thumb space on each side of the course. origin is
        // the physical offset of lane zero, including any asymmetric inset.
        float top, bottom, height=960;
        float side, origin, pageWidth=540;
        float Extra { get { return height-960; } }

        public float Fit(float safeWidth,float safeHeight,float topPixels,float bottomPixels,
            float leftPixels=0,float rightPixels=0)
        {
            float scale=Math.Min(safeWidth/540,safeHeight/960);
            if(scale<=0) return 0;
            CancelDrag();
            side=Math.Max(0,(safeWidth-540*scale)/(2*scale));
            origin=side+leftPixels/scale;
            pageWidth=540+2*side+(leftPixels+rightPixels)/scale;
            height=Math.Max(960,safeHeight/scale);
            top=topPixels/scale;
            bottom=bottomPixels/scale;
            return scale;
        }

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
            x-=origin;
            y-=top;
            if(x< -side || x>=540+side || y<0 || y>=height) return Button.None;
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
            blit(sprites[key],origin+x-w/2,top+y-h/2,w,h,alpha);
        }

        void Label(string key,float x,float y,float height)
        {
            Region src=sprites[key];
            Pic(key,x,y,src.W*height/src.H,height);
        }

        // Draw two or three digits from the atlas without formatting strings.
        void StageNumber(int stage,float x,float y,float h)
        {
            float step=h*0.78f;
            if(stage>=100) Label(Digits[stage/100],x-step,y,h);
            Label(Digits[stage/10%10],stage>=100?x:x-step/2,y,h);
            Label(Digits[stage%10],stage>=100?x+step:x+step/2,y,h);
        }

        void Number(string s,float x,float y,float h)
        {
            float width=0;
            foreach(char c in s) width+=c=='.'?h*0.36f:h*0.78f;
            x-=width/2;
            foreach(char c in s)
            {
                float w=c=='.'?h*0.36f:h*0.78f;
                string key=c=='.'?".":c=='/'?"/":Digits[c-'0'];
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
            if(primary) Pic("action",x,y,w,h);
            else Pic("underline",x,y+h*0.30f,w<200?110:152,16);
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
            if(game.Page!=Page.Settings) CancelDrag();
            targets.Clear();
            Run r=game.Run;
            bool field=game.Page!=Page.Home && game.Page!=Page.Map && game.Page!=Page.Settings;
            float offset=field?(r.PreviousCamera+(r.Camera-r.PreviousCamera)*game.Fraction)*0.45f%480:0;
            // Overlap the filtered edges at fractional phone scales.
            float tileHeight=height>960 || top+bottom>0 ? 482 : 481;
            for(float edge=offset;edge<height+bottom;edge+=480)
                Paper(edge+240,tileHeight);
            for(float edge=offset;edge> -top;edge-=480)
                Paper(edge-240,tileHeight);
            if(game.Page==Page.Home) Home();
            else if(game.Page==Page.Map) Map();
            else if(game.Page==Page.Settings) Settings();
            else
            {
                Field(game.Run);
                if(game.Page!=Page.Play) Overlay(game.Run);
            }
        }

        void Paper(float y,float h)
        {
            // Keep the holes and red margin at their original size. Continue
            // the blue ruling with a strip sampled beyond the binding.
            Region paper=sprites["paper"];
            float row=top+y-h/2;
            blit(paper,0,row,540,h,1);
            if(pageWidth<=540) return;
            float extra=pageWidth-540+2;
            int strip=Math.Min(paper.W-66,Math.Max(3,(int)Math.Ceiling(extra)));
            blit(new Region(paper.X+64,paper.Y,strip,paper.H),538,row,extra,h,1);
        }

        void Home()
        {
            int total=0;
            foreach(int n in game.Best) total+=n;
            Pic("star",77-side,57,32,32);
            if(total!=lastTotal) { totalLabel=total+"/"+(Course.Count*3); lastTotal=total; }
            Number(totalLabel,164-side,57,23);
            Icon(Button.Settings,"gear",478+side,57,44);
            float middle=Extra*0.5f;
            Pic("logo",280,221+Extra*0.23f,419,226);
            Pic("cloud",106,410+middle,92,47,0.80f);
            Pic("trail",359,428+middle,123,72);
            Pic("plane",454,397+middle,103,68);
            Pic("spark",154,484+middle,22,27);
            Pic("spark",374,460+middle,18,22);
            Pic("spark",398,478+middle,10,12);
            Pic("star",431,551+middle,35,35);
            Pic("ticks",177,568+middle,48,31);
            float phase=game.Clock*3.2f;
            float bounce=Math.Abs((float)Math.Sin(phase));
            float y=549+middle-75*bounce;
            Pic("ball",276,y,112,112);
            Pic("crown",276,y-72,75,50);
            Pic("slab",276,610+middle,171,27);
            Pic("ticks",378,586+middle,38,25);
            Bar(Button.Accept,game.Unlocked>0?"이어하기":"시작하기",275,718+Extra*0.78f,282,83,true);
            Pic("right",370,718+Extra*0.78f,31,31);
            Bar(Button.Map,"코스 선택",275,816+Extra*0.87f,274,76);
        }

        void Map()
        {
            float title=172+Extra*0.18f;
            Pic("highlight",270,62,170,34);
            Pic(Margins[game.World%Margins.Length],396,title-5,49,47);
            Icon(Button.Home,"left",59-side,59,36);
            Icon(Button.Settings,"gear",481+side,59,40);
            Label("코스 선택",270,60,25);
            Label(Worlds[game.World],262,title,32);
            if(game.World>0) Icon(Button.Previous,"left",66,title,36);
            if(game.World<Course.Worlds-1) Icon(Button.Next,"right",474,title,36);
            for(int i=0;i<10;i++)
            {
                int index=game.World*10+i;
                bool locked=index>game.Unlocked, current=index==game.Unlocked;
                float x=162+i%2*216;
                float y=(291+i/2*118)*(height/960);
                Pic(current?"tileOn":"tile",x,y,200,100,locked?0.37f:1);
                StageNumber(index+1,x-47,y,27);
                if(locked) Pic("lock",x+46,y,18,22);
                else
                {
                    Stars(game.Best[index],x+38,y,22);
                    Area(Button.Stage+i,x,y,200,100);
                }
            }
            Label("WORLD",237,height-67,15);
            Number(WorldNumbers[game.World],330,height-67,19);
        }

        string Hint()
        {
            if(game.Level==0)
            {
                if(game.Run.Last==1) return "빗금 발판은 옆으로 돌아가요";
                return game.Run.Time>3.5f?"점선은 밑에서 통과!":"공중에서 톡! 한 번 더 점프";
            }
            if(game.Level==1) return "빗금 발판은 옆으로 돌아가요";
            if(game.Level==2) return "높은 곳은 꼭대기에서 한 번 더";
            if(game.Level==4) return "화살표 발판은 움직여요";
            if(game.Level==6) return "옆으로 나가서 점프 후 복귀";
            if(game.Level==10) return "주황 발판은 한 번만!";
            if(game.Level==20) return "가시를 피해요";
            return null;
        }

        void Field(Run r)
        {
            float t=game.Fraction;
            // Keep the fall boundary at the physical bottom. Extra space
            // reveals upcoming pads above the ball without changing physics.
            float camera=r.PreviousCamera+(r.Camera-r.PreviousCamera)*t;
            float baseY=height+bottom-226+camera;
            float cycle=height+bottom+140;
            float drift=camera*0.20f;
            if(side>54)
            {
                // Pencil rules mark the unchanged bounce limits on open folds.
                Pic("red",0,height/2,1.5f,height+2*bottom,0.31f);
                Pic("red",540,height/2,1.5f,height+2*bottom,0.31f);
            }
            Pic(Margins[game.World%Margins.Length],456+side,(drift+226)%cycle-60,80,76,0.41f);
            Pic("cloud",95-side,(drift+424)%cycle-60,104,53,0.43f);
            Pic("plane",457+side,(drift+753)%cycle-60,85,56,0.34f);
            float bx=r.PreviousX+(r.X-r.PreviousX)*t;
            float by=baseY-r.PreviousY-(r.Y-r.PreviousY)*t-Run.Radius;
            for(int i=r.FirstPad;i<r.Pads.Length;i++)
            {
                Pad p=r.Pads[i];
                float y=baseY-p.Y;
                if(y< -45) break;
                if(p.Gone || y>height+bottom+80) continue;
                // A tall screen can see moving pads beyond the simulation window.
                float x=i>=r.PadLimit && p.Kind==Kind.Ferry ? p.FerryX(r.Time,i) : p.X;
                float width=p.Width;
                if(p.BreakAt>0) width*=Math.Max(0,(p.BreakAt-r.Time)/0.27f);
                if(width<1) continue;
                bool fragile=p.Kind==Kind.Fragile;
                Pic(p.Solid?"slab":fragile?"fragile":Lines[(int)p.Y%3],x,y+(p.Solid||fragile?8:4),
                    width,p.Solid||fragile?24:20);
                if(p.Kind==Kind.Goal) Pic("flag",x+11,y-37,51,78);
                if(p.Kind==Kind.Thorns) Pic("spikes",x+p.SpikeOffset,y-13,43,32);
                if(p.Star) Pic("star",x,y-56+3*(float)Math.Sin(r.Time*3+p.Y),41,41);
                if(p.Kind==Kind.Ferry) Pic("move",x,y+19,49,16);
                if(p.High) Pic("double",x-p.Width/2+12,y+31,16,20);
            }
            if(Math.Abs(r.Speed)>540) Pic("speed",bx,by+(r.Speed>0?30:-30),21,21,0.65f);
            Pic(r.Charged?"ball":"spent",bx,by,40,40);
            float burst=(r.Time-r.LastStar)*2.6f;
            if(burst>=0 && burst<1)
                for(int i=0;i<6;i++)
                {
                    double angle=i*Math.PI/3;
                    float radius=23+burst*40;
                    Pic("spark",bx+(float)Math.Cos(angle)*radius,by+(float)Math.Sin(angle)*radius,12,14);
                }
            Pic("clean",pageWidth/2-origin,(78-top)/2,pageWidth,78+top);
            Label("STAGE",65-side,26,15);
            int stage=game.Level+1;
            if(stage>=100) Label(Digits[stage/100],47-side,52,24);
            Label(Digits[stage/10%10],(stage>=100?65:56)-side,52,24);
            Label(Digits[stage%10],(stage>=100?83:74)-side,52,24);
            Stars(r.Stars,168-side,40,26);
            Timer(r.Time,369+side,41,24);
            Icon(Button.Pause,"pause",482+side,41,40);
            Pic("faint",pageWidth/2-origin,78,pageWidth,2);
            float progress=Math.Max(0,Math.Min(1,r.Y/r.Pads[r.Pads.Length-1].Y));
            if(progress>0) Pic("red",pageWidth*progress/2-origin,78,pageWidth*progress,3);
            if(r.Last<2 && (r.Time<7 || (game.Level==0 && r.Last==1)) && r.Y>=r.Camera)
            {
                string hint=Hint();
                if(hint!=null)
                {
                    float hintY=height-178+Math.Min(bottom,20);
                    if(hintY+23>ControlY-ControlDiameter/2) hintY=122;
                    Pic("highlight",270,hintY,Math.Max(246,sprites[hint].W*23f/sprites[hint].H+42),40,0.83f);
                    Label(hint,270,hintY,23);
                }
            }

            Controls(false,baseY-r.Y);
        }

        float ControlDiameter { get { return 96*(8+game.SizeStep)/10f; } }
        // Local paper coordinates exclude the top inset. Include the extra
        // eight units of touch padding inside the physical lower half too.
        float Midline { get { return (height+bottom-top)/2; } }
        float Lowest { get { return height-64; } }
        float Travel { get { return Math.Max(0,Lowest-Midline-ControlDiameter/2-8); } }
        float SavedY
        {
            get
            {
                if(game.Lift.HasValue) return Lowest-Travel*game.Lift.Value;
                float offset=game.LiftStep==0?0:15+(game.LiftStep-1)*24;
                return Lowest-Math.Min(Travel,offset);
            }
        }
        int dragId;
        Button grabbed;
        float dragY,grabOffset;
        public bool Dragging { get { return grabbed!=Button.None; } }
        public float ControlY { get { return Dragging?dragY:SavedY; } }

        public void BeginDrag(int id,Button button,float y)
        {
            if(game.Page!=Page.Settings || Dragging || (button!=Button.Left && button!=Button.Right &&
                button!=Button.Jump && button!=Button.DragHandle)) return;
            dragId=id;
            grabbed=button;
            dragY=SavedY;
            grabOffset=y-top-dragY;
        }

        public void Drag(int id,float y)
        {
            if(!Dragging || id!=dragId) return;
            dragY=Math.Max(Lowest-Travel,Math.Min(Lowest,y-top-grabOffset));
        }

        public void EndDrag(int id)
        {
            if(!Dragging || id!=dragId) return;
            CancelDrag();
            if(Travel>0 && Math.Abs(dragY-SavedY)>0.01f)
                game.SetLift(Math.Min(1,Math.Max(0,(Lowest-dragY)/Travel)));
        }

        public void CancelDrag() { grabbed=Button.None; }
        public void CancelDrag(int id) { if(id==dragId) CancelDrag(); }

        // Settings and play share the exact same artwork, anchors and hit boxes.
        void Controls(bool preview,float ballY)
        {
            float d=ControlDiameter, y=ControlY;
            float opacity=!preview && Math.Abs(ballY-Run.Radius-y)<d/2+Run.Radius+15 ? 0.38f:0.98f;
            bool left=preview?grabbed==Button.Left:game.Left;
            bool right=preview?grabbed==Button.Right:game.Right;
            bool charged=preview?grabbed!=Button.Jump:game.Run.Charged;
            float arrow=d*43/96;
            Pic(left?"down":"control",89-side,y,d,d,opacity);
            Pic(right?"down":"control",222-side,y,d,d,opacity);
            Pic("left",89-side,y,arrow,arrow);
            Pic("right",222-side,y,arrow,arrow);
            Pic(charged?"jump":"down",449+side,y,d,d,opacity);
            Pic("up",449+side,y,arrow,arrow);
            // Leave a small finger margin without overlapping adjacent buttons.
            float w=d+36, h=Math.Min(d+16,2*(height-y));
            float clip=Math.Max(0,(w-132)/2);
            Area(Button.Left,89-side-clip/2,y,w-clip,h);
            Area(Button.Right,222-side+clip/2,y,w-clip,h);
            Area(Button.Jump,449+side,y,d+54,h);
            if(preview)
            {
                Pic("drag",335,y,30,54,Dragging?1:0.72f);
                Area(Button.DragHandle,335,y,76,h);
            }
        }

        void SizeAdjuster(float y)
        {
            int value=game.SizeStep;
            Label("버튼 크기",150,y,24);
            float low=value==0?0.28f:1, high=value==4?0.28f:1;
            Pic("control",247,y,54,54,low);
            Pic("minus",247,y,25,25,low);
            Pic("control",421,y,54,54,high);
            Pic("plus",421,y,25,25,high);
            for(int i=0;i<5;i++)
            {
                float d=i==value?22:12;
                Pic(i==value?"down":"control",294+i*20,y,d,d,i==value?1:0.68f);
            }
            if(value>0) Area(Button.Smaller,247,y,76,74);
            if(value<4) Area(Button.Bigger,421,y,76,74);
        }

        void Settings()
        {
            float cy=Midline/2-30;
            Pic("modal",270,cy,458,Math.Min(416,Midline-80));
            float title=game.OpenPolicy==null?270:166;
            Pic("highlight",title,cy-111,148,36);
            Pic("gear",title-43,cy-114,33,33);
            Label("설정",title+21,cy-114,32);
            if(game.OpenPolicy!=null)
                Bar(Button.Policy,"policy",365,cy-114,176,64);
            float audioY=cy-40;
            Pic(game.Muted?"silent":"sound",126,audioY,33,33);
            Label("소리",170,audioY,24);
            Label(game.Muted?"끔":"켬",334,audioY,22);
            Pic(game.Muted?"switchOff":"switchOn",402,audioY,84,46);
            Area(Button.Audio,270,audioY,358,76);
            SizeAdjuster(cy+36);
            if(game.Ads!=null && game.Ads.PrivacyRequired)
            {
                Bar(Button.Privacy,"privacy",170,cy+116,170,58);
                Bar(Button.Accept,"완료",364,cy+116,162,72,true);
            }
            else Bar(Button.Accept,"완료",270,cy+116,316,72,true);
            Label("dragHint",270,Midline-31,24);
            for(int i=-2;i<=2;i++) Pic("dash",270+i*96,Midline,90,12,Dragging?1:0.54f);
            Controls(true,0);
        }

        void Overlay(Run r)
        {
            targets.Clear();
            float full=top+height+bottom;
            float center=height/2;
            Pic("ink",pageWidth/2-origin,full/2-top,pageWidth,full,0.28f);
            Pic("modal",270,center,442,524);
            bool won=game.Page==Page.Won, paused=game.Page==Page.Pause;
            bool final=won && game.Level==Course.Count-1;
            string headline=paused?"잠시 멈춤":won?(final?"전체 완주":"코스 완주"):
                r.End==Result.Fall?"앗, 떨어졌다!":"앗, 가시!";
            if(paused) Icon(Button.Settings,"gear",425,center-178,40);
            Label(headline,270,center-178,32);
            Stars(r.Stars,270,center-105,43);
            Number(r.Time.ToString("0.00",CultureInfo.InvariantCulture),270,center-35,34);
            if(game.CanRevive)
            {
                Label("revive",270,center+10,26);
                Pic("underline",270,center+26,164,12);
                Label("assisted",270,center+44,17);
                Area(Button.Revive,270,center+19,286,68);
            }
            else if(r.Revived) Label("assisted",270,center+13,22);
            else if(game.Times[game.Level]>0)
            {
                Label("최고 기록",217,center+13,19);
                Number(game.Times[game.Level].ToString("0.00",CultureInfo.InvariantCulture),325,center+13,20);
            }
            Bar(Button.Accept,paused?"계속하기":won?(final?"코스 선택":"다음 코스"):"다시 도전",270,center+100,354,75,true);
            if(paused || won) Bar(Button.Retry,"다시 도전",179,center+185,171,64);
            else Icon(Button.Audio,game.Muted?"silent":"sound",179,center+185,35);
            Bar(final?Button.Home:Button.Map,final?"처음으로":"코스 선택",361,center+185,171,64);
        }
    }
}
