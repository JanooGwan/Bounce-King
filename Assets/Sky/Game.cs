using System;
using System.Text;
using System.Globalization;

namespace Sky
{
    public enum Page { Home, Map, Play, Pause, Lost, Won, Settings }
    public enum Button { None, Accept, Map, Home, Previous, Next, Retry, Pause, Audio, Left, Right, Jump,
        Settings, Smaller, Bigger, DragHandle, Revive, Privacy, Policy, Stage }

    public enum AdKind { Reward, Interstitial, Privacy }
    public interface IGameAds
    {
        bool RewardReady { get; }
        bool PrivacyRequired { get; }
        bool TryShow(AdKind kind,Action<bool> finished);
    }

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
        public IGameAds Ads;
        public Action OpenPolicy;
        public bool AdBusy { get; private set; }
        public bool CanRevive { get { return Page==Page.Lost && Run!=null && !Run.Revived &&
            !AdBusy && Ads!=null && Ads.RewardReady; } }
        int clears,completed,request;
        long nextBreak;
        bool breakDue;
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
            if (AdBusy || index < 0 || index > Unlocked) return;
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
            if(AdBusy) return;
            if (Page == Page.Settings) Switch(previousPage);
            else if (Page == Page.Play) Switch(Page.Pause);
            else if (Page == Page.Pause) Switch(Page.Play);
            else if (Page == Page.Map) { World=Unlocked/10; Switch(Page.Home); }
            else if (Page != Page.Home) Switch(Page.Map);
        }

        public void Accept()
        {
            if(AdBusy) return;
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
                    if(breakDue && DateTime.UtcNow.Ticks>=nextBreak && Show(AdKind.Interstitial)) break;
                    NextLevel();
                    break;
                case Page.Play: jump=true; break;
            }
        }

        void NextLevel()
        {
            if(Level+1<Course.Count) Start(Level+1);
            else Switch(Page.Map);
        }

        bool Show(AdKind kind)
        {
            if(Ads==null || AdBusy) return false;
            int ticket=++request;
            AdBusy=true;
            if(Ads.TryShow(kind,delegate(bool success)
            {
                if(!AdBusy || ticket!=request) return;
                AdBusy=false;
                if(kind==AdKind.Privacy) return;
                if(success || kind==AdKind.Reward)
                {
                    nextBreak=DateTime.UtcNow.AddSeconds(180).Ticks;
                    Persist();
                }
                if(kind==AdKind.Interstitial) NextLevel();
                else if(success && Page==Page.Lost)
                {
                    Run.Revive();
                    accumulator=0;
                    Switch(Page.Play);
                }
            })) return true;
            AdBusy=false;
            return false;
        }

        public void Press(Button id)
        {
            if (AdBusy || id == Button.None) return;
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
                case Button.Revive: if(CanRevive) Show(AdKind.Reward); break;
                case Button.Privacy: if(Page==Page.Settings && Ads!=null && Ads.PrivacyRequired) Show(AdKind.Privacy); break;
                case Button.Policy: if(Page==Page.Settings && OpenPolicy!=null) OpenPolicy(); break;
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
            if(AdBusy) return;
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
                    clears=(clears+1)%5;
                    breakDue=clears==0;
                    Record(Level,Run.Stars,Run.Revived?0:Run.Time);
                }
                else Switch(Page.Lost);
                break;
            }
        }

        public void Record(int index, int stars, float time)
        {
            if(Ads==null && index<completed && (time==0 || Times[index]>0 && time>=Times[index]) && stars<=Best[index]) return;
            completed=Math.Max(completed,index+1);
            Best[index]=Math.Max(Best[index],stars);
            if(time>0) Times[index]=Times[index] == 0 ? time : Math.Min(Times[index],time);
            Unlocked=Math.Min(Course.Count-1,Math.Max(Unlocked,index+1));
            Persist();
        }

        void Persist() { if (Store != null) Store(Save()); }

        public string Save()
        {
            var data = new StringBuilder(Muted ? "1" : "0");
            data.Append(",").Append(SizeStep).Append(",").Append(LiftStep);
            data.Append(",");
            if(Lift.HasValue) data.Append(Lift.Value.ToString("R",CultureInfo.InvariantCulture));
            data.Append(",").Append(clears).Append(",").Append(nextBreak);
            for (int i=0; i<completed; i++)
                data.Append("|").Append(Best[i]).Append(",").Append(Times[i]==0?"-":Times[i].ToString("R", CultureInfo.InvariantCulture));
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
            if(prefs.Length<5 || !int.TryParse(prefs[4],out clears) || clears<0 || clears>=5) clears=0;
            if(prefs.Length<6 || !long.TryParse(prefs[5],out nextBreak)) nextBreak=0;
            completed=0;
            for(int i=1; i<entries.Length && i<=Course.Count; i++)
            {
                string[] pair=entries[i].Split(',');
                int stars;
                float time=0;
                if(pair.Length!=2 || !int.TryParse(pair[0],out stars) || stars<0 || stars>3) break;
                if(pair[1]!="-" && (!float.TryParse(pair[1],NumberStyles.Float,CultureInfo.InvariantCulture,out time) ||
                    !(time>0 && time<float.MaxValue))) break;
                completed=i;
                Best[i-1]=stars;
                Times[i-1]=time;
                Unlocked=Math.Min(Course.Count-1,i);
            }
            World=Unlocked/10;
        }
    }
}
