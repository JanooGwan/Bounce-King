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
        Rect bounds;
        float scale;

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
            game.Load(PlayerPrefs.GetString(SaveKey,""));
            game.Store=Save;
            Fit();
            temple.Draw();
            speaker=gameObject.AddComponent<AudioSource>();
            foreach(Cue cue in Enum.GetValues(typeof(Cue)))
            {
                float[] samples=Tones.Make(cue);
                var clip=AudioClip.Create(cue.ToString(),samples.Length,1,Tones.Rate,false);
                clip.SetData(samples,0);
                clips[(int)cue]=clip;
            }
            game.Audio=cue=>speaker.PlayOneShot(clips[(int)cue]);
        }

        static void Save(string data)
        {
            PlayerPrefs.SetString(SaveKey,data);
            PlayerPrefs.Save();
        }

        void OnDestroy()
        {
            Application.targetFrameRate=previousRate;
            if(!Application.isMobilePlatform) QualitySettings.vSyncCount=previousVSync;
            OnDemandRendering.renderFrameInterval=previousInterval;
            if(temple!=null) temple.Dispose();
            foreach(AudioClip clip in clips) if(clip) Destroy(clip);
        }

        void Fit()
        {
            int width=Screen.width, height=Screen.height;
            Rect safe=Screen.safeArea;
            if(width==screenWidth && height==screenHeight && safe==previousSafe) return;
            screenWidth=width;
            screenHeight=height;
            previousSafe=safe;
            dirty=true;
            scale=Mathf.Min(safe.width/540,safe.height/960);
            if(scale<=0) { scale=1; return; }
            eye.orthographicSize=height/(2*scale);
            eye.transform.position=new Vector3(270+(width*0.5f-safe.center.x)/scale,
                -480+(height*0.5f-safe.center.y)/scale,-1100);
            bounds=new Rect(safe.center.x-270*scale,height-safe.center.y-480*scale,
                540*scale,960*scale);
        }

        void Pointer(Vector2 position,bool down,ref bool left,ref bool right)
        {
            Button b=view.Hit((position.x-bounds.x)/scale,(Screen.height-position.y-bounds.y)/scale);
            if(b==Button.Left) left=true;
            else if(b==Button.Right) right=true;
            else if(down) game.Press(b);
        }

        void Update()
        {
            Fit();
            Page last=game.Page;
            int world=game.World;
            bool muted=game.Muted;
            bool left=Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            bool right=Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(game.Page==Page.Home) Application.Quit();
                else game.Back();
            }
            else if(Input.GetKeyDown(KeyCode.R) && game.Page!=Page.Home && game.Page!=Page.Map)
                game.Start(game.Level);
            else if(Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                game.Accept();

            // A held finger can steer, but only the start of a separate tap spends a jump.
            if(Input.touchCount>0)
            {
                for(int i=0;i<Input.touchCount;i++)
                {
                    Touch t=Input.GetTouch(i);
                    if(t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled) continue;
                    Page before=game.Page;
                    Pointer(t.position,t.phase==TouchPhase.Began,ref left,ref right);
                    if(before!=game.Page) break;
                }
            }
            else if(Input.GetMouseButton(0))
                Pointer(Input.mousePosition,Input.GetMouseButtonDown(0),ref left,ref right);

            game.Tick(Time.unscaledDeltaTime,(right?1:0)-(left?1:0),false);
            bool redraw=dirty || last!=game.Page || world!=game.World || muted!=game.Muted ||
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

        void OnApplicationPause(bool paused)
        {
            if(paused && game.Page==Page.Play) { game.Back(); dirty=true; }
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused && game.Page==Page.Play) { game.Back(); dirty=true; }
        }

    }
}
