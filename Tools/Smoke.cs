using System;
using System.Drawing;
using System.Drawing.Imaging;
using Sky;

class Smoke
{
    sealed class PreviewAds : IGameAds
    {
        public bool RewardReady { get { return true; } }
        public bool PrivacyRequired { get { return true; } }
        public bool TryShow(AdKind kind,Action<bool> done) { return false; }
    }
    static void Main()
    {
        try { Verify(); }
        catch(Exception error) { Console.Error.WriteLine(error.Message); Environment.Exit(1); }
    }

    static void CheckClock()
    {
        using(var owner=new System.Windows.Forms.Control())
        {
            owner.CreateControl();
            int frames=0;
            using(var clock=new FrameClock(owner,delegate { frames++; }))
            {
                for(int cycle=0;cycle<2;cycle++)
                {
                    clock.Paused=true;
                    int before=frames;
                    System.Threading.Thread.Sleep(65);
                    System.Windows.Forms.Application.DoEvents();
                    if(frames!=before) throw new Exception("Idle clock still ticking");
                    clock.Paused=false;
                    var watch=System.Diagnostics.Stopwatch.StartNew();
                    while(frames==before && watch.ElapsedMilliseconds<1500)
                    {
                        System.Threading.Thread.Sleep(5);
                        System.Windows.Forms.Application.DoEvents();
                    }
                    if(frames==before) throw new Exception("Clock did not resume");
                }
                clock.Paused=true;
            }
        }
        Console.WriteLine("Desktop clock pause, resume and shutdown OK");
    }

    static void CheckTallScreen()
    {
        var game=new Game { Unlocked=5 };
        using(var painter=new Painter(game))
        using(var frame=new Bitmap(720,1600))
        using(var surface=Graphics.FromImage(frame))
        {
            var view=painter.View;
            // Physical pixels, including the camera cutout and gesture strip.
            float scale=view.Fit(720,1516,64,20);
            Action<string> draw=delegate(string name)
            {
                surface.Clear(Color.Transparent);
                painter.Draw(surface,scale);
                for(int y=1;y<1599;y++)
                    if(frame.GetPixel(350,y).A<220) throw new Exception(name+" gap at "+y);
                frame.Save("Builds/tall-"+name+".png",ImageFormat.Png);
            };
            Action<int,int,Button> hit=delegate(int x,int y,Button button)
            {
                if(view.Hit(x/scale,y/scale)!=button) throw new Exception("Tall touch "+button);
            };
            draw("home");
            hit(637,140,Button.Settings);
            game.Press(Button.Settings);
            draw("settings");
            hit(119,1475,Button.Left);
            game.Back();
            game.Press(Button.Map);
            draw("map");
            hit(504,896,Button.Stage+5);
            game.Start(5);
            draw("play");
            hit(643,119,Button.Pause);
            hit(119,1475,Button.Left);
            hit(296,1475,Button.Right);
            hit(599,1475,Button.Jump);
            hit(119,1238,Button.Jump);
            hit(250,27,Button.None);
            hit(250,1598,Button.None);
            game.Back();
            draw("pause");
            hit(360,955,Button.Accept);
            game.Accept();
            for(int i=0;i<7200 && game.Page==Page.Play;i++)
                game.Tick(Run.Dt,Pilot.Axis(game.Run),Pilot.Tap(game.Run));
            if(game.Page!=Page.Won) throw new Exception("Tall finish");
            draw("won");
            hit(360,955,Button.Accept);
            hit(238,1069,Button.Retry);
            hit(482,1069,Button.Map);
            if(frame.GetPixel(300,8).R>235 || frame.GetPixel(300,1590).R>235)
                throw new Exception("Result shade must extend to screen edges");
            game.Start(5);
            scale=view.Fit(720,1600,0,0);
            draw("full");
            hit(119,1495,Button.Left);
            view.Fit(540,960,0,0);
            painter.Draw(surface,1);
            if(view.Hit(89,881)!=Button.Left || view.Hit(89,1121)!=Button.None)
                throw new Exception("Reset portrait layout");
        }
        Console.WriteLine("20:9 paper, safe areas, controls, overlay and resize OK");
    }

    static void Verify()
    {
        CheckClock();
        CheckTallScreen();
        using(var frame=new Bitmap(540,960))
        using(var graphics=Graphics.FromImage(frame))
        {
            using (var window=new Desktop())
            {
                if(!window.Text.StartsWith("Good Bounce   |")) throw new Exception("Window title");
                window.DrawToBitmap(frame, new Rectangle(0,0,540,960));
                Console.WriteLine("Desktop form, resources, audio initialization and initial paint OK");
            }
            var practice=Desktop.Practice();
            using(var trial=new Painter(practice))
            {
                trial.Draw(graphics,1);
                frame.Save("Builds/practice.png",ImageFormat.Png);
                practice.Press(trial.View.Hit(162,291));
                if(practice.Page!=Page.Play || practice.Level!=60 || practice.Store!=null)
                    throw new Exception("Practice must start at stage 61 without persistence");
                practice.Start(Course.Count-1);
                if(practice.Level!=Course.Count-1) throw new Exception("Locked practice stage");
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
                press(478,57,Button.Settings);
                snap("settings");
                int policyOpens=0;
                g.OpenPolicy=delegate { policyOpens++; };
                snap("settings-policy");
                press(365,96,Button.Policy);
                g.Ads=new PreviewAds();
                snap("settings-consent");
                press(365,96,Button.Policy);
                if(policyOpens!=2 || g.Page!=Page.Settings || painter.View.Hit(170,326)!=Button.Privacy)
                    throw new Exception("Policy link and consent options must remain independent");
                g.Ads=null;
                g.OpenPolicy=null;
                snap("settings");
                press(402,170,Button.Audio);
                press(421,246,Button.Bigger);
                var controls=painter.View;
                controls.BeginDrag(1,controls.Hit(449,881),881);
                controls.Drag(1,0);
                snap("settings-drag");
                controls.EndDrag(1);
                snap("settings-custom");
                press(247,246,Button.Smaller);
                controls.BeginDrag(1,controls.Hit(335,540),536);
                controls.Drag(1,881);
                controls.EndDrag(1);
                press(402,170,Button.Audio);
                press(270,326,Button.Accept);
                snap("home");
                press(260,820,Button.Map);
                snap("map");
                press(162,291,Button.Stage);
                g.Tick(0.07f,0,false);
                snap("play");
                if(painter.View.Hit(89,881)!=Button.Left || painter.View.Hit(222,881)!=Button.Right ||
                    painter.View.Hit(449,881)!=Button.Jump || painter.View.Hit(210,380)!=Button.Jump)
                    throw new Exception("Notebook touch zones");
                using(var small=new Bitmap(360,640))
                using(var surface=Graphics.FromImage(small))
                {
                    painter.Draw(surface,2f/3);
                    for(int row=1;row<639;row++)
                        if(small.GetPixel(328,row).A<220) throw new Exception("Paper seam at "+row);
                }
                g.Tick(0.02f,0,true);
                if(g.Run.Charged) throw new Exception("Second jump not spent");
                snap("spent");
                for(int i=0;i<150;i++) g.Tick(0.02f,0,false);
                bool hint=false;
                var atlas=System.IO.File.ReadAllLines("Assets/Resources/Sky/ArtIndex.txt");
                string[] hintRect=Array.Find(atlas,line=>line.StartsWith("공중에서 톡! 한 번 더 점프|")).Split('|');
                var tutorial=new View(g,String.Join("\n",atlas),
                    delegate(Sky.Region src,float x,float y,float w,float h,float opacity)
                    {
                        if(src.X==int.Parse(hintRect[1]) && src.Y==int.Parse(hintRect[2]) &&
                            y>750 && y<790 && h>=20 && x>=0 && x+w<=540 && opacity>0.8f) hint=true;
                    });
                tutorial.Draw();
                if(!hint) throw new Exception("First-stage instructions vanished before 3 seconds");
                press(475,58,Button.Pause);
                snap("pause");
                press(425,302,Button.Settings);
                snap("settings-paused");
                press(270,326,Button.Accept);
                snap("pause");
                press(260,575,Button.Accept);
                for(int i=0;i<120;i++) g.Tick(0.02f,-1,false);
                snap("fail");
                g.Ads=new PreviewAds();
                snap("revive");
                if(painter.View.Hit(270,490)!=Button.Revive || painter.View.Hit(270,580)!=Button.Accept)
                    throw new Exception("revive or retry target");
                g.Ads=null;
                press(267,580,Button.Accept);
                for(int i=0;i<Course.Count;i++) g.Record(i,i%4,15);
                for(int i=0;i<Course.Count;i++)
                {
                    g.Start(i);
                    if(i%10==0) snap("world"+i);
                    if(i==99) snap("hundred");
                    for(int k=0;k<7200 && g.Page==Page.Play;k++)
                    {
                        Run r=g.Run;
                        g.Tick(Run.Dt,Pilot.Axis(r),Pilot.Tap(r));
                        if(i==32 && k==460) snap("night");
                    }
                    if(g.Page!=Page.Won || g.Run.Stars!=3) throw new Exception("finish "+i);
                    if(i==Course.Count-1) snap("finish");
                }
                press(270,579,Button.Accept);
                snap("cleared");
                if(g.World!=Course.Worlds-1) throw new Exception("Final world");
                for(int w=Course.Worlds-1;w>=0;w--)
                {
                    painter.Draw(graphics,1);
                    if(g.World!=w) throw new Exception("Skipped world "+w);
                    if(w>0) press(66,172,Button.Previous);
                }
                for(int w=1;w<Course.Worlds;w++)
                {
                    painter.Draw(graphics,1);
                    press(474,172,Button.Next);
                }
                painter.Draw(graphics,1);
                press(378,763,Button.Stage+9);
                if(g.Level!=Course.Count-1) throw new Exception("Last stage button");
                Console.WriteLine("Rendered home, stages, play, pause, fail, all worlds and ending. Pointer actions OK");
            }
        }
    }
}
