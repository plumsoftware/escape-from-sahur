using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using YandexMobileAds;
using YandexMobileAds.Base;
#endif

namespace EscapeFromSahur
{
    public sealed class LevelInterstitial : MonoBehaviour
    {
#if UNITY_ANDROID && !UNITY_EDITOR
#if (SAHUR_RUSTORE && SAHUR_GOOGLEPLAY) || (SAHUR_RUSTORE && SAHUR_APPGALLERY) || (SAHUR_GOOGLEPLAY && SAHUR_APPGALLERY)
#error Only one Sahur store can be selected per Android build profile.
#endif
#if DEVELOPMENT_BUILD
        const string AdUnit="demo-interstitial-yandex";
#elif SAHUR_GOOGLEPLAY
        const string AdUnit="";
#elif SAHUR_APPGALLERY
        const string AdUnit="R-M-20766120-1";
#else
        // RuStore and the original Android Release profile.
        const string AdUnit="R-M-20703641-1";
#endif
        const string LastShownKey="LevelInterstitial.LastShownUtcTicks";
        public static bool CanLoad
        {
            get
            {
                if(string.IsNullOrWhiteSpace(AdUnit))return false;
                if(!long.TryParse(PlayerPrefs.GetString(LastShownKey,""),out long last) || last<=0)
                    return true;
                return DateTime.UtcNow.Ticks-last>10L*TimeSpan.TicksPerMinute;
            }
        }
        InterstitialAdLoader loader;
        Interstitial ad;
        bool loading,displaying,shown;
        int request;

        public IEnumerator Present(Action presenting)
        {
            if(!CanLoad || loading || displaying)yield break;
            int id=++request;
            loading=true;
            float deadline=Time.realtimeSinceStartup+9;
            try
            {
                loader=new InterstitialAdLoader();
                loader.LoadAd(new AdRequest(AdUnit),
                    loaded=>{
                        if(id!=request || !loading) { loaded.Destroy(); return; }
                        ad=loaded;
                        loading=false;
                    },
                    failure=>{
                        if(id!=request)return;
                        loading=false;
                        Debug.LogWarning("[Interstitial] "+failure.Message);
                        GameTelemetry.Track("interstitial_load_failed");
                    });
            }
            catch(Exception e) { Debug.LogWarning(e.Message); loading=false; }
            while(loading && Time.realtimeSinceStartup<deadline) yield return null;
            if(loading)Debug.LogWarning("[Interstitial] Load timed out.");
            if(loading || ad==null) { Release(); yield break; }
            while(!Application.isFocused)yield return null;

            displaying=true;
            shown=false;
            try
            {
                ad.OnAdDismissed+=Dismissed;
                ad.OnAdFailedToShow+=Failed;
                ad.OnAdShown+=Shown;
                ad.Show();
            }
            catch(Exception e) { Debug.LogWarning(e.Message); displaying=false; }
            deadline=Time.realtimeSinceStartup+10;
            bool notified=false;
            while(displaying)
            {
                if(shown && !notified)
                {
                    notified=true;
                    presenting();
                }
                if(!shown && Application.isFocused && Time.realtimeSinceStartup>deadline)
                {
                    Debug.LogWarning("[Interstitial] Show timed out.");
                    break;
                }
                yield return null;
            }
            Release();
        }

        void Shown(object sender,EventArgs args)
        {
            if(sender!=ad || !displaying || shown) return;
            shown=true;
            GameTelemetry.Track("interstitial_shown");
            PlayerPrefs.SetString(LastShownKey,DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
        }
        void Dismissed(object sender,EventArgs args) { if(sender==ad) displaying=false; }
        void Failed(object sender,AdFailureEventArgs args)
        {
            if(sender!=ad)return;
            displaying=false;
            Debug.LogWarning("[Interstitial] "+args.Message);
        }
        void OnDestroy()=>Release();
        void Release()
        {
            request++;
            displaying=false;
            try
            {
                if(loading) loader?.CancelLoading();
                if(ad!=null)
                {
                    ad.OnAdDismissed-=Dismissed;
                    ad.OnAdFailedToShow-=Failed;
                    ad.OnAdShown-=Shown;
                    ad.Destroy();
                }
            }
            catch(Exception e) { Debug.LogWarning(e.Message); }
            loading=false;
            loader=null;
            ad=null;
        }
#else
        public static bool CanLoad=>false;
        public IEnumerator Present(Action presenting) { yield break; }
#endif
    }
}
