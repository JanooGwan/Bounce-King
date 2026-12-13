using System;
using System.Collections.Generic;
using Sky;

// Device panel sizes followed by browser-reported sizes. See docs/phone-screens.md.
// Insets are stress cases, not claims about a specific OS or navigation mode.
static class PhoneCheck
{
    static readonly int[,] sizes={
        {640,1136}, {750,1334}, {1080,1920}, {828,1792}, {1125,2436}, {1080,2340},
        {1170,2532}, {1284,2778}, {1179,2556}, {1290,2796}, {1206,2622}, {1260,2736},
        {1320,2868}, {1440,2960}, {1440,3040}, {1080,2400}, {1440,3200}, {1440,3088},
        {1440,3120}, {720,1600}, {1080,2640}, {1080,2520}, {904,2316}, {1812,2176},
        {968,2376}, {1856,2160}, {1968,2184}, {1248,1972}, {1848,2448}, {2256,2504},
        {1080,2424}, {1280,2856}, {1344,2992}, {1080,2364}, {2076,2152}, {720,1640},
        {1220,2712}, {720,1604}, {720,1612}, {1080,2392}, {1084,2412}, {1280,2800},
        {1440,3168}, {1644,3840}, {414,896}, {384,832}, {360,780}, {412,892},
        {390,844}, {375,667}, {360,800}, {393,873}
    };

    public static void Verify(string index, Dictionary<string,Region> art)
    {
        int cases=0,peak=0;
        var game=new Game { Unlocked=5, OpenPolicy=delegate {} };
        int width=0,height=0,count=0;
        float scale=0;
        bool paperLeft=false,paperRight=false,shade=false;
        int corners=0;
        Region paper=art["paper"];
        var view=new View(game,index,delegate(Region src,float x,float y,float w,float h,float alpha)
        {
            count++;
            if(src.Y==paper.Y && src.H==paper.H && src.X>=paper.X && src.X<paper.X+paper.W)
            {
                bool left=x*scale<0.1f, right=(x+w)*scale>=width-0.1f;
                if(y*scale<=0.1f) corners|=(left?1:0)|(right?2:0);
                if((y+h)*scale>=height-0.1f) corners|=(left?4:0)|(right?8:0);
                if(y*scale<=height/2 && (y+h)*scale>=height/2)
                {
                    paperLeft|=left;
                    paperRight|=right;
                }
            }
            if(src.Equals(art["ink"]) && x*scale<0.1f && y*scale<0.1f &&
               (x+w)*scale>=width-0.1f && (y+h)*scale>=height-0.1f) shade=true;
        });
        Action draw=delegate
        {
            paperLeft=paperRight=shade=false;
            corners=count=0;
            view.Draw();
            peak=Math.Max(peak,count);
            if(corners!=15 || !paperLeft || !paperRight || count>128 ||
                (game.Page==Page.Pause || game.Page==Page.Won || game.Page==Page.Lost) && !shade)
                throw new Exception("Coverage "+width+"x"+height+" "+game.Page+" count "+count);
        };
        Action<float,float,Button> hit=delegate(float x,float y,Button expected)
        {
            if(view.Hit(x/scale,y/scale)!=expected)
                throw new Exception("Touch "+width+"x"+height+" "+game.Page+" "+expected);
        };
        // Sweep the intermediate shapes produced by resizing or unfolding.
        int listed=sizes.GetLength(0);
        for(int i=0;i<listed+181;i++)
        for(int mode=0;mode<4;mode++)
        {
            width=i<listed?sizes[i,0]:1000;
            height=i<listed?sizes[i,1]:1000+10*(i-listed);
            int unit=Math.Min(width,height/2);
            int top=mode==0?0:mode==1?unit/13:unit/6;
            int bottom=mode==0?0:mode==1?unit/25:unit/10;
            int left=mode==3?unit/20:0, right=mode==3?unit/45:0;
            float usable=height-top-bottom, middle=(width+left-right)/2f;
            scale=view.Fit(width-left-right,usable,top,bottom,left,right);
            game.Load("0,2,1");
            game.Press(Button.Home);
            draw();
            hit(width-right-62*scale,top+57*scale,Button.Settings);
            game.Press(Button.Map);
            draw();
            hit(middle+108*scale,top+527*usable/960,Button.Stage+5);
            game.Start(5);
            draw();
            float controls=height-bottom-79*scale;
            hit(width-right-58*scale,top+41*scale,Button.Pause);
            hit(left+89*scale,controls,Button.Left);
            hit(left+222*scale,controls,Button.Right);
            hit(width-right-91*scale,controls,Button.Jump);
            hit(middle,height/2,Button.Jump);
            hit(middle,top-1,Button.None);
            hit(middle,height-bottom+1,Button.None);
            hit(left-1,controls,Button.None);
            hit(width-right+1,controls,Button.None);
            game.Back();
            draw();
            hit(middle+155*scale,top+usable/2-178*scale,Button.Settings);
            game.Press(Button.Settings);
            draw();
            float cy=top+(height/2f-top)/2-30*scale;
            hit(middle+95*scale,cy-114*scale,Button.Policy);
            hit(middle+132*scale,cy-40*scale,Button.Audio);
            hit(middle-23*scale,cy+36*scale,Button.Smaller);
            hit(middle+151*scale,cy+36*scale,Button.Bigger);
            hit(middle,cy+116*scale,Button.Accept);
            game.Press(Button.Smaller);
            game.Press(Button.Smaller);
            for(int size=0;size<5;size++)
            {
                for(int lift=0;lift<5;lift++)
                {
                    if(game.SizeStep!=size) throw new Exception("Settings step");
                    float low=height-bottom-64*scale;
                    float high=height/2f+(96*(8+size)/20f+8)*scale;
                    float y=low+(high-low)*lift/4;
                    float start=top/scale+view.ControlY;
                    draw();
                    Button grabbed=view.Hit((left+89*scale)/scale,start);
                    if(grabbed!=Button.Left) throw new Exception("Missing drag target");
                    view.BeginDrag(3,grabbed,start);
                    view.Drag(3,lift==0?2*height/scale:lift==4?-100:y/scale);
                    view.EndDrag(3);
                    if(Math.Abs(top+view.ControlY*scale-y)>0.1f)
                        throw new Exception("Drag position "+width+"x"+height);
                    float edge=(96*(8+size)/20f+5)*scale;
                    draw();
                    hit(left+89*scale,y,Button.Left);
                    hit(left+222*scale,y,Button.Right);
                    hit(width-right-91*scale,y,Button.Jump);
                    hit(middle+65*scale,y,Button.DragHandle);
                    if(lift==4) hit(left+89*scale,height/2f-1,Button.None);
                    hit(left+89*scale,y-edge,Button.Left);
                    hit(left+89*scale,y-edge-6*scale,Button.None);
                    hit(left+89*scale,height-bottom+1,Button.None);
                    game.Accept();
                    game.Accept();
                    draw();
                    hit(left+89*scale,y-edge,Button.Left);
                    hit(left+89*scale,y-edge-6*scale,Button.Jump);
                    hit(left+222*scale,y,Button.Right);
                    hit(middle+65*scale,y,Button.Jump);
                    if(lift==4) hit(left+89*scale,height/2f-1,Button.Jump);
                    game.Back();
                    game.Press(Button.Settings);
                }
                if(size<4) game.Press(Button.Bigger);
            }
            game.Press(Button.Smaller);
            game.Press(Button.Smaller);
            game.Back();
            draw();
            hit(middle,top+usable/2+100*scale,Button.Accept);
            game.Page=Page.Lost;
            draw();
            game.Page=Page.Won;
            draw();
            hit(middle-91*scale,top+usable/2+185*scale,Button.Retry);
            hit(middle+91*scale,top+usable/2+185*scale,Button.Map);
            cases++;
        }
        // Switch cover -> inner -> cover mid-jump without restarting the course.
        game.Load("0,2,1");
        game.Start(5);
        Run run=game.Run;
        for(int frame=0;game.Page==Page.Play && frame<7200;frame++)
        {
            game.Tick(Run.Dt,Pilot.Axis(run),Pilot.Tap(run));
            if(frame%60!=0) continue;
            bool cover=frame%120==0;
            width=cover?904:1812;
            height=cover?2316:2176;
            scale=view.Fit(width,height-132,84,48);
            draw();
            hit(89*scale,height-48-79*scale,Button.Left);
            hit(width-58*scale,84+41*scale,Button.Pause);
        }
        if(game.Run!=run || game.Page!=Page.Won || run.Stars!=3)
            throw new Exception("Resize during play");
        Console.WriteLine("Verified {0} control layouts in preview and play",cases*25);
        Console.WriteLine("Phone layouts {0}, peak quads {1}, safe area and controls OK",cases,peak);
    }
}
