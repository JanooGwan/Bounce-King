using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sky
{
    // The original scenes remain playable independently. This scene owns the new campaign.
    [RequireComponent(typeof(Camera))]
    public sealed class SkyCampaign : MonoBehaviour
    {
        const string SaveKey="BounceKing.Sky.v1";
        readonly Game game=new Game();
        readonly AudioClip[] clips=new AudioClip[7];
        Camera eye;
        UnityTemple temple;
        int previousRate, previousVSync, previousInterval, screenWidth, screenHeight;
        Rect previousSafe;
        bool idle;
        bool dirty=true;
        AudioSource speaker;
        View view;
        float scale;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidAds ads;
        bool returningFromAd;
#endif

        void Awake()
        {
            previousRate=Application.targetFrameRate;
            previousVSync=QualitySettings.vSyncCount;
            previousInterval=OnDemandRendering.renderFrameInterval;
            OnDemandRendering.renderFrameInterval=1;
            // Desktop vSync overrides the frame cap, including on 144/240 Hz screens.
            if(!Application.isMobilePlatform) QualitySettings.vSyncCount=0;
            Application.targetFrameRate=Application.isMobilePlatform && SystemInfo.systemMemorySize<3000
                ? 30 : Game.MaxFps;
            eye=GetComponent<Camera>();
            eye.orthographic=true;
            eye.allowHDR=false;
            eye.allowMSAA=false;
            eye.farClipPlane=2200;
            temple=new UnityTemple(game);
            view=temple.View;
            game.Load(LoadProgress());
            game.Store=Save;
            Fit();
            speaker=gameObject.AddComponent<AudioSource>();
            foreach(Cue cue in Enum.GetValues(typeof(Cue)))
            {
                float[] samples=Tones.Make(cue);
                var clip=AudioClip.Create(cue.ToString(),samples.Length,1,Tones.Rate,false);
                clip.SetData(samples,0);
                clips[(int)cue]=clip;
            }
            game.Audio=cue=>speaker.PlayOneShot(clips[(int)cue]);
            game.OpenPolicy=()=>Application.OpenURL("https://janoogwan.github.io/privacy/");
#if UNITY_ANDROID && !UNITY_EDITOR
            ads=new AndroidAds(()=>dirty=true);
            game.Ads=ads;
#endif
        }

        static string LoadProgress()
        {
            string current=PlayerPrefs.GetString(SaveKey,"");
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Unity scopes Windows preferences to the product name. Use the
            // previous game's value only until Good Bounce has its own save.
            if(current.Length==0) return PreviousProgress();
#endif
            return current;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [System.Runtime.InteropServices.DllImport("advapi32.dll",
            CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true)]
        static extern int RegGetValueW(IntPtr key,string path,string name,uint flags,
            IntPtr type,[System.Runtime.InteropServices.Out] byte[] data,ref uint length);

        static string PreviousProgress()
        {
#if UNITY_EDITOR_WIN
            const string path=@"Software\Unity\UnityEditor\Janoo Games\Bounce King";
#else
            const string path=@"Software\Janoo Games\Bounce King";
#endif
            // Unity 2022 stores the UTF-8 string under a hashed REG_BINARY name.
            const uint binaryOnly=0x08;
            var user=new IntPtr(unchecked((int)0x80000001));
            byte[] bytes=new byte[8192];
            uint length=(uint)bytes.Length;
            if(RegGetValueW(user,path,SaveKey+"_h188354232",binaryOnly,
                IntPtr.Zero,bytes,ref length)!=0) return "";
            return System.Text.Encoding.UTF8.GetString(bytes,0,(int)length).TrimEnd('\0');
        }
#endif

        static void Save(string data)
        {
            PlayerPrefs.SetString(SaveKey,data);
            PlayerPrefs.Save();
        }

        void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            ads?.Dispose();
#endif
            Application.targetFrameRate=previousRate;
            if(!Application.isMobilePlatform) QualitySettings.vSyncCount=previousVSync;
            OnDemandRendering.renderFrameInterval=previousInterval;
            if(temple!=null) temple.Dispose();
            foreach(AudioClip clip in clips) if(clip) Destroy(clip);
        }

        bool Fit()
        {
            int width=Screen.width, height=Screen.height;
            Rect safe=Screen.safeArea;
            if(width<=0 || height<=0 || safe.width<=0 || safe.height<=0) return false;
            if(width==screenWidth && height==screenHeight && safe==previousSafe) return true;
            screenWidth=width;
            screenHeight=height;
            previousSafe=safe;
            dirty=true;
            scale=view.Fit(safe.width,safe.height,height-safe.yMax,safe.yMin,safe.xMin,width-safe.xMax);
            eye.orthographicSize=height/(2*scale);
            eye.transform.position=new Vector3(width/(2*scale),-eye.orthographicSize,-1100);
            // Folding can change the safe rectangle between two touches.
            // Refresh the targets before this frame reads input.
            temple.Draw();
            return true;
        }

        const int MouseId=-1;
        void Pointer(int id,Vector2 position,bool down,bool up,ref bool left,ref bool right)
        {
            float y=(screenHeight-position.y)/scale;
            if(view.Dragging)
            {
                view.Drag(id,y);
                if(up) view.EndDrag(id);
                return;
            }
            if(up) return;
            Button b=view.Hit(position.x/scale,y);
            if(game.Page==Page.Settings)
            {
                if(!down) return;
                view.BeginDrag(id,b,y);
                if(!view.Dragging) game.Press(b);
            }
            else if(b==Button.Left) left=true;
            else if(b==Button.Right) right=true;
            else if(down) game.Press(b);
        }

        void Update()
        {
            if(!Fit()) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(game.AdBusy) return;
            ads.Poll(game.Page);
            if(returningFromAd)
            {
                dirty=true;
                if(Input.touchCount==0 && !Input.GetMouseButton(0)) returningFromAd=false;
                return;
            }
#endif
            Page last=game.Page;
            int world=game.World;
            bool muted=game.Muted;
            int size=game.SizeStep;
            bool dragging=view.Dragging;
            float previousY=dragging?view.ControlY:0;
            bool left=Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            bool right=Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(game.Page==Page.Home) Application.Quit();
                else game.Back();
            }
            else if(Input.GetKeyDown(KeyCode.R) && game.Page!=Page.Home && game.Page!=Page.Map && game.Page!=Page.Settings)
                game.Start(game.Level);
            else if(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                game.Accept();

            // A held finger can steer, but only the start of a separate tap spends a jump.
            if(last!=game.Page) view.CancelDrag();
            else if(Input.touchCount>0)
            {
                for(int i=0;i<Input.touchCount;i++)
                {
                    Touch t=Input.GetTouch(i);
                    if(t.phase==TouchPhase.Canceled) { view.CancelDrag(t.fingerId); continue; }
                    Page before=game.Page;
                    Pointer(t.fingerId,t.position,t.phase==TouchPhase.Began,t.phase==TouchPhase.Ended,ref left,ref right);
                    if(before!=game.Page) break;
                }
            }
            else if(Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
                Pointer(MouseId,Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),ref left,ref right);
            else if(view.Dragging) view.CancelDrag();

#if UNITY_ANDROID && !UNITY_EDITOR
            if(game.AdBusy)
            {
                returningFromAd=true;
                speaker.Stop();
                return;
            }
#endif
            game.Tick(Time.unscaledDeltaTime,(right?1:0)-(left?1:0),false);
            bool redraw=dirty || last!=game.Page || world!=game.World || muted!=game.Muted ||
                size!=game.SizeStep || dragging!=view.Dragging || (dragging && previousY!=view.ControlY) ||
                game.Page==Page.Home || game.Page==Page.Play;
            // Keep polling input every Update. Only skip renders on unchanged static pages.
            bool resting=!redraw;
            if(idle!=resting)
            {
                idle=resting;
                OnDemandRendering.renderFrameInterval=idle?4:1;
            }
            if(redraw)
            {
                temple.Draw();
                dirty=false;
            }
        }

        void SuspendInput()
        {
            if(view!=null && view.Dragging) { view.CancelDrag(); dirty=true; }
            if(game.Page==Page.Play) { game.Back(); dirty=true; }
        }

        void OnApplicationPause(bool paused) { if(paused) SuspendInput(); }
        void OnApplicationFocus(bool focused) { if(!focused) SuspendInput(); }

    }
}
