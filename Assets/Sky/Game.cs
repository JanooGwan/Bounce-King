using System;
using System.Text;
using System.Globalization;

namespace Sky
{
    public enum Page { Home, Map, Play, Pause, Lost, Won, Settings }
    public enum Button { None, Accept, Map, Home, Previous, Next, Retry, Pause, Audio, Left, Right, Jump,
        Settings, Smaller, Bigger, DragHandle, Stage }

    public sealed class Game
    {
        // Presentation cap. The simulation keeps its own fixed step in Run.Dt.
        public const int MaxFps=120;

        public Page Page;
        public Run Run;
        public readonly int[] Best = new int[Course.Count];
        public readonly float[] Times = new float[Course.Count];
        public int Level, World, Unlocked;
        public bool Muted, Left, Right;
        public int SizeStep { get; private set; }
        public int LiftStep { get; private set; }
        // Null keeps the original five fixed offsets until the first drag.
        public float? Lift { get; private set; }
        Page previousPage;

        public Game()
        {
            SizeStep=2;
            LiftStep=1;
        }

        public Action<Cue> Audio;
        public Action<string> Store;
        public float Clock;
        public float Fraction { get { return Page==Page.Play ? accumulator/Run.Dt : 1; } }
        float accumulator;
        bool jump;

        public void Start(int index)
        {
            if (index < 0 || index > Unlocked) return;
            World = index/10;
            if(Run!=null && Level==index) Run.Restart();
            else
            {
                Level=index;
                Run=new Run(index);
                Run.Sound=Play;
            }
            accumulator = 0;
            Switch(Page.Play);
        }

        void Switch(Page page)
        {
            Page = page;
            Left = Right = jump = false;
        }

        void Play(Cue cue) { if (!Muted && Audio != null) Audio(cue); }

        public void Back()
        {
            if (Page == Page.Settings) Switch(previousPage);
            else if (Page == Page.Play) Switch(Page.Pause);
            else if (Page == Page.Pause) Switch(Page.Play);
            else if (Page == Page.Map) { World=Unlocked/10; Switch(Page.Home); }
            else if (Page != Page.Home) Switch(Page.Map);
        }

        public void Accept()
        {
            switch (Page)
            {
                case Page.Home: Start(Unlocked); break;
                case Page.Map:
                    if (World*10 <= Unlocked) Start(Math.Min(World*10+9,Unlocked));
                    break;
                case Page.Settings:
                case Page.Pause: Back(); break;
                case Page.Lost: Start(Level); break;
                case Page.Won:
                    if (Level+1 < Course.Count) Start(Level+1);
                    else Switch(Page.Map);
                    break;
                case Page.Play: jump=true; break;
            }
        }

        public void Press(Button id)
        {
            if (id == Button.None) return;
            if (Page==Page.Settings && (id==Button.Left || id==Button.Right || id==Button.Jump || id==Button.DragHandle)) return;
            if (id==Button.Audio)
            {
                Muted=!Muted;
                Play(Cue.Tap);
                Persist();
                return;
            }
            if (id >= Button.Stage) { Start(World*10+(int)id-(int)Button.Stage); return; }
            if (id != Button.Jump && id != Button.Left && id != Button.Right) Play(Cue.Tap);
            switch (id)
            {
                case Button.Accept: Accept(); break;
                case Button.Map: Switch(Page.Map); break;
                case Button.Home: World=Unlocked/10; Switch(Page.Home); break;
                case Button.Next: World=Math.Min(Course.Worlds-1,World+1); break;
                case Button.Previous: World=Math.Max(0,World-1); break;
                case Button.Pause: Back(); break;
                case Button.Retry: Start(Level); break;
                case Button.Jump: jump=true; break;
                case Button.Settings:
                    if(Page==Page.Home || Page==Page.Map || Page==Page.Pause)
                    {
                        previousPage=Page;
                        Switch(Page.Settings);
                    }
                    break;
                case Button.Smaller: Resize(SizeStep-1); break;
                case Button.Bigger: Resize(SizeStep+1); break;
            }
        }

        void Resize(int size)
        {
            if(Page!=Page.Settings || size<0 || size>4) return;
            SizeStep=size;
            Persist();
        }

        public void SetLift(float fraction)
        {
            if(Page!=Page.Settings || !(fraction>=0 && fraction<=1) || fraction==Lift) return;
            Lift=fraction;
            Persist();
        }

        public void Tick(float seconds, int axis, bool tap)
        {
            Clock += seconds;
            if (Page != Page.Play) return;
            Left = axis < 0;
            Right = axis > 0;
            jump |= tap;
            accumulator += Math.Min(seconds,0.1f);
            while (accumulator >= Run.Dt)
            {
                accumulator -= Run.Dt;
                Run.Step(axis,jump);
                jump=false;
                if (Run.End == Result.None) continue;
                if (Run.End == Result.Clear)
                {
                    Switch(Page.Won);
                    Record(Level,Run.Stars,Run.Time);
                }
                else Switch(Page.Lost);
                break;
            }
        }

        public void Record(int index, int stars, float time)
        {
            if(Times[index]>0 && time>=Times[index] && stars<=Best[index]) return;
            Best[index]=Math.Max(Best[index],stars);
            Times[index]=Times[index] == 0 ? time : Math.Min(Times[index],time);
            Unlocked=Math.Min(Course.Count-1,Math.Max(Unlocked,index+1));
            Persist();
        }

        void Persist() { if (Store != null) Store(Save()); }

        public string Save()
        {
            var data = new StringBuilder(Muted ? "1" : "0");
            data.Append(",").Append(SizeStep).Append(",").Append(LiftStep);
            if(Lift.HasValue) data.Append(",").Append(Lift.Value.ToString("R",CultureInfo.InvariantCulture));
            for (int i=0; i<Times.Length && Times[i]>0; i++)
                data.Append("|").Append(Best[i]).Append(",").Append(Times[i].ToString("R", CultureInfo.InvariantCulture));
            return data.ToString();
        }

        public void Load(string data)
        {
            if (String.IsNullOrEmpty(data)) return;
            string[] entries=data.Split('|');
            // Older saves contain only the mute flag before the first pipe.
            string[] prefs=entries[0].Split(',');
            Muted=prefs[0]=="1";
            int size,lift;
            SizeStep=prefs.Length>1 && int.TryParse(prefs[1],out size) && size>=0 && size<=4 ? size : 2;
            LiftStep=prefs.Length>2 && int.TryParse(prefs[2],out lift) && lift>=0 && lift<=4 ? lift : 1;
            float fraction;
            Lift=prefs.Length>3 && float.TryParse(prefs[3],NumberStyles.Float,CultureInfo.InvariantCulture,out fraction)
                && fraction>=0 && fraction<=1 ? fraction : (float?)null;
            for(int i=1; i<entries.Length && i<=Course.Count; i++)
            {
                string[] pair=entries[i].Split(',');
                int stars;
                float time;
                if(pair.Length!=2 || !int.TryParse(pair[0],out stars) || stars<0 || stars>3 ||
                    !float.TryParse(pair[1],NumberStyles.Float,CultureInfo.InvariantCulture,out time) ||
                    !(time>0 && time<float.MaxValue)) break;
                Best[i-1]=stars;
                Times[i-1]=time;
                Unlocked=Math.Min(Course.Count-1,i);
            }
            World=Unlocked/10;
        }
    }
}
