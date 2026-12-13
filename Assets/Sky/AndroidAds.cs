#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Sky
{
    // Demo by default. Export-Android.ps1 substitutes both IDs in a private build copy only.
    internal sealed class AndroidAds : IGameAds, IDisposable
    {
        const string RewardId="ca-app-pub-3940256099942544/5224354917";
        const string BreakId="ca-app-pub-3940256099942544/1033173712";
        readonly Action changed;
        RewardedAd reward;
        InterstitialAd interstitial;
        bool initialized,initializing,allowed,disposed,formPending,earned;
        float nextCheck,rewardExpiry,breakExpiry;
        int generation;
        Action<bool> finish;

        public bool RewardReady { get { return reward!=null && reward.CanShowAd(); } }
        public bool PrivacyRequired { get; private set; }

        public AndroidAds(Action refresh)
        {
            changed=refresh;
            // UMP runs before MobileAds.Initialize. Its callbacks also use
            // this queue, so the Unity update hook must already exist.
            GoogleMobileAds.Common.MobileAdsEventExecutor.Initialize();
            MobileAds.RaiseAdEventsOnUnityMainThread=true;
            UpdateConsent();
        }

        void UpdateConsent()
        {
            nextCheck=float.PositiveInfinity;
            ConsentInformation.Update(new ConsentRequestParameters(),error=>
            {
                if(disposed) return;
                if(error!=null) { Debug.LogWarning("AndroidAds: consent update failed: "+error.Message); CheckConsent(); return; }
                formPending=true;
            });
        }

        void CheckConsent()
        {
            if(disposed) return;
            PrivacyRequired=ConsentInformation.PrivacyOptionsRequirementStatus==PrivacyOptionsRequirementStatus.Required;
            allowed=ConsentInformation.CanRequestAds();
            Debug.Log("AndroidAds: can request ads = "+allowed);
            changed();
            nextCheck=Time.realtimeSinceStartup+60;
            if(!allowed) return;
            if(initialized) { Preload(); return; }
            if(initializing) return;
            initializing=true;
            MobileAds.Initialize(status=>
            {
                if(disposed) return;
                initializing=false;
                initialized=status!=null;
                if(initialized && allowed) Preload();
            });
        }

        public void Poll(Page page)
        {
            if(disposed || finish!=null) return;
            // Don't interrupt a run if the consent response arrives after Start.
            if(formPending && page!=Page.Play)
            {
                formPending=false;
                ConsentForm.LoadAndShowConsentFormIfRequired(error=>CheckConsent());
                return;
            }
            float now=Time.realtimeSinceStartup;
            if(now<nextCheck) return;
            if(reward!=null && now>=rewardExpiry) { reward.Destroy(); reward=null; changed(); }
            if(interstitial!=null && now>=breakExpiry) { interstitial.Destroy(); interstitial=null; }
            if(!allowed) UpdateConsent();
            else if(!initialized) CheckConsent();
            else Preload();
        }

        bool loadingReward,loadingBreak;
        void Preload()
        {
            nextCheck=Time.realtimeSinceStartup+45;
            int version=generation;
            if(reward==null && !loadingReward)
            {
                loadingReward=true;
                RewardedAd.Load(RewardId,new AdRequest(),(ad,error)=>
                {
                    if(disposed || version!=generation) { ad?.Destroy(); return; }
                    loadingReward=false;
                    if(error!=null || ad==null) { Debug.LogWarning("AndroidAds: reward load failed: "+error?.GetMessage()); ad?.Destroy(); return; }
                    Debug.Log("AndroidAds: reward ready");
                    reward=ad;
                    rewardExpiry=Time.realtimeSinceStartup+3300;
                    changed();
                });
            }
            if(interstitial==null && !loadingBreak)
            {
                loadingBreak=true;
                InterstitialAd.Load(BreakId,new AdRequest(),(ad,error)=>
                {
                    if(disposed || version!=generation) { ad?.Destroy(); return; }
                    loadingBreak=false;
                    if(error!=null || ad==null) { Debug.LogWarning("AndroidAds: interstitial load failed: "+error?.GetMessage()); ad?.Destroy(); return; }
                    Debug.Log("AndroidAds: interstitial ready");
                    interstitial=ad;
                    breakExpiry=Time.realtimeSinceStartup+3300;
                });
            }
        }

        public bool TryShow(AdKind kind,Action<bool> done)
        {
            if(disposed || finish!=null) return false;
            if(kind==AdKind.Privacy)
            {
                if(!PrivacyRequired) return false;
                finish=done;
                ClearCache();
                allowed=false;
                ConsentForm.ShowPrivacyOptionsForm(error=>
                {
                    if(disposed) return;
                    finish=null;
                    done(error==null);
                    CheckConsent();
                });
                return true;
            }
            bool revive=kind==AdKind.Reward;
            if(!allowed || (revive ? !RewardReady : interstitial==null || !interstitial.CanShowAd())) return false;
            finish=done;
            earned=false;
            try
            {
                if(revive)
                {
                    var ad=reward;
                    ad.OnAdFullScreenContentClosed+=()=>{ if(reward==ad) Close(true,earned); };
                    ad.OnAdFullScreenContentFailed+=error=>{ if(reward==ad) Close(true,false); };
                    ad.Show(prize=>{ if(reward==ad) earned=true; });
                }
                else
                {
                    var ad=interstitial;
                    ad.OnAdFullScreenContentClosed+=()=>{ if(interstitial==ad) Close(false,true); };
                    ad.OnAdFullScreenContentFailed+=error=>{ if(interstitial==ad) Close(false,false); };
                    ad.Show();
                }
            }
            catch(Exception error)
            {
                Debug.LogWarning(error.Message);
                Close(revive,false);
            }
            return true;
        }

        void Close(bool revive,bool success)
        {
            if(disposed || finish==null) return;
            Debug.Log("AndroidAds: "+(revive?"reward":"interstitial")+" completed = "+success);
            var callback=finish;
            finish=null;
            if(revive) { reward.Destroy(); reward=null; }
            else { interstitial.Destroy(); interstitial=null; }
            callback(success);
            changed();
            nextCheck=0;
        }

        void ClearCache()
        {
            generation++;
            loadingReward=loadingBreak=false;
            reward?.Destroy();
            interstitial?.Destroy();
            reward=null;
            interstitial=null;
        }

        public void Dispose()
        {
            disposed=true;
            finish=null;
            ClearCache();
        }
    }
}
#endif
