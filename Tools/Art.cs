// Offline pen plotter. Bake once so even the roughest marks stay still in motion.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

class Art
{
    static readonly Bitmap sheet=new Bitmap(2048,1024);
    static readonly Graphics g=Graphics.FromImage(sheet);
    static readonly StringBuilder index=new StringBuilder();
    static Random rng=new Random(923);
    static readonly List<Rectangle> packed=new List<Rectangle>();
    static readonly Color Ink=Hex("263043"), Blue=Hex("276ABE"), Pale=Hex("80BDDC"),
        Red=Hex("E7493D"), Yellow=Hex("FFCE42"), Gray=Hex("6A7786"), Paper=Hex("FFFCF1");
    static Color Hex(string s) { return ColorTranslator.FromHtml("#"+s); }
    static Color A(Color c,int alpha) { return Color.FromArgb(alpha,c); }
    static float J(float amp) { return (float)(rng.NextDouble()*2-1)*amp; }

    // Search at occupied rectangle edges, with a gutter for bilinear sampling.
    static void Begin(string key,int w,int h)
    {
        var box=new Rectangle(3,3,w+6,h+6);
        while(true)
        {
            int next=sheet.Height+1;
            box.X=3;
            while(box.Right<=sheet.Width)
            {
                int last=box.X;
                foreach(var other in packed)
                    if(box.IntersectsWith(other)) { box.X=other.Right; next=Math.Min(next,other.Bottom); }
                if(box.X==last) break;
            }
            if(box.Right<=sheet.Width && box.Bottom<=sheet.Height) break;
            box.Y=next;
            if(box.Bottom>sheet.Height) throw new Exception("Full atlas at "+key);
        }
        packed.Add(box);
        g.ResetTransform();
        g.ResetClip();
        g.TranslateTransform(box.X,box.Y);
        g.SetClip(new Rectangle(0,0,w,h));
        index.AppendFormat("{0}|{1}|{2}|{3}|{4}\n",key,box.X,box.Y,w,h);
    }

    static PointF[] P(params float[] xy)
    {
        var pts=new PointF[xy.Length/2];
        for(int i=0;i<pts.Length;i++) pts[i]=new PointF(xy[i*2],xy[i*2+1]);
        return pts;
    }

    static PointF[] Oval(float x,float y,float rx,float ry)
    {
        var p=new PointF[45];
        for(int i=0;i<p.Length;i++)
        {
            double a=i*Math.PI/22;
            p[i]=new PointF(x+rx*(float)Math.Cos(a),y+ry*(float)Math.Sin(a));
        }
        return p;
    }

    static void Stroke(Color c,float weight,PointF[] path,bool close=false)
    {
        using(var pen=new Pen(c,weight))
        {
            pen.StartCap=pen.EndCap=LineCap.Round;
            PointF prev=path[0];
            for(int i=1;i<path.Length+(close?1:0);i++)
            {
                var a=path[i-1]; var b=path[i%path.Length];
                float dx=b.X-a.X,dy=b.Y-a.Y;
                int steps=1+(int)(Math.Sqrt(dx*dx+dy*dy)/8);
                float rough=Math.Min(1.2f,weight*0.26f);
                for(int j=1;j<=steps;j++)
                {
                    float t=(float)j/steps;
                    var q=new PointF(a.X+dx*t+J(rough),a.Y+dy*t+J(rough));
                    pen.Width=weight*(1+J(0.17f));
                    g.DrawLine(pen,prev,q);
                    prev=q;
                }
            }
        }
    }
    static void L(Color c,float weight,params float[] xy) { Stroke(c,weight,P(xy)); }
    static void Fill(Color c,PointF[] shape)
    {
        using(var brush=new SolidBrush(c)) g.FillPolygon(brush,shape);
    }

    // Slanted strokes of varying pressure leave fine gaps in the pigment.
    static void Pencil(PointF[] shape,Color color,float size,float slope=0.57f)
    {
        using(var path=new GraphicsPath())
        {
            path.AddPolygon(shape);
            var bounds=path.GetBounds();
            var save=g.Save();
            g.SetClip(path,CombineMode.Intersect);
            Fill(A(color,132),shape);
            float d=bounds.Height*slope;
            for(float x=bounds.Left-Math.Abs(d);x<bounds.Right+Math.Abs(d);x+=size*0.7f)
                L(A(color,146+(int)J(75)),size*(1+J(0.42f)),x+J(2),bounds.Top-1,x-d+J(2),bounds.Bottom+1);
            for(int i=0;i<bounds.Width*bounds.Height/38;i++)
            {
                float x=bounds.Left+bounds.Width*(0.5f+J(0.5f)),y=bounds.Top+bounds.Height*(0.5f+J(0.5f));
                L(i%3==0?A(Ink,27):A(Paper,92),0.4f+J(0.26f),x,y,x-8*slope,y+8);
            }
            g.Restore(save);
        }
    }

    static void Label(string key,string text,int height,Color c,string family="나눔바른펜")
    {
        using(var face=new FontFamily(family))
        using(var path=new GraphicsPath())
        using(var brush=new SolidBrush(c))
        using(var edge=new Pen(c,0.85f))
        {
            path.AddString(text,face,face.IsStyleAvailable(FontStyle.Bold)?1:0,100,new Point(0,0),StringFormat.GenericTypographic);
            var b=path.GetBounds();
            float s=height/b.Height;
            float sx=text.Length==1?Math.Min(s,27/b.Width):s;
            Begin(key,(int)Math.Ceiling(b.Width*sx)+6,height+6);
            using(var m=new Matrix(sx,0,0,s,3-b.X*sx,3-b.Y*s)) path.Transform(m);
            g.FillPath(brush,path);
            g.DrawPath(edge,path);
        }
    }

    static void Page()
    {
        Begin("paper",540,480);
        using(var b=new SolidBrush(Paper)) g.FillRectangle(b,0,0,540,480);
        for(int i=0;i<44000;i++)
        {
            float x=270+J(270),y=240+J(240);
            using(var b=new SolidBrush(A(i%3==0?Ink:Hex("BA9867"),(int)(13+J(10)))))
                g.FillRectangle(b,x,y,1+J(0.75f),1+J(0.65f));
        }
        using(var pen=new Pen(A(Pale,113),1))
            for(int i=0;i<12;i++) g.DrawLine(pen,0,i*40+21,540,i*40+21);
        using(var pen=new Pen(A(Red,97),1.4f)) g.DrawLine(pen,43,0,43,480);
        for(int j=0;j<3;j++)
        {
            int y=70+160*j;
            Fill(Hex("E9E5D8"),Oval(18,y,8,8));
            Fill(Hex("D1D3CA"),Oval(18,y-1,6,5.5f));
            L(A(Gray,95),1,12,y,14,y-4,19,y-6,23,y-4);
        }
    }

    // Individually outlined letters, drawn on a 60 by 80 grid.
    static void Letter(char ch,Color tint)
    {
        PointF[] outside; PointF[][] holes={};
        switch(ch)
        {
            case 'B':
                outside=P(2,3,27,0,44,2,54,8,57,17,55,29,48,36,42,38,53,43,59,54,58,66,49,75,34,80,4,79);
                holes=new[]{P(21,16,31,15,37,18,37,24,32,29,21,30),P(21,47,34,47,40,52,38,60,30,63,21,63)};
                break;
            case 'O':
                outside=P(1,35,5,17,15,5,28,0,42,2,53,10,60,26,60,52,54,69,43,78,25,81,12,75,4,62);
                holes=new[]{P(21,26,27,18,35,19,40,29,40,49,37,59,31,63,24,60,20,51)};
                break;
            case 'U': outside=P(1,3,21,1,21,51,25,60,32,62,39,55,40,2,59,3,58,56,54,69,44,77,30,81,15,78,6,69,2,57); break;
            case 'N': outside=P(2,79,2,3,19,1,41,41,39,2,57,1,59,78,42,80,20,40,21,79); break;
            case 'C': outside=P(57,9,49,25,38,20,29,20,21,27,20,46,24,57,31,62,43,60,52,55,60,71,47,79,27,81,13,75,4,63,0,43,3,22,11,9,25,1,43,0); break;
            case 'E': outside=P(3,2,56,1,55,19,23,19,23,32,49,31,49,47,22,48,22,61,57,60,57,78,3,80); break;
            case 'D':
                outside=P(3,2,27,0,43,4,54,13,60,28,60,52,55,66,43,76,29,80,3,79);
                holes=new[]{P(22,18,31,19,38,26,40,37,39,51,34,59,23,62)};
                break;
            case 'G': outside=P(56,8,49,24,38,19,29,19,21,26,19,43,23,57,32,63,43,61,43,50,32,50,32,36,60,35,59,72,44,79,25,80,12,74,3,61,0,39,5,19,14,7,29,0,44,1); break;
            default: throw new ArgumentException("Missing logo letter "+ch);
        }
        var saved=g.Save();
        g.TranslateTransform(3,5);
        Fill(Ink,outside);
        Stroke(Ink,3,outside,true);
        g.Restore(saved);
        Fill(Paper,outside);
        Pencil(outside,tint,2.2f);
        Stroke(Ink,3.2f,outside,true);
        foreach(var hole in holes) { Fill(Paper,hole); Stroke(Ink,2.9f,hole,true); }
    }

    static void Logo()
    {
        // Reserve the original title's random draws so a lettering change
        // cannot shift any pencil marks in the subsequent sprites.
        var pageRandom=rng;
        for(int n=0;n<53100;n++) pageRandom.NextDouble();
        rng=new Random(314);
        Begin("logo",840,452);
        g.ScaleTransform(2,2);
        g.TranslateTransform(7,30);
        g.RotateTransform(-4);
        const string first="GOOD", second="BOUNCE";
        float[] tilt={-5,3,-2,3,-3,2,-2,2,3,1};
        for(int i=0;i<first.Length+second.Length;i++)
        {
            bool top=i<first.Length;
            var state=g.Save();
            g.TranslateTransform(top?43+i*78:(i-first.Length)*66,(top?0:101)+J(1.6f));
            g.RotateTransform(tilt[i]);
            if(top) g.ScaleTransform(1.13f,1.1f);
            Letter(top?first[i]:second[i-first.Length],top?Hex("619EE1"):Yellow);
            g.Restore(state);
        }
        L(Red,3,49,196,124,194,218,196,285,198,350,202);
        L(Red,1.6f,81,201,203,200,314,201);
        rng=pageRandom;
    }

    static void Star(float x,float y,float r,bool empty=false)
    {
        PointF[] stars=new PointF[10];
        for(int i=0;i<10;i++)
        {
            double a=i*Math.PI/5+0.11;
            float length=r*(i%2==0?1:0.49f);
            stars[i]=new PointF(x+length*(float)Math.Sin(a),y-length*(float)Math.Cos(a));
        }
        Fill(Paper,stars);
        if(!empty) Pencil(stars,Yellow,3.6f);
        Stroke(empty?Gray:Ink,r*0.1f,stars,true);
    }

    static void Orb(string key,Color paint)
    {
        Begin(key,208,208);
        var circle=Oval(104,104,93,93);
        Fill(Paper,circle);
        Pencil(circle,paint,5,-0.76f);
        Stroke(Ink,7,circle,true);
        Stroke(A(Ink,164),2.3f,Oval(104,103,97,94),true);
        L(Paper,8,38,71,46,57,58,47,66,43);
        Fill(Ink,Oval(80,94,6,12));
        Fill(Ink,Oval(135,91,6,12));
        L(Ink,5,91,116,97,122,108,124,118,120,123,113);
        L(A(Ink,120),2,169,142,160,156,142,170);
    }

    static void Pads()
    {
        foreach(string key in new[]{"dash","dash2","dash3"})
        {
            Begin(key,264,42);
            for(int j=0;j<5;j++)
            {
                int x=4+j*52;
                L(A(Pale,164),15,x+4,19+J(2),x+38,18+J(2));
                L(Blue,6,x,12+J(1),x+22,11+J(1),x+41,12+J(1));
                L(Blue,2,x+4,17,x+39,16+J(1));
            }
        }
        Begin("slab",264,48);
        var slab=P(4,8,93,7,183,9,258,8,260,40,148,39,80,41,5,39);
        Fill(Paper,slab);
        Pencil(slab,Hex("BBBFBD"),2);
        for(int x=10;x<244;x+=14) L(Ink,2.6f,x,37,x+18+J(4),10);
        Stroke(Ink,4.6f,slab,true);
        L(Ink,2,9,43,132,42,259,41);
        Begin("fragile",264,48);
        for(int i=0;i<4;i++)
        {
            int x=4+i*64;
            PointF[] piece=P(x,9,x+53,9,x+46,21,x+54,32,x+1,32,x+7,20);
            Pencil(piece,Hex("FF9834"),3);
            Stroke(Hex("984216"),3.5f,piece,true);
        }
        Begin("spikes",88,64);
        var spikes=P(4,59,24,5,43,57,64,3,84,59);
        Pencil(spikes,Red,3);
        Stroke(Ink,4,spikes,true);
        Begin("flag",102,156);
        L(Ink,6,16,151,15,77,13,8);
        var flag=P(16,11,51,7,95,16,72,41,94,64,57,55,16,58);
        Pencil(flag,Red,4);
        Stroke(Ink,5,flag,true);
        L(Ink,4,3,152,33,152);
        Begin("move",100,32);
        L(Blue,4,17,4,5,17,20,26);
        L(Blue,4,82,4,96,15,81,27);
        L(Blue,4,7,16,49,15,94,15);
        Begin("double",36,44);
        L(Blue,5,4,18,18,5,32,18);
        L(Blue,5,4,36,18,23,32,36);
        Begin("speed",58,65);
        L(Ink,3,11,5,6,31);
        L(Ink,4,28,14,25,59);
        L(Ink,3,46,5,47,28);
        Begin("spark",40,48);
        var s=P(19,3,23,19,36,23,23,27,19,45,15,27,4,23,15,18);
        Fill(Yellow,s);
        Stroke(Ink,2,s,true);
    }

    static void Doodles()
    {
        Begin("crown",156,103);
        var crown=P(28,92,7,34,51,51,68,7,99,44,146,12,132,76);
        Pencil(crown,Yellow,4);
        Stroke(Ink,5,crown,true);
        L(Ink,3,29,81,134,66);
        foreach(var q in new[]{new PointF(8,33),new PointF(68,7),new PointF(147,12)})
            Fill(Ink,Oval(q.X,q.Y,6,6));
        Begin("plane",222,146);
        var plane=P(8,61,211,8,146,131,101,93,69,119,66,80);
        Fill(Paper,plane);
        Pencil(P(68,80,208,11,103,94,69,119),Pale,3);
        Stroke(Ink,4,plane,true);
        L(Ink,3,67,81,207,10,90,82,146,130);
        L(Ink,3,70,117,90,83);
        Begin("cloud",208,106);
        var cloud=P(22,94,8,85,5,69,12,55,23,48,40,49,39,34,51,15,73,6,97,9,
            113,22,121,42,133,31,150,28,164,35,170,52,188,54,201,67,199,83,185,93,105,95);
        Fill(Paper,cloud);
        Stroke(Blue,3.5f,cloud,true);
        L(Pale,3,17,78,29,85,77,85);
        Begin("trail",246,143);
        PointF last=new PointF(7,131);
        for(int i=1;i<=96;i++)
        {
            float t=i/96f;
            var q=new PointF(7+230*t+36*(float)Math.Sin(t*6.28),
                131-94*t-25*(float)Math.Sin(t*8.2));
            if(i%6<4) L(Gray,2.3f,last.X,last.Y,q.X,q.Y);
            last=q;
        }
        Begin("sun",142,142);
        Pencil(Oval(71,71,36,36),Yellow,3);
        Stroke(Ink,3,Oval(71,71,36,36));
        for(int i=0;i<10;i++)
        {
            double a=i*0.628;
            float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
            L(Ink,3,71+dx*49,71+dy*49,71+dx*(64+J(4)),71+dy*(64+J(4)));
        }
        Begin("flower",130,134);
        for(int i=0;i<5;i++)
        {
            double a=i*1.256;
            var petal=Oval(65+32*(float)Math.Cos(a),67+32*(float)Math.Sin(a),23,24);
            Pencil(petal,Hex("F3919F"),4);
            Stroke(Ink,3,petal);
        }
        Fill(Yellow,Oval(65,66,16,16));
        Stroke(Ink,3,Oval(65,66,16,16));
        Begin("leaf",160,120);
        var leaf=P(16,97,19,64,32,37,52,21,91,13,131,13,152,6,143,35,126,66,111,82,86,96,50,102);
        Pencil(leaf,Hex("72BA8B"),4);
        Stroke(Ink,4,leaf,true);
        L(Ink,3,6,110,55,77,98,45,129,29);
        L(Ink,3,49,48,53,78,89,78);
        Begin("moon",144,144);
        var moon=P(87,10,62,13,40,26,23,52,20,83,34,111,52,126,78,132,108,125,130,101,
            111,104,89,99,70,83,62,63,64,40,75,21);
        Pencil(moon,Yellow,4);
        Stroke(Ink,4,moon,true);
        Star(105,44,17);
        Begin("snow",144,144);
        for(int i=0;i<6;i++)
        {
            var save=g.Save();
            g.TranslateTransform(72,72);
            g.RotateTransform(i*60+12);
            L(Blue,4,0,0,0,-65);
            L(Blue,4,-17,-56,0,-37,17,-56);
            g.Restore(save);
        }
        Begin("planet",180,144);
        var planet=Oval(90,72,55,55);
        Pencil(planet,Hex("ADA4D7"),4);
        Stroke(Ink,4,planet);
        L(Ink,4,34,76,14,89,5,100,7,108,26,110,69,101,123,83,164,60,174,48,171,41,151,42,139,46);
        Begin("ticks",116,72);
        L(Ink,5,7,54,39,66);
        L(Ink,5,33,12,58,49);
        L(Ink,5,92,7,83,42);
    }

    static void Box(string key,int w,int h,Color tint)
    {
        Begin(key,w,h);
        var box=P(6,9,w/2,6,w-9,8,w-6,h-10,w/2,h-6,8,h-7);
        Fill(Paper,box);
        if(tint!=Paper) Pencil(box,tint,5.2f,0.29f);
        Stroke(Ink,3.6f,box,true);
        L(Ink,2.1f,11,h-4,w-5,h-6,w-4,13);
    }

    static void UI()
    {
        Begin("modal",468,548);
        var page=P(9,18,455,10,462,529,16,540);
        Fill(Paper,page);
        for(int y=68;y<520;y+=40) L(A(Pale,89),1.3f,18,y,451,y-7);
        Stroke(Ink,3,page,true);
        Pencil(P(164,9,303,2,310,38,168,43),Yellow,6);
        Box("action",418,102,Yellow);
        Box("tileOn",218,108,Yellow);
        Box("tile",218,108,Paper);
        Begin("underline",240,26);
        L(Blue,4,7,10,85,7,174,10,234,12);
        L(Blue,2,58,16,154,14,202,17);
        Begin("highlight",410,46);
        for(int j=0;j<5;j++) L(A(Yellow,88),10,8+J(3),11+j*6,201,9+j*6,400+J(5),8+j*6);
        foreach(string key in new[]{"control","down","jump"})
        {
            Begin(key,120,120);
            var c=Oval(59,59,50,49);
            Fill(Paper,c);
            if(key!="control") Pencil(c,key=="jump"?Hex("FF9181"):Pale,4);
            Stroke(Ink,4,c,true);
            Stroke(A(Ink,148),1.8f,Oval(61,61,53,49));
        }
        Begin("star",88,88);
        Star(44,46,39);
        Begin("empty",88,88);
        Star(44,46,39,true);
        Begin("left",80,80);
        L(Ink,6,40,9,10,38,41,69);
        L(Ink,6,12,39,69,39);
        Begin("right",80,80);
        L(Ink,6,40,9,70,38,39,69);
        L(Ink,6,69,39,11,39);
        Begin("up",80,80);
        L(Ink,6,10,38,39,9,69,38);
        L(Ink,6,39,11,40,70);
        Begin("pause",72,72);
        L(Ink,11,23,13,22,59);
        L(Ink,11,50,12,49,58);
        Begin("lock",46,54);
        L(Gray,4,11,23,12,11,17,6,26,5,33,11,34,22);
        Stroke(Gray,4,P(6,22,40,21,40,47,7,48),true);
        L(Gray,4,23,30,23,38);
        foreach(var key in new[]{"sound","silent"})
        {
            Begin(key,78,78);
            var speaker=P(5,28,19,27,37,12,37,65,19,50,6,50);
            Pencil(speaker,Blue,3);
            Stroke(Ink,4,speaker,true);
            if(key=="silent") { L(Red,5,49,30,70,51); L(Red,5,49,52,70,28); }
            else { L(Ink,4,49,27,54,34,55,43,50,52); L(Ink,4,59,16,68,27,70,42,67,52,60,61); }
        }
        foreach(string key in new[]{"ink","clean","faint","red"})
        {
            Begin(key,12,12);
            using(var b=new SolidBrush(key=="ink"?Ink:key=="clean"?Paper:key=="red"?Red:Pale))
                g.FillRectangle(b,0,0,12,12);
        }
    }

    static void Type()
    {
        Label("revive","▶ 광고 보고 부활",26,Blue);
        Label("assisted","부활 시 시간 기록 제외",21,Gray);
        Label("privacy","개인정보 설정",22,Blue);
        foreach(string s in new[]{"새벽 성채","벚꽃 노을","비취 폭포","달빛 탑","오로라 빙하","일식의 제단",
            "시작하기","이어하기","다음 코스","계속하기","코스 선택","다시 도전","잠시 멈춤",
            "전체 완주","코스 완주","앗, 떨어졌다!","앗, 가시!","최고 기록","처음으로"})
            Label(s,s,35,Ink);
        foreach(string s in new[]{"점선은 밑에서 통과!","빗금 발판은 옆으로 돌아가요","화살표 발판은 움직여요","주황 발판은 한 번만!","가시를 피해요",
            "옆으로 나가서 점프 후 복귀","높은 곳은 꼭대기에서 한 번 더","공중에서 톡! 한 번 더 점프"})
            Label(s,s,28,Ink);
        foreach(string key in new[]{"STAGE","WORLD"})
            Label(key,key,26,Blue,"Segoe Print");
        foreach(char c in "0123456789/") Label(c.ToString(),c.ToString(),38,Ink,"Segoe Print");
        foreach(string s in new[]{"바람 언덕","가시 정원","낙엽 다리","초승달 길","얼음 절벽","유성 지대","태양 계단","장미 미로","회오리 숲","한밤의 탑","눈보라 고개","마지막 궤도"})
            Label(s,s,28,Ink);
        Begin(".",16,44);
        Fill(Ink,Oval(7,36,5,5));
    }

    static void Settings()
    {
        Label("dragHint","버튼을 위아래로 끌어 보세요",22,Blue);
        Label("버튼 크기","버튼 크기",28,Ink);
        Begin("gear",56,56);
        var teeth=new PointF[32];
        for(int i=0;i<teeth.Length;i++)
        {
            double a=(i-0.5)*Math.PI/16;
            float r=i%4<2?25:19;
            teeth[i]=new PointF(28+r*(float)Math.Cos(a),28+r*(float)Math.Sin(a));
        }
        Pencil(teeth,Pale,2.2f);
        Stroke(Ink,2.8f,teeth,true);
        Fill(Paper,Oval(28,28,8,8));
        Stroke(Ink,2.6f,Oval(28,28,8,8));

        foreach(string key in new[]{"switchOn","switchOff"})
        {
            Begin(key,84,46);
            bool on=key=="switchOn";
            var outline=P(23,4,62,4,71,6,78,13,81,23,78,33,71,40,62,42,
                23,42,14,40,6,33,3,23,6,13,13,6);
            Fill(Paper,outline);
            Pencil(outline,on?Hex("65C798"):Hex("C3C7CD"),3);
            Stroke(Ink,2.7f,outline,true);
            var thumb=Oval(on?61:23,23,14,14);
            Fill(Paper,thumb);
            Stroke(Ink,2.4f,thumb,true);
        }
        foreach(string key in new[]{"minus","plus"})
        {
            Begin(key,32,32);
            L(Ink,3.5f,4,16,28,16);
            if(key=="plus") L(Ink,3.5f,16,4,16,28);
        }
        Begin("drag",32,58);
        L(Blue,3,5,16,16,5,27,16);
        L(Blue,3,16,5,16,53);
        L(Blue,3,5,42,16,53,27,42);

        foreach(string s in new[]{"설정","소리","완료","켬","끔"})
            Label(s,s,28,Ink);
    }

    static void Main()
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Page();
        Logo();
        UI();
        Orb("ball",Red);
        Orb("spent",Hex("539AE3"));
        Pads();
        Doodles();
        Type();
        Settings();
        Label("policy","개인정보처리방침",24,Blue);
        sheet.Save("Assets/Resources/Sky/Art.png",ImageFormat.Png);
        File.WriteAllText("Assets/Resources/Sky/ArtIndex.txt",index.ToString(),new UTF8Encoding(false));
        Console.WriteLine("Notebook sprites: "+packed.Count);
    }
}
