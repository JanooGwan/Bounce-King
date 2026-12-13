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

class Painter
{
    public readonly View View;
    readonly Bitmap art, skies;
    Graphics output;
    float zoom;
    readonly ImageAttributes alpha=new ImageAttributes();
    readonly ColorMatrix matrix=new ColorMatrix();

    public Painter(Game game)
    {
        Assembly assembly=typeof(Painter).Assembly;
        art=new Bitmap(assembly.GetManifestResourceStream("Art"));
        skies=new Bitmap(assembly.GetManifestResourceStream("Skies"));
        using(var reader=new StreamReader(assembly.GetManifestResourceStream("Index")))
            View=new View(game,reader.ReadToEnd(),Blit);
    }

    void Blit(Sky.Region src,float x,float y,float w,float h,float opacity)
    {
        var dest=new Rectangle((int)Math.Round(x*zoom),(int)Math.Round(y*zoom),
            Math.Max(1,(int)Math.Round(w*zoom)),Math.Max(1,(int)Math.Round(h*zoom)));
        if(opacity<1)
        {
            matrix.Matrix33=opacity;
            alpha.SetColorMatrix(matrix);
        }
        output.DrawImage(src.Sky?skies:art,dest,src.X,src.Y,src.W,src.H,
            GraphicsUnit.Pixel,opacity<1?alpha:null);
    }

    public void Draw(Graphics graphics,float scale)
    {
        output=graphics;
        zoom=scale;
        View.Draw();
    }
}

sealed class Desktop : Form
{
    readonly Game game=new Game();
    readonly Painter painter;
    readonly Timer timer=new Timer();
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly HashSet<Keys> held=new HashSet<Keys>();
    readonly Dictionary<Cue,SoundPlayer> clips=new Dictionary<Cue,SoundPlayer>();
    Button pointer;
    float zoom;
    double previous;
    readonly string save=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BounceKing","sky-v1.txt");

    public Desktop()
    {
        Text="Bounce King   |   ← →   Space   R   Esc";
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;
        KeyPreview=true;
        zoom=Math.Min(1,(Screen.PrimaryScreen.WorkingArea.Height-66)/960f);
        ClientSize=new Size((int)(540*zoom),(int)(960*zoom));
        painter=new Painter(game);
        if(File.Exists(save)) game.Load(File.ReadAllText(save));
        game.Store=delegate(string data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(save));
            File.WriteAllText(save,data);
        };
        foreach(Cue cue in Enum.GetValues(typeof(Cue))) clips.Add(cue,Clip(cue));
        game.Audio=delegate(Cue cue) { clips[cue].Play(); };
        timer.Interval=15;
        timer.Tick+=Frame;
        timer.Start();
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

    void Frame(object sender,EventArgs e)
    {
        double now=watch.Elapsed.TotalSeconds;
        bool left=held.Contains(Keys.Left) || held.Contains(Keys.A) || pointer==Button.Left;
        bool right=held.Contains(Keys.Right) || held.Contains(Keys.D) || pointer==Button.Right;
        game.Tick((float)(now-previous),(right?1:0)-(left?1:0),false);
        previous=now;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e) { painter.Draw(e.Graphics,zoom); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        pointer=painter.View.Hit(e.X/zoom,e.Y/zoom);
        game.Press(pointer);
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e) { pointer=Button.None; }
    protected override bool IsInputKey(Keys key)
    {
        return key==Keys.Left || key==Keys.Right || base.IsInputKey(key);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(!held.Add(e.KeyCode)) return;
        if(e.KeyCode==Keys.Escape) game.Back();
        if(e.KeyCode==Keys.R && game.Run!=null && game.Page!=Page.Home && game.Page!=Page.Map)
            game.Start(game.Level);
        if(e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter) game.Accept();
    }
    protected override void OnKeyUp(KeyEventArgs e) { held.Remove(e.KeyCode); }
    protected override void OnDeactivate(EventArgs e)
    {
        held.Clear();
        pointer=Button.None;
        if(game.Page==Page.Play) game.Back();
        base.OnDeactivate(e);
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing)
        {
            timer.Dispose();
            foreach(var clip in clips.Values) clip.Dispose();
        }
        base.Dispose(disposing);
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new Desktop());
    }
}
