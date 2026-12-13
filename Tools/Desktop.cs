using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Reflection;
using System.Windows.Forms;
using Sky;
using Button=Sky.Button;
using View=Sky.View;

sealed class Painter : IDisposable
{
    public readonly View View;
    readonly Bitmap art;
    readonly Dictionary<long,Bitmap> images=new Dictionary<long,Bitmap>();
    readonly Dictionary<int,SolidBrush> brushes=new Dictionary<int,SolidBrush>();
    Graphics output;
    float zoom;

    public Painter(Game game)
    {
        Assembly assembly=typeof(Painter).Assembly;
        using(var stream=assembly.GetManifestResourceStream("Art"))
        using(var source=new Bitmap(stream))
        {
            art=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppPArgb);
            using(var canvas=Graphics.FromImage(art)) canvas.DrawImageUnscaled(source,0,0);
        }
        using(var reader=new StreamReader(assembly.GetManifestResourceStream("Index")))
            View=new View(game,reader.ReadToEnd(),Blit);
    }

    void Blit(Sky.Region src,float x,float y,float w,float h,float opacity)
    {
        var dest=new Rectangle((int)Math.Round(x*zoom),(int)Math.Round(y*zoom),
            Math.Max(1,(int)Math.Round(w*zoom)),Math.Max(1,(int)Math.Round(h*zoom)));
        byte alpha=(byte)Math.Round(opacity*255);
        if(src.Flat)
        {
            int id=(src.X<<20)|(src.Y<<8)|alpha;
            SolidBrush brush;
            if(!brushes.TryGetValue(id,out brush))
            {
                brush=new SolidBrush(Color.FromArgb(alpha,art.GetPixel(src.X+5,src.Y+5)));
                brushes.Add(id,brush);
            }
            output.FillRectangle(brush,dest);
            return;
        }
        // Atlas origin, output size and opacity determine a reusable premultiplied tile.
        long key=((long)src.X<<50)|((long)src.Y<<38)|((long)dest.Width<<23)|((long)dest.Height<<8)|alpha;
        Bitmap image;
        if(!images.TryGetValue(key,out image))
        {
            image=new Bitmap(dest.Width,dest.Height,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(image))
            using(var attr=new ImageAttributes())
            {
                if(alpha<255) attr.SetColorMatrix(new ColorMatrix { Matrix33=opacity });
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(art,new Rectangle(0,0,dest.Width,dest.Height),src.X,src.Y,src.W,src.H,GraphicsUnit.Pixel,attr);
            }
            images.Add(key,image);
        }
        output.DrawImageUnscaled(image,dest.X,dest.Y);
    }

    public void Draw(Graphics graphics,float scale)
    {
        output=graphics;
        zoom=scale;
        View.Draw();
    }

    public void Dispose()
    {
        foreach(Bitmap image in images.Values) image.Dispose();
        foreach(SolidBrush brush in brushes.Values) brush.Dispose();
        art.Dispose();
    }
}

sealed class Desktop : Form
{
    readonly Game game;
    readonly Painter painter;
    FrameClock clock;
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly HashSet<Keys> held=new HashSet<Keys>();
    readonly Dictionary<Cue,SoundPlayer> clips=new Dictionary<Cue,SoundPlayer>();
    Button pointer;
    float zoom;
    double previous;
    readonly string save=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BounceKing","sky-v1.txt");

    internal static Game Practice()
    {
        return new Game { Page=Page.Map,World=6,Unlocked=Course.Count-1 };
    }

    public Desktop(bool practice=false)
    {
        game=practice?Practice():new Game();
        Text="Good Bounce   |   ← →   Space   R   Esc";
        if(practice) Text+="  |  연습 · 저장 안 함";
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;
        KeyPreview=true;
        zoom=Math.Min(1,(Screen.PrimaryScreen.WorkingArea.Height-66)/960f);
        ClientSize=new Size((int)(540*zoom),(int)(960*zoom));
        painter=new Painter(game);
        if(!practice)
        {
            if(File.Exists(save)) game.Load(File.ReadAllText(save));
            game.Store=delegate(string data)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(save));
                File.WriteAllText(save,data);
            };
        }
        foreach(Cue cue in Enum.GetValues(typeof(Cue))) clips.Add(cue,Clip(cue));
        game.Audio=delegate(Cue cue) { clips[cue].Play(); };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        previous=watch.Elapsed.TotalSeconds;
        clock=new FrameClock(this,Frame);
        RefreshClock();
    }

    void RefreshClock()
    {
        if(clock==null) return;
        bool idle=WindowState==FormWindowState.Minimized ||
            (game.Page!=Page.Home && game.Page!=Page.Play);
        // Exclude time spent browsing, paused or minimized from the next tick.
        if(clock.Paused && !idle) previous=watch.Elapsed.TotalSeconds;
        clock.Paused=idle;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        RefreshClock();
    }

    static SoundPlayer Clip(Cue cue)
    {
        float[] samples=Tones.Make(cue);
        var stream=new MemoryStream();
        var w=new BinaryWriter(stream);
        w.Write("RIFF".ToCharArray());
        w.Write(36+samples.Length*2);
        w.Write("WAVEfmt ".ToCharArray());
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(Tones.Rate);
        w.Write(Tones.Rate*2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data".ToCharArray());
        w.Write(samples.Length*2);
        foreach(float s in samples) w.Write((short)(32767*s));
        stream.Position=0;
        var player=new SoundPlayer(stream);
        player.Load();
        return player;
    }

    void Frame()
    {
        double now=watch.Elapsed.TotalSeconds;
        bool left=held.Contains(Keys.Left) || held.Contains(Keys.A) || pointer==Button.Left;
        bool right=held.Contains(Keys.Right) || held.Contains(Keys.D) || pointer==Button.Right;
        game.Tick((float)(now-previous),(right?1:0)-(left?1:0),false);
        previous=now;
        if(game.Page==Page.Play || game.Page==Page.Home) Invalidate();
        else RefreshClock();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        painter.Draw(e.Graphics,zoom);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if(e.Button!=MouseButtons.Left) return;
        pointer=painter.View.Hit(e.X/zoom,e.Y/zoom);
        painter.View.BeginDrag(0,pointer,e.Y/zoom);
        if(painter.View.Dragging) pointer=Button.None;
        else game.Press(pointer);
        RefreshClock();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if(!painter.View.Dragging) return;
        painter.View.Drag(0,e.Y/zoom);
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if(e.Button!=MouseButtons.Left) return;
        pointer=Button.None;
        if(!painter.View.Dragging) return;
        painter.View.Drag(0,e.Y/zoom);
        painter.View.EndDrag(0);
        Invalidate();
    }
    protected override bool IsInputKey(Keys key)
    {
        return key==Keys.Left || key==Keys.Right || base.IsInputKey(key);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(!held.Add(e.KeyCode)) return;
        Page before=game.Page;
        if(e.KeyCode==Keys.Escape) game.Back();
        if(e.KeyCode==Keys.R && game.Run!=null && game.Page!=Page.Home && game.Page!=Page.Map && game.Page!=Page.Settings)
            game.Start(game.Level);
        if(e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter) game.Accept();
        if(before!=game.Page) RefreshClock();
    }
    protected override void OnKeyUp(KeyEventArgs e) { held.Remove(e.KeyCode); }
    protected override void OnDeactivate(EventArgs e)
    {
        held.Clear();
        if(painter.View.Dragging) { painter.View.CancelDrag(); Invalidate(); }
        pointer=Button.None;
        if(game.Page==Page.Play) { game.Back(); RefreshClock(); }
        base.OnDeactivate(e);
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing)
        {
            if(clock!=null) { clock.Dispose(); clock=null; }
            painter.Dispose();
            foreach(var clip in clips.Values) clip.Dispose();
        }
        base.Dispose(disposing);
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
#if PRACTICE
        Application.Run(new Desktop(true));
#else
        Application.Run(new Desktop());
#endif
    }
}
