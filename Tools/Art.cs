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
    const string Ink="1B2430", Gray="65717B", Red="F34834", Teal="00867F", Gold="F9B620", White="FFFFFF";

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

    static void Main()
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        string[] paper={"F7F7F2","FFF1E9","E9F7F2","F1EDFB","ECF4FC","FCF4DD"};
        for(int i=0;i<paper.Length;i++) Block("bg"+i,12,12,0,paper[i]);
        Block("ink",12,12,0,Ink);
        Block("red",12,12,0,Red);
        Block("faint",12,12,0,"D4DAD9");
        Block("ball",128,128,64,Red);
        Begin("spent",128,128);
        using(var pen=new Pen(ColorTranslator.FromHtml("#"+Red),17))
            g.DrawEllipse(pen,9,9,110,110);
        Block("dot",20,20,10,Ink);
        Block("accent",20,20,10,Red);
        Block("action",440,80,13,Ink);
        Block("secondary",440,80,13,White);
        Block("tile",128,112,12,White);
        Block("tileOn",128,112,12,Ink);
        Block("control",130,90,18,White);
        Block("down",130,90,18,"DCE3E4");
        Block("jump",130,90,18,Red);
        Block("modal",460,490,24,White);
        Block("option",175,72,10,"EDF0F1");

        Begin("pass",240,16);
        for(int i=0;i<8;i++) Line(Teal,12,6+i*30,8,19+i*30,8);
        Begin("break",240,16);
        for(int i=0;i<4;i++) Line("BA620E",12,6+i*60,8,45+i*60,8);
        Begin("move",100,32);
        Line(Teal,5,18,4,5,16,18,28);
        Line(Teal,5,82,4,95,16,82,28);
        Line(Teal,5,6,16,94,16);
        Begin("flag",56,76);
        Line(Ink,5,6,72,6,4);
        Polygon(Red,9,3,54,3,40,21,54,39,9,39);
        Begin("spike",78,54);
        Polygon(Red,0,54,20,0,39,50,58,0,78,54);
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
        Text("BOUNCE","BOUNCE",122,Ink,"Arial Black",false);
        Text("KING","KING",122,Ink,"Arial Black",false);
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
