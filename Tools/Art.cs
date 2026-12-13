// Offline vector and type atlas for both Unity and Windows.
using System;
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
    static int x=3,y=3,row;
    const string Ink="142E40", Gray="385164", Red="CB3529", Teal="0E4854", Gold="DE931E", White="FFFCF0";

    static SolidBrush Brush(string color) { return new SolidBrush(ColorTranslator.FromHtml("#"+color)); }

    static void Begin(string key,int w,int h)
    {
        if(x+w+4>sheet.Width) { y+=row+5; row=0; x=3; }
        if(y+h>=sheet.Height) throw new Exception("Atlas overflow: "+key);
        g.ResetTransform();
        g.ResetClip();
        g.TranslateTransform(x,y);
        g.SetClip(new Rectangle(0,0,w,h));
        index.AppendFormat("{0}|{1}|{2}|{3}|{4}\n",key,x,y,w,h);
        x+=w+5;
        row=Math.Max(h,row);
    }

    static void Block(string key,int w,int h,int radius,string color)
    {
        Begin(key,w,h);
        using(var b=Brush(color))
        using(var path=new GraphicsPath())
        {
            if(radius==0) { g.FillRectangle(b,0,0,w,h); return; }
            int d=radius*2;
            path.AddArc(0,0,d,d,180,90);
            path.AddArc(w-d,0,d,d,270,90);
            path.AddArc(w-d,h-d,d,d,0,90);
            path.AddArc(0,h-d,d,d,90,90);
            path.CloseFigure();
            g.FillPath(b,path);
        }
    }

    static void Line(string color,float width,params int[] coords)
    {
        var points=Points(coords);
        using(var pen=new Pen(ColorTranslator.FromHtml("#"+color),width))
        {
            pen.LineJoin=LineJoin.Round;
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawLines(pen,points);
        }
    }

    static Point[] Points(int[] coords)
    {
        var pts=new Point[coords.Length/2];
        for(int i=0;i<pts.Length;i++) pts[i]=new Point(coords[i*2],coords[i*2+1]);
        return pts;
    }

    static void Polygon(string color,params int[] coords)
    {
        using(var brush=Brush(color)) g.FillPolygon(brush,Points(coords));
    }

    static void Text(string key,string text,int height,string color,string family="Malgun Gothic",bool bold=true)
    {
        using(var path=new GraphicsPath())
        using(var face=new FontFamily(family))
        using(var brush=Brush(color))
        {
            path.AddString(text,face,bold?1:0,100,new Point(0,0),StringFormat.GenericTypographic);
            var bounds=path.GetBounds();
            float scale=height/bounds.Height;
            Begin(key,(int)Math.Ceiling(bounds.Width*scale)+4,height+4);
            using(var m=new Matrix(scale,0,0,scale,2-bounds.X*scale,2-bounds.Y*scale))
                path.Transform(m);
            g.FillPath(brush,path);
        }
    }

    static void Panel(string key,int w,int h,int radius,string top,string bottom)
    {
        Begin(key,w,h);
        using(var shape=new GraphicsPath())
        {
            int d=2*radius;
            shape.AddArc(2,2,d,d,180,90);
            shape.AddArc(w-d-2,2,d,d,270,90);
            shape.AddArc(w-d-2,h-d-2,d,d,0,90);
            shape.AddArc(2,h-d-2,d,d,90,90);
            shape.CloseFigure();
            using(var paint=new LinearGradientBrush(new Rectangle(0,0,w,h),
                ColorTranslator.FromHtml("#"+top),ColorTranslator.FromHtml("#"+bottom),90f))
                g.FillPath(paint,shape);
            using(var border=new Pen(Color.FromArgb(225,189,107),3)) g.DrawPath(border,shape);
            if(key=="action")
            {
                using(var inset=new Matrix((w-12f)/w,0,0,(h-12f)/h,6,6)) shape.Transform(inset);
                using(var edge=new Pen(Color.FromArgb(155,236,212,158),1.4f)) g.DrawPath(edge,shape);
            }
        }
    }

    static void Title(string word,int w,int h)
    {
        Begin(word,w+24,h+32);
        using(var path=new GraphicsPath())
        using(var face=new FontFamily("Times New Roman"))
        {
            path.AddString(word,face,1,100,new Point(0,0),StringFormat.GenericTypographic);
            var bounds=path.GetBounds();
            float sx=w/bounds.Width,sy=h/bounds.Height;
            using(var m=new Matrix(sx,0,0,sy,12-bounds.X*sx,12-bounds.Y*sy))
                path.Transform(m);
            using(var shadow=new Pen(Color.FromArgb(31,48,61),14){LineJoin=LineJoin.Round})
            {
                g.TranslateTransform(0,7);
                g.DrawPath(shadow,path);
                g.TranslateTransform(0,-7);
                shadow.Width=11;
                shadow.Color=Color.FromArgb(116,74,27);
                g.DrawPath(shadow,path);
                shadow.Width=7;
                shadow.Color=Color.FromArgb(255,207,102);
                g.DrawPath(shadow,path);
            }
            using(var paint=new LinearGradientBrush(new Rectangle(0,0,w,h+16),
                Color.White,Color.FromArgb(255,235,179),90f)) g.FillPath(paint,path);
        }
    }

    static void Main()
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Title("BOUNCE",723,117);
        Title("KING",528,129);
        Block("ink",12,12,0,Ink);
        Block("red",12,12,0,Red);
        Block("faint",12,12,0,"D4DAD9");
        Block("mist",12,12,0,"FEFBF1");
        Panel("action",440,80,14,"18636C","082738");
        Panel("secondary",440,80,14,"FFFFFD","F6EDDE");
        Panel("tile",200,100,14,"FFFFFF","F6F2E7");
        Panel("tileOn",200,100,14,Teal,Ink);
        Panel("control",130,90,20,"FFFFFF","F7EEDD");
        Panel("down",130,90,20,"A2BAC5","56768B");
        Panel("jump",130,90,20,"FA5E3C","A81725");
        Panel("modal",460,490,22,"FFFEF6","F7F2E8");
        Panel("option",175,72,12,"FFFFFF","F6EDDE");
        Panel("ribbon",510,88,17,"FFFEF6","F8F3E5");
        Panel("hint",400,54,20,"FFFEF6","F8F3E5");
        Panel("soundBox",58,58,26,"FFFEF6","F8F3E5");
        Panel("counter",190,58,26,"FFFEF6","F8F3E5");
        Begin("move",100,32);
        foreach(int k in new[]{10,5})
        {
            string color=k==10?White:Teal;
            Line(color,k,18,5,5,16,18,27);
            Line(color,k,82,5,95,16,82,27);
            Line(color,k,6,16,94,16);
        }
        foreach(string key in new[]{"star","empty"})
        {
            Begin(key,80,80);
            Polygon(key=="star"?Gold:"D4DADB",40,1,52,26,80,30,60,50,65,78,40,64,15,78,20,50,0,30,28,26);
        }
        Begin("pause",52,52);
        Line(Ink,7,16,9,16,43);
        Line(Ink,7,36,9,36,43);
        Begin("left",64,64);
        Line(Ink,6,35,11,13,32,35,53);
        Line(Ink,6,14,32,56,32);
        Begin("right",64,64);
        Line(Ink,6,29,11,51,32,29,53);
        Line(Ink,6,50,32,8,32);
        Begin("up",64,64);
        Line(White,6,10,32,32,10,54,32);
        Line(White,6,32,10,32,56);
        Begin("double",32,40);
        Line(White,8,4,17,16,5,28,17);
        Line(White,8,4,34,16,22,28,34);
        Line(Gray,4,4,17,16,5,28,17);
        Line(Gray,4,4,34,16,22,28,34);
        Begin("lock",42,50);
        using(var pen=new Pen(ColorTranslator.FromHtml("#849096"),4))
        {
            g.DrawArc(pen,10,4,22,28,180,180);
            g.DrawRectangle(pen,5,19,32,25);
        }
        Begin("sound",64,64);
        Polygon(Ink,6,24,16,24,32,10,32,54,16,40,6,40);
        using(var pen=new Pen(ColorTranslator.FromHtml("#"+Ink),4))
        {
            g.DrawArc(pen,21,18,26,28,-55,110);
            g.DrawArc(pen,12,8,46,48,-55,110);
        }
        Begin("silent",64,64);
        Polygon(Ink,6,24,16,24,32,10,32,54,16,40,6,40);
        Line(Ink,4,41,24,56,40);
        Line(Ink,4,56,24,41,40);
        foreach(string s in new[]{"구름 초원","벚꽃 노을","비취 폭포","달빛 탑","오로라 빙하","별의 왕국",
            "코스 선택","다시 도전","잠시 멈춤","전체 완주","코스 완주","화면 밖으로 떨어졌어요","가시에 닿았어요","최고 기록","처음으로"})
            Text(s,s,32,Ink);
        foreach(string s in new[]{"시작하기","이어하기","다시 도전","다음 코스","계속하기","코스 선택"})
            Text("on"+s,s,32,White);
        foreach(string s in new[]{"점선은 아래에서 통과","실선은 옆으로 돌아서","화살표는 이동 발판","주황 발판은 한 번만","빨간 가시는 피하기",
            "옆으로 나가서 점프 후 복귀","높은 곳은 정점에서 한 번 더","좌우 이동  /  탭으로 한 번 더 점프","이동","공중 점프"})
            Text(s,s,28,Gray);
        foreach(string s in new[]{"STAGE","WORLD"})
            Text(s,s,24,Gray,"Arial");
        foreach(char c in "0123456789/")
        {
            Text(c.ToString(),c.ToString(),36,Ink,"Arial");
            Text("on"+c,c.ToString(),36,White,"Arial");
        }
        Begin(".",14,40);
        using(var brush=Brush(Ink)) g.FillEllipse(brush,3,29,8,8);
        sheet.Save("Assets/Resources/Sky/Art.png",ImageFormat.Png);
        File.WriteAllText("Assets/Resources/Sky/ArtIndex.txt",index.ToString(),new UTF8Encoding(false));
        Console.WriteLine("Atlas rows used: "+(y+row));
    }
}
