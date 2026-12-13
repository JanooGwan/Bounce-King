using System;
using System.Drawing;
using System.Drawing.Imaging;
using Sky;

class Smoke
{
    static void Main()
    {
        try { Verify(); }
        catch(Exception error) { Console.Error.WriteLine(error.Message); Environment.Exit(1); }
    }

    static void Verify()
    {
        using(var frame=new Bitmap(540,960))
        using(var graphics=Graphics.FromImage(frame))
        {
            using (var window=new Desktop())
            {
                window.DrawToBitmap(frame, new Rectangle(0,0,540,960));
                Console.WriteLine("Desktop form, resources, audio initialization and initial paint OK");
            }
            var g=new Game();
            using(var painter=new Painter(g))
            {
                Action<string> snap=delegate(string name)
                {
                    painter.Draw(graphics,1);
                    frame.Save("Builds/"+name+".png",ImageFormat.Png);
                };
                Action<int,int,Button> press=delegate(int x,int y,Button expected)
                {
                    Button hit=painter.View.Hit(x,y);
                    if(hit!=expected) throw new Exception("hit "+hit+" vs "+expected);
                    g.Press(hit);
                };
                snap("home");
                press(260,820,Button.Map);
                snap("map");
                press(162,291,Button.Stage);
                g.Tick(0.07f,0,false);
                snap("play");
                for(int i=0;i<150;i++) g.Tick(0.02f,0,false);
                bool hint=false;
                var tutorial=new View(g,System.IO.File.ReadAllText("Assets/Resources/Sky/ArtIndex.txt"),
                    delegate(Sky.Region src,float x,float y,float w,float h,float opacity)
                    {
                        if(y>750 && y<790 && w>200 && h==20) hint=true;
                    });
                tutorial.Draw();
                if(!hint) throw new Exception("First-stage instructions vanished before 3 seconds");
                press(475,58,Button.Pause);
                snap("pause");
                press(260,575,Button.Accept);
                for(int i=0;i<120;i++) g.Tick(0.02f,-1,false);
                snap("fail");
                press(267,580,Button.Accept);
                for(int i=0;i<60;i++) g.Record(i,i%4,15);
                for(int i=0;i<60;i++)
                {
                    g.Start(i);
                    if(i%10==0) snap("world"+i);
                    for(int k=0;k<7200 && g.Page==Page.Play;k++)
                    {
                        Run r=g.Run;
                        g.Tick(Run.Dt,Pilot.Axis(r),Pilot.Tap(r));
                        if(i==32 && k==460) snap("night");
                    }
                    if(g.Page!=Page.Won || g.Run.Stars!=3) throw new Exception("finish "+i);
                    if(i==59) snap("finish");
                }
                press(270,579,Button.Accept);
                snap("cleared");
                Console.WriteLine("Rendered home, stages, play, pause, fail, all worlds and ending. Pointer actions OK");
            }
        }
    }
}
