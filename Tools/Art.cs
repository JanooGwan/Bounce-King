// Builds the original vector artwork and lettering into a single runtime sprite sheet.
// Run on Windows with Malgun Gothic and Arial Black installed.
using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

class Art
{
    static Bitmap sheet = new Bitmap(2048,2048);
    static Graphics g = Graphics.FromImage(sheet);
    static StringBuilder index = new StringBuilder();
    static int x=3, y=3, row;
    const string Ink="193063", White="ffffff", Gold="ffd647", Navy="213e78";

    static Color C(string hex) { return ColorTranslator.FromHtml("#"+hex); }
    static void Begin(string key,int w,int h)
    {
        if (x+w+4>sheet.Width) { y+=row+5; row=0; x=3; }
        if (y+h>=sheet.Height) throw new Exception("Atlas overflow: "+key);
        g.ResetTransform();
        g.ResetClip();
        g.TranslateTransform(x,y);
        g.SetClip(new Rectangle(0,0,w,h));
        index.AppendFormat("{0}|{1}|{2}|{3}|{4}\n",key,x,y,w,h);
        x+=w+5;
        row=Math.Max(h,row);
    }

    static void Paint(GraphicsPath p, string a, string b=null, float stroke=0,string edge=Ink)
    {
        var r=p.GetBounds();
        r.Inflate(1,1);
        using (var brush=new LinearGradientBrush(r,C(a),C(b??a),90f))
            g.FillPath(brush,p);
        if(stroke>0) using (var pen=new Pen(C(edge),stroke) {LineJoin=LineJoin.Round})
            g.DrawPath(pen,p);
        p.Dispose();
    }

    static void Box(float l,float t,float w,float h,float r,string a,string b=null,float stroke=0,string edge=Ink)
    {
        var p=new GraphicsPath();
        float d=r*2;
        p.AddArc(l,t,d,d,180,90);
        p.AddArc(l+w-d,t,d,d,270,90);
        p.AddArc(l+w-d,t+h-d,d,d,0,90);
        p.AddArc(l,t+h-d,d,d,90,90);
        p.CloseFigure();
        Paint(p,a,b,stroke,edge);
    }

    static void Dot(float l,float t,float w,float h,string a,string b=null,float stroke=0,string edge=Ink)
    {
        var p=new GraphicsPath();
        p.AddEllipse(l,t,w,h);
        Paint(p,a,b,stroke,edge);
    }

    static void Poly(string a,string b,float stroke,params int[] coords)
    {
        var pts=new Point[coords.Length/2];
        for(int i=0;i<pts.Length;i++) pts[i]=new Point(coords[i*2],coords[i*2+1]);
        var p=new GraphicsPath();
        p.AddPolygon(pts);
        Paint(p,a,b,stroke);
    }

    static GraphicsPath Letters(string s,int w,int h,bool ko)
    {
        var path=new GraphicsPath();
        using (var family=new FontFamily(ko?"Malgun Gothic":"Arial Black"))
            path.AddString(s,family,ko?1:0,100,new Point(0,0),StringFormat.GenericTypographic);
        var r=path.GetBounds();
        using (var m=new Matrix(w/r.Width,0,0,h/r.Height,-r.X*w/r.Width,-r.Y*h/r.Height))
            path.Transform(m);
        return path;
    }

    static void Title(string key,int w,int h,bool gold)
    {
        Begin(key,w+42,h+58);
        g.TranslateTransform(21,20);
        using(var p=Letters(key,w,h,false))
        {
            using(var pen=new Pen(C(Ink),37) {LineJoin=LineJoin.Round})
            {
                g.TranslateTransform(0,13);
                g.DrawPath(pen,p);
                g.TranslateTransform(0,-13);
                g.DrawPath(pen,p);
                pen.Width=22;
                pen.Color=C(gold?"fc7930":"3c97db");
                g.DrawPath(pen,p);
                pen.Width=9;
                pen.Color=C(gold?"fff5ad":White);
                g.DrawPath(pen,p);
            }
            Paint((GraphicsPath)p.Clone(),gold?"fff874":White,gold?"ffaf20":"b8f9ff");
        }
    }

    static void Ball()
    {
        Begin("ball",240,300);
        Dot(8,67,224,224,"ffffff","b8ceff",12);
        Dot(20,78,198,189,"ffffff","effaff");
        Dot(47,104,43,30,White);
        foreach (int a in new[]{72,140})
        {
            Dot(a,148,28,48,Ink,"314e86");
            Dot(a+5,152,12,15,White);
        }
        Dot(38,192,38,20,"ffb4aa","ff819c");
        Dot(164,192,38,20,"ffb4aa","ff819c");
        using(var pen=new Pen(C(Ink),8){StartCap=LineCap.Round,EndCap=LineCap.Round})
            g.DrawArc(pen,103,190,34,24,15,150);
        // Crown with a raised ruby and three gold finials.
        g.TranslateTransform(-16,17);
        g.RotateTransform(-8);
        Poly("ffea55","ff9b16",10,54,31,92,55,120,13,148,55,186,31,172,92,68,92);
        Box(61,79,117,24,11,"fff76e","ffb92f",8);
        foreach(int a in new[]{53,120,187}) Dot(a-12,a==120?3:16,24,24,"ffff9c",Gold,7);
        Poly("ff9096","ef275d",6,120,49,135,65,120,81,105,65);
    }

    static void Items()
    {
        Begin("star",100,100);
        Poly("fffd82","ff9c11",7,50,7,64,33,94,39,73,61,77,91,50,78,23,91,27,61,6,39,36,33);
        Poly("fffade","ffe557",0,50,16,50,52,16,42,40,39);
        Dot(36,46,7,13,Ink);
        Dot(57,46,7,13,Ink);
        Begin("empty",100,100);
        Poly("96b3da","6881b2",6,50,7,64,33,94,39,73,61,77,91,50,78,23,91,27,61,6,39,36,33);
        Begin("shine",60,60);
        Poly(White,"fffab9",0,30,0,37,22,60,30,37,38,30,60,23,38,0,30,23,22);
        Begin("puff",64,64); Dot(2,2,60,60,White,"c4f6ff");
        Begin("ring",100,100);
        using (var pen=new Pen(C(White),6)) g.DrawEllipse(pen,4,4,92,92);
        Begin("flag",100,120);
        Box(12,10,10,108,5,White,"b0e8ff",5);
        Poly("ff9b51","fa2764",6,21,17,94,41,21,65);
        Dot(5,4,24,24,"fffdd8",Gold,5);
        Begin("spike",80,64);
        Poly("fff1ed","ef2055",6,4,60,20,16,31,35,45,4,57,34,65,17,76,60);
        Begin("up",64,52);
        Poly(White,"c6fffe",5,4,34,32,6,60,34,50,45,32,28,14,45);
        Begin("left",64,64);
        Poly(Navy,Ink,0,5,32,40,3,40,19,60,19,60,45,40,45,40,61);
        Begin("right",64,64);
        Poly(Navy,Ink,0,59,32,24,3,24,19,4,19,4,45,24,45,24,61);
        Begin("pause",64,64);
        Box(9,6,18,52,6,Navy,Ink);
        Box(37,6,18,52,6,Navy,Ink);
        Begin("lock",60,68);
        Box(13,4,34,47,17,"a1bcdc",null,6);
        Box(5,26,50,37,8,"f3faff","b5cdef",6);
        Dot(24,37,12,16,Navy);
    }


    static void Platforms()
    {
        string[] top={"adff80","82fff9","ffe4a1","ff916f","fffa95"};
        string[] bottom={"20be96","139ee9","ee8632","ed3462","ffae21"};
        for(int i=0;i<5;i++)
        {
            Begin("pad"+i,260,76);
            Box(12,16,236,52,25,"98bcff","5676b4",9);
            Box(5,5,250,43,20,top[i],bottom[i],9);
            Box(24,11,212,6,3,White);
            if(i==1)
            {
                Poly(White,null,0,40,28,58,18,58,38);
                Poly(White,null,0,220,28,202,18,202,38);
                Box(84,25,92,7,3,White);
            }
            if(i==2) Poly(Ink,null,0,107,3,127,3,112,21,139,26,117,53,119,33,92,29);
            if(i==4) for(int n=0;n<12;n++) Box(34+n*16,19+n%2*11,16,11,1,Navy);
        }
        Begin("cloud",420,142);
        Dot(12,24,396,109,"dffaff","89c1f7",9);
        foreach (int a in new[]{8,80,171,258,320}) Dot(a,12+(int)(14*Math.Sin(a)),90,86,White,"d6f5fe");
        Dot(41,27,334,78,White,"e2faff");
    }

    static void Panel(string key,int w,int h,int r,string a,string b,bool raised)
    {
        Begin(key,w,h);
        if(raised) Box(5,12,w-10,h-17,r,Ink,Ink,7);
        Box(5,5,w-10,h-(raised?21:10),r,a,b,7);
        if(raised) Box(r,11,w-2*r,6,3,"fff6d9");
    }

    static void Main()
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Title("BOUNCE",590,122,false);
        Title("KING",437,135,true);
        Ball();
        Items();
        Platforms();
        Panel("play",430,116,45,"fff66e","ffac20",true);
        Panel("ice",430,116,45,White,"abe5ff",true);
        Panel("card",480,500,48,"ffffff","d8edff",false);
        Panel("strip",480,72,31,"ffffff","d8edff",false);
        Panel("tag",400,72,30,"304f89",Ink,false);
        Panel("tile",142,144,28,White,"bce6ff",true);
        Panel("chosen",142,144,28,"fff579","ffb52a",true);
        Panel("dim",142,144,28,"95b2d4","718cb6",true);
        Panel("key",156,156,66,"f5ffff","91d9fe",true);
        Panel("hot",156,156,66,"fff777","ffb121",true);
        Begin("shade",10,10); using(var brush=new SolidBrush(C(Ink))) g.FillRectangle(brush,0,0,10,10);
        Begin("line",24,24); Box(0,0,24,24,12,Gold);
        foreach(string s in new[]{"구름 초원","벚꽃 노을","비취 폭포","달빛 탑","오로라 빙하","별의 왕국",
            "코스 선택","시작하기","이어하기","다시 도전","다음 코스","계속하기","잠시 멈춤","하늘 정복!","완주 성공!",
            "아래로 떨어졌어요","가시에 닿았어요","점프","최고 기록","왼쪽","오른쪽","처음으로",
            "좌우를 누르고 화면을 탭해 점프","높은 곳은 정점에서 한 번 더!","화살표 발판은 좌우로 움직여요","금이 간 발판은 한 번만 밟아요","빨간 가시를 조심하세요",
            "바람을 타고 더 높이","빙하 위를 가볍게","마지막 왕관을 향해","공중 점프","전부 완주!","소리","무음","초"})
        {
            int w=(int)(s.Replace(" ","").Length*32+(s.Length-s.Replace(" ","").Length)*14);
            Begin(s,w+6,40);
            g.TranslateTransform(3,3);
            Paint(Letters(s,w,34,true),Ink,null,0.8f);
        }
        Begin(".",14,40);
        Dot(2,27,10,10,Ink);
        foreach(char ch in "0123456789/")
        {
            int width=ch=='/'?15:26;
            Begin(ch.ToString(),width+4,40);
            g.TranslateTransform(2,3);
            Paint(Letters(ch.ToString(),width,34,false),Ink);
        }
        sheet.Save("Assets/Resources/Sky/Art.png",ImageFormat.Png);
        File.WriteAllText("Assets/Resources/Sky/ArtIndex.txt",index.ToString(),new UTF8Encoding(false));
        Console.WriteLine("Atlas rows used: "+(y+row));
    }
}
